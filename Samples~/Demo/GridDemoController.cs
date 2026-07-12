using System.Collections.Generic;
using KidzDev.Unity.Grid;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KidzDev.Unity.Grid.Demo
{
    /// <summary>
    /// Interactive demo: left-click places/removes a 2x1 building footprint; right-click moves the path
    /// start. A* path preview from the path start to whatever cell the mouse currently hovers updates live,
    /// routing around placed buildings.
    /// </summary>
    public class GridDemoController : MonoBehaviour
    {
        [SerializeField] private int _width = 10;
        [SerializeField] private int _height = 10;
        [SerializeField] private float _cellSize = 1f;

        private Grid<bool> _grid;
        private GridLayout3D _layout;
        private GridRaycaster _raycaster;
        private Footprint _footprint;
        private GridCoord _pathStart;
        private IReadOnlyList<GridCoord> _previewPath = System.Array.Empty<GridCoord>();
        private GridCoord? _hoveredCell;

        private readonly Dictionary<GridCoord, GameObject> _buildingCubes = new Dictionary<GridCoord, GameObject>();
        private readonly List<GameObject> _pathMarkers = new List<GameObject>();
        private GameObject _hoverMarker;
        private GameObject _startMarker;

        internal Grid<bool> DebugGrid => _grid;
        internal IReadOnlyList<GridCoord> DebugPreviewPath => _previewPath;
        internal GridCoord? DebugHoveredCell => _hoveredCell;

        private void Awake()
        {
            _grid = new Grid<bool>(_width, _height);
            _layout = new GridLayout3D { CellSize = new Vector2(_cellSize, _cellSize), Origin = Vector3.zero };
            _raycaster = new GridRaycaster(_layout);
            _footprint = Footprint.Rect(2, 1);
            _pathStart = GridCoord.Zero;

            BuildGround();
            _hoverMarker = CreateMarker(Color.yellow, PrimitiveType.Cube, new Vector3(_cellSize * 0.9f, 0.05f, _cellSize * 0.9f));
            _startMarker = CreateMarker(Color.blue, PrimitiveType.Sphere, Vector3.one * (_cellSize * 0.5f));

            RefreshPathPreview();
        }

        private void BuildGround()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(transform);
            ground.transform.localScale = new Vector3(_width * _cellSize / 10f, 1f, _height * _cellSize / 10f);
            ground.transform.position = new Vector3(_width * _cellSize / 2f, 0f, _height * _cellSize / 2f);
        }

        private static Shader _unlitShader;

        // GameObject.CreatePrimitive's default material resolves to whatever shader the project's active
        // render pipeline provides (e.g. a 2D-Lit shader under URP's 2D Renderer) — with no light in the
        // demo scene, a lit shader can render fully washed out regardless of the tint color actually being
        // set correctly. An unlit shader sidesteps lighting state entirely so the demo's colors are always
        // visible, independent of which render pipeline (or 2D vs 3D renderer) the host project uses.
        private static Shader UnlitShader => _unlitShader != null
            ? _unlitShader
            : _unlitShader = Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("HDRP/Unlit")
                ?? Shader.Find("Unlit/Color");

        private static void ApplyUnlitColor(Renderer renderer, Color color)
        {
            var shader = UnlitShader;
            if (shader != null)
                renderer.material = new Material(shader);

            renderer.material.color = color;
        }

        private GameObject CreateMarker(Color color, PrimitiveType shape, Vector3 scale)
        {
            var marker = GameObject.CreatePrimitive(shape);
            marker.name = shape + "Marker";
            marker.transform.SetParent(transform);
            marker.transform.localScale = scale;
            Object.Destroy(marker.GetComponent<Collider>());
            ApplyUnlitColor(marker.GetComponent<Renderer>(), color);
            return marker;
        }

        private void Update()
        {
            var cam = Camera.main;
            var mouse = Mouse.current;
            if (cam == null || mouse == null) return;

            var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            _hoveredCell = _raycaster.TryGetCell(ray, out var cell) && _grid.InBounds(cell) ? cell : (GridCoord?)null;

            UpdateHoverMarker();

            if (mouse.leftButton.wasPressedThisFrame && _hoveredCell.HasValue)
                TogglePlacement(_hoveredCell.Value);

            if (mouse.rightButton.wasPressedThisFrame && _hoveredCell.HasValue)
            {
                _pathStart = _hoveredCell.Value;
                _startMarker.transform.position = _layout.CellCenterToWorld(_pathStart) + Vector3.up * 0.5f;
            }

            RefreshPathPreview();
        }

        internal bool IsExactFootprint(GridCoord origin)
        {
            foreach (var c in _footprint.GetCells(origin))
            {
                if (!_grid.TryGet(c, 0, out var occupied) || !occupied)
                    return false;
            }

            return true;
        }

        internal void TogglePlacement(GridCoord cell)
        {
            if (_grid.CanPlace(cell, _footprint, isFree: occupied => !occupied))
            {
                _grid.Place(cell, _footprint, _ => true);
                SpawnBuildingCubes(cell);
            }
            else if (IsExactFootprint(cell))
            {
                _grid.Remove(cell, _footprint, false);
                RemoveBuildingCubes(cell);
            }
        }

        private void SpawnBuildingCubes(GridCoord origin)
        {
            foreach (var c in _footprint.GetCells(origin))
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = "Building_" + c;
                cube.transform.SetParent(transform);
                cube.transform.position = _layout.CellCenterToWorld(c) + Vector3.up * 0.5f;
                cube.transform.localScale = new Vector3(_cellSize * 0.9f, 1f, _cellSize * 0.9f);
                ApplyUnlitColor(cube.GetComponent<Renderer>(), Color.red);
                _buildingCubes[c] = cube;
            }
        }

        private void RemoveBuildingCubes(GridCoord origin)
        {
            foreach (var c in _footprint.GetCells(origin))
            {
                if (_buildingCubes.TryGetValue(c, out var cube))
                {
                    Object.Destroy(cube);
                    _buildingCubes.Remove(c);
                }
            }
        }

        private void UpdateHoverMarker()
        {
            _hoverMarker.SetActive(_hoveredCell.HasValue);
            if (_hoveredCell.HasValue)
                _hoverMarker.transform.position = _layout.CellCenterToWorld(_hoveredCell.Value) + Vector3.up * 0.05f;
        }

        internal void RefreshPathPreview()
        {
            foreach (var marker in _pathMarkers)
                Object.Destroy(marker);
            _pathMarkers.Clear();

            if (!_hoveredCell.HasValue)
            {
                _previewPath = System.Array.Empty<GridCoord>();
                return;
            }

            _previewPath = GridPathfinder.FindPath(
                _grid,
                _pathStart,
                _hoveredCell.Value,
                isWalkable: occupied => !occupied,
                cost: _ => 1f,
                neighborMode: NeighborMode.Four);

            foreach (var c in _previewPath)
            {
                var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                marker.name = "Path_" + c;
                marker.transform.SetParent(transform);
                marker.transform.position = _layout.CellCenterToWorld(c) + Vector3.up * 0.3f;
                marker.transform.localScale = Vector3.one * (_cellSize * 0.3f);
                Object.Destroy(marker.GetComponent<Collider>());
                ApplyUnlitColor(marker.GetComponent<Renderer>(), Color.green);
                _pathMarkers.Add(marker);
            }
        }

        private void OnGUI()
        {
            GUI.Label(new Rect(10, 10, 500, 80),
                "Left-click: place/remove a 2x1 building (red).\n" +
                "Right-click: move the path start (blue).\n" +
                "Green spheres: live A* path preview from start to your cursor, routing around buildings.");
        }
    }
}
