// -----------------------------------------------------------------------------
// Author:        Jondahl Rhenius
// AI Assistance: Copilot for information & documentation
// -----------------------------------------------------------------------------

namespace Photon.Benchmarks;

/// <summary>
/// Describes the environment in which a benchmark report was produced.
/// </summary>
/// <param name="RunAtUtc">The UTC timestamp at which the benchmark started.</param>
/// <param name="Framework">The description of the installed .NET runtime.</param>
/// <param name="OperatingSystem">The operating system description.</param>
/// <param name="OsArchitecture">The operating system architecture.</param>
/// <param name="ProcessArchitecture">The process architecture.</param>
/// <param name="ProcessorCount">The number of logical processors available to the process.</param>
/// <param name="ProcessorName">The processor name reported by the operating system, if available.</param>
public sealed record BenchmarkEnvironment(
    DateTimeOffset RunAtUtc,
    string Framework,
    string OperatingSystem,
    string OsArchitecture,
    string ProcessArchitecture,
    int ProcessorCount,
    string ProcessorName
);

/// <summary>
/// Summarizes the configuration and aggregate measurements for a benchmark run.
/// </summary>
/// <param name="ImageWidth">The rendered image width in pixels.</param>
/// <param name="ImageHeight">The rendered image height in pixels.</param>
/// <param name="DurationMilliseconds">The elapsed benchmark execution time, including setup and warm-up renders.</param>
/// <param name="ModelCount">The number of models tested.</param>
/// <param name="AccelerationStructureCount">The number of acceleration structures tested.</param>
/// <param name="RunsPerModelAndAccelerationStructure">The number of runs per model and acceleration structure.</param>
public sealed record BenchmarkSummary(
    int ImageWidth,
    int ImageHeight,
    double DurationMilliseconds,
    int ModelCount,
    int AccelerationStructureCount,
    int RunsPerModelAndAccelerationStructure
);

/// <summary>
/// Contains the environment, summary, and per-model results for a benchmark run.
/// </summary>
/// <param name="Environment">The system environment used for the benchmark.</param>
/// <param name="Summary">The aggregate measurements for the complete benchmark run.</param>
/// <param name="Models">The aggregated results for each benchmarked model.</param>
public sealed record BenchmarkReport(
    BenchmarkEnvironment Environment,
    BenchmarkSummary Summary,
    IReadOnlyList<ModelBenchmarkResult> Models
);

/// <summary>
/// Contains the results for all acceleration structures tested with one model.
/// </summary>
/// <param name="ModelName">The display name of the benchmarked model.</param>
/// <param name="TriangleCount">The number of triangles in the scene.</param>
/// <param name="Results">The results for each acceleration structure.</param>
public sealed record ModelBenchmarkResult(
    string ModelName,
    int TriangleCount,
    IReadOnlyList<BenchmarkResult> Results
);

/// <summary>
/// Contains the aggregated measurements for one acceleration structure on a model.
/// </summary>
/// <param name="AccelerationStructureName">The name of the acceleration structure implementation.</param>
/// <param name="AverageAccelerationStructureBuildMilliseconds">The average time to build the acceleration structure, in milliseconds.</param>
/// <param name="AverageRenderMilliseconds">The average render time, in milliseconds.</param>
/// <param name="PrimaryRaysPerSecond">The aggregate number of primary rays rendered per second.</param>
public sealed record BenchmarkResult(
    string AccelerationStructureName,
    double AverageAccelerationStructureBuildMilliseconds,
    double AverageRenderMilliseconds,
    double PrimaryRaysPerSecond
);
