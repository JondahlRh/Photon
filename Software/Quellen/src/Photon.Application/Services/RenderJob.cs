// -----------------------------------------------------------------------------
// Author:        Luca Lengl, XISander
// AI Assistance: Claude for Information, Bug and Warning
// -----------------------------------------------------------------------------

using Photon.Core.Imaging;
using Photon.Core.Rendering;
using Photon.Core.Scenes;

namespace Photon.Application.Services;

/// <summary>
/// One render with its own scene, settings, frame buffer and cancellation.
/// </summary>
/// <remarks>
/// Each job owns its data, so several jobs can run at the same time.
/// </remarks>
public sealed class RenderJob : IDisposable
{
    /// <summary>Requests the cancellation of this render.</summary>
    private readonly CancellationTokenSource _cancellation = new();

    /// <summary>
    /// Initializes a new render job with a black frame buffer in the size of the camera.
    /// </summary>
    /// <param name="scene">The immutable scene to render.</param>
    /// <param name="settings">The immutable render settings.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown if <paramref name="scene"/> or <paramref name="settings"/> is null.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown if the camera width or height is zero or negative.
    /// </exception>
    /// <exception cref="OverflowException">Thrown if the image has too many pixels.</exception>
    public RenderJob(Scene scene, RenderSettings settings)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(settings);

        Scene = scene;
        Settings = settings;
        FrameBuffer = new FrameBuffer(scene.Camera.Width, scene.Camera.Height);
    }

    /// <summary>
    /// Gets the scene to render.
    /// </summary>
    public Scene Scene { get; }

    /// <summary>
    /// Gets the render settings.
    /// </summary>
    public RenderSettings Settings { get; }

    /// <summary>
    /// Gets the buffer that receives the image tile by tile.
    /// </summary>
    public FrameBuffer FrameBuffer { get; }

    /// <summary>
    /// Gets the current state of the job.
    /// </summary>
    public RenderJobStatus Status { get; private set; } = RenderJobStatus.Created;

    /// <summary>
    /// Gets the key figures of the finished render, or <c>null</c> until the render is completed.
    /// </summary>
    public RenderStatistics? Statistics { get; private set; }

    /// <summary>
    /// Renders the image on a background thread, so the calling thread stays free.
    /// </summary>
    /// <param name="renderer">The rendering method.</param>
    /// <returns>The key figures of the finished render.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="renderer"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown if the job was already started.</exception>
    /// <exception cref="OperationCanceledException">
    /// Thrown if the render was cancelled; finished tiles stay in the frame buffer.
    /// </exception>
    public async Task<RenderStatistics> RunAsync(IRenderer renderer)
    {
        ArgumentNullException.ThrowIfNull(renderer);

        if (Status != RenderJobStatus.Created)
        {
            throw new InvalidOperationException("A render job can only be started once.");
        }

        Status = RenderJobStatus.Running;
        CancellationToken cancellationToken = _cancellation.Token;

        try
        {
            RenderStatistics statistics = await Task.Run(() =>
                renderer.Render(Scene, Settings, FrameBuffer, cancellationToken)
            );

            Statistics = statistics;
            Status = RenderJobStatus.Completed;
            return statistics;
        }
        catch (OperationCanceledException)
        {
            Status = RenderJobStatus.Cancelled;
            throw;
        }
        catch
        {
            Status = RenderJobStatus.Failed;
            throw;
        }
    }

    /// <summary>
    /// Requests the cancellation of the render. Tiles that are already finished stay in the
    /// frame buffer.
    /// </summary>
    public void Cancel()
    {
        _cancellation.Cancel();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _cancellation.Dispose();
    }
}
