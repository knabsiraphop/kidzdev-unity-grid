using System.Collections.Generic;

namespace KidzDev.Unity.Grid
{
    /// <summary>Standalone ring-walk coordinate generator, independent of any grid or bounds.</summary>
    public static class SpiralSearch
    {
        /// <summary>
        /// Yields <paramref name="origin"/> (ring 0), then each expanding square ring outward up to
        /// <paramref name="maxRadius"/>. Callers are responsible for bounds/availability checks.
        /// </summary>
        public static IEnumerable<GridCoord> Cells(GridCoord origin, int maxRadius)
        {
            yield return origin;

            for (var radius = 1; radius <= maxRadius; radius++)
            {
                var top = origin.Y + radius;
                var bottom = origin.Y - radius;
                var left = origin.X - radius;
                var right = origin.X + radius;

                // Top and bottom edges, full width.
                for (var x = left; x <= right; x++)
                {
                    yield return new GridCoord(x, top);
                    yield return new GridCoord(x, bottom);
                }

                // Left and right edges, excluding corners already yielded above.
                for (var y = bottom + 1; y <= top - 1; y++)
                {
                    yield return new GridCoord(left, y);
                    yield return new GridCoord(right, y);
                }
            }
        }
    }
}
