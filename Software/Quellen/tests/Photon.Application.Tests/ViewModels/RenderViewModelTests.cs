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

    [Fact]
    public async Task ElapsedTimeRunsWhileRenderingAndIsKeptAfterwards()
    {
        using var renderer = new HalfwayPausingRenderer();
        const int size = 2 * FrameBuffer.DefaultTileSize;
        using var viewModel = new RenderViewModel(
            TestRenderers.CreateScene(size, size),
            RenderSettings.Default,
            renderer
        );
        TimeSpan? elapsedWhileRunning = null;
        viewModel.FrameUpdated += (_, _) =>
        {
            if (elapsedWhileRunning is null && viewModel.FrameBuffer.CompletedTileCount == 2)
            {
                elapsedWhileRunning = viewModel.Elapsed;
                renderer.Release();
            }
        };
        Assert.Equal(TimeSpan.Zero, viewModel.Elapsed);

        await viewModel.RunAsync();

        Assert.NotNull(elapsedWhileRunning);
        Assert.True(elapsedWhileRunning > TimeSpan.Zero);
        Assert.True(viewModel.Elapsed >= elapsedWhileRunning);
    }

    [Theory]
    [InlineData(0, "00:00.0")]
    [InlineData(340, "00:00.3")]
    [InlineData(12_345, "00:12.3")]
    [InlineData(75_000, "01:15.0")]
    [InlineData(3_723_000, "1:02:03")]
    public void ElapsedTextShowsTenthsOfSecondsAndHoursIfNeeded(int milliseconds, string expected)
    {
        using var viewModel = CreateRender();

        viewModel.Elapsed = TimeSpan.FromMilliseconds(milliseconds);

        Assert.Equal(expected, viewModel.ElapsedText);
    }

    [Fact]
    public async Task SavePngPassesFinishedImageAndPathToExporter()
    {
        var exporter = new FakeImageExporter();
        using var viewModel = CreateRender(exporter);
        await viewModel.RunAsync();

        await viewModel.SavePngAsync("/tmp/out/render.png");

        Assert.Equal(1, exporter.CallCount);
        Assert.Same(viewModel.FrameBuffer, exporter.Buffer);
        Assert.Equal("/tmp/out/render.png", exporter.Path);
        Assert.Equal("Saved render.png.", viewModel.StatusText);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task SavePngRejectsInvalidPath(string? path)
    {
        var exporter = new FakeImageExporter();
        using var viewModel = CreateRender(exporter);
        await viewModel.RunAsync();

        await Assert.ThrowsAnyAsync<ArgumentException>(() => viewModel.SavePngAsync(path!));

        Assert.Equal(0, exporter.CallCount);
    }

    [Fact]
    public async Task SavePngWithoutExporterThrows()
    {
        using var viewModel = CreateRender();
        await viewModel.RunAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => viewModel.SavePngAsync("a.png"));
    }

    [Fact]
    public async Task SavePngBeforeRenderFinishedThrows()
    {
        var exporter = new FakeImageExporter();
        using var viewModel = CreateRender(exporter);

        await Assert.ThrowsAsync<InvalidOperationException>(() => viewModel.SavePngAsync("a.png"));

        Assert.Equal(0, exporter.CallCount);
        Assert.False(viewModel.IsFinished);
    }

    [Fact]
    public async Task SavePngPropagatesExporterFailure()
    {
        var exporter = new FakeImageExporter { Failure = new IOException("disk full") };
        using var viewModel = CreateRender(exporter);
        await viewModel.RunAsync();

        await Assert.ThrowsAsync<IOException>(() => viewModel.SavePngAsync("a.png"));
    }

    [Fact]
    public void EditSceneCommandAsksForTheScene()
    {
        using var viewModel = CreateRender();
        int requests = 0;
        viewModel.EditSceneRequested += (_, _) => requests++;

        viewModel.EditSceneCommand.Execute(null);

        Assert.Equal(1, requests);
    }

    [Fact]
    public async Task ExitAfterRenderClosesWithoutCancelling()
    {
        using var viewModel = CreateRender();
        int closeRequests = 0;
        viewModel.CloseRequested += (_, _) => closeRequests++;
        await viewModel.RunAsync();

        viewModel.ExitCommand.Execute(null);

        Assert.Equal(1, closeRequests);
        Assert.Equal(RenderJobStatus.Completed, viewModel.Job.Status);
    }

    [Fact]
    public async Task ExitWhileRenderingCancelsAndCloses()
    {
        using var renderer = new HalfwayPausingRenderer();
        const int size = 2 * FrameBuffer.DefaultTileSize;
        using var viewModel = new RenderViewModel(
            TestRenderers.CreateScene(size, size),
            RenderSettings.Default,
            renderer
        );
        int closeRequests = 0;
        viewModel.CloseRequested += (_, _) => closeRequests++;
        viewModel.FrameUpdated += (_, _) =>
        {
            if (closeRequests == 0 && viewModel.FrameBuffer.CompletedTileCount == 2)
            {
                viewModel.ExitCommand.Execute(null);
            }
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(viewModel.RunAsync);

        Assert.Equal(1, closeRequests);
        Assert.Equal(RenderJobStatus.Cancelled, viewModel.Job.Status);
    }

    [Fact]
    public async Task DisposeWhileRenderingCancelsAndReleasesTheJobAfterwards()
    {
        using var renderer = new HalfwayPausingRenderer();
        const int size = 2 * FrameBuffer.DefaultTileSize;
        using var viewModel = new RenderViewModel(
            TestRenderers.CreateScene(size, size),
            RenderSettings.Default,
            renderer
        );
        bool disposed = false;
        viewModel.FrameUpdated += (_, _) =>
        {
            if (!disposed && viewModel.FrameBuffer.CompletedTileCount == 2)
            {
                disposed = true;
                viewModel.Dispose();
            }
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(viewModel.RunAsync);

        Assert.True(disposed);
        Assert.Equal(RenderJobStatus.Cancelled, viewModel.Job.Status);
        Assert.Throws<ObjectDisposedException>(viewModel.Job.Cancel);
    }

    private static RenderViewModel CreateRender(IImageExporter? exporter = null)
    {
        return new RenderViewModel(
            TestRenderers.CreateScene(8, 6),
            RenderSettings.Default,
            new FillingRenderer(),
            exporter
        );
    }

    private sealed class FakeImageExporter : IImageExporter
    {
        public int CallCount { get; private set; }

        public FrameBuffer? Buffer { get; private set; }

        public string? Path { get; private set; }

        public Exception? Failure { get; init; }

        public Task ExportPngAsync(FrameBuffer buffer, string path)
        {
            CallCount++;
            Buffer = buffer;
            Path = path;
            return Failure is null ? Task.CompletedTask : Task.FromException(Failure);
        }
    }
}
