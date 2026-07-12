using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace KidzDev.Unity.Grid.Tests.Editor
{
    public class FootprintTests
    {
        [Test]
        public void Default_BehavesAsSingle()
        {
            var footprint = default(Footprint);

            Assert.AreEqual(1, footprint.Offsets.Count);
            Assert.AreEqual(GridCoord.Zero, footprint.Offsets[0]);
            CollectionAssert.AreEqual(new[] { new GridCoord(3, 4) }, footprint.GetCells(new GridCoord(3, 4)).ToList());
        }

        [Test]
        public void Single_HasOneOffsetAtZero()
        {
            var footprint = Footprint.Single();

            Assert.AreEqual(1, footprint.Offsets.Count);
            Assert.AreEqual(GridCoord.Zero, footprint.Offsets[0]);
        }

        [Test]
        public void Rect_ProducesWidthTimesHeightOffsets()
        {
            var footprint = Footprint.Rect(2, 3);

            Assert.AreEqual(6, footprint.Offsets.Count);
            CollectionAssert.Contains(footprint.Offsets, new GridCoord(0, 0));
            CollectionAssert.Contains(footprint.Offsets, new GridCoord(1, 2));
        }

        [Test]
        public void Rect_InvalidDimensions_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Footprint.Rect(0, 1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Footprint.Rect(1, -1));
        }

        [Test]
        public void FromOffsets_UsesGivenOffsetsExactly()
        {
            var footprint = Footprint.FromOffsets(new GridCoord(0, 0), new GridCoord(2, 0));

            Assert.AreEqual(2, footprint.Offsets.Count);
            CollectionAssert.Contains(footprint.Offsets, new GridCoord(2, 0));
        }

        [Test]
        public void FromOffsets_Empty_Throws()
        {
            Assert.Throws<System.ArgumentException>(() => Footprint.FromOffsets());
        }

        [Test]
        public void GetCells_TranslatesOffsetsByOrigin()
        {
            var footprint = Footprint.Rect(2, 2);
            var cells = footprint.GetCells(new GridCoord(5, 5)).ToList();

            CollectionAssert.Contains(cells, new GridCoord(5, 5));
            CollectionAssert.Contains(cells, new GridCoord(6, 6));
        }
    }
}
