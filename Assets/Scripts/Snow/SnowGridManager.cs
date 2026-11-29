using System;
using System.Collections.Generic;
using UnityEngine;
using CleanSnow.Core;

namespace CleanSnow.Snow
{
    /// <summary>
    /// Manages a seamless 128m x 128m chunked deformable snow mesh (16x16 SnowChunks) with Perlin drifts,
    /// 4 unlockable snow zones, smooth falloff carving, 98.5%->100% zone auto-clear, and AI target lookup.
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

        [Header("Chunked Deformable Mesh")]
        [SerializeField] private float mapSize = 128f;
        [SerializeField] private int chunksPerSide = 16;
        [SerializeField] private int quadsPerChunk = 14;
        [SerializeField] private Vector3 mapOriginOffset = new Vector3(-64f, 0f, -24f);
        [SerializeField] private Material snowMaterial;
        [SerializeField] private Transform chunksRoot;

        [Header("Perlin Dunes & Base Safe Transition")]
        [SerializeField] private Vector3 baseCenter = new Vector3(0f, 0f, -6f);
        [SerializeField] private float baseClearRadius = 0f;
        [SerializeField] private float baseEdgeTransition = 2.0f;
        [SerializeField] private float primaryNoiseScale = 0.052f;
        [SerializeField] private float detailNoiseScale = 0.135f;
        [SerializeField] private Vector2 noiseOffset = new Vector2(17.3f, 41.7f);

        [Header("Carving, Anti Z-Fighting & Snow Value")]
        [SerializeField] private float clearedHeightThreshold = 0.01f;
        [SerializeField] private float buriedVisualY = -0.08f;
        [SerializeField] private float verticalDigScale = 0.55f;
        [SerializeField] private float snowUnitsPerCubicMeter = 1.8f;

        [Header("Vertex Color Shading (Linear Calibrated)")]
        [SerializeField] private Color snowCrestColor = Color.white;
        [SerializeField] private Color snowIceTintColor = new Color(0.863f, 0.933f, 1.0f, 1f);

        [Header("Indoor Exclusion & Safe Zones")]
        [SerializeField] private ExclusionBox[] indoorExclusionBoxes;
        [SerializeField] private SafeZone[] safeZones;

        private int vertsPerSideGlobal;
        private float vertexSpacing;
        private Vector3 gridOriginWorld;
        private float[] initialHeights;
        private float[] currentHeights;
        private int[] vertexZoneIndices;
        private SnowChunk[,] chunks;
        private bool[,] dirtyChunks;
        private readonly List<SnowChunk> activeChunks = new List<SnowChunk>();
        private readonly float[] zoneRemovedScratch = new float[8];

        private int lastReportedTenths = -1;

        public float TotalInitialSnow { get; private set; }
        public float RemainingSnow { get; private set; }
        public int ChunkCount => activeChunks.Count;
        public int ActiveSnowVertexCount { get; private set; }
        public float ClearedHeightThreshold => clearedHeightThreshold;
        public float VertexSpacing => vertexSpacing;
        public float MapSize => mapSize;

        public float ClearedPercent
        {
            get
            {
                if (ZoneManager.Instance != null && ZoneManager.Instance.AllZonesCompleted)
                    return 100f;
                if (TotalInitialSnow <= 0f)
                    return 100f;
                return Mathf.Clamp01(1f - (RemainingSnow / TotalInitialSnow)) * 100f;
            }
        }

        public event Action<float> OnSnowProgressChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            InitializeSnowField();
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

            ZoneManager zoneMgr = ZoneManager.Instance != null ? ZoneManager.Instance : FindFirstObjectByType<ZoneManager>();
            if (zoneMgr != null)
            {
                zoneMgr.EnsureDefaultZones();
                zoneMgr.ResetSnowTotals();
            }

            int totalQuadsPerSide = chunksPerSide * quadsPerChunk;
            vertsPerSideGlobal = totalQuadsPerSide + 1;
            vertexSpacing = mapSize / totalQuadsPerSide;
            gridOriginWorld = mapOriginOffset;

