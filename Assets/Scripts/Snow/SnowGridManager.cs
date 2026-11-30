using System;
using System.Collections.Generic;
using UnityEngine;

namespace CleanSnow.Snow
{
    /// <summary>
    /// Manages a seamless 128m x 128m open deformable snow mesh (16x16 SnowChunks) with Perlin dunes,
    /// giant diggable Gaussian snow mountains (3.5m - 6.5m), elevated slope raycasting,
    /// height-based value rewards, and 98.5% -> 100% auto-completion.
    /// </summary>
    public class SnowGridManager : MonoBehaviour
    {
        public static SnowGridManager Instance { get; private set; }

        [Serializable]
        public struct SafeZone
        {
            public string label;
            public Vector3 center;
            public float radius;
        }

        [Serializable]
        public struct ExclusionBox
        {
            public string label;
            public Vector3 center;
            public Vector3 size;
            public float edgeFeather;
        }

        [Serializable]
        public struct SnowMountainPeak
        {
            public string label;
            public Vector2 centerXZ;
            public float peakHeight;
            public float radius;
        }

        [Header("Chunked Deformable Mesh")]
        [SerializeField] private float mapSize = 160f;
        [SerializeField] private int chunksPerSide = 20;
        [SerializeField] private int quadsPerChunk = 14;
        [SerializeField] private Vector3 mapOriginOffset = new Vector3(-80f, 0f, -32f);
        [SerializeField] private Material snowMaterial;
        [SerializeField] private Transform chunksRoot;

        [Header("Base Terrain Dunes & Mountain Peaks")]
        [SerializeField] private Vector3 baseCenter = new Vector3(0f, 0f, -6f);
        [SerializeField] private float baseClearRadius = 0f;
        [SerializeField] private float baseEdgeTransition = 2.2f;
        [SerializeField] private float innerHeightMin = 0.40f;
        [SerializeField] private float innerHeightMax = 0.70f;
        [SerializeField] private float outerBaseHeightMin = 0.75f;
        [SerializeField] private float outerBaseHeightMax = 1.25f;
        [SerializeField] private float primaryNoiseScale = 0.032f;
        [SerializeField] private float detailNoiseScale = 0.075f;
        [SerializeField] private Vector2 noiseOffset = new Vector2(17.3f, 41.7f);
        [SerializeField] private SnowMountainPeak[] mountainPeaks;

        [Header("Carving, Anti Z-Fighting, Mountain Value & Completion")]
        [SerializeField] private float clearedHeightThreshold = 0.02f;
        [SerializeField] private float buriedVisualY = -0.12f;
        [SerializeField] private float verticalDigScale = 0.65f;
        [SerializeField] private float snowUnitsPerCubicMeter = 1.6f;
        [SerializeField] private float autoCompleteThresholdPercent = 98.5f;

        [Header("Vertex Color Shading (Linear Calibrated)")]
        [SerializeField] private Color snowCrestColor = Color.white;
        [SerializeField] private Color snowIceTintColor = new Color(0.76f, 0.89f, 1.0f, 1f);

        [Header("Indoor Exclusion & Safe Zones")]
        [SerializeField] private ExclusionBox[] indoorExclusionBoxes;
        [SerializeField] private SafeZone[] safeZones;

        private int vertsPerSideGlobal;
        private float vertexSpacing;
        private Vector3 gridOriginWorld;
        private float[] initialHeights;
        private float[] currentHeights;
        private SnowChunk[,] chunks;
        private bool[,] dirtyChunks;
        private bool hasDirtyChunks;
        private readonly List<SnowChunk> activeChunks = new List<SnowChunk>();

        private int lastReportedTenths = -1;

        public float TotalInitialSnow { get; private set; }
        public float RemainingSnow { get; private set; }
        public int ChunkCount => activeChunks.Count;
        public int ActiveSnowVertexCount { get; private set; }
        public float ClearedHeightThreshold => clearedHeightThreshold;
        public float VertexSpacing => vertexSpacing;
        public float MapSize => mapSize;
        public float MaxInitialSnowHeight { get; private set; }
        public bool IsMapCompleted { get; private set; }

        public float ClearedPercent
        {
            get
            {
                if (IsMapCompleted)
                    return 100f;
                if (TotalInitialSnow <= 0f)
                    return 100f;
                return Mathf.Clamp01(1f - (RemainingSnow / TotalInitialSnow)) * 100f;
            }
        }

        public event Action<float> OnSnowProgressChanged;
        public event Action OnMapCleared100Percent;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            EnsureDefaultMountains();
            InitializeSnowField();
        }

        public void EnsureDefaultMountains()
        {
            if (mountainPeaks != null && mountainPeaks.Length >= 6)
                return;

            mountainPeaks = new SnowMountainPeak[]
            {
                new SnowMountainPeak { label = "Peak_TitanNorth", centerXZ = new Vector2(4f, 102f), peakHeight = 7.4f, radius = 26f },
                new SnowMountainPeak { label = "Peak_GlacierNE", centerXZ = new Vector2(48f, 88f), peakHeight = 6.8f, radius = 24f },
                new SnowMountainPeak { label = "Peak_GlacierNW", centerXZ = new Vector2(-48f, 82f), peakHeight = 6.4f, radius = 23f },
                new SnowMountainPeak { label = "Peak_EastRidge", centerXZ = new Vector2(52f, 34f), peakHeight = 5.4f, radius = 20f },
                new SnowMountainPeak { label = "Peak_WestRidge", centerXZ = new Vector2(-50f, 30f), peakHeight = 5.1f, radius = 19f },
                new SnowMountainPeak { label = "Peak_MidDrift", centerXZ = new Vector2(-22f, 52f), peakHeight = 4.3f, radius = 16f },
                new SnowMountainPeak { label = "Peak_SouthDrift", centerXZ = new Vector2(36f, -10f), peakHeight = 4.2f, radius = 15f }
            };
        }

