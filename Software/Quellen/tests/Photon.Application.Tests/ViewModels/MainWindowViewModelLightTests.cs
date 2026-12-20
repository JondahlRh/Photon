// -----------------------------------------------------------------------------
// Author:        ChatGPT Codex
// AI Assistance: Written entirely by ChatGPT Codex.
// -----------------------------------------------------------------------------

using System.Numerics;
using System.Windows.Input;
using Photon.Application.Tests.Support;
using Photon.Application.ViewModels;
using Photon.Core.Scenes;

namespace Photon.Application.Tests.ViewModels;

/// <summary>Checks editing and camera-relative movement of multiple scene lights.</summary>
public sealed class MainWindowViewModelLightTests
{
    /// <summary>Adding a light requires loaded geometry.</summary>
    [Fact]
    public void AddLightWithoutModelLeavesTheSceneEmpty()
    {
        var viewModel = new MainWindowViewModel();

        viewModel.AddLightCommand.Execute(null);

        Assert.Empty(viewModel.Lights);
        Assert.Empty(viewModel.PreviewLights);
        Assert.Null(viewModel.SelectedLight);
        Assert.False(viewModel.HasLights);
        Assert.False(viewModel.HasSelectedLight);
        Assert.Equal("Import a model before adding a light.", viewModel.StatusText);
    }

    /// <summary>New lights get distinct names and become the active editor selection.</summary>
    [Fact]
    public async Task AddingLightsNamesThemInOrderAndSelectsTheNewest()
    {
        using var model = new TestObjFile();
        var viewModel = new MainWindowViewModel();
        await viewModel.LoadModelAsync(model.Path);

        for (int index = 0; index < 3; index++)
        {
            viewModel.AddLightCommand.Execute(null);

            Assert.Equal($"Light {index + 1}", viewModel.Lights[index].Name);
            Assert.Same(viewModel.Lights[index], viewModel.SelectedLight);
            Assert.Equal(index + 1, viewModel.PreviewLights.Length);
        }

        Assert.True(viewModel.HasLights);
        Assert.True(viewModel.HasSelectedLight);
    }

    /// <summary>New lights are placed between the current camera and the model center.</summary>
    [Fact]
    public async Task AddLightUsesTheRotatedAndZoomedCameraPosition()
    {
        using var file = new TestObjFile();
        var viewModel = new MainWindowViewModel
        {
            RenderWidth = 32,
            RenderHeight = 64,
            CameraOrientation = Quaternion.CreateFromYawPitchRoll(0.7f, 0.3f, 0.2f),
            CameraZoom = 3f,
        };
        Model model = await viewModel.LoadModelAsync(file.Path);
        Camera camera = Camera.FrameBounds(model.Bounds, 32, 64, viewModel.CameraOrientation, 3f);

        viewModel.AddLightCommand.Execute(null);

        Vector3 position = Assert.Single(viewModel.PreviewLights).Position;
        Assert.True(
            Vector3.Distance((camera.Position + model.Bounds.Center) / 2f, position) < 1e-5f
        );
    }

    /// <summary>The editor prevents adding more lights than the preview supports.</summary>
    [Fact]
    public async Task AddingSeventeenthLightKeepsTheSixteenExistingLights()
    {
        using var model = new TestObjFile();
        var viewModel = new MainWindowViewModel();
        await viewModel.LoadModelAsync(model.Path);
        for (int index = 0; index < 16; index++)
        {
            viewModel.AddLightCommand.Execute(null);
        }

        LightViewModel? selected = viewModel.SelectedLight;
        PointLight[] snapshots = viewModel.PreviewLights;
        viewModel.AddLightCommand.Execute(null);

        Assert.Equal(16, viewModel.Lights.Count);
        Assert.Equal(16, viewModel.PreviewLights.Length);
        Assert.Same(selected, viewModel.SelectedLight);
        Assert.Same(snapshots, viewModel.PreviewLights);
        Assert.Equal("A maximum of 16 point lights is supported.", viewModel.StatusText);
    }

