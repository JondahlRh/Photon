// -----------------------------------------------------------------------------
// Author:        Luca Lengl, XISander
// AI Assistance: Claude for Information, Bug, Warning, tile rendering and render helpers
// -----------------------------------------------------------------------------

using System.Numerics;
using Photon.Application.ViewModels;
using Photon.Core.Imaging;
using Photon.Core.Rendering;
using Photon.Core.Scenes;

namespace Photon.Application.Tests.Support;

/// <summary>
/// Small scenes and renderers for tests that only need the frame buffer behaviour.
/// </summary>
internal static class TestRenderers
{
    public static Scene CreateScene(int width, int height)
    {
        var mesh = new Mesh(
            [new Vector3(-3f, -3f, -10f), new Vector3(3f, -3f, -10f), new Vector3(0f, 3f, -10f)],
            [Vector3.UnitZ, Vector3.UnitZ, Vector3.UnitZ],
            [0, 1, 2],
            Material.Default
        );
        var camera = new Camera(Matrix4x4.Identity, width, height, new Vector3(0f, 0f, 10f));
        return new Scene(new Model([mesh]), new Lighting(Vector3.Zero, []), camera);
    }

    public static RenderStatistics CreateStatistics(FrameBuffer target)
    {
        return new RenderStatistics(
            target.Width,
            target.Height,
            1,
            TimeSpan.Zero,
            TimeSpan.Zero,
            (long)target.Width * target.Height
        );
    }

    /// <summary>
    /// Runs the render command and returns the render it started.
    /// </summary>
    /// <param name="viewModel">The main window view model with the scene to render.</param>
    /// <returns>The started render, or <c>null</c> if no render was started.</returns>
    public static async Task<RenderViewModel?> StartRenderAsync(MainWindowViewModel viewModel)
    {
        RenderViewModel? started = null;
        void OnStarted(object? sender, RenderViewModel render) => started = render;

        viewModel.RenderStarted += OnStarted;
        try
        {
            await viewModel.StartRenderCommand.ExecuteAsync(null);
        }
        finally
        {
            viewModel.RenderStarted -= OnStarted;
        }

        return started;
    }

    /// <summary>
    /// Runs the render command and returns the render, which must have started.
    /// </summary>
    /// <param name="viewModel">The main window view model with the scene to render.</param>
    /// <returns>The started render.</returns>
    public static async Task<RenderViewModel> RenderAsync(MainWindowViewModel viewModel)
    {
        RenderViewModel? started = await StartRenderAsync(viewModel);
        Assert.NotNull(started);
        return started;
    }

    /// <summary>
    /// Renders and loads the scene back, like "Edit Scene" in the render window.
    /// </summary>
    /// <param name="viewModel">The main window view model with the scene to render.</param>
    /// <returns>The finished render.</returns>
    public static async Task<RenderViewModel> RenderAndEditSceneAsync(MainWindowViewModel viewModel)
    {
        RenderViewModel render = await RenderAsync(viewModel);
        render.EditSceneCommand.Execute(null);
        return render;
    }
}

/// <summary>
/// Marks every tile as completed without tracing any rays.
/// </summary>
internal sealed class FillingRenderer : IRenderer
{
    public RenderStatistics Render(
        Scene scene,
        RenderSettings settings,
        FrameBuffer target,
        CancellationToken cancellationToken
    )
    {
        for (int index = 0; index < target.TileCount; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            target.MarkTileCompleted(index);
        }

        return TestRenderers.CreateStatistics(target);
    }
}

/// <summary>
/// Always fails, so tests can check how render errors are reported.
/// </summary>
internal sealed class FailingRenderer : IRenderer
{
    public RenderStatistics Render(
        Scene scene,
        RenderSettings settings,
        FrameBuffer target,
        CancellationToken cancellationToken
    )
    {
        throw new InvalidOperationException("Render failed.");
    }
}

/// <summary>
/// Completes the first half of the tiles, then waits until the test releases it.
/// </summary>
internal sealed class HalfwayPausingRenderer : IRenderer, IDisposable
{
    private readonly ManualResetEventSlim _release = new();

    public static TimeSpan Timeout { get; } = TimeSpan.FromSeconds(10);

    public void Release() => _release.Set();

    public RenderStatistics Render(
        Scene scene,
        RenderSettings settings,
        FrameBuffer target,
        CancellationToken cancellationToken
    )
    {
        int half = target.TileCount / 2;
        for (int index = 0; index < half; index++)
        {
            target.MarkTileCompleted(index);
        }

        _release.Wait(Timeout, cancellationToken);

        for (int index = half; index < target.TileCount; index++)
        {
            target.MarkTileCompleted(index);
        }

        return TestRenderers.CreateStatistics(target);
    }

    public void Dispose() => _release.Dispose();
}
