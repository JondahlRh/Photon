// -----------------------------------------------------------------------------
// Author:        Luca Lengl, XISander
// AI Assistance: Claude for Information, Bug, Warning
// -----------------------------------------------------------------------------

using Photon.Application.Services;
using Photon.Application.Tests.Support;
using Photon.Core.Rendering;

namespace Photon.Application.Tests.Services;

public sealed class RenderJobTests
{
    [Fact]
    public void NewJobHasBufferInCameraSize()
    {
        using var job = new RenderJob(TestRenderers.CreateScene(8, 5), RenderSettings.Default);

        Assert.Equal(RenderJobStatus.Created, job.Status);
        Assert.Equal(8, job.FrameBuffer.Width);
        Assert.Equal(5, job.FrameBuffer.Height);
        Assert.Equal(0, job.FrameBuffer.CompletedTileCount);
        Assert.Null(job.Statistics);
    }

    [Fact]
    public async Task FinishedJobIsCompletedAndKeepsStatistics()
    {
        using var job = new RenderJob(TestRenderers.CreateScene(8, 5), RenderSettings.Default);

        RenderStatistics statistics = await job.RunAsync(
            new RayTracer(AccelerationStructureFactory.CreateBvh)
        );

        Assert.Equal(RenderJobStatus.Completed, job.Status);
        Assert.Same(statistics, job.Statistics);
        Assert.True(job.FrameBuffer.IsComplete);
    }

    [Fact]
    public async Task CancelledJobIsCancelledAndCompletesNoRow()
    {
        using var job = new RenderJob(TestRenderers.CreateScene(8, 5), RenderSettings.Default);
        job.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            job.RunAsync(new RayTracer(AccelerationStructureFactory.CreateBvh))
        );

        Assert.Equal(RenderJobStatus.Cancelled, job.Status);
        Assert.Equal(0, job.FrameBuffer.CompletedTileCount);
        Assert.Null(job.Statistics);
    }

    [Fact]
    public async Task FailingRendererMarksJobAsFailed()
    {
        using var job = new RenderJob(TestRenderers.CreateScene(8, 5), RenderSettings.Default);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            job.RunAsync(new FailingRenderer())
        );

        Assert.Equal(RenderJobStatus.Failed, job.Status);
    }

    [Fact]
    public async Task JobCanOnlyRunOnce()
    {
        using var job = new RenderJob(TestRenderers.CreateScene(8, 5), RenderSettings.Default);
        await job.RunAsync(new FillingRenderer());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            job.RunAsync(new FillingRenderer())
        );

        Assert.Equal(RenderJobStatus.Completed, job.Status);
    }

    [Fact]
    public void NullArgumentsAreRejected()
    {
        Assert.Throws<ArgumentNullException>(() => new RenderJob(null!, RenderSettings.Default));
        Assert.Throws<ArgumentNullException>(() =>
            new RenderJob(TestRenderers.CreateScene(8, 5), null!)
        );
    }
}
