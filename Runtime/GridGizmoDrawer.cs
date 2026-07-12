using System;
using UnityEngine;

namespace KidzDev.Unity.Grid
{
    /// <summary>Which plane a <see cref="GridGizmoDrawer"/> visualizes.</summary>
    public enum GridPlane
    {
        XY,
        XZ
    }

    /// <summary>
    /// Editor-only gizmo visualization of grid lines and per-cell color overlays. Purely visual — no
    /// gameplay logic, so it has no dedicated test.
    /// </summary>
    public sealed class GridGizmoDrawer : MonoBehaviour
    {
        [SerializeField] private int _width = 10;
        [SerializeField] private int _height = 10;
        [SerializeField] private GridPlane _plane = GridPlane.XY;
        [SerializeField] private Vector2 _cellSize = Vector2.one;
        [SerializeField] private Vector3 _origin = Vector3.zero;
        [SerializeField] private Color _lineColor = Color.gray;

        /// <summary>Set from code to color individual cells (e.g. occupied/path overlay); null cells are left undrawn.</summary>
        public Func<GridCoord, Color?> CellColorOverride { get; set; }

        // Plain GridLayout2D/3D fields aren't reliably "unset" once Unity's serializer touches them, so the
        // plane is picked via an enum instead — the drawing code below still only ever talks to IGridLayout.
        private IGridLayout BuildLayout() =>
            _plane == GridPlane.XZ
                ? (IGridLayout)new GridLayout3D { CellSize = _cellSize, Origin = _origin }
                : new GridLayout2D { CellSize = _cellSize, Origin = _origin };

        private void OnDrawGizmos()
        {
            if (_width <= 0 || _height <= 0) return;

            var layout = BuildLayout();

            Gizmos.color = _lineColor;
            for (var y = 0; y <= _height; y++)
                Gizmos.DrawLine(layout.CellToWorld(new GridCoord(0, y)), layout.CellToWorld(new GridCoord(_width, y)));
            for (var x = 0; x <= _width; x++)
                Gizmos.DrawLine(layout.CellToWorld(new GridCoord(x, 0)), layout.CellToWorld(new GridCoord(x, _height)));

            if (CellColorOverride == null) return;

            for (var y = 0; y < _height; y++)
            for (var x = 0; x < _width; x++)
            {
                var coord = new GridCoord(x, y);
                var color = CellColorOverride(coord);
                if (color == null) continue;

                Gizmos.color = color.Value;
                Gizmos.DrawSphere(layout.CellCenterToWorld(coord), Mathf.Min(_cellSize.x, _cellSize.y) * 0.25f);
            }
        }
    }
}
