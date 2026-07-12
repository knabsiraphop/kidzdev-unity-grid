using System;
using UnityEngine;

namespace KidzDev.Unity.Grid
{
    /// <summary>
    /// XY-plane world/cell conversion for 2D games. Plain serializable class, not a MonoBehaviour, so it
    /// stays EditMode-testable with zero scene setup.
    /// </summary>
    [Serializable]
    public sealed class GridLayout2D : IGridLayout
    {
        public Vector2 CellSize = Vector2.one;
        public Vector3 Origin = Vector3.zero;

        public GridCoord WorldToCell(Vector3 world)
        {
            if (CellSize.x == 0f || CellSize.y == 0f)
                throw new InvalidOperationException("GridLayout2D.CellSize components must be non-zero.");

            var x = Mathf.FloorToInt((world.x - Origin.x) / CellSize.x);
            var y = Mathf.FloorToInt((world.y - Origin.y) / CellSize.y);
            return new GridCoord(x, y);
        }

        public Vector3 CellToWorld(GridCoord coord) =>
            new Vector3(Origin.x + coord.X * CellSize.x, Origin.y + coord.Y * CellSize.y, Origin.z);

        public Vector3 CellCenterToWorld(GridCoord coord) =>
            CellToWorld(coord) + new Vector3(CellSize.x * 0.5f, CellSize.y * 0.5f, 0f);
    }
}
