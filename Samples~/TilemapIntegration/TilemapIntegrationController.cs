using KidzDev.Unity.Grid;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace KidzDev.Unity.Grid.Demo.TilemapIntegration
{
    /// <summary>
    /// Demonstrates <see cref="UnityGridAdapter"/>: a real Unity Tilemap renders the visuals, while this
    /// package's <see cref="Grid{TCell}"/> stores gameplay occupancy data at the exact same cell
    /// coordinates — no separate coordinate math, because the adapter derives everything from the same
    /// <see cref="UnityEngine.Grid"/> component the Tilemap is parented to.
    /// </summary>
    public class TilemapIntegrationController : MonoBehaviour
    {
        [SerializeField] private int _width = 10;
        [SerializeField] private int _height = 10;

        private Grid<bool> _occupancy;
        private UnityGridAdapter _adapter;
        private GridRaycaster _raycaster;
        private Tilemap _tilemap;
        private TileBase _emptyTile;
        private TileBase _occupiedTile;
        private GameObject _hoverMarker;
        private GridCoord? _hoveredCell;

        private void Awake()
        {
            _occupancy = new Grid<bool>(_width, _height);

            var gridGo = new GameObject("TilemapGrid");
            gridGo.transform.SetParent(transform);
            var unityGrid = gridGo.AddComponent<UnityEngine.Grid>();
            unityGrid.cellSize = Vector3.one;

            var tilemapGo = new GameObject("Tilemap");
            tilemapGo.transform.SetParent(gridGo.transform);
            _tilemap = tilemapGo.AddComponent<Tilemap>();
            tilemapGo.AddComponent<TilemapRenderer>();

            _adapter = new UnityGridAdapter(unityGrid);
            _raycaster = new GridRaycaster(_adapter, new Plane(Vector3.back, gridGo.transform.position));

            _emptyTile = CreateTile(new Color(0.6f, 0.6f, 0.6f, 0.35f));
            _occupiedTile = CreateTile(new Color(1f, 0.45f, 0.1f, 1f));

            for (var y = 0; y < _height; y++)
            for (var x = 0; x < _width; x++)
                _tilemap.SetTile(new Vector3Int(x, y, 0), _emptyTile);

            _hoverMarker = CreateHoverQuad();

            var cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = Mathf.Max(_width, _height) * 0.6f;
                cam.transform.position = new Vector3(_width / 2f, _height / 2f, -10f);
                cam.transform.rotation = Quaternion.identity;
            }
        }

        private static Sprite _squareSprite;
        private static Sprite SquareSprite => _squareSprite != null ? _squareSprite : _squareSprite = CreateSquareSprite();

        private static Sprite CreateSquareSprite()
        {
            const int size = 32;
            var texture = new Texture2D(size, size);
            var pixels = new Color[size * size];
            for (var i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Tile CreateTile(Color color)
        {
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = SquareSprite;
            tile.color = color;
            return tile;
        }

        private static Shader _unlitShader;

        // See the main Demo sample for why: CreatePrimitive's default material can resolve to a lit shader
        // that renders washed out with no light in the scene, regardless of the tint color being set correctly.
        private static Shader UnlitShader => _unlitShader != null
            ? _unlitShader
            : _unlitShader = Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("HDRP/Unlit")
                ?? Shader.Find("Unlit/Color");

        private GameObject CreateHoverQuad()
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "HoverMarker";
            quad.transform.SetParent(transform);
            Object.Destroy(quad.GetComponent<Collider>());

            var shader = UnlitShader;
            var renderer = quad.GetComponent<Renderer>();
            if (shader != null)
                renderer.material = new Material(shader);
            renderer.material.color = new Color(1f, 1f, 0f, 0.5f);

            return quad;
        }

        private void Update()
        {
            var cam = Camera.main;
            var mouse = Mouse.current;
            if (cam == null || mouse == null) return;

            var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            _hoveredCell = _raycaster.TryGetCell(ray, out var cell) && _occupancy.InBounds(cell) ? cell : (GridCoord?)null;

            _hoverMarker.SetActive(_hoveredCell.HasValue);
            if (_hoveredCell.HasValue)
                _hoverMarker.transform.position = _adapter.CellCenterToWorld(_hoveredCell.Value);

            if (mouse.leftButton.wasPressedThisFrame && _hoveredCell.HasValue)
                ToggleCell(_hoveredCell.Value);
        }

        private void ToggleCell(GridCoord coord)
        {
            var cellPos = new Vector3Int(coord.X, coord.Y, 0);
            var occupied = _occupancy.TryGet(coord, 0, out var value) && value;

            if (occupied)
            {
                _occupancy[coord] = false;
                _tilemap.SetTile(cellPos, _emptyTile);
            }
            else
            {
                _occupancy[coord] = true;
                _tilemap.SetTile(cellPos, _occupiedTile);
            }
        }

        private void OnGUI()
        {
            GUI.Label(new Rect(10, 10, 700, 110),
                "Click a tile to toggle it occupied (orange) / empty (gray) — this paints the real Unity\n" +
                "Tilemap AND writes to this package's Grid<bool> at the exact same cell, via UnityGridAdapter.\n" +
                "No separate coordinate math: the adapter derives GridCoord <-> Vector3Int straight from the\n" +
                "Tilemap's own Grid component.\n\n" +
                $"Hovered cell: {(_hoveredCell.HasValue ? _hoveredCell.Value.ToString() : "none")}");
        }
    }
}
