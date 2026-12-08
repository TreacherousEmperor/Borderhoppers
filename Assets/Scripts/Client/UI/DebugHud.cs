using Game.Core;
using UnityEngine;

namespace Game.Client
{
    /// <summary>
    /// Jednoduché ladicí HUD (IMGUI): kolo, vybraná jednotka a poslední zpráva.
    /// Je to záměrně náhrada, kterou časem vyměníš za UI Toolkit/uGUI; stačí poslouchat
    /// stejné události (SelectionModel.Changed, CommandProcessor.Executed/Rejected, GameEvents).
    /// </summary>
    public sealed class DebugHud : MonoBehaviour
    {
        GameState state;
        SelectionModel selection;
        CommandProcessor commands;
        PlayerController player;
        string message = "";
        GUIStyle style;

        void OnDestroy() => Unbind();

        public void Initialize(GameState gameState, SelectionModel selectionModel, CommandProcessor processor, PlayerController playerController)
        {
            Unbind();
            state = gameState; selection = selectionModel; commands = processor; player = playerController;
            message = "";

            commands.Executed += OnCommandResult;
            commands.Rejected += OnCommandResult;
            player.Message += OnMessage;
        }

        public void Unbind()
        {
            if (commands != null) { commands.Executed -= OnCommandResult; commands.Rejected -= OnCommandResult; }
            if (player != null) player.Message -= OnMessage;
            state = null; selection = null; commands = null; player = null;
        }

        void OnCommandResult(ICommand command, CommandResult result)
        {
            if (!string.IsNullOrEmpty(result.Message)) message = result.Message;
        }

        void OnMessage(string text) => message = text;

        void OnGUI()
        {
            if (state == null) return;

            if (style == null)   // GUI.skin je dostupný jen v OnGUI; styl se vyrobí jednou
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 16 };
                style.normal.textColor = Color.white;
            }

            var unit = selection.Selected;
            string info = unit != null
                ? $"Kolo {state.Turn}   |   {unit.Name}   pohyb {unit.MovePoints}/{unit.Type.MovePoints}   zbývá buněk: {unit.Path.Count}"
                : $"Kolo {state.Turn}   |   nic nevybráno (LMB výběr, RMB cíl, mezerník další kolo)";

            GUI.Label(new Rect(10, 10, 1000, 24), info, style);
            GUI.Label(new Rect(10, 34, 1000, 24), message, style);
        }
    }
}
