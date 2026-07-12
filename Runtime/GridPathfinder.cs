using System;
using System.Collections.Generic;

namespace KidzDev.Unity.Grid
{
    /// <summary>Synchronous A* over <see cref="Grid{TCell}"/>, with no game-specific coupling.</summary>
    public static class GridPathfinder
    {
        /// <summary>
        /// Finds a path from <paramref name="start"/> to <paramref name="goal"/> on <paramref name="layer"/>
        /// (0 by default) of <paramref name="grid"/>. Returns an empty (never null) list if <paramref name="start"/> equals
        /// <paramref name="goal"/> or if no path exists — callers never need to guard against a null result.
        /// The returned path includes both <paramref name="start"/> and <paramref name="goal"/>.
        /// Synchronous and unbounded: an unreachable goal explores the entire reachable region before giving
        /// up, and the open-set scan is O(n) per step (fine at the grid sizes this package targets; avoid
        /// calling this every frame for many agents on very large grids).
        /// </summary>
        /// <param name="isWalkable">Whether a cell can be entered.</param>
        /// <param name="cost">
        /// The cost of stepping into a given cell (not an edge weight). Must return values &gt;= 1 for the
        /// shortest-path guarantee to hold — the Manhattan/Chebyshev heuristics assume no cell costs less
        /// than one step. Smaller or negative values still terminate (the closed set never reopens a node)
        /// but can yield a valid, non-shortest path.
        /// </param>
        public static IReadOnlyList<GridCoord> FindPath<TCell>(
            Grid<TCell> grid,
            GridCoord start,
            GridCoord goal,
            Func<TCell, bool> isWalkable,
            Func<TCell, float> cost,
            NeighborMode neighborMode = NeighborMode.Four,
            int layer = 0)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (isWalkable == null) throw new ArgumentNullException(nameof(isWalkable));
            if (cost == null) throw new ArgumentNullException(nameof(cost));

            if (start == goal)
                return Array.Empty<GridCoord>();

            if (!grid.InBounds(start) || !grid.InBounds(goal))
                return Array.Empty<GridCoord>();

            Func<GridCoord, GridCoord, int> heuristic = neighborMode == NeighborMode.Eight
                ? GridCoord.ChebyshevDistance
                : (Func<GridCoord, GridCoord, int>)GridCoord.ManhattanDistance;

            var openSet = new List<GridCoord> { start };
            var cameFrom = new Dictionary<GridCoord, GridCoord>();
            var gScore = new Dictionary<GridCoord, float> { [start] = 0f };
            var fScore = new Dictionary<GridCoord, float> { [start] = heuristic(start, goal) };
            var closed = new HashSet<GridCoord>();

            while (openSet.Count > 0)
            {
                var currentIndex = LowestFScoreIndex(openSet, fScore);
                var current = openSet[currentIndex];

                if (current == goal)
                    return ReconstructPath(cameFrom, current);

                openSet.RemoveAt(currentIndex);
                closed.Add(current);

                var neighbors = neighborMode == NeighborMode.Eight ? current.Neighbors8() : current.Neighbors4();
                foreach (var neighbor in neighbors)
                {
                    if (closed.Contains(neighbor)) continue;
                    if (!grid.TryGet(neighbor, layer, out var neighborCell)) continue;
                    if (!isWalkable(neighborCell)) continue;

                    var tentativeG = gScore[current] + cost(neighborCell);
                    if (gScore.TryGetValue(neighbor, out var existingG) && tentativeG >= existingG)
                        continue;

                    cameFrom[neighbor] = current;
                    gScore[neighbor] = tentativeG;
                    fScore[neighbor] = tentativeG + heuristic(neighbor, goal);

                    if (!openSet.Contains(neighbor))
                        openSet.Add(neighbor);
                }
            }

            return Array.Empty<GridCoord>();
        }

        private static int LowestFScoreIndex(List<GridCoord> openSet, Dictionary<GridCoord, float> fScore)
        {
            var bestIndex = 0;
            var bestF = fScore.TryGetValue(openSet[0], out var f0) ? f0 : float.MaxValue;

            for (var i = 1; i < openSet.Count; i++)
            {
                var candidateF = fScore.TryGetValue(openSet[i], out var fc) ? fc : float.MaxValue;
                if (candidateF < bestF)
                {
                    bestF = candidateF;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        private static IReadOnlyList<GridCoord> ReconstructPath(Dictionary<GridCoord, GridCoord> cameFrom, GridCoord current)
        {
            var path = new List<GridCoord> { current };
            while (cameFrom.TryGetValue(current, out var previous))
            {
                current = previous;
                path.Add(current);
            }

            path.Reverse();
            return path;
        }
    }
}
