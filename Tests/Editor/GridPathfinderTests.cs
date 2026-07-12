using NUnit.Framework;

namespace KidzDev.Unity.Grid.Tests.Editor
{
    public class GridPathfinderTests
    {
        private static Grid<char> BuildGrid(string[] rows)
        {
            var height = rows.Length;
            var width = rows[0].Length;
            var grid = new Grid<char>(width, height);

            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                grid[x, y] = rows[y][x];

            return grid;
        }

        private static bool IsWalkable(char c) => c != '#';
        private static float UniformCost(char c) => 1f;

        [Test]
        public void FindPath_StartEqualsGoal_ReturnsEmpty()
        {
            var grid = BuildGrid(new[] { "..." });
            var path = GridPathfinder.FindPath(grid, new GridCoord(1, 0), new GridCoord(1, 0), IsWalkable, UniformCost);

            Assert.IsNotNull(path);
            Assert.AreEqual(0, path.Count);
        }

        [Test]
        public void FindPath_OpenStraightLine_ReturnsShortestPathInclusive()
        {
            var grid = BuildGrid(new[] { "....." });
            var path = GridPathfinder.FindPath(grid, new GridCoord(0, 0), new GridCoord(4, 0), IsWalkable, UniformCost);

            Assert.AreEqual(5, path.Count);
            Assert.AreEqual(new GridCoord(0, 0), path[0]);
            Assert.AreEqual(new GridCoord(4, 0), path[path.Count - 1]);
        }

        [Test]
        public void FindPath_WallForcesDetour_ReturnsLongerPathAroundIt()
        {
            var grid = BuildGrid(new[]
            {
                ".....",
                ".###.",
                "....."
            });

            var path = GridPathfinder.FindPath(grid, new GridCoord(0, 1), new GridCoord(4, 1), IsWalkable, UniformCost);

            Assert.AreEqual(7, path.Count); // manhattan distance would give 5 cells if unobstructed
            CollectionAssert.DoesNotContain(path, new GridCoord(1, 1));
            CollectionAssert.DoesNotContain(path, new GridCoord(2, 1));
            CollectionAssert.DoesNotContain(path, new GridCoord(3, 1));
        }

        [Test]
        public void FindPath_Unreachable_ReturnsEmptyNotNull()
        {
            var grid = BuildGrid(new[]
            {
                ".#.",
                ".#.",
                ".#."
            });

            var path = GridPathfinder.FindPath(grid, new GridCoord(0, 0), new GridCoord(2, 0), IsWalkable, UniformCost);

            Assert.IsNotNull(path);
            Assert.AreEqual(0, path.Count);
        }

        [Test]
        public void FindPath_PrefersCheaperRouteOverShorterOne()
        {
            var grid = BuildGrid(new[]
            {
                "...",
                ".X.",
                "..."
            });

            var path = GridPathfinder.FindPath(
                grid,
                new GridCoord(0, 1),
                new GridCoord(2, 1),
                isWalkable: _ => true,
                cost: c => c == 'X' ? 10f : 1f);

            // The detour (5 cells, total cost 4) is cheaper than the straight line through 'X' (3 cells, total cost 11).
            Assert.AreEqual(5, path.Count);
            CollectionAssert.DoesNotContain(path, new GridCoord(1, 1));
        }

        [Test]
        public void FindPath_EightNeighborMode_FindsShorterDiagonalPath()
        {
            var grid = new Grid<bool>(5, 5);
            var start = new GridCoord(0, 0);
            var goal = new GridCoord(3, 3);

            var fourPath = GridPathfinder.FindPath(grid, start, goal, _ => true, _ => 1f, NeighborMode.Four);
            var eightPath = GridPathfinder.FindPath(grid, start, goal, _ => true, _ => 1f, NeighborMode.Eight);

            Assert.AreEqual(7, fourPath.Count);
            Assert.AreEqual(4, eightPath.Count);
        }
    }
}
