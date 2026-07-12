using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace KidzDev.Unity.Grid.Tests.Editor
{
    public class SpiralSearchTests
    {
        [Test]
        public void Cells_FirstResultIsOrigin()
        {
            var origin = new GridCoord(3, 3);
            var first = SpiralSearch.Cells(origin, 2).First();

            Assert.AreEqual(origin, first);
        }

        [Test]
        public void Cells_MaxRadiusZero_YieldsOnlyOrigin()
        {
            var results = SpiralSearch.Cells(GridCoord.Zero, 0).ToList();

            Assert.AreEqual(1, results.Count);
            Assert.AreEqual(GridCoord.Zero, results[0]);
        }

        [Test]
        public void Cells_CoversFullSquareWithNoDuplicates()
        {
            const int maxRadius = 3;
            var results = SpiralSearch.Cells(GridCoord.Zero, maxRadius).ToList();
            var expectedCount = (2 * maxRadius + 1) * (2 * maxRadius + 1);

            Assert.AreEqual(expectedCount, results.Count);
            Assert.AreEqual(expectedCount, new HashSet<GridCoord>(results).Count);
        }

        [Test]
        public void Cells_EveryResultWithinChebyshevDistanceOfMaxRadius()
        {
            const int maxRadius = 2;
            var origin = new GridCoord(5, 5);

            foreach (var coord in SpiralSearch.Cells(origin, maxRadius))
                Assert.LessOrEqual(GridCoord.ChebyshevDistance(origin, coord), maxRadius);
        }
    }
}
