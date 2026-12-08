namespace Game.Core
{
    /// <summary>Ukončí kolo: obnoví pohyb všem jednotkám a dojde jim zbytek cesty.</summary>
    public sealed class EndTurnCommand : ICommand
    {
        public CommandResult Validate(GameState state) => CommandResult.Ok();

        public void Execute(GameState state)
        {
            state.Turn++;

            var units = state.Units.All;
            for (int i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                unit.StartTurn();
                MovementSystem.Advance(state, unit);
            }

            state.Events.RaiseTurnStarted(state.Turn);
        }
    }
}
