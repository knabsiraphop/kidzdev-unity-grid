using System;

namespace KidzDev.Unity.Grid
{
    /// <summary>2D integer grid coordinate.</summary>
    public readonly struct GridCoord : IEquatable<GridCoord>
    {
        public int X { get; }
        public int Y { get; }

        public GridCoord(int x, int y)
        {
            X = x;
            Y = y;
        }

        public static readonly GridCoord Zero = new GridCoord(0, 0);

        public static GridCoord operator +(GridCoord a, GridCoord b) => new GridCoord(a.X + b.X, a.Y + b.Y);
        public static GridCoord operator -(GridCoord a, GridCoord b) => new GridCoord(a.X - b.X, a.Y - b.Y);
        public static bool operator ==(GridCoord a, GridCoord b) => a.X == b.X && a.Y == b.Y;
        public static bool operator !=(GridCoord a, GridCoord b) => !(a == b);

        public bool Equals(GridCoord other) => this == other;
        public override bool Equals(object obj) => obj is GridCoord other && Equals(other);
        public override int GetHashCode() => (X, Y).GetHashCode();
        public override string ToString() => $"({X}, {Y})";

        private static readonly GridCoord[] Offsets4 =
        {
            new GridCoord(1, 0), new GridCoord(-1, 0), new GridCoord(0, 1), new GridCoord(0, -1)
        };

        private static readonly GridCoord[] Offsets8 =
        {
            new GridCoord(1, 0), new GridCoord(-1, 0), new GridCoord(0, 1), new GridCoord(0, -1),
            new GridCoord(1, 1), new GridCoord(1, -1), new GridCoord(-1, 1), new GridCoord(-1, -1)
        };

        /// <summary>4-connected neighbors (no bounds checking).</summary>
        public GridCoord[] Neighbors4()
        {
            var result = new GridCoord[4];
            for (var i = 0; i < 4; i++)
                result[i] = this + Offsets4[i];
            return result;
        }

        /// <summary>8-connected neighbors (no bounds checking).</summary>
        public GridCoord[] Neighbors8()
        {
            var result = new GridCoord[8];
            for (var i = 0; i < 8; i++)
                result[i] = this + Offsets8[i];
            return result;
        }

        public static int ManhattanDistance(GridCoord a, GridCoord b) =>
            Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

        public static int ChebyshevDistance(GridCoord a, GridCoord b) =>
            Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
    }
}