        private void InitializeSnowField()
        {
            if (chunksRoot == null)
                chunksRoot = transform;

            if (snowMaterial == null)
            {
                Shader fallback = Shader.Find("CleanSnow/URP Snow VertexColor") ?? Shader.Find("Universal Render Pipeline/Lit");
                if (fallback != null)
                {
                    snowMaterial = new Material(fallback);
                    snowMaterial.color = Color.white;
                }
            }

            for (int i = chunksRoot.childCount - 1; i >= 0; i--)
                Destroy(chunksRoot.GetChild(i).gameObject);

            EnsureDefaultMountains();

            int totalQuadsPerSide = chunksPerSide * quadsPerChunk;
            vertsPerSideGlobal = totalQuadsPerSide + 1;
            vertexSpacing = mapSize / totalQuadsPerSide;
            gridOriginWorld = mapOriginOffset;

            int totalVerts = vertsPerSideGlobal * vertsPerSideGlobal;
            initialHeights = new float[totalVerts];
            currentHeights = new float[totalVerts];
            chunks = new SnowChunk[chunksPerSide, chunksPerSide];
            dirtyChunks = new bool[chunksPerSide, chunksPerSide];
            activeChunks.Clear();

            float cellArea = vertexSpacing * vertexSpacing;
            TotalInitialSnow = 0f;
            ActiveSnowVertexCount = 0;
            MaxInitialSnowHeight = 0f;
            IsMapCompleted = false;

            for (int gz = 0; gz < vertsPerSideGlobal; gz++)
            {
                float wz = gridOriginWorld.z + gz * vertexSpacing;
                for (int gx = 0; gx < vertsPerSideGlobal; gx++)
                {
                    float wx = gridOriginWorld.x + gx * vertexSpacing;
                    float h = ComputeInitialHeightAtWorld(wx, wz);

                    int idx = GridIndex(gx, gz);
                    initialHeights[idx] = h;
                    currentHeights[idx] = h;

                    if (h > MaxInitialSnowHeight)
                        MaxInitialSnowHeight = h;

                    if (h > clearedHeightThreshold)
                    {
                        TotalInitialSnow += h * cellArea * snowUnitsPerCubicMeter;
                        ActiveSnowVertexCount++;
                    }
                }
            }

            RemainingSnow = TotalInitialSnow;

            for (int cz = 0; cz < chunksPerSide; cz++)
            {
                for (int cx = 0; cx < chunksPerSide; cx++)
                {
                    GameObject go = new GameObject($"SnowChunk_{cx}_{cz}");
                    go.transform.SetParent(chunksRoot, false);
                    go.layer = 0;

                    SnowChunk chunk = go.AddComponent<SnowChunk>();
                    chunk.Initialize(cx, cz, quadsPerChunk, vertexSpacing, gridOriginWorld, snowMaterial);
                    chunk.RebuildFromGrid(this);

                    chunks[cx, cz] = chunk;
                    activeChunks.Add(chunk);
                }
            }

            NotifyProgressIfChanged(force: true);
        }

        private float ComputeInitialHeightAtWorld(float wx, float wz)
        {
            float zoneMask = 1.0f;

            if (indoorExclusionBoxes != null)
            {
                for (int i = 0; i < indoorExclusionBoxes.Length; i++)
                {
                    ExclusionBox box = indoorExclusionBoxes[i];
                    float halfX = Mathf.Max(0f, box.size.x * 0.5f);
                    float halfZ = Mathf.Max(0f, box.size.z * 0.5f);
                    float dx = Mathf.Max(0f, Mathf.Abs(wx - box.center.x) - halfX);
                    float dz = Mathf.Max(0f, Mathf.Abs(wz - box.center.z) - halfZ);
                    float boxDist = Mathf.Sqrt(dx * dx + dz * dz);

                    if (boxDist <= 0.0001f)
                        return 0f;

                    if (box.edgeFeather > 0.01f)
                        zoneMask *= Mathf.SmoothStep(0f, 1f, boxDist / box.edgeFeather);
                }
            }

            float baseDx = wx - baseCenter.x;
            float baseDz = wz - baseCenter.z;
            float distFromBase = Mathf.Sqrt(baseDx * baseDx + baseDz * baseDz);

            if (baseClearRadius > 0.01f)
                zoneMask *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(baseClearRadius, baseClearRadius + baseEdgeTransition, distFromBase));

            if (zoneMask <= 0.001f)
                return 0f;

