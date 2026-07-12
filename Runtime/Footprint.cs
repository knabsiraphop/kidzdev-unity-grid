using System;
using System.Collections.Generic;

namespace KidzDev.Unity.Grid
{
    /// <summary>
    /// A multi-cell occupancy shape, expressed as offsets relative to a placement origin.
    /// <c>default(Footprint)</c> behaves the same as <see cref="Single"/> — a struct's default is always
    /// reachable (an unassigned field, <c>= default</c>), so it's treated as a real single-cell footprint
    /// rather than left to throw on first use.
    /// </summary>
    public readonly struct Footprint
    {
        private static readonly GridCoord[] SingleCellOffsets = { GridCoord.Zero };

        private readonly GridCoord[] _offsets;

        public IReadOnlyList<GridCoord> Offsets => _offsets ?? SingleCellOffsets;

        private Footprint(GridCoord[] offsets)
        {
            _offsets = offsets;
        }

        /// <summary>A single-cell footprint occupying only the origin.</summary>
        public static Footprint Single() => new Footprint(SingleCellOffsets);

        /// <summary>A w x h rectangular footprint anchored at (0, 0).</summary>
        public static Footprint Rect(int width, int height)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));

            var offsets = new GridCoord[width * height];
            var i = 0;
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                offsets[i++] = new GridCoord(x, y);

            return new Footprint(offsets);
        }

        /// <summary>A footprint built from arbitrary relative offsets.</summary>
        public static Footprint FromOffsets(params GridCoord[] offsets)
        {
            if (offsets == null) throw new ArgumentNullException(nameof(offsets));
            if (offsets.Length == 0) throw new ArgumentException("A footprint needs at least one offset.", nameof(offsets));

            var copy = new GridCoord[offsets.Length];
            Array.Copy(offsets, copy, offsets.Length);
            return new Footprint(copy);
        }

        /// <summary>Yields each absolute cell this footprint occupies when placed at <paramref name="origin"/>.</summary>
        public IEnumerable<GridCoord> GetCells(GridCoord origin)
        {
            foreach (var offset in Offsets)
                yield return origin + offset;
        }
    }
}
