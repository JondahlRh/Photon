// -----------------------------------------------------------------------------
// Author:        Jondahl Rhenius
// AI Assistance: Copilot for information & documentation
// -----------------------------------------------------------------------------

using System.Text.Json;
using Photon.Benchmarks;
using Photon.Core.Rendering;

/// <summary>
/// Provides the benchmark application entry point.
/// </summary>
internal static partial class Program
{
    /// <summary>
    /// Configuration describing the benchmark resolution, repetitions, scenes, and acceleration structures.
    /// </summary>
    private static readonly BenchmarkConfiguration _benchmarkConfiguration = new(
        ImageWidth: 1920,
        ImageHeight: 1080,
        Runs: 10,
        Models:
        [
            new("Cube on plane", "examples/cube-on-plane.obj"),
            new("Rocket", "examples/rocket.obj"),
            new("Cube", "examples/shuttle.obj"),
        ],
        AccelerationStructures:
        [
            new("BVH", AccelerationStructureFactory.CreateBvh),
            new("Brute Force", AccelerationStructureFactory.CreateBruteForce),
        ]
    );

    /// <summary>
    /// JSON settings used to format benchmark reports.
    /// </summary>
    private static readonly JsonSerializerOptions _jsonSerializerOptions = new()
    {
        WriteIndented = true,
    };

    /// <summary>
    /// Runs all configured benchmarks and writes the report to the local artifacts directory.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    public static void Main(string[] args)
    {
        BenchmarkReport report = Benchmark.RunAll(_benchmarkConfiguration);

        string json = JsonSerializer.Serialize(report, _jsonSerializerOptions);
        string outputDirectory = Path.Combine(
            RepositoryPaths.FindRoot(),
            "artifacts",
            "benchmarks"
        );
        Directory.CreateDirectory(outputDirectory);
        string outputPath = Path.Combine(outputDirectory, "benchmark-results.json");
        File.WriteAllText(outputPath, json);
        Console.WriteLine($"Benchmark report written to {outputPath}");
    }
}