            if (safeZones != null)
            {
                for (int i = 0; i < safeZones.Length; i++)
                {
                    Vector3 c = safeZones[i].center;
                    float r = safeZones[i].radius;
                    float dx = wx - c.x;
                    float dz = wz - c.z;
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d <= r)
                        return 0f;

                    float safeFade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(r, r + 1.25f, d));
                    zoneMask *= safeFade;
                }
            }

            if (zoneMask <= 0.001f)
                return 0f;

            // Gentle snow near warehouse & ParkedCar (0..22m), deeper wind-sculpted drifts farther out (22..75m).
            float radialT = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(22f, 75f, distFromBase));
            float minH = Mathf.Lerp(innerHeightMin, outerBaseHeightMin, radialT);
            float maxH = Mathf.Lerp(innerHeightMax, outerBaseHeightMax, radialT);

            // 3-octave FBM Perlin Noise for natural wind-carved Snow Planet dunes.
            float n1 = Mathf.PerlinNoise((wx + noiseOffset.x) * primaryNoiseScale, (wz + noiseOffset.y) * primaryNoiseScale);
            float n2 = Mathf.PerlinNoise((wx - noiseOffset.y) * detailNoiseScale, (wz + noiseOffset.x) * detailNoiseScale);
            float n3 = Mathf.PerlinNoise((wx + noiseOffset.x * 2.1f) * 0.17f, (wz - noiseOffset.y * 1.6f) * 0.17f);
            float n = Mathf.Clamp01(n1 * 0.58f + n2 * 0.28f + n3 * 0.14f);

            float baseHeight = Mathf.Lerp(minH, maxH, n);

            // Additive Gaussian snow mountains (4.2m - 7.4m) sculpted directly on deformable SnowChunks.
            float mountainContrib = 0f;
            if (mountainPeaks != null)
            {
                for (int i = 0; i < mountainPeaks.Length; i++)
                {
                    SnowMountainPeak peak = mountainPeaks[i];
                    if (peak.peakHeight <= 0.01f || peak.radius <= 0.1f)
                        continue;

                    float mdx = wx - peak.centerXZ.x;
                    float mdz = wz - peak.centerXZ.y;
                    float distSq = mdx * mdx + mdz * mdz;
                    float sigma = peak.radius * 0.46f;
                    float gauss = Mathf.Exp(-distSq / (2f * sigma * sigma));
                    mountainContrib += peak.peakHeight * gauss * Mathf.Lerp(0.86f, 1.12f, n);
                }
            }

            // Keep mountain bases clear of warehouse & front porch so starting yard stays 0.4m - 0.7m.
            float porchClear = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(14f, 26f, distFromBase));
            float height = (baseHeight + mountainContrib * porchClear) * zoneMask;
            height = Mathf.Min(height, 7.8f);
            return height < 0.05f ? 0f : height;
        }

        private int GridIndex(int gx, int gz) => gz * vertsPerSideGlobal + gx;

        public float GetHeightAtGrid(int gx, int gz)
        {
            int cx = Mathf.Clamp(gx, 0, vertsPerSideGlobal - 1);
            int cz = Mathf.Clamp(gz, 0, vertsPerSideGlobal - 1);
            return currentHeights[GridIndex(cx, cz)];
        }

        public float GetVisualYAtGrid(int gx, int gz)
        {
            float h = GetHeightAtGrid(gx, gz);
            return h <= clearedHeightThreshold ? buriedVisualY : h;
        }

        public Vector3 ComputeGlobalNormal(int gx, int gz)
        {
            float hL = GetVisualYAtGrid(gx - 1, gz);
            float hR = GetVisualYAtGrid(gx + 1, gz);
            float hD = GetVisualYAtGrid(gx, gz - 1);
            float hU = GetVisualYAtGrid(gx, gz + 1);
            return new Vector3(hL - hR, 2f * vertexSpacing, hD - hU).normalized;
        }

        public Color ComputeVertexColor(int gx, int gz)
        {
            int idx = GridIndex(Mathf.Clamp(gx, 0, vertsPerSideGlobal - 1), Mathf.Clamp(gz, 0, vertsPerSideGlobal - 1));
            float h = currentHeights[idx];
            if (h <= clearedHeightThreshold)
                return snowIceTintColor.linear;

            float initH = Mathf.Max(0.01f, initialHeights[idx]);
            float nAvg = 0.25f * (
                GetVisualYAtGrid(gx - 1, gz) +
                GetVisualYAtGrid(gx + 1, gz) +
                GetVisualYAtGrid(gx, gz - 1) +
                GetVisualYAtGrid(gx, gz + 1));

            // Emphasize slope relief & carved walls in ice-blue so 3.5m - 6.5m mountains read clearly.
            float concavity = Mathf.Clamp01((nAvg - h) * 2.4f);
            float carvedExpose = Mathf.Clamp01((initH - h) / initH) * 0.55f;
            float baseDepthTint = Mathf.Clamp01(1f - h / 1.15f) * 0.26f;
            float mountainSlopeTint = initH >= 1.5f ? Mathf.Clamp01(1f - Mathf.Abs(h - initH * 0.5f) / initH) * 0.22f : 0f;

            float tint = Mathf.Clamp01(baseDepthTint + carvedExpose + concavity * 0.60f + mountainSlopeTint);
            return Color.Lerp(snowCrestColor, snowIceTintColor, tint).linear;
        }

        public float GetSnowHeightAtWorldPos(Vector3 worldPos)
        {
            if (currentHeights == null || vertsPerSideGlobal <= 1)
                return 0f;

            float fx = (worldPos.x - gridOriginWorld.x) / vertexSpacing;
            float fz = (worldPos.z - gridOriginWorld.z) / vertexSpacing;

            if (fx < 0f || fx > vertsPerSideGlobal - 1 || fz < 0f || fz > vertsPerSideGlobal - 1)
                return 0f;

            int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, vertsPerSideGlobal - 2);
            int z0 = Mathf.Clamp(Mathf.FloorToInt(fz), 0, vertsPerSideGlobal - 2);
            int x1 = x0 + 1;
            int z1 = z0 + 1;

            float tx = Mathf.Clamp01(fx - x0);
            float tz = Mathf.Clamp01(fz - z0);

            float h00 = currentHeights[GridIndex(x0, z0)];
            float h10 = currentHeights[GridIndex(x1, z0)];
            float h01 = currentHeights[GridIndex(x0, z1)];
            float h11 = currentHeights[GridIndex(x1, z1)];

            float h0 = Mathf.Lerp(h00, h10, tx);
            float h1 = Mathf.Lerp(h01, h11, tx);
            return Mathf.Lerp(h0, h1, tz);
        }

        /// <summary>
        /// World Y a character's feet rest on: snow behaves like packed sand, characters sink `sinkDepth`
        /// into it and stand on the remainder (so tall snow hills/mountains are solid and walkable).
        /// </summary>
        public float GetSupportYAtWorldPos(Vector3 worldPos, float sinkDepth)
        {
            float h = GetSnowHeightAtWorldPos(worldPos);
            return gridOriginWorld.y + Mathf.Max(0f, h - Mathf.Max(0f, sinkDepth));
        }

        /// <summary>
        /// Call right after CharacterController.Move(). The snow mesh has no MeshCollider (for 60 FPS deformation),
        /// so this resolves the character against the heightfield: lifts it onto the snow surface, snaps it down
        /// while walking downhill, and blocks walking straight into steep carved snow walls.
        /// Returns true when the character is standing on snow (treat as grounded).
        /// </summary>
        public bool ResolveCharacterOnSnow(
            CharacterController cc,
            Vector3 previousPosition,
            bool wasGroundedOnSnow,
            float sinkDepth,
            float maxClimbSlope,
            float maxStepUp,
            float snapDownDistance,
            ref float steepBlockedTimer)
        {
            if (cc == null || !cc.enabled || currentHeights == null)
                return false;

            Transform t = cc.transform;
            float scaleY = Mathf.Abs(t.lossyScale.y);
            float footOffset = (cc.center.y - cc.height * 0.5f) * scaleY;

            Vector3 pos = t.position;
            Vector3 horizDelta = new Vector3(pos.x - previousPosition.x, 0f, pos.z - previousPosition.z);
            float run = horizDelta.magnitude;
            float supportOld = GetSupportYAtWorldPos(previousPosition, sinkDepth);

            // 1) Block walking straight into steep snow walls (carved cliffs), with sliding along the wall.
            if (run > 0.0005f)
            {
                if (IsSteepSnowWall(previousPosition, horizDelta, supportOld, sinkDepth, maxClimbSlope, maxStepUp))
                {
                    steepBlockedTimer += Time.deltaTime;

                    // Anti-trap: after pushing for a while the player scrambles up instead of being stuck in a pit.
                    if (steepBlockedTimer < 0.9f)
                    {
                        Vector3 slideX = new Vector3(horizDelta.x, 0f, 0f);
                        Vector3 slideZ = new Vector3(0f, 0f, horizDelta.z);
                        Vector3 allowed = Vector3.zero;
                        if (slideX.sqrMagnitude > 1e-8f && !IsSteepSnowWall(previousPosition, slideX, supportOld, sinkDepth, maxClimbSlope, maxStepUp))
                            allowed = slideX;
                        else if (slideZ.sqrMagnitude > 1e-8f && !IsSteepSnowWall(previousPosition, slideZ, supportOld, sinkDepth, maxClimbSlope, maxStepUp))
                            allowed = slideZ;

                        cc.Move(allowed - horizDelta);
                        pos = t.position;
                    }
                }
                else
                {
                    steepBlockedTimer = 0f;
                }
            }

            // 2) Keep feet on top of the snow surface.
            float feetY = pos.y + footOffset;
            float supportNew = GetSupportYAtWorldPos(pos, sinkDepth);
            bool hasSnowSupport = supportNew > gridOriginWorld.y + 0.005f;

            if (feetY < supportNew - 0.0005f)
            {
                float gap = supportNew - feetY;
                // Gentle slopes snap instantly; tall scrambles rise smoothly instead of teleporting.
                float maxLift = Mathf.Max(0.45f, 9f * Time.deltaTime);
                cc.Move(Vector3.up * Mathf.Min(gap, maxLift));
                return true;
            }

            float above = feetY - supportNew;
            if (hasSnowSupport && wasGroundedOnSnow && above <= snapDownDistance)
            {
                if (above > 0.0005f)
                    cc.Move(Vector3.down * above);
                return true;
            }

            return hasSnowSupport && above <= 0.06f;
        }

        private bool IsSteepSnowWall(Vector3 fromPos, Vector3 horizDelta, float supportFrom, float sinkDepth, float maxClimbSlope, float maxStepUp)
        {
            float run = horizDelta.magnitude;
            if (run <= 1e-5f)
                return false;

            Vector3 dir = horizDelta / run;
            float probeDist = Mathf.Max(run, vertexSpacing * 1.1f);
            float supportProbe = GetSupportYAtWorldPos(fromPos + dir * probeDist, sinkDepth);
            float rise = supportProbe - supportFrom;
            return rise > maxStepUp && rise / probeDist > maxClimbSlope;
        }

        private void LateUpdate()
        {
            if (hasDirtyChunks)
                FlushDirtyChunks();
        }

        public void FlushDirtyChunksNow()
        {
            FlushDirtyChunks();
        }

        public Vector3 GetSnowNormalAtWorldPos(Vector3 worldPos)
        {
            if (currentHeights == null || vertsPerSideGlobal <= 1)
                return Vector3.up;

            float eps = Mathf.Max(0.2f, vertexSpacing);
            float hL = GetSnowHeightAtWorldPos(new Vector3(worldPos.x - eps, 0f, worldPos.z));
            float hR = GetSnowHeightAtWorldPos(new Vector3(worldPos.x + eps, 0f, worldPos.z));
            float hD = GetSnowHeightAtWorldPos(new Vector3(worldPos.x, 0f, worldPos.z - eps));
            float hU = GetSnowHeightAtWorldPos(new Vector3(worldPos.x, 0f, worldPos.z + eps));
            return new Vector3(hL - hR, 2f * eps, hD - hU).normalized;
        }

        /// <summary>
        /// Marches a ray through the heightfield snow mesh in 0.15m steps to hit elevated mountain walls & slopes accurately.
        /// </summary>
        public bool RaycastSnowSurface(Ray ray, float maxDistance, out Vector3 hitPoint)
        {
            hitPoint = Vector3.zero;
            if (currentHeights == null || maxDistance <= 0.1f)
                return false;

            const float step = 0.15f;
            float prevT = 0.0f;

            for (float t = step; t <= maxDistance + 0.001f; t += step)
            {
                float sampleT = Mathf.Min(t, maxDistance);
                Vector3 p = ray.origin + ray.direction * sampleT;
                float snowH = GetSnowHeightAtWorldPos(p);

                if (snowH > clearedHeightThreshold && p.y <= snowH + 0.06f)
                {
                    float lo = prevT;
                    float hi = sampleT;
                    for (int iter = 0; iter < 5; iter++)
                    {
                        float mid = 0.5f * (lo + hi);
                        Vector3 pm = ray.origin + ray.direction * mid;
                        float hm = GetSnowHeightAtWorldPos(pm);
                        if (hm > clearedHeightThreshold && pm.y <= hm + 0.03f)
                            hi = mid;
                        else
                            lo = mid;
                    }

                    Vector3 refined = ray.origin + ray.direction * hi;
                    float refinedH = GetSnowHeightAtWorldPos(refined);
                    hitPoint = new Vector3(refined.x, Mathf.Max(0f, refinedH), refined.z);
                    return true;
                }

                prevT = sampleT;
            }

            return false;
        }

        public bool HasSnowInRadius(Vector3 worldCenter, float radius)
        {
            if (currentHeights == null || radius <= 0f)
                return false;

            GetGridBounds(worldCenter, radius, out int minGx, out int maxGx, out int minGz, out int maxGz);
            float rSq = radius * radius;

            for (int gz = minGz; gz <= maxGz; gz++)
            {
                float wz = gridOriginWorld.z + gz * vertexSpacing;
                float dz = wz - worldCenter.z;
                for (int gx = minGx; gx <= maxGx; gx++)
                {
                    if (currentHeights[GridIndex(gx, gz)] <= clearedHeightThreshold)
                        continue;

                    float wx = gridOriginWorld.x + gx * vertexSpacing;
                    float dx = wx - worldCenter.x;
                    if (dx * dx + dz * dz <= rSq)
                        return true;
                }
            }

            return false;
        }

        public bool IsPointInsideIndoorExclusion(Vector3 worldPos, float extraPadding = 0f)
        {
            if (indoorExclusionBoxes == null)
                return false;

            for (int i = 0; i < indoorExclusionBoxes.Length; i++)
            {
                ExclusionBox box = indoorExclusionBoxes[i];
                float halfX = Mathf.Max(0f, box.size.x * 0.5f) + extraPadding;
                float halfZ = Mathf.Max(0f, box.size.z * 0.5f) + extraPadding;
                if (Mathf.Abs(worldPos.x - box.center.x) <= halfX &&
                    Mathf.Abs(worldPos.z - box.center.z) <= halfZ)
                {
                    return true;
                }
            }

            return false;
        }

        public Vector3 ResolveOutOfIndoorExclusion(Vector3 worldPos, float extraPadding = 0.85f)
        {
            if (indoorExclusionBoxes == null)
                return worldPos;

            Vector3 result = worldPos;
            for (int i = 0; i < indoorExclusionBoxes.Length; i++)
            {
                ExclusionBox box = indoorExclusionBoxes[i];
                float halfX = Mathf.Max(0f, box.size.x * 0.5f) + extraPadding;
                float halfZ = Mathf.Max(0f, box.size.z * 0.5f) + extraPadding;

                float dx = result.x - box.center.x;
                float dz = result.z - box.center.z;
                float penX = halfX - Mathf.Abs(dx);
                float penZ = halfZ - Mathf.Abs(dz);

                if (penX > 0f && penZ > 0f)
                {
                    if (penX < penZ)
                        result.x = box.center.x + (dx >= 0f ? halfX : -halfX);
                    else
                        result.z = box.center.z + (dz >= 0f ? halfZ : -halfZ);
                }
            }

            return result;
        }

        public Vector3 ClampToPlayableBounds(Vector3 worldPos, float margin = 2.0f)
        {
            float minX = gridOriginWorld.x + margin;
            float maxX = gridOriginWorld.x + mapSize - margin;
            float minZ = gridOriginWorld.z + margin;
            float maxZ = gridOriginWorld.z + mapSize - margin;
            return new Vector3(
                Mathf.Clamp(worldPos.x, minX, maxX),
                worldPos.y,
                Mathf.Clamp(worldPos.z, minZ, maxZ));
        }

        public bool HasSnowForClearer(ISnowClearer clearer)
        {
            if (currentHeights == null || clearer == null || clearer.ClearingRadius <= 0f)
                return false;

            float queryRadius = clearer.UseConeClearing ? clearer.ClearingRadius * 1.35f : clearer.ClearingRadius;
            float searchRadius = Mathf.Max(queryRadius, vertexSpacing * 0.90f);
            GetGridBounds(clearer.ClearingOrigin, searchRadius, out int minGx, out int maxGx, out int minGz, out int maxGz);

            float minFallbackDistSq = searchRadius * searchRadius;
            bool hasNearestFallback = false;

            for (int gz = minGz; gz <= maxGz; gz++)
            {
                float wz = gridOriginWorld.z + gz * vertexSpacing;
                float dz = wz - clearer.ClearingOrigin.z;
                for (int gx = minGx; gx <= maxGx; gx++)
                {
                    if (currentHeights[GridIndex(gx, gz)] <= clearedHeightThreshold)
                        continue;

                    float wx = gridOriginWorld.x + gx * vertexSpacing;
                    if (IsPointInsideClearerShape(wx, wz, clearer, out _))
                        return true;

                    float dx = wx - clearer.ClearingOrigin.x;
                    if (dx * dx + dz * dz <= minFallbackDistSq)
                        hasNearestFallback = true;
                }
            }

            return hasNearestFallback && clearer.ClearingRadius < vertexSpacing * 1.5f;
        }

        public float ClearSnowInRadius(ISnowClearer clearer, float maxAllowedAmount, float deltaTime, out Vector3 lastHitWorldPos)
        {
            return ClearSnowInRadius(clearer, maxAllowedAmount, deltaTime, out lastHitWorldPos, out _, out _);
        }

        public float ClearSnowInRadius(
            ISnowClearer clearer,
            float maxAllowedAmount,
            float deltaTime,
            out Vector3 lastHitWorldPos,
            out int brokenLayerTier)
        {
            return ClearSnowInRadius(clearer, maxAllowedAmount, deltaTime, out lastHitWorldPos, out brokenLayerTier, out _);
        }

        public float ClearSnowInRadius(
            ISnowClearer clearer,
            float maxAllowedAmount,
            float deltaTime,
            out Vector3 lastHitWorldPos,
            out int brokenLayerTier,
            out float weightedSnowCollected)
        {
            lastHitWorldPos = clearer != null ? clearer.ClearingOrigin : Vector3.zero;
            brokenLayerTier = 0;
            weightedSnowCollected = 0f;

            if (IsMapCompleted || currentHeights == null || clearer == null || !clearer.CanClearSnow || maxAllowedAmount <= 0f || deltaTime <= 0f)
                return 0f;

            Vector3 origin = clearer.ClearingOrigin;
            float queryRadius = clearer.UseConeClearing ? clearer.ClearingRadius * 1.35f : clearer.ClearingRadius;
            float searchRadius = Mathf.Max(queryRadius, vertexSpacing * 0.90f);
            GetGridBounds(origin, searchRadius, out int minGx, out int maxGx, out int minGz, out int maxGz);

            float cellArea = vertexSpacing * vertexSpacing;
            float snowFactor = cellArea * snowUnitsPerCubicMeter;
            float baseDepthCarve = clearer.ClearingPower * verticalDigScale * deltaTime;
            float totalCollected = 0f;
            bool anyModified = false;
            Vector3 bestHitXZ = origin;
            float bestHitH = 0f;

            int nearestGx = -1;
            int nearestGz = -1;
            float nearestDistSq = searchRadius * searchRadius;

            for (int gz = minGz; gz <= maxGz; gz++)
            {
                float wz = gridOriginWorld.z + gz * vertexSpacing;
                float dz = wz - origin.z;
                for (int gx = minGx; gx <= maxGx; gx++)
                {
                    if (totalCollected >= maxAllowedAmount)
                        break;

                    int idx = GridIndex(gx, gz);
                    float curH = currentHeights[idx];
                    if (curH <= clearedHeightThreshold)
                        continue;

                    float wx = gridOriginWorld.x + gx * vertexSpacing;
                    float dx = wx - origin.x;
                    float dSq = dx * dx + dz * dz;
                    if (dSq < nearestDistSq)
                    {
                        nearestDistSq = dSq;
                        nearestGx = gx;
                        nearestGz = gz;
                    }

                    if (!IsPointInsideClearerShape(wx, wz, clearer, out float shapeWeight))
                        continue;

                    if (TryCarveSingleVertex(
                            gx, gz, idx, wx, wz, shapeWeight, baseDepthCarve, snowFactor, maxAllowedAmount,
                            ref totalCollected, ref weightedSnowCollected, ref brokenLayerTier, ref bestHitH, ref bestHitXZ))
                    {
                        anyModified = true;
                    }
                }
            }

            // Anti-miss safeguard for small radii (such as BareHands 0.75m) landing between grid vertices.
            if (!anyModified && nearestGx >= 0 && totalCollected < maxAllowedAmount)
            {
                int idx = GridIndex(nearestGx, nearestGz);
                float wx = gridOriginWorld.x + nearestGx * vertexSpacing;
                float wz = gridOriginWorld.z + nearestGz * vertexSpacing;
                if (TryCarveSingleVertex(
                        nearestGx, nearestGz, idx, wx, wz, 0.65f, baseDepthCarve, snowFactor, maxAllowedAmount,
                        ref totalCollected, ref weightedSnowCollected, ref brokenLayerTier, ref bestHitH, ref bestHitXZ))
                {
                    anyModified = true;
                }
            }

            if (anyModified)
            {
                lastHitWorldPos = bestHitXZ;

                if (!IsMapCompleted && ClearedPercent >= autoCompleteThresholdPercent)
                {
                    CompleteWholeMap100Percent();
                }
                else
                {
                    NotifyProgressIfChanged(force: false);
                }
            }

            return totalCollected;
        }

        private bool TryCarveSingleVertex(
            int gx,
            int gz,
            int idx,
            float wx,
            float wz,
            float shapeWeight,
            float baseDepthCarve,
            float snowFactor,
            float maxAllowedAmount,
            ref float totalCollected,
            ref float weightedSnowCollected,
            ref int brokenLayerTier,
            ref float bestHitH,
            ref Vector3 bestHitXZ)
        {
            float curH = currentHeights[idx];
            if (curH <= clearedHeightThreshold)
                return false;

            float heightDigBoost = 1.0f + Mathf.Clamp01((curH - 0.8f) / 4.5f) * 1.65f;
            float heightValueMult = 1.0f + Mathf.Clamp01((curH - 0.65f) / 5.0f) * 2.6f;

            float desiredDh = baseDepthCarve * shapeWeight * heightDigBoost;
            float maxPossibleDh = (maxAllowedAmount - totalCollected) / snowFactor;
            float actualDh = Mathf.Min(curH, Mathf.Min(desiredDh, maxPossibleDh));
            if (actualDh <= 0.0001f)
                return false;

            float initH = initialHeights[idx];
            float newH = curH - actualDh;
            float deltaSnowUnits;

            if (newH <= clearedHeightThreshold)
            {
                deltaSnowUnits = curH * snowFactor;
                currentHeights[idx] = 0f;
                ActiveSnowVertexCount = Mathf.Max(0, ActiveSnowVertexCount - 1);

                if (initH >= 1.2f)
                    brokenLayerTier = Mathf.Max(brokenLayerTier, 3);
                else if (initH >= 0.45f)
                    brokenLayerTier = Mathf.Max(brokenLayerTier, 2);
            }
            else
            {
                deltaSnowUnits = actualDh * snowFactor;
                currentHeights[idx] = newH;

                if (initH >= 1.2f && curH > 0.8f && newH <= 0.8f)
                    brokenLayerTier = Mathf.Max(brokenLayerTier, 3);
            }

            totalCollected += deltaSnowUnits;
            weightedSnowCollected += deltaSnowUnits * heightValueMult;
            RemainingSnow = Mathf.Max(0f, RemainingSnow - deltaSnowUnits);

            if (curH > bestHitH)
            {
                bestHitH = curH;
                bestHitXZ = new Vector3(wx, newH, wz);
            }

            MarkVertexAndNeighborsDirty(gx, gz);
            return true;
        }

        /// <summary>
        /// Auto-clears the remaining &lt;=1.5% snow fragments across the whole map and fires OnMapCleared100Percent.
        /// </summary>
        public void ForceClearAllRemainingSnow()
        {
            if (IsMapCompleted)
                return;

            CompleteWholeMap100Percent();
        }

        /// <summary>
        /// Helper for gameplay & Play Mode verification: removes an explicit percentage of remaining snow
        /// and triggers the 98.5% -> 100% auto-complete path naturally.
        /// </summary>
        public void ClearFractionForTest(float targetClearedRatio)
        {
            if (currentHeights == null || IsMapCompleted)
                return;

            int cutZ = Mathf.Clamp(Mathf.RoundToInt(vertsPerSideGlobal * Mathf.Clamp01(targetClearedRatio)), 0, vertsPerSideGlobal - 1);
            float cellArea = vertexSpacing * vertexSpacing;
            float snowFactor = cellArea * snowUnitsPerCubicMeter;

            for (int gz = 0; gz < cutZ; gz++)
            {
                for (int gx = 0; gx < vertsPerSideGlobal; gx++)
                {
                    int idx = GridIndex(gx, gz);
                    float curH = currentHeights[idx];
                    if (curH <= 0f)
                        continue;

                    if (curH > clearedHeightThreshold)
                    {
                        RemainingSnow = Mathf.Max(0f, RemainingSnow - curH * snowFactor);
                        ActiveSnowVertexCount = Mathf.Max(0, ActiveSnowVertexCount - 1);
                    }

                    currentHeights[idx] = 0f;
                    MarkVertexAndNeighborsDirty(gx, gz);
                }
            }

            FlushDirtyChunks();

            if (!IsMapCompleted && ClearedPercent >= autoCompleteThresholdPercent)
                CompleteWholeMap100Percent();
            else
                NotifyProgressIfChanged(force: true);
        }

        private void CompleteWholeMap100Percent()
        {
            IsMapCompleted = true;
            hasDirtyChunks = false;
            RemainingSnow = 0f;
            ActiveSnowVertexCount = 0;

            if (currentHeights != null)
            {
                for (int i = 0; i < currentHeights.Length; i++)
                    currentHeights[i] = 0f;
            }

            for (int cz = 0; cz < chunksPerSide; cz++)
            {
                for (int cx = 0; cx < chunksPerSide; cx++)
                    chunks[cx, cz]?.RebuildFromGrid(this);
            }

            NotifyProgressIfChanged(force: true);
            OnMapCleared100Percent?.Invoke();
        }

        public bool TryFindNearestSnowCell(Vector3 fromPos, int agentSeed, out Vector3 targetPos)
        {
            targetPos = Vector3.zero;
            if (currentHeights == null || activeChunks.Count == 0 || IsMapCompleted)
                return false;

            float best1 = float.MaxValue;
            float best2 = float.MaxValue;
            float best3 = float.MaxValue;
            Vector3 p1 = Vector3.zero;
            Vector3 p2 = Vector3.zero;
            Vector3 p3 = Vector3.zero;
            int found = 0;

            for (int cz = 0; cz < chunksPerSide; cz++)
            {
                for (int cx = 0; cx < chunksPerSide; cx++)
                {
                    SnowChunk chunk = chunks[cx, cz];
                    if (chunk == null || !chunk.HasRemainingSnow)
                        continue;

                    int startGx = cx * quadsPerChunk;
                    int startGz = cz * quadsPerChunk;
                    int endGx = startGx + quadsPerChunk;
                    int endGz = startGz + quadsPerChunk;

                    for (int gz = startGz; gz <= endGz; gz += 2)
                    {
                        float wz = gridOriginWorld.z + gz * vertexSpacing;
                        float dz = wz - fromPos.z;
                        for (int gx = startGx; gx <= endGx; gx += 2)
                        {
                            if (currentHeights[GridIndex(gx, gz)] <= clearedHeightThreshold)
                                continue;

                            float wx = gridOriginWorld.x + gx * vertexSpacing;
                            float dx = wx - fromPos.x;
                            float distSq = dx * dx + dz * dz;
                            Vector3 pos = new Vector3(wx, 0f, wz);

                            if (distSq < best1)
                            {
                                best3 = best2; p3 = p2;
                                best2 = best1; p2 = p1;
                                best1 = distSq; p1 = pos;
                                found++;
                            }
                            else if (distSq < best2)
                            {
                                best3 = best2; p3 = p2;
                                best2 = distSq; p2 = pos;
                                found++;
                            }
                            else if (distSq < best3)
                            {
                                best3 = distSq; p3 = pos;
                                found++;
                            }
                        }
                    }
                }
            }

            if (found == 0)
                return false;

            int pick = Mathf.Abs(agentSeed) % Mathf.Min(3, found);
            targetPos = pick == 0 ? p1 : (pick == 1 ? p2 : p3);
            return true;
        }

        private void MarkVertexAndNeighborsDirty(int gx, int gz)
        {
            for (int oz = -1; oz <= 1; oz++)
            {
                int ngz = Mathf.Clamp(gz + oz, 0, vertsPerSideGlobal - 1);
                int minCz = Mathf.Clamp((ngz - 1) / quadsPerChunk, 0, chunksPerSide - 1);
                int maxCz = Mathf.Clamp(ngz / quadsPerChunk, 0, chunksPerSide - 1);

                for (int ox = -1; ox <= 1; ox++)
                {
                    int ngx = Mathf.Clamp(gx + ox, 0, vertsPerSideGlobal - 1);
                    int minCx = Mathf.Clamp((ngx - 1) / quadsPerChunk, 0, chunksPerSide - 1);
                    int maxCx = Mathf.Clamp(ngx / quadsPerChunk, 0, chunksPerSide - 1);

                    for (int cz = minCz; cz <= maxCz; cz++)
                    {
                        for (int cx = minCx; cx <= maxCx; cx++)
                        {
                            dirtyChunks[cx, cz] = true;
                            hasDirtyChunks = true;
                        }
                    }
                }
            }
        }

        private void FlushDirtyChunks()
        {
            hasDirtyChunks = false;
            if (dirtyChunks == null || chunks == null)
                return;

            for (int cz = 0; cz < chunksPerSide; cz++)
            {
                for (int cx = 0; cx < chunksPerSide; cx++)
                {
                    if (!dirtyChunks[cx, cz])
                        continue;

                    dirtyChunks[cx, cz] = false;
                    chunks[cx, cz]?.RebuildFromGrid(this);
                }
            }
        }

        private static bool IsPointInsideClearerShape(float wx, float wz, ISnowClearer clearer, out float falloffWeight)
        {
            float dx = wx - clearer.ClearingOrigin.x;
            float dz = wz - clearer.ClearingOrigin.z;
            float distSq = dx * dx + dz * dz;
            float r = clearer.ClearingRadius;

            if (!clearer.UseConeClearing)
            {
                if (distSq > r * r)
                {
                    falloffWeight = 0f;
                    return false;
                }

                float t = Mathf.Sqrt(distSq) / Mathf.Max(0.01f, r);
                float exp = Mathf.Clamp(clearer.FalloffExponent, 0.8f, 3.5f);
                falloffWeight = Mathf.Max(0.14f, Mathf.Pow(1f - t * t, exp));
                return true;
            }

            float coreR = r * 0.78f;
            if (distSq <= coreR * coreR)
            {
                float t = Mathf.Sqrt(distSq) / Mathf.Max(0.01f, coreR);
                float exp = Mathf.Clamp(clearer.FalloffExponent, 0.8f, 3.5f);
                falloffWeight = Mathf.Max(0.22f, Mathf.Pow(1f - t * t, exp));
                return true;
            }

            float maxR = r * 1.35f;
            if (distSq > maxR * maxR || distSq < 0.0001f)
            {
                falloffWeight = 0f;
                return false;
            }

            Vector3 fwd = clearer.ClearingForward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.0001f)
            {
                falloffWeight = 0f;
                return false;
            }

            fwd.Normalize();
            float dist = Mathf.Sqrt(distSq);
            float dot = (dx * fwd.x + dz * fwd.z) / dist;
            float minCos = Mathf.Cos(clearer.ConeHalfAngleDegrees * Mathf.Deg2Rad);
            if (dot < minCos)
            {
                falloffWeight = 0f;
                return false;
            }

            float radT = Mathf.Clamp01((dist - coreR) / Mathf.Max(0.01f, maxR - coreR));
            float angT = Mathf.Clamp01((dot - minCos) / Mathf.Max(0.01f, 1f - minCos));
            falloffWeight = Mathf.Max(0.20f, (1f - radT * 0.65f) * Mathf.Lerp(0.45f, 1f, angT));
            return true;
        }

        private void GetGridBounds(Vector3 worldCenter, float radius, out int minGx, out int maxGx, out int minGz, out int maxGz)
        {
            float localX = worldCenter.x - gridOriginWorld.x;
            float localZ = worldCenter.z - gridOriginWorld.z;

            minGx = Mathf.Clamp(Mathf.FloorToInt((localX - radius) / vertexSpacing), 0, vertsPerSideGlobal - 1);
            maxGx = Mathf.Clamp(Mathf.CeilToInt((localX + radius) / vertexSpacing), 0, vertsPerSideGlobal - 1);
            minGz = Mathf.Clamp(Mathf.FloorToInt((localZ - radius) / vertexSpacing), 0, vertsPerSideGlobal - 1);
            maxGz = Mathf.Clamp(Mathf.CeilToInt((localZ + radius) / vertexSpacing), 0, vertsPerSideGlobal - 1);
        }

        private void NotifyProgressIfChanged(bool force)
        {
            float pct = ClearedPercent;
            int tenths = Mathf.FloorToInt(pct * 10f);
            if (force || tenths != lastReportedTenths || RemainingSnow <= 0.001f || IsMapCompleted)
            {
                lastReportedTenths = tenths;
                OnSnowProgressChanged?.Invoke(pct);
            }
        }
    }
}
