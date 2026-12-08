// -----------------------------------------------------------------------------
// Author:        Jondahl Rhenius, Florian Hipp, Luca Lengl, XISander
// AI Assistance: Autocompletion, Copilot for Information, Claude for Information, Bug, parallel and tile rendering
// -----------------------------------------------------------------------------

using System.Diagnostics;
using System.Numerics;
using System.Runtime.ExceptionServices;
using Photon.Core.Imaging;
using Photon.Core.Mathematics;
using Photon.Core.Scenes;

namespace Photon.Core.Rendering;

/// <summary>
/// A ray tracer that renders a scene into a buffer. This is the main entry point for rendering.
/// </summary>
public sealed class RayTracer : IRenderer
{
    /// <summary>
    /// Calculates the color at each visible surface point.
    /// </summary>
    private readonly ILightingModel _lightingModel;

    /// <summary>
    /// Creates the acceleration structure used to intersect rays with a scene.
    /// </summary>
    private readonly AccelerationStructureCreator _createAccelerationStructure;

    /// <summary>
    /// Initializes a new ray tracer that lights surfaces with <see cref="PhongLighting"/>.
    /// </summary>
    public RayTracer(AccelerationStructureCreator createAccelerationStructure)
        : this(new PhongLighting(), createAccelerationStructure) { }

    /// <summary>
    /// Initializes a new ray tracer with the given lighting model.
    /// </summary>
    /// <param name="lightingModel">Calculates the color at each visible surface point.</param>
    /// <param name="createAccelerationStructure">Creates the acceleration structure used to intersect rays with a scene.</param>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="lightingModel"/> is null.</exception>
    public RayTracer(
        ILightingModel lightingModel,
        AccelerationStructureCreator createAccelerationStructure
    )
    {
        ArgumentNullException.ThrowIfNull(lightingModel);
        ArgumentNullException.ThrowIfNull(createAccelerationStructure);

        _lightingModel = lightingModel;
        _createAccelerationStructure = createAccelerationStructure;
    }

    /// <inheritdoc/>
    public RenderStatistics Render(
        Scene scene,
        RenderSettings settings,
        FrameBuffer target,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(target);

        if (scene.Camera.Width != target.Width || scene.Camera.Height != target.Height)
        {
            throw new ArgumentException(
                "The buffer size does not match the camera.",
                nameof(target)
            );
        }

        var accelerationStructureStopwatch = Stopwatch.StartNew();
        var accelerationStructure = _createAccelerationStructure(scene);
        accelerationStructureStopwatch.Stop();

        var parallelOptions = new ParallelOptions
        {
            CancellationToken = cancellationToken,
            MaxDegreeOfParallelism = settings.MaxDegreeOfParallelism,
        };

        var renderStopwatch = Stopwatch.StartNew();

        try
        {
            // Each tile is rendered by exactly one worker that writes only its own pixels.
            Parallel.For(
                0,
                target.TileCount,
                parallelOptions,
                index =>
                    RenderTile(
                        index,
                        scene,
                        settings,
                        accelerationStructure,
                        target,
                        cancellationToken
                    )
            );
        }
        catch (AggregateException exception)
        {
            // Parallel.For collects the errors of all workers, which usually fail for the same
            // reason. Rethrow the first one so callers see the same exception types as with a
            // single thread.
            ExceptionDispatchInfo.Throw(exception.InnerExceptions[0]);
        }

        return new RenderStatistics(
            target.Width,
            target.Height,
            scene.Model.TriangleCount,
            accelerationStructureStopwatch.Elapsed,
            renderStopwatch.Elapsed,
            (long)target.Width * target.Height
        );
    }

    /// <summary>
    /// Renders one tile row by row and marks it as completed in the buffer.
    /// </summary>
    /// <param name="index">The number of the tile to render.</param>
    /// <param name="scene">The scene to render.</param>
    /// <param name="settings">The render settings.</param>
    /// <param name="accelerationStructure">Finds the nearest hit of a ray.</param>
    /// <param name="target">The buffer that receives the tile.</param>
    /// <param name="cancellationToken">Checked before each row.</param>
    private void RenderTile(
        int index,
        Scene scene,
        RenderSettings settings,
        IAccelerationStructure accelerationStructure,
        FrameBuffer target,
        CancellationToken cancellationToken
    )
    {
        Tile tile = target.GetTile(index);

        for (int y = tile.Y; y < tile.Y + tile.Height; y++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            
            for (int x = tile.X; x < tile.X + tile.Width; x++)
            {
                var ray = scene.Camera.CreatePrimaryRay(x, y);
                target.SetPixel(x, y, Trace(ray, scene, settings, accelerationStructure));
            }
        }

        target.MarkTileCompleted(index);
    }

    /// <summary>
    /// Calculates the color that a ray sees.
    /// </summary>
    /// <param name="ray">The ray to follow.</param>
    /// <param name="scene">The scene to render.</param>
    /// <param name="settings">The render settings.</param>
    /// <param name="accelerationStructure">Finds the nearest hit of a ray.</param>
    /// <returns>The linear RGB color of the nearest hit, or the background color.</returns>
    private Vector3 Trace(
        in Ray ray,
        Scene scene,
        RenderSettings settings,
        IAccelerationStructure accelerationStructure
    )
    {
        var foundHit = accelerationStructure.Intersect(
            ray,
            FloatComparison.Epsilon,
            float.MaxValue,
            out HitInfo closestHitInfo
        );
        if (!foundHit)
        {
            return settings.BackgroundColor;
        }

        return _lightingModel.Shade(ray, closestHitInfo, scene.Lighting, accelerationStructure);
    }
}
