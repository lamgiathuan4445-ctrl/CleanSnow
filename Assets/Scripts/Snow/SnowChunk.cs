using UnityEngine;
using UnityEngine.Rendering;

namespace CleanSnow.Snow
{
    /// <summary>
    /// Single deformable snow mesh tile managed by SnowGridManager.
    /// Uses pre-allocated vertex/normal/color buffers with no MeshCollider for 60 FPS updates.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SnowChunk : MonoBehaviour
    {
        private MeshFilter meshFilter;
        private MeshRenderer meshRenderer;
        private Mesh mesh;

        private int chunkX;
        private int chunkZ;
        private int quadsPerChunk;
        private int vertsPerSide;
        private float vertexSpacing;

        private Vector3[] vertices;
        private Vector3[] normals;
        private Color[] colors;
        private Vector2[] uvs;
        private int[] triangles;

        public bool HasRemainingSnow { get; private set; }
        public Vector3 WorldCenter { get; private set; }

        public void Initialize(
            int cx,
            int cz,
            int quads,
            float spacing,
            Vector3 gridOriginWorld,
            Material snowMaterial)
        {
            chunkX = cx;
            chunkZ = cz;
            quadsPerChunk = quads;
            vertsPerSide = quads + 1;
            vertexSpacing = spacing;

            float chunkWorldSize = quadsPerChunk * vertexSpacing;
            Vector3 chunkOrigin = new Vector3(
                gridOriginWorld.x + chunkX * chunkWorldSize,
                0f,
                gridOriginWorld.z + chunkZ * chunkWorldSize);

            transform.position = chunkOrigin;
            transform.rotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            WorldCenter = chunkOrigin + new Vector3(chunkWorldSize * 0.5f, 0f, chunkWorldSize * 0.5f);

            meshFilter = GetComponent<MeshFilter>();
            meshRenderer = GetComponent<MeshRenderer>();

            meshRenderer.sharedMaterial = snowMaterial;
            meshRenderer.shadowCastingMode = ShadowCastingMode.On;
            meshRenderer.receiveShadows = true;

            int vertCount = vertsPerSide * vertsPerSide;
            vertices = new Vector3[vertCount];
            normals = new Vector3[vertCount];
            colors = new Color[vertCount];
            uvs = new Vector2[vertCount];
            triangles = new int[quadsPerChunk * quadsPerChunk * 6];

            for (int lz = 0; lz < vertsPerSide; lz++)
            {
                for (int lx = 0; lx < vertsPerSide; lx++)
                {
                    int idx = lz * vertsPerSide + lx;
                    uvs[idx] = new Vector2(
                        (float)lx / quadsPerChunk,
                        (float)lz / quadsPerChunk);
                }
            }

            int triIdx = 0;
            for (int lz = 0; lz < quadsPerChunk; lz++)
            {
                for (int lx = 0; lx < quadsPerChunk; lx++)
                {
                    int v00 = lz * vertsPerSide + lx;
                    int v10 = v00 + 1;
                    int v01 = (lz + 1) * vertsPerSide + lx;
                    int v11 = v01 + 1;

                    // Clockwise winding facing +Y in Unity left-handed space.
                    triangles[triIdx++] = v00;
                    triangles[triIdx++] = v01;
                    triangles[triIdx++] = v11;

                    triangles[triIdx++] = v00;
                    triangles[triIdx++] = v11;
                    triangles[triIdx++] = v10;
                }
            }

            if (mesh == null)
            {
                mesh = new Mesh
                {
                    name = $"SnowChunk_{chunkX}_{chunkZ}_Mesh"
                };
                mesh.MarkDynamic();
            }
            else
            {
                mesh.Clear();
            }

            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.normals = normals;
            mesh.colors = colors;
            mesh.bounds = new Bounds(
                new Vector3(chunkWorldSize * 0.5f, 7.0f, chunkWorldSize * 0.5f),
                new Vector3(chunkWorldSize + 1.0f, 16.0f, chunkWorldSize + 1.0f));

            meshFilter.sharedMesh = mesh;
        }

        public void RebuildFromGrid(SnowGridManager manager)
        {
            if (manager == null || mesh == null)
                return;

            int startGx = chunkX * quadsPerChunk;
            int startGz = chunkZ * quadsPerChunk;
            bool anySnow = false;

            for (int lz = 0; lz < vertsPerSide; lz++)
            {
                int gz = startGz + lz;
                float localZ = lz * vertexSpacing;

                for (int lx = 0; lx < vertsPerSide; lx++)
                {
                    int gx = startGx + lx;
                    int localIdx = lz * vertsPerSide + lx;

                    float snowH = manager.GetHeightAtGrid(gx, gz);
                    if (snowH > manager.ClearedHeightThreshold)
                        anySnow = true;

                    float visualY = manager.GetVisualYAtGrid(gx, gz);
                    vertices[localIdx] = new Vector3(lx * vertexSpacing, visualY, localZ);
                    normals[localIdx] = manager.ComputeGlobalNormal(gx, gz);
                    colors[localIdx] = manager.ComputeVertexColor(gx, gz);
                }
            }

            HasRemainingSnow = anySnow;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.colors = colors;

            if (meshRenderer != null && meshRenderer.enabled != anySnow)
                meshRenderer.enabled = anySnow;
        }

        private void OnDestroy()
        {
            if (mesh != null)
            {
                Destroy(mesh);
                mesh = null;
            }
        }
    }
}
