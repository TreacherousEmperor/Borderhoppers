using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// A* po grafu buněk. Jedna instance na svět; buffery se používají znovu
    /// (verzovací razítka místo mazání polí), takže hledání cesty nealokuje.
    /// Není thread-safe (jedna instance = jedno hledání najednou).
    /// </summary>
    public sealed class Pathfinder
    {
        readonly List<Cell> cells;
        readonly MinHeap open = new MinHeap(512);
        readonly float[] g;
        readonly int[] prev;
        readonly int[] seen;      // == version: g/prev jsou platné v tomto hledání
        readonly int[] closed;    // == version: uzel je uzavřený
        readonly float maxStep;   // nejdelší vzdálenost mezi sousedními středy (pro přípustnou heuristiku)
        int version;

        public Pathfinder(World world)
        {
            cells = world.cells;
            int n = cells.Count;
            g = new float[n];
            prev = new int[n];
            seen = new int[n];
            closed = new int[n];

            float m = 0.0001f;
            for (int i = 0; i < n; i++)
            {
                var c = cells[i];
                for (int k = 0; k < c.neighbors.Count; k++)
                    m = Mathf.Max(m, Vector2.Distance(c.center, c.neighbors[k].center));
            }
            maxStep = m;
        }

        /// <summary>
        /// Najde nejlevnější cestu. Do <paramref name="result"/> zapíše buňky bez startovní.
        /// Vrací false, když cíl nejde dosáhnout.
        /// </summary>
        public bool FindPath(Cell start, Cell goal, IMovementProfile profile, List<Cell> result)
        {
            result.Clear();
            if (start == null || goal == null || start == goal || !profile.CanEnter(goal)) return false;

            version++;
            float hScale = profile.MinCost / maxStep;
            Vector2 goalPos = goal.center;

            open.Clear();
            g[start.id] = 0f;
            prev[start.id] = -1;
            seen[start.id] = version;
            open.Push(Vector2.Distance(start.center, goalPos) * hScale, start.id);

            while (open.Count > 0)
            {
                int id = open.Pop();
                if (closed[id] == version) continue;      // zastaralý záznam v haldě
                closed[id] = version;

                if (id == goal.id)
                {
                    for (int c = id; c != start.id; c = prev[c]) result.Add(cells[c]);
                    result.Reverse();
                    return true;
                }

                var cell = cells[id];
                float gc = g[id];
                for (int i = 0; i < cell.neighbors.Count; i++)
                {
                    var nb = cell.neighbors[i];
                    if (closed[nb.id] == version || !profile.CanEnter(nb)) continue;

                    float ng = gc + profile.CostToEnter(nb);
                    if (seen[nb.id] != version || ng < g[nb.id])
                    {
                        seen[nb.id] = version;
                        g[nb.id] = ng;
                        prev[nb.id] = id;
                        open.Push(ng + Vector2.Distance(nb.center, goalPos) * hScale, nb.id);
                    }
                }
            }
            return false;
        }
    }
}
