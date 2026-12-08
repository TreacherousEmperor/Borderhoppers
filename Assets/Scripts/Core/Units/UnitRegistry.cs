using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Všechny jednotky ve hře + index "kdo stojí na které buňce" (O(1) dotaz).
    /// Mění se jen zevnitř Core (GameState, příkazy, systémy).
    /// </summary>
    public sealed class UnitRegistry
    {
        static readonly List<Unit> Empty = new List<Unit>(0);

        readonly List<Unit> all = new List<Unit>();
        readonly Dictionary<int, Unit> byId = new Dictionary<int, Unit>();
        readonly Dictionary<int, List<Unit>> byCell = new Dictionary<int, List<Unit>>();
        int nextId = 1;

        public IReadOnlyList<Unit> All => all;

        public Unit Get(int id) => byId.TryGetValue(id, out var u) ? u : null;

        public IReadOnlyList<Unit> At(Cell cell) => byCell.TryGetValue(cell.id, out var list) ? list : Empty;

        internal Unit Create(UnitType type, int ownerId, Cell cell)
        {
            var unit = new Unit(nextId++, ownerId, type, cell);
            all.Add(unit);
            byId.Add(unit.Id, unit);
            AddAt(cell, unit);
            return unit;
        }

        internal bool Remove(Unit unit)
        {
            if (!byId.Remove(unit.Id)) return false;
            all.Remove(unit);
            RemoveAt(unit.Cell, unit);
            return true;
        }

        internal void Relocate(Unit unit, Cell to)
        {
            RemoveAt(unit.Cell, unit);
            unit.Cell = to;
            AddAt(to, unit);
        }

        void AddAt(Cell cell, Unit unit)
        {
            if (!byCell.TryGetValue(cell.id, out var list))
            {
                list = new List<Unit>(2);
                byCell[cell.id] = list;
            }
            list.Add(unit);
        }

        void RemoveAt(Cell cell, Unit unit)
        {
            if (!byCell.TryGetValue(cell.id, out var list)) return;
            list.Remove(unit);
            if (list.Count == 0) byCell.Remove(cell.id);
        }
    }
}
