using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Stav jedné jednotky. Žádný GameObject, Transform ani Renderer: vizuál žije v Client vrstvě.
    /// Stav se mění jen přes příkazy a systémy (settery jsou internal), takže ho jde uložit, přehrát i poslat po síti.
    /// </summary>
    public sealed class Unit
    {
        internal readonly List<Cell> path = new List<Cell>();

        public int Id { get; }
        public int OwnerId { get; }
        public UnitType Type { get; }
        public string Name => Type.DisplayName;

        public Cell Cell { get; internal set; }
        public float MovePoints { get; internal set; }
        public int Hp { get; internal set; }

        /// <summary>Zbývající cesta (může se táhnout přes víc kol).</summary>
        public IReadOnlyList<Cell> Path => path;
        public bool HasPath => path.Count > 0;

        internal Unit(int id, int ownerId, UnitType type, Cell cell)
        {
            Id = id; OwnerId = ownerId; Type = type; Cell = cell;
            MovePoints = type.MovePoints;
            Hp = type.MaxHp;
        }

        public bool CanEnter(Cell cell) => Type.Profile.CanEnter(cell);
        public float CostToEnter(Cell cell) => Type.Profile.CostToEnter(cell);

        internal void StartTurn() => MovePoints = Type.MovePoints;
    }
}
