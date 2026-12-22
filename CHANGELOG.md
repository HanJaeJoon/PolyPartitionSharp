# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Package icon.

## [0.1.1] - 2026-12-22

### Fixed

- `TryRemoveHoles`, `TryTriangulateEC` and `TryConvexPartitionHM` (list overloads) threw
  `IndexOutOfRangeException` when the list contained a hole with no points. They now return `false`.

### Changed

- The `netstandard2.0` target no longer depends on `System.Memory` (it was never used).
- XML docs: every `Try*` method documents its return value and the exceptions thrown for null input.
- README and XML docs: limitation B (non-monotone pieces) also occurs, rarely, without holes;
  limitation C (counter-clockwise hole not rejected) also applies to `TryRemoveHoles`.

## [0.1.0] - 2026-11-01

### Added

- Initial C# port of [polypartition](https://github.com/ivanfratric/polypartition): `Polygon`,
  `PolygonPoint` (with the upstream user `Id`), `PolygonOrientation`, and `PolyPartition` with
  `TryRemoveHoles`, `TryTriangulateEC`, `TryTriangulateOPT`, `TryTriangulateMONO`,
  `TryMonotonePartition`, `TryConvexPartitionHM`, and `TryConvexPartitionOPT`.
  Outputs match the upstream test fixtures exactly.
- README sections on input requirements, known limitations inherited from upstream (non-convex
  `TryConvexPartitionOPT` parts, invalid MONO pieces with holes, MONO filling a counter-clockwise
  hole) with workarounds, building an index buffer from point ids, and choosing an algorithm for
  many holes. The XML docs of the affected methods note the same limitations.

[Unreleased]: https://github.com/HanJaeJoon/PolyPartitionSharp/compare/v0.1.1...HEAD
[0.1.1]: https://github.com/HanJaeJoon/PolyPartitionSharp/compare/v0.1.0...v0.1.1
[0.1.0]: https://github.com/HanJaeJoon/PolyPartitionSharp/releases/tag/v0.1.0
