namespace Game.Core
{
    /// <summary>
    /// Pravidla pohybu: kam se smí vstoupit a kolik to stojí. Pathfinder o jednotkách nic neví,
    /// jen se ptá profilu. Nový způsob pohybu (loď, jízda, horští lovci...) = nová implementace.
    /// </summary>
    public interface IMovementProfile
    {
        /// <summary>Nejmenší možná cena kroku (pro heuristiku A*). Musí být &gt; 0.</summary>
        float MinCost { get; }
        bool CanEnter(Cell cell);
        float CostToEnter(Cell cell);
    }

    public enum MoveType { Land, Air }

    public static class MovementProfiles
    {
        public static readonly IMovementProfile Land = new LandProfile();
        public static readonly IMovementProfile Air = new AirProfile();

        public static IMovementProfile For(MoveType type)
        {
            switch (type)
            {
                case MoveType.Air: return Air;
                default: return Land;
            }
        }

        sealed class LandProfile : IMovementProfile
        {
            public float MinCost => 1f;
            public bool CanEnter(Cell cell) => cell.Passable;          // ne voda, ne hory
            public float CostToEnter(Cell cell) => cell.MoveCost;      // kopce a lesy stojí víc
        }

        sealed class AirProfile : IMovementProfile
        {
            public float MinCost => 1f;
            public bool CanEnter(Cell cell) => true;                   // vzduch nic neblokuje
            public float CostToEnter(Cell cell) => 1f;
        }
    }
}
