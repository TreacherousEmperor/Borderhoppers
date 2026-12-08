using Game.Core;
using UnityEngine;

namespace Game.Client
{
    /// <summary>
    /// Composition root: jediné místo, které vytváří objekty a propojuje je mezi sebou.
    /// Ostatní třídy dostávají závislosti přes Initialize(...) a nehledají se přes singletony ani Find*.
    /// Pořadí inicializace je zde explicitní, takže nezávisí na pořadí Awake/Start.
    ///
    /// Stačí tenhle skript na prázdném GameObjectu: pomocné děti (World, Units, ...) si vyrobí sám.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] WorldSettings settings = new WorldSettings();
        [SerializeField] StrategyCameraRig cameraRig;
        [SerializeField, Tooltip("Když je prázdné, použije se Camera.main")] Camera mainCamera;

        WorldView worldView;
        UnitViewManager unitViews;
        PlayerController player;
        PathView pathView;
        DebugHud hud;

        GameInput input;
        GameState state;
        CommandProcessor commands;
        SelectionModel selection;

        public GameState State => state;

        void Awake()
        {
            worldView = Ensure<WorldView>("World");
            unitViews = Ensure<UnitViewManager>("Units");
            pathView = Ensure<PathView>("Path");
            player = Ensure<PlayerController>("Player");
            hud = Ensure<DebugHud>("Hud");
        }

        void Start() => StartGame();

        void OnDestroy() => Shutdown();

        [ContextMenu("Restart game")]
        public void StartGame()
        {
            Shutdown();

            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera == null) { Debug.LogError("Chybí kamera s tagem MainCamera."); return; }

            // --- jádro ---
            World world = WorldGenerator.Generate(settings);
            state = new GameState(world);
            commands = new CommandProcessor(state);
            selection = new SelectionModel();

            input = new GameInput();
            input.Enable();

            // --- pohledy ---
            worldView.Build(world);
            unitViews.Initialize(state, worldView.Surface, selection);

            // --- scénář: startovní jednotky ---
            Cell start = world.startPositions.Count > 0 ? world.startPositions[0] : world.cells.Find(c => c.Passable);
            state.SpawnUnit("soldier", 0, start);
            state.SpawnUnit("airship", 0, start);

            // --- ovládání a UI ---
            player.Initialize(state, commands, input, worldView.Surface, unitViews, selection, mainCamera);
            pathView.Initialize(state, worldView.Surface, selection, unitViews);
            hud.Initialize(state, selection, commands, player);

            if (cameraRig != null)
            {
                Vector3 origin = worldView.transform.position;
                var bounds = new Rect(origin.x, origin.z, world.width, world.height);
                cameraRig.Initialize(input, bounds, worldView.Surface.CellPos(start));
            }
            else Debug.LogWarning("GameBootstrap: není přiřazený StrategyCameraRig, kamera se nebude ovládat.");
        }

        void Shutdown()
        {
            if (cameraRig != null) cameraRig.Unbind();
            if (hud != null) hud.Unbind();
            if (pathView != null) pathView.Unbind();
            if (player != null) player.Unbind();
            if (unitViews != null) unitViews.Unbind();

            if (input != null) { input.Dispose(); input = null; }
            state = null; commands = null; selection = null;
        }

        T Ensure<T>(string childName) where T : Component
        {
            var existing = GetComponentInChildren<T>(true);
            if (existing != null) return existing;

            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }
    }
}
