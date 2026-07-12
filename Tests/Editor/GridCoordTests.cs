using NUnit.Framework;

namespace KidzDev.Unity.Grid.Tests.Editor
{
    public class GridCoordTests
    {
        [Test]
        public void Addition_SumsComponents()
        {
            var result = new GridCoord(1, 2) + new GridCoord(3, 4);
            Assert.AreEqual(new GridCoord(4, 6), result);
        }

        [Test]
        public void Subtraction_DiffsComponents()
        {
            var result = new GridCoord(5, 5) - new GridCoord(2, 1);
            Assert.AreEqual(new GridCoord(3, 4), result);
        }

        [Test]
        public void Equality_ComparesByValue()
        {
            Assert.AreEqual(new GridCoord(1, 1), new GridCoord(1, 1));
            Assert.AreNotEqual(new GridCoord(1, 1), new GridCoord(1, 2));
            Assert.IsTrue(new GridCoord(1, 1) == new GridCoord(1, 1));
            Assert.IsTrue(new GridCoord(1, 1) != new GridCoord(2, 1));
        }

        [Test]
        public void Neighbors4_ReturnsFourOrthogonalCells()
        {
            var neighbors = new GridCoord(2, 2).Neighbors4();

            Assert.AreEqual(4, neighbors.Length);
            CollectionAssert.Contains(neighbors, new GridCoord(3, 2));
            CollectionAssert.Contains(neighbors, new GridCoord(1, 2));
            CollectionAssert.Contains(neighbors, new GridCoord(2, 3));
            CollectionAssert.Contains(neighbors, new GridCoord(2, 1));
        }

        [Test]
        public void Neighbors8_ReturnsFourOrthogonalPlusFourDiagonalCells()
        {
            var neighbors = new GridCoord(2, 2).Neighbors8();

            Assert.AreEqual(8, neighbors.Length);
            CollectionAssert.Contains(neighbors, new GridCoord(3, 3));
            CollectionAssert.Contains(neighbors, new GridCoord(1, 1));
            CollectionAssert.Contains(neighbors, new GridCoord(3, 1));
            CollectionAssert.Contains(neighbors, new GridCoord(1, 3));
        }

        [Test]
        public void ManhattanDistance_SumsAbsoluteDeltas()
        {
            Assert.AreEqual(7, GridCoord.ManhattanDistance(new GridCoord(0, 0), new GridCoord(3, 4)));
        }

        [Test]
        public void ChebyshevDistance_TakesMaxAbsoluteDelta()
        {
            Assert.AreEqual(4, GridCoord.ChebyshevDistance(new GridCoord(0, 0), new GridCoord(3, 4)));
        }
    }
}
