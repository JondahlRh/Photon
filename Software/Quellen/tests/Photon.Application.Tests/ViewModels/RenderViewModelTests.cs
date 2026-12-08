// -----------------------------------------------------------------------------
// Author:        Luca Lengl, XISander, Florian Hipp
// AI Assistance: Claude for Information, Bug, Warning
// -----------------------------------------------------------------------------

using Photon.Application.Services;
using Photon.Application.Tests.Support;
using Photon.Application.ViewModels;
using Photon.Core.Imaging;
using Photon.Core.Rendering;

namespace Photon.Application.Tests.ViewModels;

public sealed class RenderViewModelTests
{
    [Fact]
    public async Task FinishedRenderReportsFullProgress()
    {
        using var viewModel = new RenderViewModel(
            TestRenderers.CreateScene(8, 6),
            RenderSettings.Default,
            new RayTracer(AccelerationStructureFactory.CreateBvh)
        );
        int updates = 0;
        viewModel.FrameUpdated += (_, _) => updates++;

        await viewModel.RunAsync();

        Assert.True(viewModel.FrameBuffer.IsComplete);
        Assert.Equal(100d, viewModel.ProgressPercent);
        Assert.False(viewModel.IsRunning);
        Assert.Equal("Render finished.", viewModel.StatusText);
        Assert.Equal(RenderJobStatus.Completed, viewModel.Job.Status);
        Assert.True(updates > 0);
    }

    [Fact]
    public async Task ProgressIsShownWhileRenderRuns()
    {
        using var renderer = new HalfwayPausingRenderer();
        // Two by two tiles of the default size, so half of the tiles is exactly half of the pixels.
        const int size = 2 * FrameBuffer.DefaultTileSize;
        using var viewModel = new RenderViewModel(
            TestRenderers.CreateScene(size, size),
            RenderSettings.Default,
            renderer
        );
        double? progressWhileRunning = null;
        bool? runningWhileHalfway = null;
        viewModel.FrameUpdated += (_, _) =>
        {
            if (progressWhileRunning is null && viewModel.FrameBuffer.CompletedTileCount == 2)
            {
                progressWhileRunning = viewModel.ProgressPercent;
                runningWhileHalfway = viewModel.IsRunning;
                renderer.Release();
            }
        };

        await viewModel.RunAsync();

        Assert.Equal(50d, progressWhileRunning);
        Assert.True(runningWhileHalfway);
        Assert.Equal(100d, viewModel.ProgressPercent);
    }

    [Fact]
    public async Task FailedRenderShowsStatusAndStopsRunning()
    {
        using var viewModel = new RenderViewModel(
            TestRenderers.CreateScene(8, 6),
            RenderSettings.Default,
            new FailingRenderer()
        );

        await Assert.ThrowsAsync<InvalidOperationException>(viewModel.RunAsync);

        Assert.Equal("Render failed.", viewModel.StatusText);
        Assert.False(viewModel.IsRunning);
        Assert.Equal(RenderJobStatus.Failed, viewModel.Job.Status);
    }

    [Fact]
    public async Task CancelledRenderShowsStatus()
    {
        using var viewModel = new RenderViewModel(
            TestRenderers.CreateScene(8, 6),
            RenderSettings.Default,
            new RayTracer(AccelerationStructureFactory.CreateBvh)
        );
        viewModel.Job.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(viewModel.RunAsync);

        Assert.Equal("Render cancelled.", viewModel.StatusText);
        Assert.Equal(0d, viewModel.ProgressPercent);
        Assert.Equal(RenderJobStatus.Cancelled, viewModel.Job.Status);
    }

    [Fact]
    public void NullRendererIsRejected()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new RenderViewModel(TestRenderers.CreateScene(8, 6), RenderSettings.Default, null!)
        );
    }

    [Fact]
    public async Task CancelCommandStopsRunningRender()
    {
        using var renderer = new HalfwayPausingRenderer();
        const int size = 2 * FrameBuffer.DefaultTileSize;
        using var viewModel = new RenderViewModel(
            TestRenderers.CreateScene(size, size),
            RenderSettings.Default,
            renderer
        );
        bool? couldCancelWhileRunning = null;
        viewModel.FrameUpdated += (_, _) =>
        {
            if (couldCancelWhileRunning is null && viewModel.FrameBuffer.CompletedTileCount == 2)
            {
                couldCancelWhileRunning = viewModel.CancelCommand.CanExecute(null);
                viewModel.CancelCommand.Execute(null);
            }
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(viewModel.RunAsync);

        Assert.True(couldCancelWhileRunning);
        Assert.Equal(RenderJobStatus.Cancelled, viewModel.Job.Status);
        Assert.Equal("Render cancelled.", viewModel.StatusText);
        Assert.False(viewModel.IsRunning);
        Assert.False(viewModel.CancelCommand.CanExecute(null));
    }

    [Fact]
    public void CancelIsNotPossibleBeforeRenderStarts()
    {
        using var viewModel = new RenderViewModel(
            TestRenderers.CreateScene(8, 6),
            RenderSettings.Default,
            new FillingRenderer()
        );

        Assert.False(viewModel.CancelCommand.CanExecute(null));
    }
}
