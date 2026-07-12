using System.Collections.Generic;
using KidzDev.Unity.Grid;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KidzDev.Unity.Grid.Demo.PlacementAndMovement
{
    /// <summary>
    /// Interactive demo combining both of this package's core use cases in one scene: base-building
    /// (left-click places/removes a 2x1 footprint) and tactics-style unit movement (right-click sends the
    /// unit there via A*, routing around whatever you've built — press Tab to compare 4-directional vs.
    /// 8-directional/diagonal movement). If you click a cell that's occupied, the unit walks to the nearest
    /// free cell instead (<see cref="Grid{TCell}.FindNearestAvailable"/>).
    /// </summary>
    public class PlacementAndMovementController : MonoBehaviour
    {
        private const float SecondsPerCell = 0.18f;
        private const int NearestAvailableSearchRadius = 6;

        [SerializeField] private int _width = 10;
        [SerializeField] private int _height = 10;
        [SerializeField] private float _cellSize = 1f;

        private Grid<bool> _grid;
        private GridLayout3D _layout;
        private GridRaycaster _raycaster;
        private Footprint _footprint;
        private NeighborMode _neighborMode = NeighborMode.Four;

        private GridCoord _unitCell;
        private IReadOnlyList<GridCoord> _movePath;
        private int _moveTargetIndex;
        private float _moveT;
        private bool IsMoving => _movePath != null && _moveTargetIndex < _movePath.Count;

        private IReadOnlyList<GridCoord> _previewPath = System.Array.Empty<GridCoord>();
        private GridCoord? _hoveredCell;
        private string _statusMessage = "";

        private readonly Dictionary<GridCoord, GameObject> _buildingCubes = new Dictionary<GridCoord, GameObject>();
        private readonly List<GameObject> _pathMarkers = new List<GameObject>();
        private GameObject _hoverMarker;
        private GameObject _unitMarker;

        private void Awake()
        {
            _grid = new Grid<bool>(_width, _height);
            _layout = new GridLayout3D { CellSize = new Vector2(_cellSize, _cellSize), Origin = Vector3.zero };
            _raycaster = new GridRaycaster(_layout);
            _footprint = Footprint.Rect(2, 1);
            _unitCell = new GridCoord(_width / 2, _height / 2);

            BuildGround();
            _hoverMarker = CreateMarker(Color.yellow, PrimitiveType.Cube, new Vector3(_cellSize * 0.9f, 0.05f, _cellSize * 0.9f));
            _unitMarker = CreateMarker(Color.cyan, PrimitiveType.Capsule, Vector3.one * (_cellSize * 0.5f));
            _unitMarker.transform.position = _layout.CellCenterToWorld(_unitCell) + Vector3.up * 0.5f;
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
            var keyboard = Keyboard.current;
            if (cam == null || mouse == null) return;

            if (keyboard != null && keyboard.tabKey.wasPressedThisFrame)
            {
                _neighborMode = _neighborMode == NeighborMode.Four ? NeighborMode.Eight : NeighborMode.Four;
                _statusMessage = $"Switched to {_neighborMode}-directional movement.";
            }

            var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            _hoveredCell = _raycaster.TryGetCell(ray, out var cell) && _grid.InBounds(cell) ? cell : (GridCoord?)null;
            UpdateHoverMarker();

            if (mouse.leftButton.wasPressedThisFrame && _hoveredCell.HasValue)
                TogglePlacement(_hoveredCell.Value);

            if (mouse.rightButton.wasPressedThisFrame && _hoveredCell.HasValue && !IsMoving)
                BeginMoveTo(_hoveredCell.Value);

            StepMovement();
            RefreshPathPreview();
        }

        private bool IsOccupied(GridCoord coord) => _grid.TryGet(coord, 0, out var occupied) && occupied;

        private bool IsFootprintFullyOccupied(GridCoord origin)
        {
            foreach (var c in _footprint.GetCells(origin))
            {
                if (!IsOccupied(c))
                    return false;
            }

            return true;
        }

        private void TogglePlacement(GridCoord cell)
        {
            foreach (var c in _footprint.GetCells(cell))
            {
                if (c == _unitCell)
                {
                    _statusMessage = "Can't build on the unit's current cell.";
                    return;
                }
            }

            if (_grid.CanPlace(cell, _footprint, isFree: occupied => !occupied))
            {
                _grid.Place(cell, _footprint, _ => true);
                SpawnBuildingCubes(cell);
                _statusMessage = "Placed a building.";
            }
            else if (IsFootprintFullyOccupied(cell))
            {
                _grid.Remove(cell, _footprint, false);
                RemoveBuildingCubes(cell);
                _statusMessage = "Removed a building.";
            }
        }

        private void BeginMoveTo(GridCoord destination)
        {
            if (IsOccupied(destination))
            {
                var nearest = _grid.FindNearestAvailable(destination, isAvailable: occupied => !occupied, NearestAvailableSearchRadius);
                if (!nearest.HasValue)
                {
                    _statusMessage = "That's occupied, and nothing free nearby either — can't move there.";
                    return;
                }

                _statusMessage = $"{destination} is occupied — moving to the nearest free cell, {nearest.Value}, instead.";
                destination = nearest.Value;
            }
            else
            {
                _statusMessage = $"Moving to {destination}.";
            }

            var path = GridPathfinder.FindPath(
                _grid, _unitCell, destination,
                isWalkable: occupied => !occupied,
                cost: _ => 1f,
                neighborMode: _neighborMode);

            if (path.Count == 0 && _unitCell != destination)
            {
                _statusMessage = $"No path to {destination} — it's cut off by buildings.";
                return;
            }

            _movePath = path;
            _moveTargetIndex = 1; // path[0] is the unit's current cell; step toward path[1] onward.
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
                neighborMode: _neighborMode);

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
            GUI.Label(new Rect(10, 10, 620, 130),
                "Left-click: place/remove a 2x1 building (red).\n" +
                "Right-click: send the unit (cyan) there — A* pathfinding routes around buildings.\n" +
                "  Clicking an occupied cell sends it to the nearest free cell instead (FindNearestAvailable).\n" +
                "Tab: toggle 4-directional / 8-directional movement (compare orthogonal-only vs. diagonal, XCOM-style).\n" +
                "Green spheres: live path preview from the unit to your cursor.\n\n" +
                $"Unit cell: {_unitCell}   Movement: {_neighborMode}-directional   {_statusMessage}");
        }
    }
}
