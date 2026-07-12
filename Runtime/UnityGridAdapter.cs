using System;
using UnityEngine;

namespace KidzDev.Unity.Grid
{
    /// <summary>
    /// Bridges to an existing <see cref="UnityEngine.GridLayout"/> (e.g. a <see cref="UnityEngine.Grid"/>
    /// hosting a Tilemap) so this package's cells line up with it, without depending on
    /// <c>com.unity.2d.tilemap</c> — <see cref="UnityEngine.Grid"/> ships in the engine's core GridModule.
    /// </summary>
    public sealed class UnityGridAdapter : IGridLayout
    {
        private readonly UnityEngine.GridLayout _unityGridLayout;

        public UnityGridAdapter(UnityEngine.GridLayout unityGridLayout)
        {
            _unityGridLayout = unityGridLayout != null
                ? unityGridLayout
                : throw new ArgumentNullException(nameof(unityGridLayout));

            // Only these two swizzles map cleanly onto a 2D GridCoord; the rest are deliberately rejected
            // rather than silently guessing which axis to drop.
            if (_unityGridLayout.cellSwizzle != UnityEngine.GridLayout.CellSwizzle.XYZ &&
                _unityGridLayout.cellSwizzle != UnityEngine.GridLayout.CellSwizzle.XZY)
            {
                throw new NotSupportedException(
                    $"UnityGridAdapter only supports CellSwizzle.XYZ (2D) and CellSwizzle.XZY (3D ground-plane); " +
                    $"'{_unityGridLayout.cellSwizzle}' has no unambiguous 2D GridCoord mapping.");
            }
        }

        public GridCoord WorldToCell(Vector3 world) => ToGridCoord(_unityGridLayout.WorldToCell(world));

        public Vector3 CellToWorld(GridCoord coord) => _unityGridLayout.CellToWorld(ToCellPosition(coord));

        // GridLayout (the abstract base) has no GetCellCenterWorld — that convenience only exists on the
        // concrete Grid/Tilemap types. Compose it from what GridLayout does expose, doing the addition in
        // local space before the single LocalToWorld transform (to avoid double-applying the transform's origin).
        public Vector3 CellCenterToWorld(GridCoord coord)
        {
            var localCellOrigin = _unityGridLayout.CellToLocal(ToCellPosition(coord));
            var localCellCenter = localCellOrigin + _unityGridLayout.GetLayoutCellCenter();
            return _unityGridLayout.LocalToWorld(localCellCenter);
        }

        // Empirically verified: both supported swizzles put the second plane axis in Vector3Int.y — for
        // XYZ that's naturally world Y, and for XZY it's world Z (the swizzle name is the world-axis order
        // feeding fields x/y/z in sequence, not a per-field rename), so both collapse to the same mapping.
        private static GridCoord ToGridCoord(Vector3Int cell) => new GridCoord(cell.x, cell.y);

        private static Vector3Int ToCellPosition(GridCoord coord) => new Vector3Int(coord.X, coord.Y, 0);
    }
}
