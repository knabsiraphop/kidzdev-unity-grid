using System;
using UnityEngine;

namespace KidzDev.Unity.Grid
{
    /// <summary>Camera ray to grid cell via plane intersection — no <see cref="Physics"/> dependency.</summary>
    public sealed class GridRaycaster
    {
        private readonly IGridLayout _layout;
        private readonly Plane _plane;

        public GridRaycaster(IGridLayout layout, Plane plane)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _plane = plane;
        }

        /// <summary>
        /// Convenience overload for the common XY-plane case. The plane is captured from <paramref name="layout"/>'s
        /// <c>Origin</c> at construction time — if you move the layout's origin afterward, construct a new
        /// <see cref="GridRaycaster"/> rather than expecting this instance to track the change.
        /// </summary>
        public GridRaycaster(GridLayout2D layout) : this(layout, new Plane(Vector3.forward, layout.Origin))
        {
        }

        /// <summary>
        /// Convenience overload for the common XZ ground-plane case. The plane is captured from <paramref name="layout"/>'s
        /// <c>Origin</c> at construction time — if you move the layout's origin afterward, construct a new
        /// <see cref="GridRaycaster"/> rather than expecting this instance to track the change.
        /// </summary>
        public GridRaycaster(GridLayout3D layout) : this(layout, new Plane(Vector3.up, layout.Origin))
        {
        }

        public bool TryGetCell(Ray ray, out GridCoord cell)
        {
            if (_plane.Raycast(ray, out var distance))
            {
                cell = _layout.WorldToCell(ray.GetPoint(distance));
                return true;
            }

            cell = default;
            return false;
        }
    }
}
