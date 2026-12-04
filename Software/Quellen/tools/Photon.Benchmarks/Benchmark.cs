// -----------------------------------------------------------------------------
// Author:        Jondahl Rhenius
// AI Assistance: Copilot for information & documentation
// -----------------------------------------------------------------------------

using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using Photon.Core.Imaging;
using Photon.Core.InputOutput;
using Photon.Core.Rendering;
using Photon.Core.Scenes;

namespace Photon.Benchmarks;

/// <summary>
/// Runs performance benchmarks for Photon rendering acceleration structures.
/// </summary>
public static class Benchmark
{
    /// <summary>
    /// The paths to the OBJ files used for benchmarking.
    /// </summary>
    private static readonly (string Name, string Path)[] _models =
    [
        ("Cube on plane", "examples/cube-on-plane.obj"),
        ("Cube", "examples/cube.obj"),
        ("Rocket", "examples/rocket.obj"),
    ];

    /// <summary>
    /// The acceleration structure implementations to benchmark.
    /// </summary>
    private static readonly (
        string Name,
        Func<Scene, IAccelerationStructure> CreateAccelerationStructure
    )[] _accelerationStructures =
    [
        ("BVH", AccelerationStructureFactory.CreateBvh),
        ("Brute Force", AccelerationStructureFactory.CreateBruteForce),
    ];

    /// <summary>
    /// Runs benchmarks for every configured model and acceleration structure.
    /// </summary>
    public static BenchmarkReport RunAll()
    {
        var stopwatch = Stopwatch.StartNew();
        var modelResults = new List<ModelBenchmarkResult>(_models.Length);
        string repositoryRoot = RepositoryPaths.FindRoot();
        var benchmarkEnvironment = CreateEnvironment();

        foreach ((string modelName, string relativeModelPath) in _models)
        {
            string modelPath = Path.Combine(repositoryRoot, relativeModelPath);
            Model model = ObjMtlImporter.Load(modelPath).Model;

            var modelBenchmarkResult = RunModel(modelName, model);
            modelResults.Add(modelBenchmarkResult);
        }

        stopwatch.Stop();
        var summary = CreateSummary(stopwatch.Elapsed, modelResults);

        return new BenchmarkReport(benchmarkEnvironment, summary, modelResults);
    }

    /// <summary>
    /// Creates aggregate measurements for the complete benchmark run.
    /// </summary>
    /// <param name="wallClockDuration">The total wall-clock duration of the benchmark run.</param>
    /// <param name="modelResults">The benchmark results for all models.</param>
    /// <returns>The aggregate benchmark summary.</returns>
    private static BenchmarkSummary CreateSummary(
        TimeSpan wallClockDuration,
        List<ModelBenchmarkResult> modelResults
    )
    {
        int accelerationStructureCount = modelResults.Count > 0 ? modelResults[0].Results.Count : 0;
        int measuredRenderCount = 0;
        long totalPrimaryRayCount = 0;

        foreach (ModelBenchmarkResult modelResult in modelResults)
        {
            foreach (BenchmarkResult result in modelResult.Results)
            {
                measuredRenderCount += result.MeasuredRunCount;
                totalPrimaryRayCount +=
                    (long)result.Width * result.Height * result.MeasuredRunCount;
            }
        }

        return new BenchmarkSummary(
            wallClockDuration.TotalMilliseconds,
            modelResults.Count,
            accelerationStructureCount,
            measuredRenderCount,
            totalPrimaryRayCount
        );
    }

    /// <summary>
    /// Creates metadata describing the environment used for benchmark execution.
    /// </summary>
    private static BenchmarkEnvironment CreateEnvironment()
    {
        return new BenchmarkEnvironment(
            DateTimeOffset.UtcNow,
            RuntimeInformation.FrameworkDescription,
            RuntimeInformation.OSDescription,
            RuntimeInformation.OSArchitecture.ToString(),
            RuntimeInformation.ProcessArchitecture.ToString(),
            Environment.ProcessorCount,
            GetProcessorName()
        );
    }

    /// <summary>
    /// Gets the processor name from operating-system-specific sources when available.
    /// </summary>
    private static string GetProcessorName()
    {
        string? processorIdentifier = Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER");
        if (!string.IsNullOrWhiteSpace(processorIdentifier))
        {
            return processorIdentifier;
        }

        const string cpuInfoPath = "/proc/cpuinfo";
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux) && File.Exists(cpuInfoPath))
        {
            foreach (string line in File.ReadLines(cpuInfoPath))
            {
                const string modelNamePrefix = "model name";
                int separatorIndex = line.IndexOf(':');
                if (
                    separatorIndex > 0
                    && line[..separatorIndex]
                        .Trim()
                        .Equals(modelNamePrefix, StringComparison.OrdinalIgnoreCase)
                )
                {
                    return line[(separatorIndex + 1)..].Trim();
                }
            }
        }

        return "Unknown";
    }

    /// <summary>
    /// Runs benchmarks for the specified model and configured acceleration structures.
    /// </summary>
    /// <param name="modelName">The display name of the model.</param>
    /// <param name="model">The model to render.</param>
    private static ModelBenchmarkResult RunModel(string modelName, Model model)
    {
        var camera = Camera.FrameBounds(model.Bounds, 1920, 1080);
        var lighting = new Lighting(new Vector3(0.1f, 0.1f, 0.1f), []);
        var scene = new Scene(model, lighting, camera);
        var renderSettings = new RenderSettings(new Vector3(0.5f, 0.5f, 0.5f));
        var frameBuffer = new FrameBuffer(scene.Camera.Width, scene.Camera.Height);

        var accelerationStructureResults = new List<BenchmarkResult>(
            _accelerationStructures.Length
        );
        foreach (
            (
                string accelerationStructureName,
                Func<Scene, IAccelerationStructure> createAccelerationStructure
            ) in _accelerationStructures
        )
        {
            var benchmarkResult = BenchmarkRunner.Run(
                accelerationStructureName,
                createAccelerationStructure,
                scene,
                renderSettings,
                frameBuffer
            );
            accelerationStructureResults.Add(benchmarkResult);
        }

        return new ModelBenchmarkResult(modelName, accelerationStructureResults);
    }
}
