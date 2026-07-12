using System;
using System.Collections.Generic;

namespace KidzDev.Unity.Grid
{
    /// <summary>
    /// Fixed-size, array-backed per-cell data storage. Supports optional stacked layers (e.g. ground +
    /// overlay) via the <paramref name="layers"/> dimension; layers are independent planes of the same
    /// width/height, not a full 3D coordinate space.
    /// </summary>
    public sealed class Grid<TCell>
    {
        public int Width { get; }
        public int Height { get; }
        public int Layers { get; }

        private readonly TCell[] _cells;

        public Grid(int width, int height, int layers = 1)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
            if (layers <= 0) throw new ArgumentOutOfRangeException(nameof(layers));

            Width = width;
            Height = height;
            Layers = layers;
            _cells = new TCell[width * height * layers];
        }

        public bool InBounds(GridCoord coord) =>
            coord.X >= 0 && coord.X < Width && coord.Y >= 0 && coord.Y < Height;

        private int Index(GridCoord coord, int layer)
        {
            if (!InBounds(coord))
                throw new ArgumentOutOfRangeException(nameof(coord), $"{coord} is outside a {Width}x{Height} grid.");
            if (layer < 0 || layer >= Layers)
                throw new ArgumentOutOfRangeException(nameof(layer));

            return coord.X + coord.Y * Width + layer * Width * Height;
        }

        public TCell this[GridCoord coord, int layer = 0]
        {
            get => _cells[Index(coord, layer)];
            set => _cells[Index(coord, layer)] = value;
        }

        public TCell this[int x, int y, int layer = 0]
        {
            get => this[new GridCoord(x, y), layer];
            set => this[new GridCoord(x, y), layer] = value;
        }

        public bool TryGet(GridCoord coord, int layer, out TCell cell)
        {
            if (!InBounds(coord) || layer < 0 || layer >= Layers)
            {
                cell = default;
                return false;
            }

            cell = _cells[Index(coord, layer)];
            return true;
        }

        public IEnumerable<(GridCoord coord, TCell cell)> Enumerate(int layer = 0)
        {
            for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
            {
                var coord = new GridCoord(x, y);
                yield return (coord, this[coord, layer]);
            }
        }

        /// <summary>True only if every cell the footprint would occupy is in-bounds and passes <paramref name="isFree"/>.</summary>
        public bool CanPlace(GridCoord origin, Footprint footprint, Func<TCell, bool> isFree, int layer = 0)
        {
            foreach (var coord in footprint.GetCells(origin))
            {
                if (!TryGet(coord, layer, out var cell) || !isFree(cell))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Writes <paramref name="cellFactory"/>'s result into every cell the footprint occupies. Callers must
        /// call <see cref="CanPlace"/> first — this method does not re-check and will throw on out-of-bounds cells.
        /// Not transactional: if it throws partway through (e.g. the footprint wasn't bounds-checked first),
        /// cells already written before the throw are left in their new state — there is no rollback.
        /// </summary>
        public void Place(GridCoord origin, Footprint footprint, Func<GridCoord, TCell> cellFactory, int layer = 0)
        {
            foreach (var coord in footprint.GetCells(origin))
                this[coord, layer] = cellFactory(coord);
        }

        public void Remove(GridCoord origin, Footprint footprint, TCell emptyValue, int layer = 0)
        {
            foreach (var coord in footprint.GetCells(origin))
                this[coord, layer] = emptyValue;
        }

        /// <summary>
        /// Finds the nearest in-bounds cell to <paramref name="origin"/> (including <paramref name="origin"/>
        /// itself) passing <paramref name="isAvailable"/>, searching outward ring by ring. Returns null if
        /// <paramref name="maxRadius"/> is exhausted with nothing found.
        /// </summary>
        public GridCoord? FindNearestAvailable(GridCoord origin, Func<TCell, bool> isAvailable, int maxRadius, int layer = 0)
        {
            foreach (var coord in SpiralSearch.Cells(origin, maxRadius))
            {
                if (TryGet(coord, layer, out var cell) && isAvailable(cell))
                    return coord;
            }

            return null;
        }
    }
}