    /// <summary>Removal updates selection and names and detaches the removed light.</summary>
    [Fact]
    public async Task RemovingSelectedLightRenamesRemainingLightsAndUnsubscribesTheRemovedLight()
    {
        using var model = new TestObjFile();
        var viewModel = new MainWindowViewModel();
        await viewModel.LoadModelAsync(model.Path);
        for (int index = 0; index < 3; index++)
        {
            viewModel.AddLightCommand.Execute(null);
        }

        LightViewModel removed = viewModel.Lights[1];
        viewModel.SelectedLight = removed;
        viewModel.RemoveLightCommand.Execute(null);

        Assert.Equal(2, viewModel.Lights.Count);
        Assert.DoesNotContain(removed, viewModel.Lights);
        Assert.Equal("Light 1", viewModel.Lights[0].Name);
        Assert.Equal("Light 2", viewModel.Lights[1].Name);
        Assert.Same(viewModel.Lights[0], viewModel.SelectedLight);
        Assert.Equal(2, viewModel.PreviewLights.Length);
        PointLight[] snapshots = viewModel.PreviewLights;

        removed.Intensity = 9f;

        Assert.Same(snapshots, viewModel.PreviewLights);

        viewModel.AddLightCommand.Execute(null);

        Assert.Equal("Light 3", viewModel.Lights[2].Name);
    }

    /// <summary>Removing the last light clears the editor and its preview snapshots.</summary>
    [Fact]
    public async Task RemovingLastLightClearsSelectionAndPreview()
    {
        using var model = new TestObjFile();
        var viewModel = new MainWindowViewModel();
        await viewModel.LoadModelAsync(model.Path);
        viewModel.AddLightCommand.Execute(null);

        viewModel.RemoveLightCommand.Execute(null);

        Assert.Empty(viewModel.Lights);
        Assert.Empty(viewModel.PreviewLights);
        Assert.Null(viewModel.SelectedLight);
        Assert.False(viewModel.HasLights);
        Assert.False(viewModel.HasSelectedLight);
    }

    /// <summary>A light can change even while another light is selected.</summary>
    [Fact]
    public async Task EditingUnselectedLightPublishesNewSnapshotsWithoutMutatingOldOnes()
    {
        using var model = new TestObjFile();
        var viewModel = new MainWindowViewModel();
        await viewModel.LoadModelAsync(model.Path);
        viewModel.AddLightCommand.Execute(null);
        viewModel.AddLightCommand.Execute(null);
        PointLight[] before = viewModel.PreviewLights;
        Vector3 originalPosition = before[0].Position;

        viewModel.Lights[0].PositionX += 2f;
        viewModel.Lights[0].ColorG = 0.5f;

        Assert.Same(viewModel.Lights[1], viewModel.SelectedLight);
        Assert.NotSame(before, viewModel.PreviewLights);
        Assert.Equal(originalPosition, before[0].Position);
        Assert.Equal(
            originalPosition + new Vector3(2f, 0f, 0f),
            viewModel.PreviewLights[0].Position
        );
        Assert.Equal(new Vector3(0.1f, 0.05f, 0.1f), viewModel.PreviewLights[0].Intensity);
        Assert.Equal(before[1].Position, viewModel.PreviewLights[1].Position);
    }

    /// <summary>Invalid input preserves the last valid preview and can be corrected.</summary>
    [Fact]
    public async Task InvalidLightEditKeepsTheLastValidPreviewUntilCorrected()
    {
        using var model = new TestObjFile();
        var viewModel = new MainWindowViewModel();
        await viewModel.LoadModelAsync(model.Path);
        viewModel.AddLightCommand.Execute(null);
        LightViewModel light = Assert.Single(viewModel.Lights);
        PointLight[] snapshots = viewModel.PreviewLights;

        light.ColorB = 2f;

        Assert.Same(snapshots, viewModel.PreviewLights);
        Assert.StartsWith("Invalid light:", viewModel.StatusText);

        light.ColorB = 0.25f;

        Assert.NotSame(snapshots, viewModel.PreviewLights);
        Assert.Equal(
            new Vector3(0.1f, 0.1f, 0.025f),
            Assert.Single(viewModel.PreviewLights).Intensity
        );
        Assert.Equal("Lights updated", viewModel.StatusText);
    }

