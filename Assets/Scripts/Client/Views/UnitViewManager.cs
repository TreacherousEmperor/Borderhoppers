using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    /// <summary>
    /// Drží vazbu "jednotka v Core -> její GameObject". Sám nic neřeší, jen poslouchá události
    /// z GameState (spawn, pohyb, odstranění) a výběr. Vzhled se konfiguruje podle typu jednotky.
    /// </summary>
    public sealed class UnitViewManager : MonoBehaviour
    {
        [Serializable]
        public sealed class UnitVisual
        {
            public string typeId;
            [Tooltip("Prefab; když je prázdný, vyrobí se primitivum")] public GameObject prefab;
            public PrimitiveType shape = PrimitiveType.Capsule;
            public Vector3 scale = Vector3.one;
            public Color color = Color.white;
            [Tooltip("Výška nad povrchem")] public float lift = 0.5f;
        }

        [SerializeField] List<UnitVisual> visuals = new List<UnitVisual>();
        [SerializeField] float moveSpeed = 10f;                 // jednotek světa za sekundu
        [SerializeField] Material outlineMaterial;              // volitelné; jinak z shaderu World/Outline

        GameState state;
        TerrainSurface surface;
        SelectionModel selection;
        UnitView highlighted;
        Material runtimeOutline;

        readonly Dictionary<int, UnitView> views = new Dictionary<int, UnitView>();
        readonly Dictionary<string, UnitVisual> visualByType = new Dictionary<string, UnitVisual>();
        static readonly UnitVisual FallbackVisual = new UnitVisual
        {
            typeId = "?", shape = PrimitiveType.Cube, scale = Vector3.one * 0.6f, color = Color.magenta, lift = 0.5f
        };

        void Reset() => visuals = DefaultVisuals();
        void OnDestroy() => Unbind();

        static List<UnitVisual> DefaultVisuals() => new List<UnitVisual>
        {
            new UnitVisual { typeId = "soldier", shape = PrimitiveType.Capsule, scale = new Vector3(0.5f, 0.6f, 0.5f),
                             color = new Color(0.8f, 0.2f, 0.2f), lift = 0.5f },
            new UnitVisual { typeId = "airship", shape = PrimitiveType.Sphere, scale = new Vector3(1.6f, 0.7f, 0.7f),
                             color = new Color(0.95f, 0.95f, 0.95f), lift = 2.5f },
        };

        // ------------------------------------------------------------ životní cyklus
        public void Initialize(GameState gameState, TerrainSurface terrain, SelectionModel selectionModel)
        {
            Unbind();
            state = gameState;
            surface = terrain;
            selection = selectionModel;

            visualByType.Clear();
            foreach (var v in (visuals != null && visuals.Count > 0) ? visuals : DefaultVisuals())
                visualByType[v.typeId] = v;

            state.Events.UnitSpawned += OnSpawned;
            state.Events.UnitRemoved += OnRemoved;
            state.Events.UnitMoved += OnMoved;
            selection.Changed += OnSelectionChanged;

            foreach (var u in state.Units.All) OnSpawned(u);
        }

        public void Unbind()
        {
            if (state != null)
            {
                state.Events.UnitSpawned -= OnSpawned;
                state.Events.UnitRemoved -= OnRemoved;
                state.Events.UnitMoved -= OnMoved;
            }
            if (selection != null) selection.Changed -= OnSelectionChanged;

            foreach (var v in views.Values)
                if (v != null) Destroy(v.gameObject);
            views.Clear();
            highlighted = null;
            state = null; selection = null; surface = null;

            if (runtimeOutline != null) { Destroy(runtimeOutline); runtimeOutline = null; }
        }

        // ------------------------------------------------------------ reakce na události
        void OnSpawned(Unit unit)
        {
            var visual = GetVisual(unit.Type.Id);

            GameObject go;
            if (visual.prefab != null)
            {
                go = Instantiate(visual.prefab, transform);
            }
            else
            {
                go = GameObject.CreatePrimitive(visual.shape);
                go.transform.SetParent(transform, false);
                go.transform.localScale = visual.scale;
                go.GetComponent<Renderer>().material.color = visual.color;
            }

            // picking jde přes obrazovku, fyzikální collidery nepotřebujeme
            foreach (var col in go.GetComponentsInChildren<Collider>()) Destroy(col);

            go.name = $"{unit.Name} #{unit.Id}";
            var view = go.AddComponent<UnitView>();
            view.Init(unit, CreateOutline(go), moveSpeed, surface.CellPos(unit.Cell, visual.lift));
            views[unit.Id] = view;
        }

        void OnRemoved(Unit unit)
        {
            if (!views.TryGetValue(unit.Id, out var view)) return;
            views.Remove(unit.Id);
            if (view == highlighted) highlighted = null;
            if (view != null) Destroy(view.gameObject);
        }

        void OnMoved(Unit unit, IReadOnlyList<Cell> steps)
        {
            if (!views.TryGetValue(unit.Id, out var view)) return;
            float lift = GetVisual(unit.Type.Id).lift;
            for (int i = 0; i < steps.Count; i++) view.EnqueueMove(surface.CellPos(steps[i], lift));
        }

        void OnSelectionChanged(Unit selected)
        {
            if (highlighted != null) highlighted.SetSelected(false);
            highlighted = (selected != null && views.TryGetValue(selected.Id, out var v)) ? v : null;
            if (highlighted != null) highlighted.SetSelected(true);
        }

        // ------------------------------------------------------------ dotazy
        public UnitView GetView(Unit unit) => unit != null && views.TryGetValue(unit.Id, out var v) ? v : null;

        /// <summary>Jednotka nejblíže kurzoru (v pixelech). Obejde se bez fyziky.</summary>
        public Unit PickUnit(Vector2 screenPos, Camera cam, float radiusPixels)
        {
            Unit best = null;
            float bestScore = float.MaxValue;

            foreach (var view in views.Values)
            {
                Vector3 sp = cam.WorldToScreenPoint(view.transform.position);
                if (sp.z <= 0f) continue;                                   // za kamerou

                float d = Vector2.Distance(screenPos, new Vector2(sp.x, sp.y));
                if (d > radiusPixels) continue;

                float score = d + sp.z * 0.01f;                             // při shodě vyhraje bližší ke kameře
                if (score < bestScore) { bestScore = score; best = view.Unit; }
            }
            return best;
        }

        // ------------------------------------------------------------ pomocné
        UnitVisual GetVisual(string typeId) => visualByType.TryGetValue(typeId, out var v) ? v : FallbackVisual;

        GameObject CreateOutline(GameObject unitObject)
        {
            var mf = unitObject.GetComponentInChildren<MeshFilter>();
            var mat = GetOutlineMaterial();
            if (mf == null || mat == null) return null;

            var o = new GameObject("Outline");
            o.transform.SetParent(mf.transform, false);
            o.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
            o.AddComponent<MeshRenderer>().sharedMaterial = mat;
            o.SetActive(false);
            return o;
        }

        Material GetOutlineMaterial()
        {
            if (outlineMaterial != null) return outlineMaterial;
            if (runtimeOutline != null) return runtimeOutline;

            var sh = Shader.Find("World/Outline");
            if (sh == null) { Debug.LogError("Shader World/Outline nenalezen. Přidej Outline.shader do projektu."); return null; }
            runtimeOutline = new Material(sh);
            return runtimeOutline;
        }
    }
}
