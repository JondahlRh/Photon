// -----------------------------------------------------------------------------
// Author:        Luca Lengl, ChatGpt Codex, Florian Hipp
// AI Assistance: Claude for Information, Bugs, Warnings, Chatgpt Codex for Light tests
// -----------------------------------------------------------------------------

using System.Numerics;
using Photon.Application.Services;
using Photon.Application.Tests.Support;
using Photon.Application.ViewModels;
using Photon.Core.Imaging;
using Photon.Core.Mathematics;
using Photon.Core.Rendering;
using Photon.Core.Scenes;

namespace Photon.Application.Tests.ViewModels;

public sealed class MainWindowViewModelRenderingTests
{
    [Fact]
    public async Task StartRenderWithoutModelShowsMessage()
    {
        var viewModel = new MainWindowViewModel();

        RenderViewModel? render = await TestRenderers.StartRenderAsync(viewModel);

        Assert.Equal("Import a model before rendering.", viewModel.StatusText);
        Assert.Null(render);
    }

    [Fact]
    public async Task RenderPublishesImportedGeometryAtRequestedResolution()
    {
        using var model = new TestObjFile();
        var viewModel = new MainWindowViewModel { RenderWidth = 24, RenderHeight = 16 };
        await viewModel.LoadModelAsync(model.Path);
        viewModel.AddLightCommand.Execute(null);

        RenderViewModel render = await TestRenderers.RenderAsync(viewModel);

        FrameBuffer result = render.FrameBuffer;
        Assert.Equal(24, result.Width);
        Assert.Equal(16, result.Height);
        Assert.True(result.IsComplete);
        Assert.True(result.GetPixel(result.Width / 2, result.Height / 2).LengthSquared() > 0.01f);
        Assert.Equal(100d, render.ProgressPercent, 1e-9);
        Assert.Equal($"Render of {Path.GetFileName(model.Path)} finished.", viewModel.StatusText);
    }

    [Fact]
    public async Task RenderStartPublishesTheRenderBeforeItRuns()
    {
        using var model = new TestObjFile();
        var viewModel = new MainWindowViewModel { RenderWidth = 16, RenderHeight = 8 };
        await viewModel.LoadModelAsync(model.Path);
        RenderViewModel? started = null;
        RenderJobStatus? statusWhenStarted = null;
        viewModel.RenderStarted += (_, render) =>
        {
            started = render;
            statusWhenStarted = render.Job.Status;
        };

        await viewModel.StartRenderCommand.ExecuteAsync(null);

        Assert.NotNull(started);
        Assert.Equal(RenderJobStatus.Created, statusWhenStarted);
        Assert.Equal(100d, started.ProgressPercent, 1e-9);
        Assert.Equal("Render finished.", started.StatusText);
        Assert.True(started.IsFinished);
    }

    [Fact]
    public async Task PointLightFromUiLightsAndShadowsTheRender()
    {
        // A floor (8 x 8 at y = 0) and a small square (2 x 2 at y = 1) above its center.
        using var model = new TestObjFile(
            """
            v -4 0 -4
            v 4 0 -4
            v 4 0 4
            v -4 0 4
            v -1 1 -1
            v 1 1 -1
            v 1 1 1
            v -1 1 1
            f 1 4 3
            f 1 3 2
            f 5 8 7
            f 5 7 6
            """
        );
        var viewModel = new MainWindowViewModel { RenderWidth = 64, RenderHeight = 64 };
        await viewModel.LoadModelAsync(model.Path);

        // Look straight down; image right is +x.
        viewModel.CameraOrientation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 2f);

        FrameBuffer unlit = (await TestRenderers.RenderAndEditSceneAsync(viewModel)).FrameBuffer;

        viewModel.AddLightCommand.Execute(null);
        LightViewModel light = Assert.Single(viewModel.Lights);
        light.PositionX = 0f;
        light.PositionY = 2f;
        light.PositionZ = 0f;
        // The editor scales intensity by 0.1; keep this shadow-contrast check strongly lit.
        light.Intensity = 20f;
        FrameBuffer lit = (await TestRenderers.RenderAsync(viewModel)).FrameBuffer;

        // The camera frames the scene from about 13 units above the floor, so one floor unit
        // covers about 4.3 pixels. Seen from the light at height 2, the square shades the
        // floor up to |x| = 2; seen from the camera, it hides the floor only up to |x| ~ 1.1.
        const int row = 32;
        const int shadowColumn = 38; // floor at x ~ 1.5: in the shadow
        const int litFloorColumn = 44; // floor at x ~ 2.9: lit

        Vector3 litFloor = lit.GetPixel(litFloorColumn, row);
        Assert.True(
            Brightness(litFloor) > Brightness(unlit.GetPixel(litFloorColumn, row)) + 0.5f,
            $"The light does not brighten the floor: {litFloor}."
        );

