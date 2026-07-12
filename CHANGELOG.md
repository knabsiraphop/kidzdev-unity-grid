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
- `GridPathfinder`: synchronous A* over `Grid<TCell>` with injected `isWalkable`/`cost` delegates and
  selectable 4- or 8-neighbor search — no game-specific coupling.
- `IGridLayout` + `GridLayout2D`/`GridLayout3D`: plain (non-MonoBehaviour) world/cell coordinate conversion,
  XY plane for 2D and XZ plane for 3D ground-plane placement.
- `UnityGridAdapter`: optional `IGridLayout` implementation that delegates to an existing
  `UnityEngine.GridLayout`/`Grid` component (e.g. one used to host a Tilemap) — adds no dependency on
  `com.unity.2d.tilemap`.
- `GridRaycaster`: camera ray to grid cell via plane intersection, no `Physics` dependency.
- `GridGizmoDrawer`: editor gizmo visualization of grid lines and per-cell color overlays.
- `Samples~/Demo`: click-to-place footprints, A* path preview, and live occupancy overlay.

### Fixed
- `default(Footprint)` (an unassigned field, or `= default`) no longer throws a `NullReferenceException` on
  first use — it now behaves the same as `Footprint.Single()`, since a struct's default is always reachable.
- `GridLayout2D`/`GridLayout3D.WorldToCell` now throw a clear `InvalidOperationException` if `CellSize` has a
  zero component, instead of silently producing `int.MinValue` coordinates that make every cell lookup fail
  with no indication why.
