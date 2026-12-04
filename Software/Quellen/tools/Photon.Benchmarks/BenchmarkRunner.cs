// -----------------------------------------------------------------------------
// Author:        Jondahl Rhenius
// AI Assistance: Copilot for information & documentation
// -----------------------------------------------------------------------------

using Photon.Core.Imaging;
using Photon.Core.Rendering;
using Photon.Core.Scenes;

namespace Photon.Benchmarks;

/// <summary>Runs rendering benchmarks.</summary>
public static class BenchmarkRunner
{
    /// <summary>The number of measured benchmark runs.</summary>
    private static readonly int _totalRuns = 10;

    /// <summary>Runs the benchmark with the specified acceleration structure factory.</summary>
    /// <param name="accelerationStructureName">The display name of the acceleration structure.</param>
    /// <param name="createAccelerationStructure">Creates an acceleration structure for each scene.</param>
    /// <param name="scene">The scene to render.</param>
    /// <param name="renderSettings">The settings used to render the scene.</param>
    /// <param name="frameBuffer">The frame buffer used for rendering.</param>
    public static BenchmarkResult Run(
        string accelerationStructureName,
        Func<Scene, IAccelerationStructure> createAccelerationStructure,
        Scene scene,
        RenderSettings renderSettings,
        FrameBuffer frameBuffer
    )
    {
        var renderer = new RayTracer(createAccelerationStructure);

        // Warm up the renderer so JIT compilation does not affect the measured runs.
        renderer.Render(scene, renderSettings, frameBuffer, CancellationToken.None);

        var totalRuntimeAccelerationStructure = 0.0;
        var totalRuntimeRender = 0.0;
        var totalRayCount = 0L;

        for (int i = 0; i < _totalRuns; i++)
        {
            var statistics = renderer.Render(
                scene,
                renderSettings,
                frameBuffer,
                CancellationToken.None
            );

            totalRuntimeAccelerationStructure += statistics
                .AccelerationStructureBuildTime
                .TotalMilliseconds;
            totalRuntimeRender += statistics.RenderTime.TotalMilliseconds;
            totalRayCount += statistics.RayCount;
        }

        return new BenchmarkResult(
            accelerationStructureName,
            scene.Camera.Width,
            scene.Camera.Height,
            scene.Model.TriangleCount,
            _totalRuns,
            Math.Round(totalRuntimeAccelerationStructure / _totalRuns, 4),
            Math.Round(totalRuntimeRender / _totalRuns, 4),
            totalRuntimeRender > 0
                ? Math.Round(totalRayCount / (totalRuntimeRender / 1000.0), 4)
                : 0.0
        );
    }
}
