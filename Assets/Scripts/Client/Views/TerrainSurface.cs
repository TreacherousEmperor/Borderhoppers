using Game.Core;
using UnityEngine;

namespace Game.Client
{
    /// <summary>
    /// Jediný zdroj pravdy o tom, jak vysoko terén ve světě je. Používá ho mesh, jednotky, kamera i picking.
    /// Picking probíhá analyticky (ray-march + prostorový index), takže nepotřebuje MeshCollider
    /// (žádné "pečení" collideru při generování, žádné problémy s orientací trojúhelníků).
    /// </summary>
    public sealed class TerrainSurface
    {
        readonly World world;
        readonly Transform root;
        readonly float maxY;
        readonly float step;
        readonly float heightScale;
        readonly float[] cornerY;

        public TerrainSurface(World world, Transform root, float heightScale)
        {
            this.world = world;
            this.root = root;
            this.heightScale = heightScale;

            maxY = heightScale + 0.1f;
            step = Mathf.Max(0.05f, Mathf.Sqrt(world.width * world.height / Mathf.Max(1, world.cells.Count)) * 0.5f);

            // výška vrcholu = průměr okolních buněk -> hladké svahy a pobřeží
            cornerY = new float[world.corners.Count];
            for (int i = 0; i < world.corners.Count; i++)
            {
                var cn = world.corners[i];
                float sum = 0f;
                for (int k = 0; k < cn.touches.Count; k++) sum += CellY(cn.touches[k]);
                cornerY[cn.id] = sum / cn.touches.Count;
            }
        }

        /// <summary>Výška (v lokálních souřadnicích světa) středu buňky.</summary>
        public float CellY(Cell c) => c.isWater ? 0f : 0.05f + c.elevation * heightScale;

        public float CornerY(Corner c) => cornerY[c.id];

        /// <summary>Střed buňky ve světových souřadnicích, volitelně zvednutý nad povrch.</summary>
        public Vector3 CellPos(Cell c, float lift = 0f) =>
            root.TransformPoint(new Vector3(c.center.x, CellY(c) + lift, c.center.y));

        /// <summary>Buňka, kterou protíná paprsek (např. z kurzoru myši).</summary>
        public bool Raycast(Ray worldRay, out Cell cell)
        {
            cell = null;

            Vector3 o = root.InverseTransformPoint(worldRay.origin);
            Vector3 d = root.InverseTransformDirection(worldRay.direction).normalized;
            if (d.y > -1e-4f) return false;                            // jen paprsky mířící dolů

            float tEnter = Mathf.Max(0f, (maxY - o.y) / d.y);          // vstup do vrstvy [0, maxY]
            float tExit = -o.y / d.y;                                  // dopad na rovinu y = 0
            if (tExit <= tEnter) return false;

            float prevT = tEnter;
            for (float t = tEnter; ; t += step)
            {
                if (t > tExit) t = tExit;

                if (Below(o + d * t))
                {
                    // zjemnění průsečíku půlením intervalu
                    float lo = prevT, hi = t;
                    for (int i = 0; i < 8; i++)
                    {
                        float mid = (lo + hi) * 0.5f;
                        if (Below(o + d * mid)) hi = mid; else lo = mid;
                    }
                    Vector3 hit = o + d * hi;
                    cell = world.GetCellAt(new Vector2(hit.x, hit.z));
                    return cell != null;
                }

                if (t >= tExit) break;
                prevT = t;
            }
            return false;
        }

        bool Below(Vector3 p)
        {
            var xz = new Vector2(p.x, p.z);
            if (!world.Contains(xz)) return false;
            return p.y <= CellY(world.GetCellAt(xz));
        }
    }
}
