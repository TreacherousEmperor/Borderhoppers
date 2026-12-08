using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Pravidla posunu po cestě. Logický stav se změní okamžitě; plynulou animaci
    /// si řeší Client vrstva z události UnitMoved (logika tak nikdy nečeká na grafiku).
    /// </summary>
    internal static class MovementSystem
    {
        internal static void Advance(GameState state, Unit unit)
        {
            if (unit.path.Count == 0 || unit.MovePoints <= 0f) return;

            List<Cell> steps = null;
            while (unit.path.Count > 0 && unit.MovePoints > 0f)
            {
                Cell next = unit.path[0];
                if (!unit.CanEnter(next)) { unit.path.Clear(); break; }   // cesta přestala platit

                // civ pravidlo: s jakýmkoli zbývajícím pohybem se dá vstoupit, zbytek se spotřebuje
                unit.MovePoints = Mathf.Max(0f, unit.MovePoints - unit.CostToEnter(next));
                unit.path.RemoveAt(0);
                state.Units.Relocate(unit, next);

                if (steps == null) steps = new List<Cell>(4);
                steps.Add(next);
            }

            if (steps != null) state.Events.RaiseUnitMoved(unit, steps);
            state.Events.RaiseUnitPathChanged(unit);
        }
    }
}
