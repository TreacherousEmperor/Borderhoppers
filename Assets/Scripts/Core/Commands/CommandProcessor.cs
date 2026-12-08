using System;
using System.Collections.Generic;

namespace Game.Core
{
    public readonly struct CommandResult
    {
        public bool Success { get; }
        public string Message { get; }

        CommandResult(bool success, string message) { Success = success; Message = message; }

        public static CommandResult Ok(string message = null) => new CommandResult(true, message);
        public static CommandResult Fail(string message) => new CommandResult(false, message);
    }

    /// <summary>
    /// Jakákoli změna herního stavu je příkaz. Hráč, AI i síť posílají totéž.
    /// Validate se volá těsně před Execute a smí si uložit mezivýsledky (např. nalezenou cestu).
    /// </summary>
    public interface ICommand
    {
        CommandResult Validate(GameState state);
        void Execute(GameState state);
    }

    public sealed class CommandProcessor
    {
        readonly GameState state;
        readonly List<ICommand> history = new List<ICommand>();

        public event Action<ICommand, CommandResult> Executed;
        public event Action<ICommand, CommandResult> Rejected;

        /// <summary>Záznam provedených příkazů (základ pro replay, undo nebo síťovou synchronizaci).</summary>
        public IReadOnlyList<ICommand> History => history;

        public CommandProcessor(GameState state) { this.state = state; }

        public CommandResult Submit(ICommand command)
        {
            var result = command.Validate(state);
            if (!result.Success)
            {
                Rejected?.Invoke(command, result);
                return result;
            }

            command.Execute(state);
            history.Add(command);
            Executed?.Invoke(command, result);
            return result;
        }
    }
}
