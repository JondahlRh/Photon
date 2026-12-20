// -----------------------------------------------------------------------------
// Author:        Jondahl Rhenius, XISander
// AI Assistance: Copilot for information & documentation; Claude for tile benchmarks
// -----------------------------------------------------------------------------

using System.Diagnostics;
using Photon.Core.Imaging;
using Photon.Core.Rendering;
using Photon.Core.Scenes;

namespace Photon.Benchmarks;

/// <summary>
/// Runs rendering benchmarks.
/// </summary>
public static class BenchmarkRunner
{
    /// <summary>
    /// The number of renders that are always done before measuring.
    /// </summary>
    private const int MinimumWarmUpRenders = 3;

    /// <summary>
    /// The time for which renders are repeated before measuring, at least.
    /// </summary>
    private static readonly TimeSpan _minimumWarmUpTime = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Runs the benchmark for one combination of acceleration structure and tiling.
    /// </summary>
    /// <param name="runCount">The number of measured benchmark runs.</param>
    /// <param name="accelerationStructure">The acceleration structure to build for the scene.</param>
    /// <param name="tiling">The tiling that divides the image.</param>
    /// <param name="scene">The scene to render.</param>
    /// <param name="renderSettings">The settings used to render the scene.</param>
    /// <returns>Build and render timings and the primary ray throughput.</returns>
    public static BenchmarkResult Run(
        int runCount,
        BenchmarkAccelerationStructure accelerationStructure,
        BenchmarkTiling tiling,
        Scene scene,
        RenderSettings renderSettings
    )
    {
        var renderer = new RayTracer(accelerationStructure.CreateAccelerationStructure);
        var frameBuffer = new FrameBuffer(
            scene.Camera.Width,
            scene.Camera.Height,
            tiling.TileWidth,
            tiling.TileHeight
        );

        // Warm up the renderer so JIT compilation does not affect the measured runs. .NET
        // optimizes frequently called methods only after a delay in the background, so a single
        // short render is not enough.
        var warmUpStopwatch = Stopwatch.StartNew();
        for (
            int warmUpIndex = 0;
            warmUpIndex < MinimumWarmUpRenders || warmUpStopwatch.Elapsed < _minimumWarmUpTime;
            warmUpIndex++
        )
        {
            renderer.Render(scene, renderSettings, frameBuffer, CancellationToken.None);
        }

        var totalAccelerationStructureBuildMilliseconds = 0.0;
        var renderMilliseconds = new double[runCount];
        var totalRayCount = 0L;

        for (int runIndex = 0; runIndex < runCount; runIndex++)
        {
            var statistics = renderer.Render(
                scene,
                renderSettings,
                frameBuffer,
                CancellationToken.None
            );

            totalAccelerationStructureBuildMilliseconds += statistics
                .AccelerationStructureBuildTime
                .TotalMilliseconds;
            renderMilliseconds[runIndex] = statistics.RenderTime.TotalMilliseconds;
            totalRayCount += statistics.RayCount;

            var multithreading =
                renderSettings.MaxDegreeOfParallelism == -1 ? ", Multithreading" : "";
            Console.WriteLine(
                $"Benchmark completed: {accelerationStructure.Name}, {tiling.Name}{multithreading} - Run {runIndex + 1}/{runCount}"
            );
        }

        double totalRenderMilliseconds = renderMilliseconds.Sum();

        return new BenchmarkResult(
            accelerationStructure.Name,
            tiling.Name,
            frameBuffer.TileWidth,
            frameBuffer.TileHeight,
            frameBuffer.TileCount,
            Math.Round(totalAccelerationStructureBuildMilliseconds / runCount, 4),
            Math.Round(totalRenderMilliseconds / runCount, 4),
            Math.Round(Median(renderMilliseconds), 4),
            Math.Round(StandardDeviation(renderMilliseconds), 4),
            totalRenderMilliseconds > 0
                ? Math.Round(totalRayCount / (totalRenderMilliseconds / 1000.0), 4)
                : 0.0
        );
    }

    /// <summary>
    /// Calculates the median, which is less affected by single slow runs than the average.
    /// </summary>
    /// <param name="values">The measured values; must not be empty.</param>
    /// <returns>The middle value, or the average of both middle values for an even count.</returns>
    private static double Median(double[] values)
    {
        double[] sorted = [.. values.Order()];
        int middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }

    /// <summary>
    /// Calculates the sample standard deviation, which shows how much the runs vary.
    /// </summary>
    /// <param name="values">The measured values; must not be empty.</param>
    /// <returns>The standard deviation, or 0 for a single value.</returns>
    private static double StandardDeviation(double[] values)
    {
        if (values.Length < 2)
        {
            return 0.0;
        }

        double average = values.Average();
        double sumOfSquares = values.Sum(value => (value - average) * (value - average));
        return Math.Sqrt(sumOfSquares / (values.Length - 1));
    }
}