        // In the shadow only the ambient light remains, exactly as without any light source.
        Vector3 shadow = lit.GetPixel(shadowColumn, row);
        Assert.True(
            Vector3.Distance(unlit.GetPixel(shadowColumn, row), shadow) < 1e-4f,
            $"The floor next to the square is not shadowed: {shadow}."
        );
        Assert.True(Brightness(shadow) > 0f);
    }

    [Fact]
    public async Task RenderCombinesColoredLightsAndUsesEditsAndRemovals()
    {
        using var model = new TestObjFile();
        var viewModel = new MainWindowViewModel
        {
            RenderWidth = 21,
            RenderHeight = 21,
            CameraOrientation = Quaternion.Identity,
        };
        await viewModel.LoadModelAsync(model.Path);
        Vector3 ambient = await RenderCenterAndEditSceneAsync(viewModel);

        viewModel.AddLightCommand.Execute(null);
        LightViewModel red = Assert.Single(viewModel.Lights);
        red.PositionX = 0f;
        red.PositionY = 0f;
        red.PositionZ = 5f;
        red.ColorR = 1f;
        red.ColorG = 0f;
        red.ColorB = 0f;
        red.Intensity = 2f;
        Vector3 redOnly = await RenderCenterAndEditSceneAsync(viewModel);

        viewModel.AddLightCommand.Execute(null);
        LightViewModel green = viewModel.Lights[1];
        green.PositionX = 0f;
        green.PositionY = 0f;
        green.PositionZ = 5f;
        green.ColorR = 0f;
        green.ColorG = 1f;
        green.ColorB = 0f;
        green.Intensity = 2f;
        Vector3 combined = await RenderCenterAndEditSceneAsync(viewModel);

        Assert.True(combined.X > ambient.X + 0.05f);
        Assert.True(combined.Y > redOnly.Y + 0.05f);
        Assert.True(MathF.Abs(combined.X - redOnly.X) < 1e-5f);
        Assert.True(MathF.Abs(combined.Z - ambient.Z) < 1e-5f);

        // Red is unselected, but changing it must still affect the next render.
        viewModel.Lights[0].Intensity = 0f;
        Vector3 greenOnly = await RenderCenterAndEditSceneAsync(viewModel);

        Assert.True(MathF.Abs(greenOnly.X - ambient.X) < 1e-5f);
        Assert.True(MathF.Abs(greenOnly.Y - combined.Y) < 1e-5f);

        viewModel.SelectedLight = viewModel.Lights[1];
        viewModel.RemoveLightCommand.Execute(null);
        Vector3 removed = await RenderCenterAndEditSceneAsync(viewModel);

        Assert.Equal(1f, Assert.Single(viewModel.Lights).ColorR);
        Assert.True(Vector3.Distance(ambient, removed) < 1e-5f);
    }

    [Theory]
    [InlineData(100f, 200f, 150f, 60f, 48, 32)]
    [InlineData(0.01f, 0f, 0f, 0f, 48, 32)]
    [InlineData(20f, -200f, -150f, -60f, 24, 48)]
    public async Task RenderFramesModelsWithDifferentSizesAndPositions(
        float scale,
        float x,
        float y,
        float z,
        int width,
        int height
    )
    {
        using var model = new TestObjFile(
            FormattableString.Invariant(
                $"""
                v {x - scale} {y - scale} {z}
                v {x + scale} {y - scale} {z}
                v {x} {y + scale} {z}
                f 1 2 3
                """
            )
        );
        var viewModel = new MainWindowViewModel { RenderWidth = width, RenderHeight = height };
        await viewModel.LoadModelAsync(model.Path);

        FrameBuffer result = (await TestRenderers.RenderAsync(viewModel)).FrameBuffer;

        Assert.NotEqual(
            RenderSettings.Default.BackgroundColor,
            result.GetPixel(width / 2, height / 2)
        );
        Assert.Equal(RenderSettings.Default.BackgroundColor, result.GetPixel(0, 0));
        Assert.Equal(
            RenderSettings.Default.BackgroundColor,
            result.GetPixel(width - 1, height - 1)
        );
    }

    [Theory]
    [InlineData(0, 16)]
    [InlineData(-1, 16)]
    [InlineData(16, 0)]
    [InlineData(16, -1)]
    [InlineData(int.MaxValue, 2)]
    public async Task InvalidResolutionDoesNotPublishResult(int width, int height)
    {
        using var model = new TestObjFile();
        var viewModel = new MainWindowViewModel { RenderWidth = width, RenderHeight = height };
        await viewModel.LoadModelAsync(model.Path);

        RenderViewModel? render = await TestRenderers.StartRenderAsync(viewModel);

        Assert.StartsWith("Render failed:", viewModel.StatusText);
        Assert.Null(render);
    }

    [Fact]
    public async Task RenderingAgainReplacesFrameAndUsesNewResolution()
    {
        using var model = new TestObjFile();
        var viewModel = new MainWindowViewModel { RenderWidth = 16, RenderHeight = 16 };
        await viewModel.LoadModelAsync(model.Path);
        RenderViewModel first = await TestRenderers.RenderAndEditSceneAsync(viewModel);
        FrameBuffer firstResult = first.FrameBuffer;

        viewModel.RenderWidth = 32;
        viewModel.RenderHeight = 12;
        FrameBuffer secondResult = (await TestRenderers.RenderAsync(viewModel)).FrameBuffer;

        Assert.NotSame(firstResult, secondResult);
        Assert.Equal(32, secondResult.Width);
        Assert.Equal(12, secondResult.Height);
        Assert.True(firstResult.IsComplete);
        Assert.True(secondResult.IsComplete);
    }

    [Fact]
    public async Task RenderLeavesOneCoreFreeForTheRenderWindow()
    {
        using var model = new TestObjFile();
        var viewModel = new MainWindowViewModel { RenderWidth = 8, RenderHeight = 8 };
        await viewModel.LoadModelAsync(model.Path);

        RenderViewModel render = await TestRenderers.RenderAsync(viewModel);

        Assert.Equal(
            Math.Max(1, Environment.ProcessorCount - 1),
            render.Job.Settings.MaxDegreeOfParallelism
        );
    }

    [Fact]
    public async Task RenderStartClearsTheEditor()
    {
        using var model = new TestObjFile();
        var viewModel = new MainWindowViewModel { RenderWidth = 16, RenderHeight = 16 };
        await viewModel.LoadModelAsync(model.Path);
        viewModel.AddLightCommand.Execute(null);

        await TestRenderers.RenderAsync(viewModel);

        Assert.Null(viewModel.LoadedModel);
        Assert.Equal(string.Empty, viewModel.ModelPath);
        Assert.Empty(viewModel.Lights);
        Assert.Null(viewModel.SelectedLight);
        Assert.Empty(viewModel.PreviewLights);
    }

    [Fact]
    public async Task EditSceneRestoresModelCameraResolutionAndLights()
    {
        using var model = new TestObjFile();
        var viewModel = new MainWindowViewModel { RenderWidth = 24, RenderHeight = 16 };
        await viewModel.LoadModelAsync(model.Path);
        Model? loaded = viewModel.LoadedModel;
        viewModel.RotateCamera(30f, 10f);
        Quaternion orientation = viewModel.CameraOrientation;
        viewModel.CameraZoom = 1.5;
        viewModel.AddLightCommand.Execute(null);
        LightViewModel light = Assert.Single(viewModel.Lights);
        light.PositionX = 1f;
        light.ColorG = 0.5f;
        light.Intensity = 3f;

        await TestRenderers.RenderAndEditSceneAsync(viewModel);

        Assert.Same(loaded, viewModel.LoadedModel);
        Assert.Equal(model.Path, viewModel.ModelPath);
        Assert.True(MathF.Abs(Quaternion.Dot(orientation, viewModel.CameraOrientation)) > 0.99999f);
        Assert.Equal(1.5, viewModel.CameraZoom, 1e-9);
        Assert.Equal(24, viewModel.RenderWidth);
        Assert.Equal(16, viewModel.RenderHeight);
        LightViewModel restored = Assert.Single(viewModel.Lights);
        Assert.NotSame(light, restored);
        Assert.Same(restored, viewModel.SelectedLight);
        Assert.True(FloatComparison.NearlyEqual(1f, restored.PositionX));
        Assert.True(FloatComparison.NearlyEqual(0.5f, restored.ColorG));
        Assert.True(FloatComparison.NearlyEqual(3f, restored.Intensity));
        Assert.Single(viewModel.PreviewLights);
    }

    [Fact]
    public async Task EditingTheRestoredSceneDoesNotChangeTheRender()
    {
        using var model = new TestObjFile();
        var viewModel = new MainWindowViewModel { RenderWidth = 16, RenderHeight = 16 };
        await viewModel.LoadModelAsync(model.Path);
        viewModel.AddLightCommand.Execute(null);
        Assert.Single(viewModel.Lights).Intensity = 2f;
        RenderViewModel render = await TestRenderers.RenderAndEditSceneAsync(viewModel);

        Assert.Single(viewModel.Lights).Intensity = 7f;
        viewModel.RemoveLightCommand.Execute(null);
        render.EditSceneCommand.Execute(null);

        Assert.True(FloatComparison.NearlyEqual(2f, Assert.Single(viewModel.Lights).Intensity));
    }

    private static float Brightness(Vector3 color)
    {
        return color.X + color.Y + color.Z;
    }

    private static async Task<Vector3> RenderCenterAndEditSceneAsync(MainWindowViewModel viewModel)
    {
        RenderViewModel render = await TestRenderers.RenderAndEditSceneAsync(viewModel);
        return render.FrameBuffer.GetPixel(10, 10);
    }

    [Fact]
    public async Task CancelledRenderShowsStatusAndPublishesNoResult()
    {
        using var model = new TestObjFile();
        var viewModel = new MainWindowViewModel { RenderWidth = 16, RenderHeight = 8 };
        await viewModel.LoadModelAsync(model.Path);
        viewModel.RenderStarted += (_, render) => render.Job.Cancel();

        RenderViewModel cancelled = await TestRenderers.RenderAsync(viewModel);

        Assert.Equal("Render cancelled.", viewModel.StatusText);
        Assert.Equal(RenderJobStatus.Cancelled, cancelled.Job.Status);
        Assert.False(cancelled.IsFinished);
    }
}
