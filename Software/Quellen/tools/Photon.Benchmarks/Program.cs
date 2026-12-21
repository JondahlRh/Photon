// -----------------------------------------------------------------------------
// Author:        Jondahl Rhenius, XISander
// AI Assistance: Copilot for information & documentation; Claude for tile benchmarks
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
    /// Configuration describing the benchmark resolution, repetitions, scenes, acceleration
    /// structures and tilings. SAH variants use injected bin counts for side-by-side comparison.
    /// </summary>
    private static readonly BenchmarkConfiguration _benchmarkConfiguration = new(
        ImageWidth: 1920,
        ImageHeight: 1080,
        Runs: 10,
        Models:
        [
            new("Cube on plane", "examples/cube-on-plane.obj"),
            new("Rocket", "examples/rocket.obj"),
            new("Shuttle", "examples/shuttle.obj"),
            new("Shuttle", "examples/ferrariF50.obj"),
        ],
        AccelerationStructures:
        [
            new("BVH", AccelerationStructureFactory.CreateBvh),
            new(
                "BVH SAH 4",
                scene => AccelerationStructureFactory.CreateSurfaceAreaHeuristicBvh(scene, 4)
            ),
            new(
                "BVH SAH 8",
                scene => AccelerationStructureFactory.CreateSurfaceAreaHeuristicBvh(scene, 8)
            ),
            new(
                "BVH SAH 12",
                scene => AccelerationStructureFactory.CreateSurfaceAreaHeuristicBvh(scene, 12)
            ),
            new(
                "BVH SAH 16",
                scene => AccelerationStructureFactory.CreateSurfaceAreaHeuristicBvh(scene, 16)
            ),
            new(
                "BVH SAH 32",
                scene => AccelerationStructureFactory.CreateSurfaceAreaHeuristicBvh(scene, 32)
            ),
            // Brute force tests every triangle for every ray, so large models would take hours.
            // new("Brute Force", AccelerationStructureFactory.CreateBruteForce, 10_000),
        ],
        Tilings:
        [
            // A tile as wide as the image and one pixel high is one row, as before tiles.
            // new("Rows", int.MaxValue, 1),
            // new("Tiles 8x8", 8, 8),
            new("Tiles 16x16", 16, 16),
            // new("Tiles 32x32", 32, 32),
            // new("Tiles 64x64", 64, 64),
            // new("Tiles 128x128", 128, 128),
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
    /// <param name="args">
    /// Optional paths of additional OBJ models, for example large models that are not part of
    /// the repository. Relative paths start at the current directory.
    /// </param>
    /// <returns>0 on success, 1 if an additional model file does not exist.</returns>
    public static int Main(string[] args)
    {
        var additionalModels = new List<BenchmarkModel>(args.Length);
        foreach (string path in args)
        {
            string fullPath = Path.GetFullPath(path);
            if (!File.Exists(fullPath))
            {
                Console.Error.WriteLine($"Model file not found: {fullPath}");
                return 1;
            }

            additionalModels.Add(new(Path.GetFileNameWithoutExtension(fullPath), fullPath));
        }

        var configuration = _benchmarkConfiguration with
        {
            Models = [.. _benchmarkConfiguration.Models, .. additionalModels],
        };

        BenchmarkReport report = Benchmark.RunAll(configuration);

        string json = JsonSerializer.Serialize(report, _jsonSerializerOptions);
        string outputDirectory = Path.Combine(
            RepositoryPaths.FindRoot(),
            "artifacts",
            "benchmarks"
        );
        Directory.CreateDirectory(outputDirectory);
        string outputPath = Path.Combine(outputDirectory, "benchmark-results.json");
        File.WriteAllText(outputPath, json);

        PrintSummary(report);
        Console.WriteLine($"Benchmark report written to {outputPath}");
        return 0;
    }

    /// <summary>
    /// Prints one line per benchmark case, so results can be compared without opening the report.
    /// </summary>
    /// <param name="report">The finished benchmark report.</param>
    private static void PrintSummary(BenchmarkReport report)
    {
        Console.WriteLine();
        Console.WriteLine(
            $"{"Model", -20} {"Structure", -12} {"Tiling", -14} {"Median ms", 10} {"Std ms", 8} {"Mrays/s", 8}"
        );

        foreach (ModelBenchmarkResult model in report.Models)
        {
            foreach (BenchmarkResult result in model.Results)
            {
                Console.WriteLine(
                    $"{model.ModelName, -20} {result.AccelerationStructureName, -12} {result.TilingName, -14} "
                        + $"{result.MedianRenderMilliseconds, 10:F1} {result.StandardDeviationRenderMilliseconds, 8:F1} "
                        + $"{result.PrimaryRaysPerSecond / 1_000_000, 8:F2}"
                );
            }
        }

        Console.WriteLine();
    }
}