    /// <summary>Movement follows camera axes, including yaw and roll, and affects only selection.</summary>
    [Theory]
    [InlineData("Left", 0f, 0f, -1f, 0f, 0f)]
    [InlineData("Right", 0f, 0f, 1f, 0f, 0f)]
    [InlineData("Up", 0f, 0f, 0f, 1f, 0f)]
    [InlineData("Down", 0f, 0f, 0f, -1f, 0f)]
    [InlineData("Forward", 0f, 0f, 0f, 0f, -1f)]
    [InlineData("Backward", 0f, 0f, 0f, 0f, 1f)]
    [InlineData("Left", 90f, 0f, 0f, 0f, 1f)]
    [InlineData("Right", 90f, 0f, 0f, 0f, -1f)]
    [InlineData("Up", 90f, 0f, 0f, 1f, 0f)]
    [InlineData("Down", 90f, 0f, 0f, -1f, 0f)]
    [InlineData("Forward", 90f, 0f, -1f, 0f, 0f)]
    [InlineData("Backward", 90f, 0f, 1f, 0f, 0f)]
    [InlineData("Left", 0f, 90f, 0f, -1f, 0f)]
    [InlineData("Right", 0f, 90f, 0f, 1f, 0f)]
    [InlineData("Up", 0f, 90f, -1f, 0f, 0f)]
    [InlineData("Down", 0f, 90f, 1f, 0f, 0f)]
    [InlineData("Forward", 0f, 90f, 0f, 0f, -1f)]
    [InlineData("Backward", 0f, 90f, 0f, 0f, 1f)]
    public async Task MovementFollowsCameraAxesAndOnlyMovesTheSelectedLight(
        string direction,
        float yawDegrees,
        float rollDegrees,
        float expectedX,
        float expectedY,
        float expectedZ
    )
    {
        // A 3-by-4 bounding box has diagonal 5, so the movement step is 0.125 world units.
        using var model = new TestObjFile("v 0 0 0\nv 3 0 0\nv 0 4 0\nf 1 2 3\n");
        var viewModel = new MainWindowViewModel
        {
            CameraOrientation = Quaternion.CreateFromYawPitchRoll(
                yawDegrees * MathF.PI / 180f,
                0f,
                rollDegrees * MathF.PI / 180f
            ),
        };
        await viewModel.LoadModelAsync(model.Path);
        viewModel.AddLightCommand.Execute(null);
        viewModel.AddLightCommand.Execute(null);
        Vector3 unselectedPosition = viewModel.PreviewLights[0].Position;
        Vector3 selectedPosition = viewModel.PreviewLights[1].Position;

        MovementCommand(viewModel, direction).Execute(null);

        Vector3 expected = selectedPosition + new Vector3(expectedX, expectedY, expectedZ) * 0.125f;
        Assert.True(Vector3.Distance(expected, viewModel.PreviewLights[1].Position) < 1e-5f);
        Assert.Equal(unselectedPosition, viewModel.PreviewLights[0].Position);
    }

    /// <summary>Movement and removal are harmless before a light can be edited.</summary>
    [Fact]
    public void MovementAndRemovalWithoutSelectionLeaveTheSceneEmpty()
    {
        var viewModel = new MainWindowViewModel();
        foreach (string direction in new[] { "Left", "Right", "Up", "Down", "Forward", "Backward" })
        {
            MovementCommand(viewModel, direction).Execute(null);
        }

        viewModel.RemoveLightCommand.Execute(null);

        Assert.Empty(viewModel.Lights);
        Assert.Empty(viewModel.PreviewLights);
        Assert.Null(viewModel.SelectedLight);
    }

    /// <summary>Finds the public command for a camera-relative movement direction.</summary>
    private static ICommand MovementCommand(MainWindowViewModel viewModel, string direction) =>
        direction switch
        {
            "Left" => viewModel.MoveLightLeftCommand,
            "Right" => viewModel.MoveLightRightCommand,
            "Up" => viewModel.MoveLightUpCommand,
            "Down" => viewModel.MoveLightDownCommand,
            "Forward" => viewModel.MoveLightForwardCommand,
            "Backward" => viewModel.MoveLightBackwardCommand,
            _ => throw new ArgumentOutOfRangeException(nameof(direction)),
        };
}
