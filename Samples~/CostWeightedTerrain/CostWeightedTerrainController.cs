using System.Collections.Generic;
using KidzDev.Unity.Grid;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KidzDev.Unity.Grid.Demo.CostWeightedTerrain
{
    public enum TerrainType
    {
        Grass,
        Mud,
        Water
    }

    /// <summary>
    /// Demonstrates <see cref="GridPathfinder"/>'s <c>cost</c> delegate actually changing route choice, not
    /// just walkable/blocked: every cell here is walkable, but Mud and Water cost more to cross than Grass,
    /// so the pathfinder detours around expensive terrain when a cheaper route exists. Left-click cycles a
    /// cell's terrain; right-click sets a new goal and sends the unit there.
    /// </summary>
    public class CostWeightedTerrainController : MonoBehaviour
    {
        private const float SecondsPerCell = 0.18f;

        [SerializeField] private int _width = 10;
        [SerializeField] private int _height = 10;
        [SerializeField] private float _cellSize = 1f;

        private Grid<TerrainType> _terrain;
        private GridLayout3D _layout;
        private GridRaycaster _raycaster;

        private GridCoord _unitCell;
        private GridCoord _goalCell;
        private IReadOnlyList<GridCoord> _movePath;
        private int _moveTargetIndex;
        private float _moveT;
        private bool IsMoving => _movePath != null && _moveTargetIndex < _movePath.Count;

        private IReadOnlyList<GridCoord> _previewPath = System.Array.Empty<GridCoord>();
        private GridCoord? _hoveredCell;

        private readonly Dictionary<GridCoord, GameObject> _terrainTiles = new Dictionary<GridCoord, GameObject>();
        private readonly List<GameObject> _pathMarkers = new List<GameObject>();
        private GameObject _unitMarker;
        private GameObject _goalMarker;
        private GameObject _hoverMarker;

        private void Awake()
        {
            _terrain = new Grid<TerrainType>(_width, _height);
            _layout = new GridLayout3D { CellSize = new Vector2(_cellSize, _cellSize), Origin = Vector3.zero };
            _raycaster = new GridRaycaster(_layout);

            _unitCell = new GridCoord(0, 0);
            _goalCell = new GridCoord(_width - 1, _height - 1);

            BuildTerrainTiles();

            _hoverMarker = CreateMarker(new Color(1f, 1f, 0f, 0.6f), PrimitiveType.Cube, new Vector3(_cellSize * 0.95f, 0.05f, _cellSize * 0.95f));
            _unitMarker = CreateMarker(Color.cyan, PrimitiveType.Capsule, Vector3.one * (_cellSize * 0.5f));
            _goalMarker = CreateMarker(Color.magenta, PrimitiveType.Sphere, Vector3.one * (_cellSize * 0.5f));

            _unitMarker.transform.position = _layout.CellCenterToWorld(_unitCell) + Vector3.up * 0.5f;
            _goalMarker.transform.position = _layout.CellCenterToWorld(_goalCell) + Vector3.up * 0.5f;

            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(_width * _cellSize * 0.5f, 12f, -6f);
                cam.transform.LookAt(new Vector3(_width * _cellSize * 0.5f, 0f, _height * _cellSize * 0.5f));
            }
        }

        private void BuildTerrainTiles()
        {
            for (var y = 0; y < _height; y++)
            for (var x = 0; x < _width; x++)
            {
                var coord = new GridCoord(x, y);
                var tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tile.name = "Terrain_" + coord;
                tile.transform.SetParent(transform);
                tile.transform.position = _layout.CellCenterToWorld(coord) + Vector3.up * 0.05f;
                tile.transform.localScale = new Vector3(_cellSize * 0.98f, 0.1f, _cellSize * 0.98f);
                ApplyUnlitColor(tile.GetComponent<Renderer>(), ColorFor(TerrainType.Grass));
                _terrainTiles[coord] = tile;
            }
        }

        private static Color ColorFor(TerrainType terrain) => terrain switch
        {
            TerrainType.Mud => new Color(0.45f, 0.3f, 0.1f),
            TerrainType.Water => new Color(0.2f, 0.4f, 0.9f),
            _ => new Color(0.3f, 0.7f, 0.25f)
        };

        private static float CostFor(TerrainType terrain) => terrain switch
        {
            TerrainType.Mud => 3f,
            TerrainType.Water => 8f,
            _ => 1f
        };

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
            if (cam == null || mouse == null) return;

            var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            _hoveredCell = _raycaster.TryGetCell(ray, out var cell) && _terrain.InBounds(cell) ? cell : (GridCoord?)null;

            _hoverMarker.SetActive(_hoveredCell.HasValue);
            if (_hoveredCell.HasValue)
                _hoverMarker.transform.position = _layout.CellCenterToWorld(_hoveredCell.Value) + Vector3.up * 0.1f;

            if (mouse.leftButton.wasPressedThisFrame && _hoveredCell.HasValue)
                CycleTerrain(_hoveredCell.Value);

            if (mouse.rightButton.wasPressedThisFrame && _hoveredCell.HasValue && !IsMoving)
                BeginMoveTo(_hoveredCell.Value);

            StepMovement();
            RefreshPathPreview();
        }

        private void CycleTerrain(GridCoord coord)
        {
            var current = _terrain[coord];
            var next = current switch
            {
                TerrainType.Grass => TerrainType.Mud,
                TerrainType.Mud => TerrainType.Water,
                _ => TerrainType.Grass
            };
            _terrain[coord] = next;
            ApplyUnlitColor(_terrainTiles[coord].GetComponent<Renderer>(), ColorFor(next));
        }

        private void BeginMoveTo(GridCoord destination)
        {
            _goalCell = destination;
            _goalMarker.transform.position = _layout.CellCenterToWorld(_goalCell) + Vector3.up * 0.5f;

            var path = GridPathfinder.FindPath(
                _terrain, _unitCell, destination,
                isWalkable: _ => true,
                cost: CostFor,
                neighborMode: NeighborMode.Four);

            if (path.Count == 0 && _unitCell != destination) return;

            _movePath = path;
            _moveTargetIndex = 1; // path[0] is the unit's current cell.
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

            if (IsMoving)
            {
                _previewPath = System.Array.Empty<GridCoord>();
                return;
            }

            _previewPath = GridPathfinder.FindPath(
                _terrain, _unitCell, _goalCell,
                isWalkable: _ => true,
                cost: CostFor,
                neighborMode: NeighborMode.Four);

            foreach (var c in _previewPath)
            {
                var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                marker.name = "Path_" + c;
                marker.transform.SetParent(transform);
                marker.transform.position = _layout.CellCenterToWorld(c) + Vector3.up * 0.3f;
                marker.transform.localScale = Vector3.one * (_cellSize * 0.25f);
                Object.Destroy(marker.GetComponent<Collider>());
                ApplyUnlitColor(marker.GetComponent<Renderer>(), Color.white);
                _pathMarkers.Add(marker);
            }
        }

        private float TotalPathCost(IReadOnlyList<GridCoord> path)
        {
            var total = 0f;
            for (var i = 1; i < path.Count; i++)
                total += CostFor(_terrain[path[i]]);
            return total;
        }

        private void OnGUI()
        {
            var previewCost = _previewPath.Count > 0 ? TotalPathCost(_previewPath) : 0f;
            GUI.Label(new Rect(10, 10, 760, 130),
                "Left-click: cycle a tile's terrain — Grass (green, cost 1) -> Mud (brown, cost 3) -> Water (blue, cost 8) -> Grass.\n" +
                "Right-click: set a new goal (magenta) and send the unit (cyan) there.\n" +
                "Every tile is walkable here — nothing blocks movement. Watch the path (white spheres) bend around\n" +
                "expensive terrain even though it could walk straight through it.\n\n" +
                $"Path length: {_previewPath.Count} cells   Total cost: {previewCost:0.0}");
        }
    }
}
