using System.Collections.Generic;
using KidzDev.Unity.Grid;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KidzDev.Unity.Grid.Demo.LayeredGrid
{
    /// <summary>
    /// Demonstrates <see cref="Grid{TCell}"/>'s stacked-layers dimension: a single grid instance holds two
    /// independent planes — layer 0 is a purely cosmetic floor variant (sand/grass) that never affects
    /// movement, layer 1 is building occupancy that does. Tab switches which layer left-click paints;
    /// <see cref="GridPathfinder"/> is pointed at layer 1 explicitly via its <c>layer</c> parameter, so
    /// painting the floor (layer 0) never disturbs the unit's pathing.
    /// </summary>
    public class LayeredGridController : MonoBehaviour
    {
        private const float SecondsPerCell = 0.18f;
        private const int FloorLayer = 0;
        private const int BuildingLayer = 1;

        [SerializeField] private int _width = 10;
        [SerializeField] private int _height = 10;
        [SerializeField] private float _cellSize = 1f;

        private Grid<bool> _grid;
        private GridLayout3D _layout;
        private GridRaycaster _raycaster;
        private Footprint _footprint;
        private int _paintLayer = FloorLayer;

        private GridCoord _unitCell;
        private IReadOnlyList<GridCoord> _movePath;
        private int _moveTargetIndex;
        private float _moveT;
        private bool IsMoving => _movePath != null && _moveTargetIndex < _movePath.Count;

        private IReadOnlyList<GridCoord> _previewPath = System.Array.Empty<GridCoord>();
        private GridCoord? _hoveredCell;
        private string _statusMessage = "";

        private readonly Dictionary<GridCoord, GameObject> _floorTiles = new Dictionary<GridCoord, GameObject>();
        private readonly Dictionary<GridCoord, GameObject> _buildingCubes = new Dictionary<GridCoord, GameObject>();
        private readonly List<GameObject> _pathMarkers = new List<GameObject>();
        private GameObject _hoverMarker;
        private GameObject _unitMarker;

        private void Awake()
        {
            _grid = new Grid<bool>(_width, _height, layers: 2);
            _layout = new GridLayout3D { CellSize = new Vector2(_cellSize, _cellSize), Origin = Vector3.zero };
            _raycaster = new GridRaycaster(_layout);
            _footprint = Footprint.Rect(2, 1);
            _unitCell = new GridCoord(_width / 2, _height / 2);

            BuildFloorTiles();
            _hoverMarker = CreateMarker(new Color(1f, 1f, 0f, 0.6f), PrimitiveType.Cube, new Vector3(_cellSize * 0.95f, 0.06f, _cellSize * 0.95f));
            _unitMarker = CreateMarker(Color.cyan, PrimitiveType.Capsule, Vector3.one * (_cellSize * 0.5f));
            _unitMarker.transform.position = _layout.CellCenterToWorld(_unitCell) + Vector3.up * 0.5f;

            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(_width * _cellSize * 0.5f, 12f, -6f);
                cam.transform.LookAt(new Vector3(_width * _cellSize * 0.5f, 0f, _height * _cellSize * 0.5f));
            }
        }

        private void BuildFloorTiles()
        {
            for (var y = 0; y < _height; y++)
            for (var x = 0; x < _width; x++)
            {
                var coord = new GridCoord(x, y);
                var tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tile.name = "Floor_" + coord;
                tile.transform.SetParent(transform);
                tile.transform.position = _layout.CellCenterToWorld(coord) + Vector3.up * 0.025f;
                tile.transform.localScale = new Vector3(_cellSize * 0.98f, 0.05f, _cellSize * 0.98f);
                ApplyUnlitColor(tile.GetComponent<Renderer>(), FloorColor(false));
                _floorTiles[coord] = tile;
            }
        }

        private static Color FloorColor(bool isGrass) => isGrass ? new Color(0.3f, 0.7f, 0.25f) : new Color(0.82f, 0.72f, 0.5f);

        private static Shader _unlitShader;

        // See the main Demo sample for why: CreatePrimitive's default material can resolve to a lit shader
        // that renders washed out with no light in the scene, regardless of the tint color being set correctly.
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
            var keyboard = Keyboard.current;
            if (cam == null || mouse == null) return;

            if (keyboard != null && keyboard.tabKey.wasPressedThisFrame)
            {
                _paintLayer = _paintLayer == FloorLayer ? BuildingLayer : FloorLayer;
                _statusMessage = $"Now painting the {(_paintLayer == FloorLayer ? "floor (cosmetic)" : "building (blocking)")} layer.";
            }

            var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            _hoveredCell = _raycaster.TryGetCell(ray, out var cell) && _grid.InBounds(cell) ? cell : (GridCoord?)null;

            _hoverMarker.SetActive(_hoveredCell.HasValue);
            if (_hoveredCell.HasValue)
                _hoverMarker.transform.position = _layout.CellCenterToWorld(_hoveredCell.Value) + Vector3.up * 0.06f;

            if (mouse.leftButton.wasPressedThisFrame && _hoveredCell.HasValue)
                Paint(_hoveredCell.Value);

            if (mouse.rightButton.wasPressedThisFrame && _hoveredCell.HasValue && !IsMoving)
                BeginMoveTo(_hoveredCell.Value);

            StepMovement();
            RefreshPathPreview();
        }

        private void Paint(GridCoord cell)
        {
            if (_paintLayer == FloorLayer)
            {
                var isGrass = _grid.TryGet(cell, FloorLayer, out var value) && value;
                _grid[cell, FloorLayer] = !isGrass;
                ApplyUnlitColor(_floorTiles[cell].GetComponent<Renderer>(), FloorColor(!isGrass));
                _statusMessage = "Painted the floor — the building layer is untouched.";
                return;
            }

            ToggleBuilding(cell);
        }

        private bool IsFootprintFullyOccupied(GridCoord origin)
        {
            foreach (var c in _footprint.GetCells(origin))
            {
                if (!_grid.TryGet(c, BuildingLayer, out var occupied) || !occupied)
                    return false;
            }

            return true;
        }

        private void ToggleBuilding(GridCoord cell)
        {
            foreach (var c in _footprint.GetCells(cell))
            {
                if (c == _unitCell)
                {
                    _statusMessage = "Can't build on the unit's current cell.";
                    return;
                }
            }

            if (_grid.CanPlace(cell, _footprint, isFree: occupied => !occupied, layer: BuildingLayer))
            {
                _grid.Place(cell, _footprint, _ => true, layer: BuildingLayer);
                SpawnBuildingCubes(cell);
                _statusMessage = "Placed a building on the building layer.";
            }
            else if (IsFootprintFullyOccupied(cell))
            {
                _grid.Remove(cell, _footprint, false, layer: BuildingLayer);
                RemoveBuildingCubes(cell);
                _statusMessage = "Removed a building.";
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

        private void BeginMoveTo(GridCoord destination)
        {
            var path = GridPathfinder.FindPath(
                _grid, _unitCell, destination,
                isWalkable: occupied => !occupied,
                cost: _ => 1f,
                neighborMode: NeighborMode.Four,
                layer: BuildingLayer);

            if (path.Count == 0 && _unitCell != destination)
            {
                _statusMessage = $"No path to {destination} on the building layer.";
                return;
            }

            _statusMessage = $"Moving to {destination}.";
            _movePath = path;
            _moveTargetIndex = 1;
            _moveT = 0f;
        }

        private void StepMovement()
        {
            if (!IsMoving) return;

            _moveT += Time.deltaTime / SecondsPerCell;
            var from = _layout.CellCenterToWorld(_movePath[_moveTargetIndex - 1]) + Vector3.up * 0.5f;
            var to = _layout.CellCenterToWorld(_movePath[_moveTargetIndex]) + Vector3.up * 0.5f;
            _unitMarker.transform.position = Vector3.Lerp(from, to, Mathf.Clamp01(_moveT));

            if (_moveT >= 1f)
            {
                _unitCell = _movePath[_moveTargetIndex];
                _moveTargetIndex++;
                _moveT = 0f;

                if (_moveTargetIndex >= _movePath.Count)
                    _movePath = null;
            }
        }

        private void RefreshPathPreview()
        {
            foreach (var marker in _pathMarkers)
                Object.Destroy(marker);
            _pathMarkers.Clear();

            if (IsMoving || !_hoveredCell.HasValue)
            {
                _previewPath = System.Array.Empty<GridCoord>();
                return;
            }

            _previewPath = GridPathfinder.FindPath(
                _grid, _unitCell, _hoveredCell.Value,
                isWalkable: occupied => !occupied,
                cost: _ => 1f,
                neighborMode: NeighborMode.Four,
                layer: BuildingLayer);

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
            GUI.Label(new Rect(10, 10, 700, 140),
                "Tab: switch which layer left-click paints.\n" +
                "  Floor layer (0): purely cosmetic sand/grass — never blocks movement.\n" +
                "  Building layer (1): places/removes a 2x1 building — this is what pathfinding reads.\n" +
                "Right-click: send the unit (cyan) there — GridPathfinder is pointed at layer 1 explicitly.\n\n" +
                $"Painting: {(_paintLayer == FloorLayer ? "Floor (cosmetic)" : "Building (blocking)")}   Unit cell: {_unitCell}   {_statusMessage}");
        }
    }
}
