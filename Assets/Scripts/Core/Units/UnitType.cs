using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Neměnná definice druhu jednotky (data, ne instance). Nový druh = nový záznam v registru,
    /// později lze plnit ze ScriptableObjectů nebo JSONu bez zásahu do logiky.
    /// </summary>
    public sealed class UnitType
    {
        public string Id { get; }
        public string DisplayName { get; }
        public MoveType MoveType { get; }
        public float MovePoints { get; }
        public int MaxHp { get; }

        public IMovementProfile Profile => MovementProfiles.For(MoveType);

        public UnitType(string id, string displayName, MoveType moveType, float movePoints, int maxHp = 100)
        {
            Id = id; DisplayName = displayName; MoveType = moveType; MovePoints = movePoints; MaxHp = maxHp;
        }
    }

    public sealed class UnitTypeRegistry
    {
        readonly Dictionary<string, UnitType> map = new Dictionary<string, UnitType>();

        public IEnumerable<UnitType> All => map.Values;

        public void Register(UnitType type) => map[type.Id] = type;

        public UnitType Get(string id)
        {
            if (!map.TryGetValue(id, out var type))
                throw new KeyNotFoundException($"Neznámý typ jednotky '{id}'.");
            return type;
        }

        public static UnitTypeRegistry CreateDefault()
        {
            var r = new UnitTypeRegistry();
            r.Register(new UnitType("soldier", "Voják", MoveType.Land, 2f));
            r.Register(new UnitType("airship", "Vzducholoď", MoveType.Air, 8f));
            return r;
        }
    }
}
