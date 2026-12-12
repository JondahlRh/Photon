// -----------------------------------------------------------------------------
// Author:        Jondahl Rhenius, XISander
// AI Assistance: Copilot for information & documentation; Claude for tile benchmarks
// -----------------------------------------------------------------------------

using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using Photon.Core.InputOutput;
using Photon.Core.Rendering;
using Photon.Core.Scenes;

namespace Photon.Benchmarks;

/// <summary>
/// Runs performance benchmarks for Photon rendering acceleration structures and tilings.
/// </summary>
public static class Benchmark
{
    /// <summary>
    /// Runs benchmarks for every configured model with every combination of acceleration
    /// structure and tiling.
    /// </summary>
    /// <param name="configuration">The settings that define the benchmark cases.</param>
    /// <returns>The report containing environment details, a summary, and individual results.</returns>
    public static BenchmarkReport RunAll(BenchmarkConfiguration configuration)
    {
        var stopwatch = Stopwatch.StartNew();

        var modelBenchmarkResults = new List<ModelBenchmarkResult>(configuration.Models.Count);
        var benchmarkEnvironment = new BenchmarkEnvironment(
            DateTimeOffset.UtcNow,
            RuntimeInformation.FrameworkDescription,
            RuntimeInformation.OSDescription,
            RuntimeInformation.OSArchitecture.ToString(),
            RuntimeInformation.ProcessArchitecture.ToString(),
            Environment.ProcessorCount,
            GetProcessorName()
        );

        string repositoryRoot = RepositoryPaths.FindRoot();
        foreach ((string modelName, string relativeModelPath) in configuration.Models)
        {
            // Path.Combine keeps absolute paths, so models outside the repository work too.
            string modelPath = Path.Combine(repositoryRoot, relativeModelPath);
            Console.WriteLine($"Loading model: {modelName} ({modelPath})");
            Model model = ObjMtlImporter.Load(modelPath).Model;

            ModelBenchmarkResult modelBenchmarkResult;

            modelBenchmarkResult = RunModel(configuration, false, modelName, model);
            modelBenchmarkResults.Add(modelBenchmarkResult);

            modelBenchmarkResult = RunModel(configuration, true, modelName, model);
            modelBenchmarkResults.Add(modelBenchmarkResult);
        }

        stopwatch.Stop();

        var summary = new BenchmarkSummary(
            ImageWidth: configuration.ImageWidth,
            ImageHeight: configuration.ImageHeight,
            DurationMilliseconds: stopwatch.Elapsed.TotalMilliseconds,
            ModelCount: modelBenchmarkResults.Count,
            AccelerationStructureCount: configuration.AccelerationStructures.Count,
            TilingCount: configuration.Tilings.Count,
            RunsPerCase: configuration.Runs
        );
        return new BenchmarkReport(benchmarkEnvironment, summary, modelBenchmarkResults);
    }

    /// <summary>
    /// Gets the processor name from operating-system-specific sources when available.
    /// </summary>
    /// <returns>The processor name, or <c>Unknown</c> when it cannot be determined.</returns>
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
    /// Runs benchmarks for the specified model with every combination of acceleration structure
    /// and tiling. Acceleration structures whose triangle limit the model exceeds are skipped.
    /// </summary>
    /// <param name="configuration">The benchmark configuration.</param>
    /// <param name="parallelRendering">Whether rendering should use parallel execution.</param>
    /// <param name="modelName">The display name of the model.</param>
    /// <param name="model">The model to render.</param>
    /// <returns>The results for each benchmarked combination.</returns>
    private static ModelBenchmarkResult RunModel(
        BenchmarkConfiguration configuration,
        bool parallelRendering,
        string modelName,
        Model model
    )
    {
        var camera = Camera.FrameBounds(
            model.Bounds,
            configuration.ImageWidth,
            configuration.ImageHeight
        );

        // One light above the camera, so every hit also traces a shadow ray as in real renders.
        var light = new PointLight(
            camera.Position + new Vector3(0f, model.Bounds.Size.Length(), 0f),
            new Vector3(0.8f, 0.8f, 0.8f)
        );
        var lighting = new Lighting(new Vector3(0.1f, 0.1f, 0.1f), [light]);
        var scene = new Scene(model, lighting, camera);
        var renderSettings = parallelRendering
            ? new RenderSettings(new Vector3(0.5f, 0.5f, 0.5f), 5, -1)
            : new RenderSettings(new Vector3(0.5f, 0.5f, 0.5f), 5, 1);

        var results = new List<BenchmarkResult>(
            configuration.AccelerationStructures.Count * configuration.Tilings.Count
        );
        foreach (var accelerationStructure in configuration.AccelerationStructures)
        {
            if (model.TriangleCount > accelerationStructure.MaxTriangleCount)
            {
                Console.WriteLine(
                    $"Skipped: {accelerationStructure.Name} for {modelName}, "
                        + $"{model.TriangleCount} triangles exceed the limit of {accelerationStructure.MaxTriangleCount}."
                );
                continue;
            }

            foreach (var tiling in configuration.Tilings)
            {
                results.Add(
                    BenchmarkRunner.Run(
                        configuration.Runs,
                        accelerationStructure,
                        tiling,
                        scene,
                        renderSettings
                    )
                );
            }
        }

        return new ModelBenchmarkResult(modelName, model.TriangleCount, parallelRendering, results);
    }
}
