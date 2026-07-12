namespace KidzDev.Unity.Grid
{
    /// <summary>Which neighbor set <see cref="GridPathfinder"/> expands during search.</summary>
    public enum NeighborMode
    {
        /// <summary>Up/down/left/right only. Heuristic: Manhattan distance.</summary>
        Four,

        /// <summary>Up/down/left/right plus diagonals. Heuristic: Chebyshev distance.</summary>
        Eight
    }
}
