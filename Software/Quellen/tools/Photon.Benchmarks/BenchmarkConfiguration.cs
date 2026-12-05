// -----------------------------------------------------------------------------
// Author:        Jondahl Rhenius, XISander
// AI Assistance: Copilot for information & documentation; Claude for tile benchmarks
// -----------------------------------------------------------------------------

using Photon.Core.Rendering;

namespace Photon.Benchmarks;

/// <summary>
/// Identifies a model to include in a benchmark run.
/// </summary>
/// <param name="Name">The display name of the model.</param>
/// <param name="RelativePath">The model file path relative to the benchmark root.</param>
public sealed record BenchmarkModel(string Name, string RelativePath);

/// <summary>
/// Identifies an acceleration structure implementation to benchmark.
/// </summary>
/// <param name="Name">The display name of the acceleration structure.</param>
/// <param name="CreateAccelerationStructure">Creates the acceleration structure for a scene.</param>
/// <param name="MaxTriangleCount">
/// Models with more triangles are skipped for this acceleration structure, so slow structures
/// can be left out for large models.
/// </param>
public sealed record BenchmarkAccelerationStructure(
    string Name,
    AccelerationStructureCreator CreateAccelerationStructure,
    int MaxTriangleCount = int.MaxValue
);

/// <summary>
/// Identifies how the image is divided into tiles that are rendered as one unit.
/// </summary>
/// <param name="Name">The display name of the tiling.</param>
/// <param name="TileWidth">
/// The tile width in pixels; values above the image width are reduced to the image width, so
/// <see cref="int.MaxValue"/> together with a height of 1 renders whole rows.
/// </param>
/// <param name="TileHeight">The tile height in pixels.</param>
public sealed record BenchmarkTiling(string Name, int TileWidth, int TileHeight);

/// <summary>
/// Contains settings that control the render dimensions, repetitions, models, acceleration
/// structures and tilings. Every model is rendered with every combination of acceleration
/// structure and tiling.
/// </summary>
/// <param name="ImageWidth">The image width in pixels.</param>
/// <param name="ImageHeight">The image height in pixels.</param>
/// <param name="Runs">The number of measured renders per benchmark case.</param>
/// <param name="Models">The models included in the benchmark.</param>
/// <param name="AccelerationStructures">The acceleration structures included in the benchmark.</param>
/// <param name="Tilings">The tilings included in the benchmark.</param>
public sealed record BenchmarkConfiguration(
    int ImageWidth,
    int ImageHeight,
    int Runs,
    IReadOnlyList<BenchmarkModel> Models,
    IReadOnlyList<BenchmarkAccelerationStructure> AccelerationStructures,
    IReadOnlyList<BenchmarkTiling> Tilings
);
