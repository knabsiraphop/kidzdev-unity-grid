using System;
using NUnit.Framework;
using UnityEngine;

namespace KidzDev.Unity.Grid.Tests.Editor
{
    public class GridLayout2D3DTests
    {
        [Test]
        public void GridLayout2D_WorldToCell_ThenCellToWorld_RoundTripsToCellOrigin()
        {
            var layout = new GridLayout2D { CellSize = new Vector2(2f, 2f), Origin = Vector3.zero };
            var coord = new GridCoord(3, 4);
            var world = layout.CellToWorld(coord);

            Assert.AreEqual(coord, layout.WorldToCell(world));
        }

        [Test]
        public void GridLayout2D_NegativeWorldCoordinates_FloorsCorrectly()
        {
            var layout = new GridLayout2D { CellSize = Vector2.one, Origin = Vector3.zero };

            // -0.5 must floor to cell -1, not 0 (a naive (int) cast truncates toward zero instead).
            var cell = layout.WorldToCell(new Vector3(-0.5f, -0.5f, 0f));

            Assert.AreEqual(new GridCoord(-1, -1), cell);
        }

        [Test]
        public void GridLayout2D_NonZeroOrigin_OffsetsConversion()
        {
            var layout = new GridLayout2D { CellSize = Vector2.one, Origin = new Vector3(10f, 10f, 0f) };

            Assert.AreEqual(new GridCoord(0, 0), layout.WorldToCell(new Vector3(10.5f, 10.5f, 0f)));
        }

        [Test]
        public void GridLayout2D_ZeroCellSizeComponent_Throws()
        {
            var layout = new GridLayout2D { CellSize = new Vector2(1f, 0f), Origin = Vector3.zero };

            Assert.Throws<InvalidOperationException>(() => layout.WorldToCell(Vector3.zero));
        }

        [Test]
        public void GridLayout2D_CellCenterToWorld_IsHalfCellPastCellOrigin()
        {
            var layout = new GridLayout2D { CellSize = new Vector2(2f, 2f), Origin = Vector3.zero };
            var coord = new GridCoord(1, 1);

            Assert.AreEqual(layout.CellToWorld(coord) + new Vector3(1f, 1f, 0f), layout.CellCenterToWorld(coord));
        }

        [Test]
        public void GridLayout3D_WorldToCell_ThenCellToWorld_RoundTripsToCellOrigin()
        {
            var layout = new GridLayout3D { CellSize = new Vector2(2f, 2f), Origin = Vector3.zero };
            var coord = new GridCoord(3, 4);
            var world = layout.CellToWorld(coord);

            Assert.AreEqual(coord, layout.WorldToCell(world));
        }

        [Test]
        public void GridLayout3D_NegativeWorldCoordinates_FloorsCorrectly()
        {
            var layout = new GridLayout3D { CellSize = Vector2.one, Origin = Vector3.zero };

            var cell = layout.WorldToCell(new Vector3(-0.5f, 0f, -0.5f));

            Assert.AreEqual(new GridCoord(-1, -1), cell);
        }

        [Test]
        public void GridLayout3D_IgnoresYAxis()
        {
            var layout = new GridLayout3D { CellSize = Vector2.one, Origin = Vector3.zero };

            Assert.AreEqual(
                layout.WorldToCell(new Vector3(1.5f, 0f, 1.5f)),
                layout.WorldToCell(new Vector3(1.5f, 99f, 1.5f)));
        }

        [Test]
        public void GridLayout3D_ZeroCellSizeComponent_Throws()
        {
            var layout = new GridLayout3D { CellSize = new Vector2(0f, 1f), Origin = Vector3.zero };

            Assert.Throws<InvalidOperationException>(() => layout.WorldToCell(Vector3.zero));
        }

        [Test]
        public void GridLayout3D_CellCenterToWorld_IsHalfCellPastCellOriginOnXZ()
        {
            var layout = new GridLayout3D { CellSize = new Vector2(2f, 2f), Origin = new Vector3(0f, 5f, 0f) };
            var coord = new GridCoord(1, 1);

            Assert.AreEqual(layout.CellToWorld(coord) + new Vector3(1f, 0f, 1f), layout.CellCenterToWorld(coord));
        }
    }
}
