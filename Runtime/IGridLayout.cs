using UnityEngine;

namespace KidzDev.Unity.Grid
{
    /// <summary>World-space &lt;-&gt; grid-cell coordinate conversion, independent of how the grid is rendered.</summary>
    public interface IGridLayout
    {
        GridCoord WorldToCell(Vector3 world);
        Vector3 CellToWorld(GridCoord coord);
        Vector3 CellCenterToWorld(GridCoord coord);
    }
}
