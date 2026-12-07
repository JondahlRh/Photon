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
    /// Runs benchmarks for every configured model and acceleration structure.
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
            string modelPath = Path.Combine(repositoryRoot, relativeModelPath);
            Model model = ObjMtlImporter.Load(modelPath).Model;

            var modelBenchmarkResult = RunModel(configuration, modelName, model);
            modelBenchmarkResults.Add(modelBenchmarkResult);
        }

        stopwatch.Stop();

        var summary = new BenchmarkSummary(
            ImageWidth: configuration.ImageWidth,
            ImageHeight: configuration.ImageHeight,
            DurationMilliseconds: stopwatch.Elapsed.TotalMilliseconds,
            ModelCount: modelBenchmarkResults.Count,
            AccelerationStructureCount: modelBenchmarkResults.Count > 0
                ? modelBenchmarkResults[0].Results.Count
                : 0,
            RunsPerModelAndAccelerationStructure: configuration.Runs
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
    /// Runs benchmarks for the specified model and configured acceleration structures.
    /// </summary>
    /// <param name="configuration">The benchmark configuration.</param>
    /// <param name="modelName">The display name of the model.</param>
    /// <param name="model">The model to render.</param>
    /// <returns>The results for each configured acceleration structure.</returns>
    private static ModelBenchmarkResult RunModel(
        BenchmarkConfiguration configuration,
        string modelName,
        Model model
    )
    {
        var camera = Camera.FrameBounds(
            model.Bounds,
            configuration.ImageWidth,
            configuration.ImageHeight
        );
        var lighting = new Lighting(new Vector3(0.1f, 0.1f, 0.1f), []);
        var scene = new Scene(model, lighting, camera);
        var renderSettings = new RenderSettings(new Vector3(0.5f, 0.5f, 0.5f));
        var frameBuffer = new FrameBuffer(scene.Camera.Width, scene.Camera.Height);

        var accelerationStructureResults = new List<BenchmarkResult>(
            configuration.AccelerationStructures.Count
        );
        foreach (
            (
                string accelerationStructureName,
                AccelerationStructureCreator createAccelerationStructure
            ) in configuration.AccelerationStructures
        )
        {
            var benchmarkResult = BenchmarkRunner.Run(
                configuration.Runs,
                accelerationStructureName,
                createAccelerationStructure,
                scene,
                renderSettings,
                frameBuffer
            );
            accelerationStructureResults.Add(benchmarkResult);
        }

        return new ModelBenchmarkResult(
            modelName,
            model.TriangleCount,
            accelerationStructureResults
        );
    }
}
