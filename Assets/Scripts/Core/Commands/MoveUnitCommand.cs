using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>Pošle jednotku na cílovou buňku. Cesta se najde ve Validate a použije v Execute.</summary>
    public sealed class MoveUnitCommand : ICommand
    {
        readonly int unitId;
        readonly int goalCellId;
        readonly List<Cell> path = new List<Cell>();
        Unit unit;

        public MoveUnitCommand(int unitId, int goalCellId)
        {
            this.unitId = unitId;
            this.goalCellId = goalCellId;
        }

        public CommandResult Validate(GameState state)
        {
            unit = state.Units.Get(unitId);
            if (unit == null) return CommandResult.Fail("Jednotka neexistuje.");
            if (goalCellId < 0 || goalCellId >= state.World.cells.Count) return CommandResult.Fail("Neplatná cílová buňka.");

            Cell goal = state.World.cells[goalCellId];
            if (goal == unit.Cell) return CommandResult.Fail($"{unit.Name} už na té buňce stojí.");
            if (!unit.CanEnter(goal)) return CommandResult.Fail($"{unit.Name} nemůže na tuto buňku.");
            if (!state.Pathfinder.FindPath(unit.Cell, goal, unit.Type.Profile, path))
                return CommandResult.Fail($"{unit.Name} se tam nedostane.");

            return unit.MovePoints > 0f
                ? CommandResult.Ok($"{unit.Name}: cesta {path.Count} buněk.")
                : CommandResult.Ok($"{unit.Name} nemá pohyb, vyrazí v dalším kole ({path.Count} buněk).");
        }

        public void Execute(GameState state)
        {
            unit.path.Clear();
            unit.path.AddRange(path);
            state.Events.RaiseUnitPathChanged(unit);
            MovementSystem.Advance(state, unit);
        }
    }
}
