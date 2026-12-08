using Game.Core;
using UnityEngine;

namespace Game.Client
{
    /// <summary>Čára zbývající cesty vybrané jednotky. Přepočítá se jen při změně výběru nebo cesty.</summary>
    public sealed class PathView : MonoBehaviour
    {
        [SerializeField] float lift = 0.4f;
        [SerializeField] float width = 0.15f;
        [SerializeField] Color color = Color.yellow;
        [SerializeField] Material lineMaterial;                 // volitelné

        LineRenderer line;
        Material runtimeMaterial;
        GameState state;
        TerrainSurface surface;
        SelectionModel selection;
        UnitViewManager unitViews;

        void OnDestroy()
        {
            Unbind();
            if (runtimeMaterial != null) Destroy(runtimeMaterial);
        }

        public void Initialize(GameState gameState, TerrainSurface terrain, SelectionModel selectionModel, UnitViewManager views)
        {
            Unbind();
            state = gameState; surface = terrain; selection = selectionModel; unitViews = views;

            EnsureLine();
            state.Events.UnitPathChanged += OnPathChanged;
            selection.Changed += OnSelectionChanged;
            Rebuild();
        }

        public void Unbind()
        {
            if (state != null) state.Events.UnitPathChanged -= OnPathChanged;
            if (selection != null) selection.Changed -= OnSelectionChanged;
            state = null; selection = null; surface = null; unitViews = null;
            if (line != null) line.positionCount = 0;
        }

        void EnsureLine()
        {
            if (line != null) return;

            line = gameObject.GetComponent<LineRenderer>();
            if (line == null) line = gameObject.AddComponent<LineRenderer>();

            if (lineMaterial != null) line.sharedMaterial = lineMaterial;
            else
            {
                var sh = Shader.Find("World/VertexColorUnlit");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                runtimeMaterial = new Material(sh);
                line.sharedMaterial = runtimeMaterial;
            }
            line.startColor = line.endColor = color;
            line.startWidth = line.endWidth = width;
            line.useWorldSpace = true;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.positionCount = 0;
        }

        void OnPathChanged(Unit unit) { if (unit == selection.Selected) Rebuild(); }
        void OnSelectionChanged(Unit unit) => Rebuild();

        void Rebuild()
        {
            var unit = selection != null ? selection.Selected : null;
            if (unit == null || !unit.HasPath) { line.positionCount = 0; return; }

            var path = unit.Path;
            line.positionCount = path.Count + 1;
            line.SetPosition(0, StartPoint(unit));
            for (int i = 0; i < path.Count; i++)
                line.SetPosition(i + 1, surface.CellPos(path[i], lift));
        }

        // čára začíná tam, kde jednotka právě vizuálně je (logika je o animaci napřed)
        void LateUpdate()
        {
            var unit = selection != null ? selection.Selected : null;
            if (unit != null && line.positionCount > 0) line.SetPosition(0, StartPoint(unit));
        }

        Vector3 StartPoint(Unit unit)
        {
            var view = unitViews.GetView(unit);
            return view != null ? view.transform.position : surface.CellPos(unit.Cell, lift);
        }
    }
}
