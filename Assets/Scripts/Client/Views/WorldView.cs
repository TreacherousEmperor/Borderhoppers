using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    /// <summary>
    /// Vykreslí svět jako low-poly mesh rozdělený na chunky (frustum culling po částech,
    /// levná aktualizace jedné oblasti). Žádné colliders; picking řeší TerrainSurface.
    /// Neobsahuje herní logiku, jen čte World.
    /// </summary>
    public sealed class WorldView : MonoBehaviour
    {
        [SerializeField] Material material;                    // volitelné: materiál s vertex colors
        [SerializeField] float heightScale = 6f;
        [SerializeField, Tooltip("Velikost chunku ve světových jednotkách")] float chunkSize = 25f;
        [SerializeField] Vector3 lightDir = new Vector3(-0.5f, 1f, -0.4f);
        [SerializeField] bool drawGizmos = true;

        public TerrainSurface Surface { get; private set; }

        sealed class Chunk
        {
            public GameObject go;
            public Mesh mesh;
            public readonly List<Cell> cells = new List<Cell>();
            public readonly List<Corner> rivers = new List<Corner>();
        }

        World world;
        Chunk[] chunks;
        int[] chunkOfCell;
        int chunksX, chunksY;
        Material activeMaterial, runtimeMaterial;
        Vector3 light;

        // sdílené buffery (znovupoužité mezi chunky, žádné alokace při rebuildu)
        readonly List<Vector3> verts = new List<Vector3>(8192);
        readonly List<Color32> cols = new List<Color32>(8192);
        readonly List<int> tris = new List<int>(8192);

        void OnDestroy() => Clear();

        // ------------------------------------------------------------ veřejné API
        public void Build(World w)
        {
            Clear();
            world = w;
            Surface = new TerrainSurface(w, transform, heightScale);
            light = lightDir.normalized;
            activeMaterial = GetMaterial();

            chunksX = Mathf.Max(1, Mathf.CeilToInt(w.width / chunkSize));
            chunksY = Mathf.Max(1, Mathf.CeilToInt(w.height / chunkSize));
            chunks = new Chunk[chunksX * chunksY];
            chunkOfCell = new int[w.cells.Count];

            foreach (var c in w.cells)
            {
                int ci = ChunkIndex(c.center);
                chunkOfCell[c.id] = ci;
                GetChunk(ci).cells.Add(c);
            }
            foreach (var cn in w.corners)
                if (cn.river > 0 && cn.down != null) GetChunk(ChunkIndex(cn.pos)).rivers.Add(cn);

            foreach (var ch in chunks)
                if (ch != null) BuildChunkMesh(ch);
        }

        /// <summary>Přestaví jen chunk, ve kterém leží buňka (např. po změně vlastníka nebo terénu).</summary>
        public void RefreshCell(Cell cell)
        {
            if (chunks == null) return;
            BuildChunkMesh(chunks[chunkOfCell[cell.id]]);
        }

        // ------------------------------------------------------------ chunky
        int ChunkIndex(Vector2 p)
        {
            int cx = Mathf.Clamp((int)(p.x / chunkSize), 0, chunksX - 1);
            int cy = Mathf.Clamp((int)(p.y / chunkSize), 0, chunksY - 1);
            return cy * chunksX + cx;
        }

        Chunk GetChunk(int index)
        {
            var ch = chunks[index];
            if (ch != null) return ch;

            ch = new Chunk();
            ch.go = new GameObject($"Chunk {index % chunksX}_{index / chunksX}");
            ch.go.transform.SetParent(transform, false);
            ch.mesh = new Mesh { name = ch.go.name };

            ch.go.AddComponent<MeshFilter>().sharedMesh = ch.mesh;
            var mr = ch.go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = activeMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            chunks[index] = ch;
            return ch;
        }

        void BuildChunkMesh(Chunk ch)
        {
            verts.Clear(); cols.Clear(); tris.Clear();

            foreach (var cell in ch.cells)
            {
                Vector3 ctr = new Vector3(cell.center.x, Surface.CellY(cell), cell.center.y);
                Color32 col = CellColor(cell);
                int n = cell.corners.Length;
                for (int k = 0; k < n; k++)
                {
                    var a = cell.corners[k];
                    var b = cell.corners[(k + 1) % n];
                    AddTri(ctr,
                           new Vector3(a.pos.x, Surface.CornerY(a), a.pos.y),
                           new Vector3(b.pos.x, Surface.CornerY(b), b.pos.y), col);
                }
            }

            // řeky: úzké pásy po hranách, šířka podle objemu
            Color32 riverCol = new Color(0.20f, 0.45f, 0.85f);
            foreach (var cn in ch.rivers)
            {
                Vector3 a = new Vector3(cn.pos.x, Surface.CornerY(cn) + 0.04f, cn.pos.y);
                Vector3 b = new Vector3(cn.down.pos.x, Surface.CornerY(cn.down) + 0.04f, cn.down.pos.y);
                Vector3 dir = b - a; dir.y = 0f;
                if (dir.sqrMagnitude < 1e-6f) continue;
                Vector3 side = Vector3.Cross(dir.normalized, Vector3.up) * (0.08f + 0.06f * Mathf.Sqrt(cn.river));
                AddTri(a - side, a + side, b + side, riverCol);
                AddTri(a - side, b + side, b - side, riverCol);
            }

            var mesh = ch.mesh;
            mesh.Clear();
            mesh.indexFormat = verts.Count > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }

        void AddTri(Vector3 p0, Vector3 p1, Vector3 p2, Color32 baseColor)
        {
            Vector3 nrm = Vector3.Cross(p1 - p0, p2 - p0);
            if (nrm.y < 0f) { (p1, p2) = (p2, p1); nrm = -nrm; }
            nrm.Normalize();

            // "zapečené" osvětlení do barvy vrcholů (shader je unlit)
            float shade = 0.55f + 0.45f * Mathf.Max(0f, Vector3.Dot(nrm, light));
            Color32 lit = new Color32(
                (byte)(baseColor.r * shade), (byte)(baseColor.g * shade), (byte)(baseColor.b * shade), 255);

            int i = verts.Count;
            verts.Add(p0); verts.Add(p1); verts.Add(p2);
            cols.Add(lit); cols.Add(lit); cols.Add(lit);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }

        // ------------------------------------------------------------ vzhled
        Material GetMaterial()
        {
            if (material != null) return material;
            var sh = Shader.Find("World/VertexColorUnlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");     // záloha (průhledný, bledší)
            runtimeMaterial = new Material(sh);
            return runtimeMaterial;
        }

        static Color32 CellColor(Cell c)
        {
            Color col;
            switch (c.biome)
            {
                case Biome.Ocean:     col = c.isShallow ? new Color(0.25f, 0.55f, 0.80f) : new Color(0.12f, 0.30f, 0.60f); break;
                case Biome.Lake:      col = new Color(0.25f, 0.55f, 0.85f); break;
                case Biome.Snow:      col = new Color(0.95f, 0.97f, 1.00f); break;
                case Biome.Tundra:    col = new Color(0.62f, 0.68f, 0.58f); break;
                case Biome.Desert:    col = new Color(0.90f, 0.80f, 0.50f); break;
                case Biome.Steppe:    col = new Color(0.72f, 0.74f, 0.40f); break;
                case Biome.Grassland: col = new Color(0.40f, 0.70f, 0.30f); break;
                case Biome.Forest:    col = new Color(0.17f, 0.45f, 0.22f); break;
                case Biome.Jungle:    col = new Color(0.08f, 0.55f, 0.28f); break;
                default:              col = Color.magenta; break;
            }
            if (c.relief == Relief.Hills)    col = Color.Lerp(col, new Color(0.55f, 0.42f, 0.28f), 0.35f);
            if (c.relief == Relief.Mountain) col = Color.Lerp(col, new Color(0.50f, 0.50f, 0.52f), 0.85f);

            // lehká variace, ať to nevypadá jako jedna plocha
            float j = (((uint)c.id * 2654435761u) >> 24) / 255f;
            float k = 0.94f + 0.12f * j;
            return new Color(Mathf.Min(1f, col.r * k), Mathf.Min(1f, col.g * k), Mathf.Min(1f, col.b * k), 1f);
        }

        // ------------------------------------------------------------ úklid a ladění
        void Clear()
        {
            if (chunks != null)
                foreach (var ch in chunks)
                    if (ch != null) { Destroy(ch.mesh); Destroy(ch.go); }
            chunks = null;
            if (runtimeMaterial != null) { Destroy(runtimeMaterial); runtimeMaterial = null; }
            Surface = null;
            world = null;
        }

        void OnDrawGizmos()
        {
            if (!drawGizmos || world == null || Surface == null) return;

            Gizmos.color = Color.red;
            foreach (var c in world.startPositions)
                Gizmos.DrawSphere(Surface.CellPos(c, 0.6f), 0.6f);

            foreach (var c in world.cells)
            {
                if (c.resource == Resource.None) continue;
                Gizmos.color = ResourceColor(c.resource);
                Gizmos.DrawCube(Surface.CellPos(c, 0.3f), Vector3.one * 0.35f);
            }
        }

        static Color ResourceColor(Resource r)
        {
            switch (r)
            {
                case Resource.Wheat:  return Color.yellow;
                case Resource.Cattle: return new Color(0.6f, 0.3f, 0.1f);
                case Resource.Fish:   return Color.cyan;
                case Resource.Fur:    return new Color(0.8f, 0.6f, 0.4f);
                case Resource.Spices: return new Color(1f, 0.4f, 0f);
                case Resource.Iron:   return Color.gray;
                case Resource.Stone:  return Color.white;
                case Resource.Gold:   return new Color(1f, 0.84f, 0f);
                default:              return Color.black;
            }
        }
    }
}
