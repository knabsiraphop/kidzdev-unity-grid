using System;
using UnityEngine;

namespace KidzDev.Unity.Grid
{
    /// <summary>
    /// XZ ground-plane world/cell conversion for 3D worlds (builders, tactics). Plain serializable class,
    /// not a MonoBehaviour, so it stays EditMode-testable with zero scene setup.
    /// </summary>
    [Serializable]
    public sealed class GridLayout3D : IGridLayout
    {
        public Vector2 CellSize = Vector2.one;
        public Vector3 Origin = Vector3.zero;

        public GridCoord WorldToCell(Vector3 world)
        {
            if (CellSize.x == 0f || CellSize.y == 0f)
                throw new InvalidOperationException("GridLayout3D.CellSize components must be non-zero.");

            var x = Mathf.FloorToInt((world.x - Origin.x) / CellSize.x);
            var z = Mathf.FloorToInt((world.z - Origin.z) / CellSize.y);
            return new GridCoord(x, z);
        }

        public Vector3 CellToWorld(GridCoord coord) =>
            new Vector3(Origin.x + coord.X * CellSize.x, Origin.y, Origin.z + coord.Y * CellSize.y);

        public Vector3 CellCenterToWorld(GridCoord coord) =>
            CellToWorld(coord) + new Vector3(CellSize.x * 0.5f, 0f, CellSize.y * 0.5f);
    }
}
