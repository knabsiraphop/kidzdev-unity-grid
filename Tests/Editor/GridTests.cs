using System;
using NUnit.Framework;

namespace KidzDev.Unity.Grid.Tests.Editor
{
    public class GridTests
    {
        [Test]
        public void Indexer_SetThenGet_ReturnsValue()
        {
            var grid = new Grid<int>(4, 4);
            grid[new GridCoord(1, 2)] = 42;

            Assert.AreEqual(42, grid[new GridCoord(1, 2)]);
        }

        [Test]
        public void Indexer_XYOverload_MatchesCoordOverload()
        {
            var grid = new Grid<int>(4, 4);
            grid[1, 2] = 7;

            Assert.AreEqual(7, grid[new GridCoord(1, 2)]);
        }

        [Test]
        public void Indexer_OutOfBounds_Throws()
        {
            var grid = new Grid<int>(4, 4);
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = grid[new GridCoord(10, 10)]);
        }

        [Test]
        public void TryGet_OutOfBounds_ReturnsFalseWithoutThrowing()
        {
            var grid = new Grid<int>(4, 4);
            var result = grid.TryGet(new GridCoord(-1, 0), 0, out var cell);

            Assert.IsFalse(result);
            Assert.AreEqual(default(int), cell);
        }

        [Test]
        public void TryGet_InBounds_ReturnsTrueWithValue()
        {
            var grid = new Grid<int>(4, 4);
            grid[new GridCoord(2, 2)] = 99;

            Assert.IsTrue(grid.TryGet(new GridCoord(2, 2), 0, out var cell));
            Assert.AreEqual(99, cell);
        }

        [Test]
        public void InBounds_ChecksWidthAndHeight()
        {
            var grid = new Grid<int>(4, 4);

            Assert.IsTrue(grid.InBounds(new GridCoord(0, 0)));
            Assert.IsTrue(grid.InBounds(new GridCoord(3, 3)));
            Assert.IsFalse(grid.InBounds(new GridCoord(4, 0)));
            Assert.IsFalse(grid.InBounds(new GridCoord(0, -1)));
        }

        [Test]
        public void Layers_AreIndependentPlanes()
        {
            var grid = new Grid<int>(2, 2, layers: 2);
            grid[new GridCoord(0, 0), 0] = 1;
            grid[new GridCoord(0, 0), 1] = 2;

            Assert.AreEqual(1, grid[new GridCoord(0, 0), 0]);
            Assert.AreEqual(2, grid[new GridCoord(0, 0), 1]);
        }

        [Test]
        public void Enumerate_YieldsEveryCellWithCoordinate()
        {
            var grid = new Grid<int>(2, 2);
            grid[0, 0] = 1;
            grid[1, 0] = 2;
            grid[0, 1] = 3;
            grid[1, 1] = 4;

            var results = new System.Collections.Generic.List<(GridCoord coord, int cell)>(grid.Enumerate());

            Assert.AreEqual(4, results.Count);
            CollectionAssert.Contains(results, (new GridCoord(1, 1), 4));
        }

        [Test]
        public void CanPlace_AllCellsFree_ReturnsTrue()
        {
            var grid = new Grid<bool>(4, 4);
            var footprint = Footprint.Rect(2, 2);

            Assert.IsTrue(grid.CanPlace(new GridCoord(0, 0), footprint, isFree: occupied => !occupied));
        }

        [Test]
        public void CanPlace_OneCellOccupied_ReturnsFalse()
        {
            var grid = new Grid<bool>(4, 4);
            grid[new GridCoord(1, 1)] = true;
            var footprint = Footprint.Rect(2, 2);

            Assert.IsFalse(grid.CanPlace(new GridCoord(0, 0), footprint, isFree: occupied => !occupied));
        }

        [Test]
        public void CanPlace_FootprintOutOfBounds_ReturnsFalse()
        {
            var grid = new Grid<bool>(4, 4);
            var footprint = Footprint.Rect(2, 2);

            Assert.IsFalse(grid.CanPlace(new GridCoord(3, 3), footprint, isFree: occupied => !occupied));
        }

        [Test]
        public void Place_WritesCellFactoryResultToEveryFootprintCell()
        {
            var grid = new Grid<bool>(4, 4);
            var footprint = Footprint.Rect(2, 2);

            grid.Place(new GridCoord(0, 0), footprint, _ => true);

            Assert.IsTrue(grid[new GridCoord(0, 0)]);
            Assert.IsTrue(grid[new GridCoord(1, 0)]);
            Assert.IsTrue(grid[new GridCoord(0, 1)]);
            Assert.IsTrue(grid[new GridCoord(1, 1)]);
            Assert.IsFalse(grid[new GridCoord(2, 2)]);
        }

        [Test]
        public void Remove_WritesEmptyValueToEveryFootprintCell()
        {
            var grid = new Grid<bool>(4, 4);
            var footprint = Footprint.Rect(2, 2);
            grid.Place(GridCoord.Zero, footprint, _ => true);

            grid.Remove(GridCoord.Zero, footprint, emptyValue: false);

            Assert.IsFalse(grid[new GridCoord(0, 0)]);
            Assert.IsFalse(grid[new GridCoord(1, 1)]);
        }

        [Test]
        public void FindNearestAvailable_OriginItselfAvailable_ReturnsOrigin()
        {
            var grid = new Grid<bool>(5, 5);
            var result = grid.FindNearestAvailable(new GridCoord(2, 2), isAvailable: occupied => !occupied, maxRadius: 3);

            Assert.AreEqual(new GridCoord(2, 2), result);
        }

        [Test]
        public void FindNearestAvailable_OriginOccupied_ReturnsNearestFreeCell()
        {
            var grid = new Grid<bool>(5, 5);
            grid[new GridCoord(2, 2)] = true;

            var result = grid.FindNearestAvailable(new GridCoord(2, 2), isAvailable: occupied => !occupied, maxRadius: 3);

            Assert.IsTrue(result.HasValue);
            Assert.AreNotEqual(new GridCoord(2, 2), result.Value);
            Assert.AreEqual(1, GridCoord.ChebyshevDistance(new GridCoord(2, 2), result.Value));
        }

        [Test]
        public void FindNearestAvailable_NothingWithinRadius_ReturnsNull()
        {
            var grid = new Grid<bool>(3, 3);
            for (var y = 0; y < 3; y++)
            for (var x = 0; x < 3; x++)
                grid[x, y] = true;

            var result = grid.FindNearestAvailable(new GridCoord(1, 1), isAvailable: occupied => !occupied, maxRadius: 2);

            Assert.IsNull(result);
        }
    }
}
