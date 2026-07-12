# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.1.0] - 2026-07-12

### Added
- `GridCoord`: 2D integer coordinate struct with arithmetic operators, `Neighbors4`/`Neighbors8`, and
  `ManhattanDistance`/`ChebyshevDistance`.
- `Grid<TCell>`: fixed-size, array-backed per-cell data storage with optional stacked layers. Indexer with
  bounds-checked `TryGet`, `InBounds`, `Enumerate`, `CanPlace`/`Place`/`Remove` for multi-cell footprint
  placement, and `FindNearestAvailable` (spiral-ring nearest-cell search).
- `Footprint`: multi-cell occupancy shape (`Single`, `Rect`, `FromOffsets` factories) used by `Grid<TCell>`'s
  placement API.
- `SpiralSearch`: standalone ring-walk coordinate generator, engine- and grid-independent.
- `GridPathfinder`: synchronous A* over `Grid<TCell>` with injected `isWalkable`/`cost` delegates,
  selectable 4- or 8-neighbor search, and an optional `layer` parameter (defaults to 0, matching every other
  `Grid<TCell>` method) — no game-specific coupling.
- `IGridLayout` + `GridLayout2D`/`GridLayout3D`: plain (non-MonoBehaviour) world/cell coordinate conversion,
  XY plane for 2D and XZ plane for 3D ground-plane placement.
- `UnityGridAdapter`: optional `IGridLayout` implementation that delegates to an existing
  `UnityEngine.GridLayout`/`Grid` component (e.g. one used to host a Tilemap) — adds no dependency on
  `com.unity.2d.tilemap`.
- `GridRaycaster`: camera ray to grid cell via plane intersection, no `Physics` dependency.
- `GridGizmoDrawer`: editor gizmo visualization of grid lines and per-cell color overlays.
- `Samples~/PlacementAndMovement`: combines both core use cases in one scene — left-click places/removes a 2x1 building
  footprint (base-building), right-click sends a unit there via A* (Tab toggles 4-directional/8-directional
  movement), routing around buildings and falling back to the nearest free cell
  (`FindNearestAvailable`) when the target cell is occupied.
- `Samples~/TilemapIntegration`: `UnityGridAdapter` bridging this package's `Grid<bool>` to a real Unity
  Tilemap — clicking a tile paints the Tilemap and writes to the data grid at the same cell, no separate
  coordinate math.
- `Samples~/CostWeightedTerrain`: `Grid<TerrainType>` (Grass/Mud/Water) showing the `cost` delegate change
  route choice — nothing is impassable, but the path bends around expensive terrain.
- `Samples~/LayeredGrid`: a single `Grid<bool>` with an independent cosmetic floor layer and a building
  layer, demonstrating `GridPathfinder`'s `layer` parameter and that the two layers never interfere.

### Fixed
- `default(Footprint)` (an unassigned field, or `= default`) no longer throws a `NullReferenceException` on
  first use — it now behaves the same as `Footprint.Single()`, since a struct's default is always reachable.
- `GridLayout2D`/`GridLayout3D.WorldToCell` now throw a clear `InvalidOperationException` if `CellSize` has a
  zero component, instead of silently producing `int.MinValue` coordinates that make every cell lookup fail
  with no indication why.
