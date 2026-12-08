namespace Game.Core
{
    /// <summary>
    /// Kořen veškerého herního stavu a služeb nad ním. Nezávisí na Unity scéně,
    /// takže jde testovat, ukládat, přehrávat a pustit na serveru.
    /// Sem se časem přidají další registry (města, hráči, diplomacie...).
    /// </summary>
    public sealed class GameState
    {
        public World World { get; }
        public UnitRegistry Units { get; } = new UnitRegistry();
        public UnitTypeRegistry UnitTypes { get; }
        public Pathfinder Pathfinder { get; }
        public GameEvents Events { get; } = new GameEvents();
        public int Turn { get; internal set; } = 1;

        public GameState(World world, UnitTypeRegistry unitTypes = null)
        {
            World = world;
            UnitTypes = unitTypes ?? UnitTypeRegistry.CreateDefault();
            Pathfinder = new Pathfinder(world);
        }

        /// <summary>Přímé vytvoření jednotky (příprava scénáře). Za hry použij příkaz.</summary>
        public Unit SpawnUnit(string typeId, int ownerId, Cell cell)
        {
            var unit = Units.Create(UnitTypes.Get(typeId), ownerId, cell);
            Events.RaiseUnitSpawned(unit);
            return unit;
        }

        public bool RemoveUnit(Unit unit)
        {
            if (!Units.Remove(unit)) return false;
            Events.RaiseUnitRemoved(unit);
            return true;
        }
    }
}
