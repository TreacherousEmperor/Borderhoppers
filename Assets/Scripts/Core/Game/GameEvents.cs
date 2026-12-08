using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Jediný kanál, kterým Core říká okolí "něco se stalo". Vyvolávat smí jen Core (internal),
    /// odebírat může kdokoliv (UI, views, zvuk, AI, statistiky).
    /// </summary>
    public sealed class GameEvents
    {
        public event Action<Unit> UnitSpawned;
        public event Action<Unit> UnitRemoved;
        public event Action<Unit> UnitPathChanged;
        public event Action<Unit, IReadOnlyList<Cell>> UnitMoved;   // buňky, přes které jednotka právě prošla
        public event Action<int> TurnStarted;

        internal void RaiseUnitSpawned(Unit u) => UnitSpawned?.Invoke(u);
        internal void RaiseUnitRemoved(Unit u) => UnitRemoved?.Invoke(u);
        internal void RaiseUnitPathChanged(Unit u) => UnitPathChanged?.Invoke(u);
        internal void RaiseUnitMoved(Unit u, IReadOnlyList<Cell> steps) => UnitMoved?.Invoke(u, steps);
        internal void RaiseTurnStarted(int turn) => TurnStarted?.Invoke(turn);
    }
}
