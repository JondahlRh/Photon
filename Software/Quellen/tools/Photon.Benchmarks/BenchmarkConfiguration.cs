// -----------------------------------------------------------------------------
// Author:        Jondahl Rhenius
// AI Assistance: Copilot for information & documentation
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
public sealed record BenchmarkAccelerationStructure(
    string Name,
    AccelerationStructureCreator CreateAccelerationStructure
);

/// <summary>
/// Contains settings that control the render dimensions, repetitions, models, and acceleration structures.
/// </summary>
/// <param name="ImageWidth">The image width in pixels.</param>
/// <param name="ImageHeight">The image height in pixels.</param>
/// <param name="Runs">The number of measured renders per benchmark case.</param>
/// <param name="Models">The models included in the benchmark.</param>
/// <param name="AccelerationStructures">The acceleration structures included in the benchmark.</param>
public sealed record BenchmarkConfiguration(
    int ImageWidth,
    int ImageHeight,
    int Runs,
    IReadOnlyList<BenchmarkModel> Models,
    IReadOnlyList<BenchmarkAccelerationStructure> AccelerationStructures
);
