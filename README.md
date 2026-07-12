# KidzDev Unity Grid

A 2D/3D grid system for gameplay state: per-cell data storage, A* pathfinding, multi-cell footprint
placement, and nearest-available-cell search — plus a thin Unity layer for world/cell conversion and
mouse/touch picking. Zero external dependencies.

```
"com.kidzdev.unity.grid": "https://github.com/knabsiraphop/kidzdev-unity-grid.git#v0.1.0"
```

## This isn't a Tilemap replacement

Unity's `Grid`/`GridLayout`/Tilemap already do coordinate math and tile rendering/painting for free. This
package doesn't try to replace that — it has no renderer and no tile assets. What it adds is what Tilemap
doesn't have: a generic per-cell **data** store, a pathfinder, multi-cell **occupancy** tracking, and a
nearest-available-cell search. **Tilemap paints tiles; `grid` stores and queries gameplay state per cell.**

If you already render your level with Tilemap, `UnityGridAdapter` aligns this package's cell coordinates to
your existing `UnityEngine.Grid` — you don't have to duplicate cell-size/origin configuration.

## Usage

### Store per-cell data

```csharp
var grid = new Grid<TileData>(width: 20, height: 20);
grid[new GridCoord(3, 4)] = new TileData { Terrain = Terrain.Grass };

if (grid.TryGet(new GridCoord(3, 4), layer: 0, out var cell))
{
    // ...
}
```

### Pathfind

```csharp
IReadOnlyList<GridCoord> path = GridPathfinder.FindPath(
    grid,
    start: new GridCoord(0, 0),
    goal: new GridCoord(10, 10),
    isWalkable: cell => cell.Terrain != Terrain.Water,
    cost: cell => cell.Terrain == Terrain.Mud ? 2f : 1f,
    neighborMode: NeighborMode.Eight);

// path is empty (not null) if start == goal, or if goal is unreachable
```

### Place multi-cell objects

```csharp
var footprint = Footprint.Rect(width: 2, height: 3); // a 2x3 building

if (grid.CanPlace(origin, footprint, isFree: cell => cell.Occupant == null))
{
    grid.Place(origin, footprint, cellFactory: cell => cell with { Occupant = building });
}
```

### Find the nearest free cell

```csharp
GridCoord? nearest = grid.FindNearestAvailable(
    origin: playerCoord,
    isAvailable: cell => cell.Occupant == null,
    maxRadius: 8);
```

### Convert world position to a cell, and back

```csharp
var layout = new GridLayout3D { CellSize = new Vector2(1f, 1f), Origin = Vector3.zero };
GridCoord cell = layout.WorldToCell(transform.position);
Vector3 worldCenter = layout.CellCenterToWorld(cell);
```

### Pick a cell with the mouse (no `Physics` dependency)

```csharp
var raycaster = new GridRaycaster(layout);

// pointerScreenPosition comes from whichever input system your project uses — the legacy
// Input.mousePosition, or UnityEngine.InputSystem.Mouse.current.position.ReadValue()
var ray = Camera.main.ScreenPointToRay(pointerScreenPosition);
if (raycaster.TryGetCell(ray, out var cell))
{
    // ...
}
```

### Align to an existing Tilemap grid

```csharp
[SerializeField] private UnityEngine.GridLayout _unityGridLayout; // your scene's Grid/Tilemap parent
IGridLayout layout = new UnityGridAdapter(_unityGridLayout);
```

## Which layout do I use?

| | `GridLayout2D` | `GridLayout3D` | `UnityGridAdapter` |
|---|---|---|---|
| Plane | XY | XZ | whatever the wrapped `GridLayout` uses |
| Needs a scene object? | no | no | yes — wraps an existing `UnityEngine.GridLayout`/`Grid` |
| Use when | 2D game, custom rendering | 3D ground-plane placement (builders, tactics) | you already render with Tilemap and want cells to line up with it |

## Known limitations

- `GridPathfinder.FindPath` is synchronous and unbounded: an unreachable goal explores the entire reachable
  region before giving up, and the open-set scan is a linear scan per step rather than a binary heap. This is
  fine at the grid sizes this package targets (validated up to a few hundred cells per side); a heap-backed
  open set is a planned, purely internal future change if larger grids or many per-frame agents need it.
- `cost` delegates passed to `FindPath` must return values >= 1 for the shortest-path guarantee to hold — the
  built-in heuristics assume no cell costs less than one step.

## API

- `GridCoord` — `X`, `Y`, arithmetic operators, `Neighbors4()`/`Neighbors8()`, `ManhattanDistance`/`ChebyshevDistance`.
- `Grid<TCell>` — indexer (`this[GridCoord, layer]`), `TryGet`, `InBounds`, `Enumerate`, `CanPlace`/`Place`/`Remove`,
  `FindNearestAvailable`.
- `Footprint` — `Footprint.Single()`, `Footprint.Rect(w, h)`, `Footprint.FromOffsets(...)`, `GetCells(origin)`.
- `SpiralSearch.Cells(origin, maxRadius)` — standalone ring-walk coordinate generator.
- `GridPathfinder.FindPath(grid, start, goal, isWalkable, cost, neighborMode, layer)` — synchronous A* (searches layer 0 by default; pass `layer` to path a non-zero layer, e.g. a building-occupancy layer separate from a cosmetic floor layer).
- `IGridLayout` — `WorldToCell`, `CellToWorld`, `CellCenterToWorld`.
- `GridLayout2D` / `GridLayout3D` — plain `IGridLayout` implementations, `CellSize` + `Origin`.
- `UnityGridAdapter` — `IGridLayout` wrapping a `UnityEngine.GridLayout`.
- `GridRaycaster` — `TryGetCell(Ray, out GridCoord)`.
- `GridGizmoDrawer` — `MonoBehaviour`, editor-only gizmo visualization.

## Samples

- **Placement And Movement** — combines both of this package's core use cases in one scene: left-click places/removes a
  2x1 building footprint (base-building), and right-click sends a unit there via A* (press Tab to compare
  4-directional vs. 8-directional/diagonal movement, XCOM-style) — the path routes around whatever you've
  built, and falls back to the nearest free cell (`FindNearestAvailable`) if you click an occupied one.
- **Tilemap Integration** — `UnityGridAdapter` bridging this package's `Grid<bool>` occupancy data to a real
  Unity Tilemap: clicking a tile paints the Tilemap and writes to the data grid at the exact same cell, with
  no separate coordinate math.
- **Cost-Weighted Terrain** — `Grid<TerrainType>` (Grass/Mud/Water) showing `GridPathfinder`'s `cost` delegate
  actually changing route choice, not just walkable/blocked: nothing is impassable here, but the path visibly
  bends around expensive terrain when a cheaper route exists.
- **Layered Grid** — a single `Grid<bool>` with two independent layers: a cosmetic floor (never blocks
  movement) and building occupancy (what `GridPathfinder`'s `layer` parameter targets). Demonstrates that
  painting one layer never disturbs the other.

## Authorship

Built with [Claude Code](https://claude.com/claude-code), Anthropic's AI coding agent: the design, direction, and review are human ([@knabsiraphop](https://github.com/knabsiraphop)); most of the implementation code was written by Claude under that direction. All code is original — nothing copied from or bundled with third-party sources.

## License

MIT — see `LICENSE.md`.
