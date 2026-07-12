using System;
using NUnit.Framework;
using UnityEngine;

namespace KidzDev.Unity.Grid.Tests.Editor
{
    public class UnityGridAdapterTests
    {
        private GameObject _gridObject;

        [TearDown]
        public void TearDown()
        {
            if (_gridObject != null)
                UnityEngine.Object.DestroyImmediate(_gridObject);
        }

        private UnityEngine.Grid CreateUnityGrid(Vector3 cellSize, Vector3 origin, UnityEngine.GridLayout.CellSwizzle swizzle)
        {
            _gridObject = new GameObject("TestGrid");
            _gridObject.transform.position = origin;
            var grid = _gridObject.AddComponent<UnityEngine.Grid>();
            grid.cellSize = cellSize;
            grid.cellSwizzle = swizzle;
            return grid;
        }

        [Test]
        public void Constructor_NullGridLayout_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new UnityGridAdapter(null));
        }

        [Test]
        public void Constructor_UnsupportedSwizzle_Throws()
        {
            var unityGrid = CreateUnityGrid(Vector3.one, Vector3.zero, UnityEngine.GridLayout.CellSwizzle.YXZ);

            Assert.Throws<NotSupportedException>(() => new UnityGridAdapter(unityGrid));
        }

        [Test]
        public void WorldToCell_DefaultSwizzle_MatchesGridLayout2D()
        {
            var origin = new Vector3(2f, 3f, 0f);
            var cellSize = new Vector3(1f, 1f, 1f);
            var unityGrid = CreateUnityGrid(cellSize, origin, UnityEngine.GridLayout.CellSwizzle.XYZ);
            var adapter = new UnityGridAdapter(unityGrid);
            var reference = new GridLayout2D { CellSize = new Vector2(cellSize.x, cellSize.y), Origin = origin };

            var worldPoints = new[]
            {
                new Vector3(2.5f, 3.5f, 0f),
                new Vector3(-3.4f, 7.9f, 0f),
                new Vector3(1.9999f, 2.9999f, 0f)
            };

            foreach (var world in worldPoints)
                Assert.AreEqual(reference.WorldToCell(world), adapter.WorldToCell(world), $"mismatch for {world}");
        }

        [Test]
        public void CellToWorld_DefaultSwizzle_MatchesGridLayout2D()
        {
            var origin = new Vector3(2f, 3f, 0f);
            var cellSize = new Vector3(1f, 1f, 1f);
            var unityGrid = CreateUnityGrid(cellSize, origin, UnityEngine.GridLayout.CellSwizzle.XYZ);
            var adapter = new UnityGridAdapter(unityGrid);
            var reference = new GridLayout2D { CellSize = new Vector2(cellSize.x, cellSize.y), Origin = origin };

            var coord = new GridCoord(4, -2);

            Assert.AreEqual(reference.CellToWorld(coord), adapter.CellToWorld(coord));
        }

        [Test]
        public void WorldToCell_ThenCellToWorld_GroundPlaneSwizzle_RoundTrips()
        {
            var unityGrid = CreateUnityGrid(Vector3.one, Vector3.zero, UnityEngine.GridLayout.CellSwizzle.XZY);
            var adapter = new UnityGridAdapter(unityGrid);

            var coord = new GridCoord(2, 3);
            var world = adapter.CellToWorld(coord);

            Assert.AreEqual(coord, adapter.WorldToCell(world));
        }

        [Test]
        public void WorldToCell_GroundPlaneSwizzle_MatchesGridLayout3D()
        {
            var origin = new Vector3(1f, 5f, 2f);
            var cellSize = new Vector3(1f, 1f, 1f);
            var unityGrid = CreateUnityGrid(cellSize, origin, UnityEngine.GridLayout.CellSwizzle.XZY);
            var adapter = new UnityGridAdapter(unityGrid);
            var reference = new GridLayout3D { CellSize = new Vector2(cellSize.x, cellSize.z), Origin = origin };

            var world = new Vector3(3.5f, 5f, 4.5f);

            Assert.AreEqual(reference.WorldToCell(world), adapter.WorldToCell(world));
        }
    }
}