            int totalVerts = vertsPerSideGlobal * vertsPerSideGlobal;
            initialHeights = new float[totalVerts];
            currentHeights = new float[totalVerts];
            vertexZoneIndices = new int[totalVerts];
            chunks = new SnowChunk[chunksPerSide, chunksPerSide];
            dirtyChunks = new bool[chunksPerSide, chunksPerSide];
            activeChunks.Clear();

            float cellArea = vertexSpacing * vertexSpacing;
            TotalInitialSnow = 0f;
            ActiveSnowVertexCount = 0;

            for (int gz = 0; gz < vertsPerSideGlobal; gz++)
            {
                float wz = gridOriginWorld.z + gz * vertexSpacing;
                for (int gx = 0; gx < vertsPerSideGlobal; gx++)
                {
                    float wx = gridOriginWorld.x + gx * vertexSpacing;
                    int zoneIdx = zoneMgr != null ? zoneMgr.GetZoneIndexAtWorldPos(wx, wz) : 0;
                    float h = ComputeInitialHeightAtWorld(wx, wz, zoneIdx, zoneMgr);

                    int idx = GridIndex(gx, gz);
                    vertexZoneIndices[idx] = zoneIdx;
                    initialHeights[idx] = h;
                    currentHeights[idx] = h;

                    if (h > clearedHeightThreshold)
                    {
                        float snowVol = h * cellArea * snowUnitsPerCubicMeter;
                        TotalInitialSnow += snowVol;
                        ActiveSnowVertexCount++;
                        zoneMgr?.RegisterZoneInitialSnow(zoneIdx, snowVol);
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

        private float ComputeInitialHeightAtWorld(float wx, float wz, int zoneIdx, ZoneManager zoneMgr)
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

            float targetH = zoneMgr != null ? zoneMgr.GetZoneTargetHeight(zoneIdx) : 0.4f;
            float minH = targetH * 0.84f;
            float maxH = targetH * 1.18f;

            float n1 = Mathf.PerlinNoise((wx + noiseOffset.x) * primaryNoiseScale, (wz + noiseOffset.y) * primaryNoiseScale);
            float n2 = Mathf.PerlinNoise((wx - noiseOffset.y) * detailNoiseScale, (wz + noiseOffset.x) * detailNoiseScale);
            float n = Mathf.Clamp01(n1 * 0.72f + n2 * 0.28f);

            float height = Mathf.Lerp(minH, maxH, n) * zoneMask;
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

            float concavity = Mathf.Clamp01((nAvg - h) * 3.0f);
            float carvedExpose = Mathf.Clamp01((initH - h) / initH) * 0.45f;
            float baseDepthTint = Mathf.Clamp01(1f - h / 0.85f) * 0.25f;
            float deepZoneShade = initH >= 0.65f ? (1f - Mathf.Clamp01(h / initH)) * 0.28f : 0f;

            float tint = Mathf.Clamp01(baseDepthTint + carvedExpose + concavity * 0.55f + deepZoneShade);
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

        public bool HasSnowInRadius(Vector3 worldCenter, float radius)
        {
            if (currentHeights == null || radius <= 0f)
                return false;

            ZoneManager zoneMgr = ZoneManager.Instance;
            GetGridBounds(worldCenter, radius, out int minGx, out int maxGx, out int minGz, out int maxGz);
            float rSq = radius * radius;

            for (int gz = minGz; gz <= maxGz; gz++)
            {
                float wz = gridOriginWorld.z + gz * vertexSpacing;
                float dz = wz - worldCenter.z;
                for (int gx = minGx; gx <= maxGx; gx++)
                {
                    int idx = GridIndex(gx, gz);
                    if (currentHeights[idx] <= clearedHeightThreshold)
                        continue;

                    if (zoneMgr != null && !zoneMgr.IsZoneUnlocked(vertexZoneIndices[idx]))
                        continue;

                    float wx = gridOriginWorld.x + gx * vertexSpacing;
                    float dx = wx - worldCenter.x;
                    if (dx * dx + dz * dz <= rSq)
                        return true;
                }
            }

            return false;
        }

        public bool HasSnowForClearer(ISnowClearer clearer)
        {
            if (currentHeights == null || clearer == null || clearer.ClearingRadius <= 0f)
                return false;

            ZoneManager zoneMgr = ZoneManager.Instance;
            float queryRadius = clearer.UseConeClearing ? clearer.ClearingRadius * 1.35f : clearer.ClearingRadius;
            GetGridBounds(clearer.ClearingOrigin, queryRadius, out int minGx, out int maxGx, out int minGz, out int maxGz);

            for (int gz = minGz; gz <= maxGz; gz++)
            {
                float wz = gridOriginWorld.z + gz * vertexSpacing;
                for (int gx = minGx; gx <= maxGx; gx++)
                {
                    int idx = GridIndex(gx, gz);
                    if (currentHeights[idx] <= clearedHeightThreshold)
                        continue;

                    if (zoneMgr != null && !zoneMgr.IsZoneUnlocked(vertexZoneIndices[idx]))
                        continue;

                    float wx = gridOriginWorld.x + gx * vertexSpacing;
                    if (IsPointInsideClearerShape(wx, wz, clearer, out _))
                        return true;
                }
            }

            return false;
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

            if (currentHeights == null || clearer == null || !clearer.CanClearSnow || maxAllowedAmount <= 0f || deltaTime <= 0f)
                return 0f;

            ZoneManager zoneMgr = ZoneManager.Instance;
            Array.Clear(zoneRemovedScratch, 0, zoneRemovedScratch.Length);

            Vector3 origin = clearer.ClearingOrigin;
            float queryRadius = clearer.UseConeClearing ? clearer.ClearingRadius * 1.35f : clearer.ClearingRadius;
            GetGridBounds(origin, queryRadius, out int minGx, out int maxGx, out int minGz, out int maxGz);

            float cellArea = vertexSpacing * vertexSpacing;
            float snowFactor = cellArea * snowUnitsPerCubicMeter;
            float baseDepthCarve = clearer.ClearingPower * verticalDigScale * deltaTime;
            float totalCollected = 0f;
            bool anyModified = false;
            Vector3 bestHitXZ = origin;
            float bestHitH = 0f;

            for (int gz = minGz; gz <= maxGz; gz++)
            {
                float wz = gridOriginWorld.z + gz * vertexSpacing;
                for (int gx = minGx; gx <= maxGx; gx++)
                {
                    if (totalCollected >= maxAllowedAmount)
                        break;

                    int idx = GridIndex(gx, gz);
                    float curH = currentHeights[idx];
                    if (curH <= clearedHeightThreshold)
                        continue;

                    int zoneIdx = vertexZoneIndices[idx];
                    if (zoneMgr != null && !zoneMgr.IsZoneUnlocked(zoneIdx))
                        continue;

                    float wx = gridOriginWorld.x + gx * vertexSpacing;
                    if (!IsPointInsideClearerShape(wx, wz, clearer, out float shapeWeight))
                        continue;

                    float desiredDh = baseDepthCarve * shapeWeight;
                    float maxPossibleDh = (maxAllowedAmount - totalCollected) / snowFactor;
                    float actualDh = Mathf.Min(curH, Mathf.Min(desiredDh, maxPossibleDh));
                    if (actualDh <= 0.0001f)
                        continue;

                    float initH = initialHeights[idx];
                    float newH = curH - actualDh;
                    float deltaSnowUnits;

                    if (newH <= clearedHeightThreshold)
                    {
                        deltaSnowUnits = curH * snowFactor;
                        currentHeights[idx] = 0f;
                        ActiveSnowVertexCount = Mathf.Max(0, ActiveSnowVertexCount - 1);

                        if (initH >= 0.65f)
                            brokenLayerTier = Mathf.Max(brokenLayerTier, 3);
                        else if (initH >= 0.30f)
                            brokenLayerTier = Mathf.Max(brokenLayerTier, 2);
                    }
                    else
                    {
                        deltaSnowUnits = actualDh * snowFactor;
                        currentHeights[idx] = newH;

                        if (initH >= 0.65f && curH > 0.58f && newH <= 0.58f)
                            brokenLayerTier = Mathf.Max(brokenLayerTier, 3);
                    }

                    float zoneMult = zoneMgr != null ? zoneMgr.GetZoneCoinMultiplier(zoneIdx) : 1.0f;
                    totalCollected += deltaSnowUnits;
                    weightedSnowCollected += deltaSnowUnits * zoneMult;
                    RemainingSnow = Mathf.Max(0f, RemainingSnow - deltaSnowUnits);

                    if (zoneIdx >= 0 && zoneIdx < zoneRemovedScratch.Length)
                        zoneRemovedScratch[zoneIdx] += deltaSnowUnits;

                    anyModified = true;

                    if (curH > bestHitH)
                    {
                        bestHitH = curH;
                        bestHitXZ = new Vector3(wx, newH, wz);
                    }

                    MarkVertexAndNeighborsDirty(gx, gz);
                }
            }

            if (anyModified)
            {
                FlushDirtyChunks();
                lastHitWorldPos = bestHitXZ;

                if (zoneMgr != null)
                {
                    int zoneCount = Mathf.Min(zoneMgr.ZoneCount, zoneRemovedScratch.Length);
                    for (int z = 0; z < zoneCount; z++)
                    {
                        if (zoneRemovedScratch[z] > 0f)
                            zoneMgr.NotifyZoneSnowRemoved(z, zoneRemovedScratch[z]);
                    }
                }

                NotifyProgressIfChanged(force: false);
            }

            return totalCollected;
        }

        /// <summary>
        /// Immediately clears all leftover snow vertices inside a zone (triggered at 98.5% -> 100% auto-complete).
        /// </summary>
        public void ForceClearZone(int zoneIndex)
        {
            if (currentHeights == null || vertexZoneIndices == null)
                return;

            float cellArea = vertexSpacing * vertexSpacing;
            float snowFactor = cellArea * snowUnitsPerCubicMeter;
            bool anyModified = false;

            for (int gz = 0; gz < vertsPerSideGlobal; gz++)
            {
                for (int gx = 0; gx < vertsPerSideGlobal; gx++)
                {
                    int idx = GridIndex(gx, gz);
                    if (vertexZoneIndices[idx] != zoneIndex)
                        continue;

                    float curH = currentHeights[idx];
                    if (curH <= 0f)
                        continue;

                    if (curH > clearedHeightThreshold)
                    {
                        float leftover = curH * snowFactor;
                        RemainingSnow = Mathf.Max(0f, RemainingSnow - leftover);
                        ActiveSnowVertexCount = Mathf.Max(0, ActiveSnowVertexCount - 1);
                    }

                    currentHeights[idx] = 0f;
                    anyModified = true;
                    MarkVertexAndNeighborsDirty(gx, gz);
                }
            }

            if (anyModified)
                FlushDirtyChunks();

            NotifyProgressIfChanged(force: true);
        }

        public bool TryFindNearestSnowCell(Vector3 fromPos, int agentSeed, out Vector3 targetPos)
        {
            targetPos = Vector3.zero;
            if (currentHeights == null || activeChunks.Count == 0)
                return false;

            ZoneManager zoneMgr = ZoneManager.Instance;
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
                            int idx = GridIndex(gx, gz);
                            if (currentHeights[idx] <= clearedHeightThreshold)
                                continue;

                            if (zoneMgr != null && !zoneMgr.IsZoneUnlocked(vertexZoneIndices[idx]))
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
                            dirtyChunks[cx, cz] = true;
                    }
                }
            }
        }

        private void FlushDirtyChunks()
        {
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
                falloffWeight = Mathf.Max(0.18f, Mathf.Pow(1f - t * t, 1.35f));
                return true;
            }

            float coreR = r * 0.78f;
            if (distSq <= coreR * coreR)
            {
                float t = Mathf.Sqrt(distSq) / Mathf.Max(0.01f, coreR);
                falloffWeight = Mathf.Max(0.25f, Mathf.Pow(1f - t * t, 1.2f));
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
            if (force || tenths != lastReportedTenths || RemainingSnow <= 0.001f)
            {
                lastReportedTenths = tenths;
                OnSnowProgressChanged?.Invoke(pct);
            }
        }
    }
}
