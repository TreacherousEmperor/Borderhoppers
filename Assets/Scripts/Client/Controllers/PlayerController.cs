using System;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    /// <summary>
    /// Překládá vstup hráče na výběr a příkazy. Nic nepočítá sám: výběr jde do SelectionModel,
    /// herní akce jako ICommand do CommandProcessoru. AI nebo síťový hráč by dělal totéž bez myši.
    /// </summary>
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField, Tooltip("Poloměr kliknutí na jednotku v pixelech")] float unitPickRadius = 40f;

        GameState state;
        GameInput input;
        CommandProcessor commands;
        TerrainSurface surface;
        UnitViewManager unitViews;
        SelectionModel selection;
        Camera cam;

        /// <summary>Zpětná vazba pro hráče, která nevznikla v příkazu (např. klik mimo mapu).</summary>
        public event Action<string> Message;

        void OnDestroy() => Unbind();

        public void Initialize(GameState gameState, CommandProcessor processor, GameInput gameInput,
                               TerrainSurface terrain, UnitViewManager views, SelectionModel selectionModel, Camera camera)
        {
            Unbind();
            state = gameState; commands = processor; input = gameInput;
            surface = terrain; unitViews = views; selection = selectionModel; cam = camera;

            input.SelectPressed += OnSelect;
            input.CommandPressed += OnCommand;
            input.EndTurnPressed += OnEndTurn;
            state.Events.UnitRemoved += OnUnitRemoved;
        }

        public void Unbind()
        {
            if (input != null)
            {
                input.SelectPressed -= OnSelect;
                input.CommandPressed -= OnCommand;
                input.EndTurnPressed -= OnEndTurn;
            }
            if (state != null) state.Events.UnitRemoved -= OnUnitRemoved;
            input = null; state = null; commands = null; surface = null; unitViews = null; selection = null; cam = null;
        }

        void OnSelect(Vector2 screenPos)
        {
            // 1) klik přímo na jednotku
            Unit picked = unitViews.PickUnit(screenPos, cam, unitPickRadius);

            // 2) klik na buňku: vybere jednotku, co na ní stojí (opakovaně přepíná mezi nimi)
            if (picked == null && surface.Raycast(cam.ScreenPointToRay(screenPos), out Cell cell))
            {
                var here = state.Units.At(cell);
                if (here.Count > 0)
                {
                    int current = -1;
                    for (int i = 0; i < here.Count; i++)
                        if (here[i] == selection.Selected) { current = i; break; }
                    picked = here[(current + 1) % here.Count];
                }
            }
            selection.Set(picked);
        }

        void OnCommand(Vector2 screenPos)
        {
            var unit = selection.Selected;
            if (unit == null) return;

            if (!surface.Raycast(cam.ScreenPointToRay(screenPos), out Cell cell))
            {
                Message?.Invoke("Klik netrefil mapu.");
                return;
            }
            commands.Submit(new MoveUnitCommand(unit.Id, cell.id));
        }

        void OnEndTurn() => commands.Submit(new EndTurnCommand());

        void OnUnitRemoved(Unit unit)
        {
            if (selection != null && selection.Selected == unit) selection.Set(null);
        }
    }
}
