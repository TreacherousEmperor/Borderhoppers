using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Rovnoměrná mřížka nad středy buněk. Hledání nejbližšího středu je průměrně O(1)
    /// (místo průchodu všemi buňkami), takže picking myší i placement jednotek jsou levné.
    /// </summary>
    public sealed class SpatialIndex
    {
        readonly List<Cell>[] buckets;
        readonly int cols, rows;
        readonly float size;

        public SpatialIndex(IReadOnlyList<Cell> cells, float width, float height)
        {
            // ~4 buňky na bucket
            size = Mathf.Max(0.01f, Mathf.Sqrt(width * height / Mathf.Max(1, cells.Count)) * 2f);
            cols = Mathf.Max(1, Mathf.CeilToInt(width / size));
            rows = Mathf.Max(1, Mathf.CeilToInt(height / size));
            buckets = new List<Cell>[cols * rows];

            for (int i = 0; i < cells.Count; i++)
            {
                var c = cells[i];
                int bx = Mathf.Clamp((int)(c.center.x / size), 0, cols - 1);
                int by = Mathf.Clamp((int)(c.center.y / size), 0, rows - 1);
                int bi = by * cols + bx;
                if (buckets[bi] == null) buckets[bi] = new List<Cell>(4);
                buckets[bi].Add(c);
            }
        }

        public Cell Nearest(Vector2 p)
        {
            int bx = Mathf.Clamp((int)(p.x / size), 0, cols - 1);
            int by = Mathf.Clamp((int)(p.y / size), 0, rows - 1);

            Cell best = null;
            float bestD = float.MaxValue;
            int maxR = Mathf.Max(cols, rows);

            for (int r = 0; r <= maxR; r++)
            {
                // projdi prstenec bucketů ve vzdálenosti r
                for (int dy = -r; dy <= r; dy++)
                {
                    int y = by + dy;
                    if (y < 0 || y >= rows) continue;

                    bool edgeRow = dy == -r || dy == r;
                    int step = edgeRow ? 1 : Mathf.Max(1, 2 * r);   // uvnitř prstence jen krajní sloupce

                    for (int dx = -r; dx <= r; dx += step)
                    {
                        int x = bx + dx;
                        if (x < 0 || x >= cols) continue;
                        var list = buckets[y * cols + x];
                        if (list == null) continue;

                        for (int i = 0; i < list.Count; i++)
                        {
                            float d = (list[i].center - p).sqrMagnitude;
                            if (d < bestD) { bestD = d; best = list[i]; }
                        }
                    }
                }

                // další prstenec je od bodu nejméně r * size daleko
                if (best != null)
                {
                    float lim = r * size;
                    if (bestD <= lim * lim) break;
                }
            }
            return best;
        }
    }
}
