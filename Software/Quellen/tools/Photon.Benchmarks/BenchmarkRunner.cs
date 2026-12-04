// -----------------------------------------------------------------------------
// Author:        Jondahl Rhenius
// AI Assistance: Copilot for information & documentation
// -----------------------------------------------------------------------------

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
    /// Runs the benchmark with the specified acceleration structure factory.
    /// </summary>
    /// <param name="runCount">The number of measured benchmark runs.</param>
    /// <param name="accelerationStructureName">The display name of the acceleration structure.</param>
    /// <param name="createAccelerationStructure">Creates an acceleration structure for each scene.</param>
    /// <param name="scene">The scene to render.</param>
    /// <param name="renderSettings">The settings used to render the scene.</param>
    /// <param name="frameBuffer">The frame buffer used for rendering.</param>
    /// <returns>Average build and render timings and the primary ray throughput.</returns>
    public static BenchmarkResult Run(
        int runCount,
        string accelerationStructureName,
        AccelerationStructureCreator createAccelerationStructure,
        Scene scene,
        RenderSettings renderSettings,
        FrameBuffer frameBuffer
    )
    {
        var renderer = new RayTracer(createAccelerationStructure);

        // Warm up the renderer so JIT compilation does not affect the measured runs.
        renderer.Render(scene, renderSettings, frameBuffer, CancellationToken.None);

        var totalAccelerationStructureBuildMilliseconds = 0.0;
        var totalRenderMilliseconds = 0.0;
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
            totalRenderMilliseconds += statistics.RenderTime.TotalMilliseconds;
            totalRayCount += statistics.RayCount;

            Console.WriteLine(
                $"Benchmark completed: {accelerationStructureName} - Run {runIndex + 1}/{runCount}"
            );
        }

        return new BenchmarkResult(
            accelerationStructureName,
            Math.Round(totalAccelerationStructureBuildMilliseconds / runCount, 4),
            Math.Round(totalRenderMilliseconds / runCount, 4),
            totalRenderMilliseconds > 0
                ? Math.Round(totalRayCount / (totalRenderMilliseconds / 1000.0), 4)
                : 0.0
        );
    }
}
