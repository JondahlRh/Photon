// -----------------------------------------------------------------------------
// Author:        BrackyDayn, Florian Hipp, MJZgh, Luca Lengl
// AI Assistance: ChatGpt for Triangle coordiantes, Summary and Exeptions; Claude for logging documentation; ChatGPT Codex for merge conflict resolution and free camera rotation; Claude for live rendering
// -----------------------------------------------------------------------------
// Inspiration (MVVM and commands): https://docs.avaloniaui.net/docs/how-to/mvvm-how-to
// Reference (camera rotation): https://learn.microsoft.com/en-us/dotnet/api/system.numerics.quaternion.createfromrotationmatrix?view=net-10.0
// Reference (camera-relative movement): https://learn.microsoft.com/en-us/dotnet/api/system.numerics.vector3.transform?view=net-10.0

using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Photon.Core.Imaging;
using Photon.Core.InputOutput;
using Photon.Core.Mathematics;
using Photon.Core.Rendering;
using Photon.Core.Scenes;

namespace Photon.Application.ViewModels;

/// <summary>
/// Provides data for the main window
/// </summary>
public sealed partial class MainWindowViewModel : ObservableObject
{
    /// <summary>The logger of this view model.</summary>
    private readonly ILogger<MainWindowViewModel> _logger;

    /// <summary>Exports the render result as image file</summary>
    private readonly IImageExporter? _imageExporter;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindowViewModel"/> class without a logger.
    /// </summary>
    public MainWindowViewModel()
        : this(null) { }

    /// <summary>The model most recently imported, or <c>null</c> if the editor is empty.</summary>
    [ObservableProperty]
    private Model? _loadedModel;

    /// <summary>
    /// Gets the collection of editable point lights in the scene.
    /// </summary>
    public ObservableCollection<LightViewModel> Lights { get; } = new();

    /// <summary>
    /// The point light currently selected for editing.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedLight))]
    private LightViewModel? _selectedLight;

    /// <summary>
    /// Gets whether a point light is selected for editing.
    /// </summary>
    public bool HasSelectedLight => SelectedLight is not null;

    /// <summary>
    /// Gets whether the scene contains at least one point light.
    /// </summary>
    public bool HasLights => Lights.Count > 0;

    /// <summary>
    /// The latest valid point-light snapshots used by the preview.
    /// </summary>
    [ObservableProperty]
    private PointLight[] _previewLights = Array.Empty<PointLight>();

    /// <summary>The renderer used to generate images.</summary>
    private readonly RayTracer _renderer = new RayTracer(AccelerationStructureFactory.CreateBvh);

    /// <summary>The most recent completed render.</summary>
    [ObservableProperty]
    private FrameBuffer? _renderResult;

    /// <summary>
    /// Raised when a render starts, so the view can show it in its own window while it runs.
    /// </summary>
    public event EventHandler<RenderViewModel>? RenderStarted;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindowViewModel"/> class.
    /// </summary>
    /// <param name="logger">The logger; <see cref="NullLogger{T}"/> is used when <c>null</c>.</param>
    /// <param name="imageExporter">Exporter used to save PNG files.</param>
    public MainWindowViewModel(
        ILogger<MainWindowViewModel>? logger,
        IImageExporter? imageExporter = null
    )
    {
        _logger = logger ?? NullLogger<MainWindowViewModel>.Instance;

        _imageExporter = imageExporter;
    }

    /// <summary>
    /// Triangle for opengl preview
    /// </summary>
    public Triangle PreviewTriangle { get; } =
        new Triangle(
            new Vector3(-0.6f, -0.5f, 0f),
            new Vector3(0.6f, -0.5f, 0f),
            new Vector3(0f, 0.6f, 0f)
        );

    /// <summary>Camera position X</summary>
    [ObservableProperty]
    private float _cameraPosX = 0f;

    /// <summary>Camera position Y</summary>
    [ObservableProperty]
    private float _cameraPosY = 2f;

    /// <summary>Camera position Z</summary>
    [ObservableProperty]
    private float _cameraPosZ = 5f;

    /// <summary>
    /// Horizontal camera rotation around the model, in degrees.
    /// </summary>
    [ObservableProperty]
    private double _cameraYaw = 135.0;

    /// <summary>
    /// Vertical camera inclination, in degrees.
    /// </summary>
    [ObservableProperty]
    private double _cameraPitch = 35.26439;

    /// <summary>Camera roll in degrees.</summary>
    [ObservableProperty]
    private double _cameraRoll;

    /// <summary>
    /// The camera orientation around the model.
    /// </summary>
    [ObservableProperty]
    private Quaternion _cameraOrientation = Quaternion.CreateFromRotationMatrix(
        Matrix4x4.CreateRotationX(-35.26439f * MathF.PI / 180f)
            * Matrix4x4.CreateRotationY(135f * MathF.PI / 180f)
    );

    /// <summary>
    /// The camera zoom factor; one represents the initial framing.
    /// </summary>
    [ObservableProperty]
    private double _cameraZoom = 1.0;

    /// <summary>Target position X</summary>
    [ObservableProperty]
    private float _targetPosX = 0f;

    /// <summary>Target position Y</summary>
    [ObservableProperty]
    private float _targetPosY = 0f;

    /// <summary>Target position Z</summary>
    [ObservableProperty]
    private float _targetPosZ = 0f;

    /// <summary>Up vector X</summary>
    [ObservableProperty]
    private float _upPosX = 0f;

    /// <summary>Up vector Y</summary>
    [ObservableProperty]
    private float _upPosY = 1f;

    /// <summary>Up vector Z</summary>
    [ObservableProperty]
    private float _upPosZ = 0f;

    /// <summary>Field of view in degrees</summary>
    [ObservableProperty]
    private float _fieldOfView = 60f;

    /// <summary>Render target width in pixels</summary>
    [ObservableProperty]
    private int _renderWidth = 1280;

    /// <summary>Render target height in pixels</summary>
    [ObservableProperty]
    private int _renderHeight = 720;

    /// <summary>Number of samples per pixel</summary>
    [ObservableProperty]
    private int _samplesPerPixel = 16;

    /// <summary>Maximum ray recursion depth</summary>
    [ObservableProperty]
    private int _maxRecursionDepth = 5;

    /// <summary>Status bar text</summary>
    [ObservableProperty]
    private string _statusText = "Ready";

    /// <summary>Render Progress</summary>
    [ObservableProperty]
    private double _progressPercent;

    /*
        /// <summary>True wenn die Render-Ansicht angezeigt wird</summary>
        [ObservableProperty]
        private bool _isResultVisible;
    */
    /*
        /// <summary>True sobald ein Renderergebnis existiert</summary>
        [ObservableProperty]
        private bool _hasRenderResult;
    */

    /// <summary>
    /// Path of the model most recently imported successfully.
    /// </summary>
    [ObservableProperty]
    private string _modelPath = string.Empty;

    /// <summary>
    /// Imports a model without blocking the UI while parsing.
    /// </summary>
    /// <param name="path">The selected OBJ file path.</param>
    /// <returns>The imported model.</returns>
    public async Task<Model> LoadModelAsync(string path)
    {
        LogLoadingModelPath(path);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        StatusText = "Importing model...";

        try
        {
            ImportResult result = await Task.Run(() => ObjMtlImporter.Load(path));
            Model model = result.Model;

            LoadedModel = model;
            UpdateCameraFields();

            ModelPath = path;
            StatusText = $"Loaded {Path.GetFileName(path)}: {model.TriangleCount} triangles.";

            foreach (string warning in result.Warnings)
            {
                LogLoadedModelWarning(warning);
            }

            LogLoadedModel(path, model.TriangleCount);

            return model;
        }
        catch (Exception exception)
        {
            StatusText = $"Import failed: {exception.Message}";
            LogLoadingModelException(exception.Message);
            throw;
        }
    }

    /// <summary>
    /// Creates a scene with a camera fitted to the imported model's bounds.
    /// </summary>
    /// <returns>The scene to render.</returns>
    private Scene CreateRenderScene()
    {
        Model model =
            LoadedModel ?? throw new InvalidOperationException("Import model before rendering");

        var camera = Camera.FrameBounds(
            model.Bounds,
            RenderWidth,
            RenderHeight,
            CameraOrientation,
            (float)CameraZoom
        );

        var lights = Lights.Select(light => light.ToPointLight()).ToArray();
        var lighting = new Lighting(new Vector3(0.15f), lights);

        return new Scene(model, lighting, camera);
    }

    /// <summary>
    /// Captures the current editor state with copies of all lights.
    /// </summary>
    /// <returns>The captured scene.</returns>
    /// <exception cref="InvalidOperationException">Thrown if no model is loaded.</exception>
    public SceneSnapshot CreateSceneSnapshot()
    {
        Model model = LoadedModel ?? throw new InvalidOperationException("Import a model first.");

        return new SceneSnapshot(
            model,
            ModelPath,
            CameraOrientation,
            CameraZoom,
            RenderWidth,
            RenderHeight,
            Lights.Select(light => light.Clone()).ToArray()
        );
    }

    /// <summary>
    /// Loads a captured scene back into the editor. The lights are copied again, so the
    /// snapshot can be restored several times.
    /// </summary>
    /// <param name="snapshot">The scene to edit again.</param>
    public void RestoreScene(SceneSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        ClearScene();

        RenderWidth = snapshot.RenderWidth;
        RenderHeight = snapshot.RenderHeight;
        LoadedModel = snapshot.Model;
        ModelPath = snapshot.ModelPath;
        CameraZoom = snapshot.CameraZoom;
        CameraOrientation = snapshot.CameraOrientation;

        foreach (LightViewModel saved in snapshot.Lights)
        {
            LightViewModel light = saved.Clone();
            light.PropertyChanged += LightPropertyChanged;
            Lights.Add(light);
        }

        SelectedLight = Lights.FirstOrDefault();
        OnPropertyChanged(nameof(HasLights));
        UpdatePreviewLights();
        UpdateCameraFields();
        StatusText = $"Editing {Path.GetFileName(snapshot.ModelPath)}.";
    }

    /// <summary>
    /// Removes the model and all lights, so a new scene can be built.
    /// </summary>
    private void ClearScene()
    {
        foreach (LightViewModel light in Lights)
        {
            light.PropertyChanged -= LightPropertyChanged;
        }

        Lights.Clear();
        SelectedLight = null;
        OnPropertyChanged(nameof(HasLights));
        PreviewLights = Array.Empty<PointLight>();
        LoadedModel = null;
        ModelPath = string.Empty;
        ResetCamera();
    }

    /// <summary>
    /// Starts a render of the current scene and clears the editor for the next scene. Several
    /// renders can run at the same time.
    /// </summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task StartRenderAsync()
    {
        if (LoadedModel is null)
        {
            StatusText = "Import a model before rendering.";
            return;
        }

        //HasRenderResult = false;
        //IsResultVisible = false;
        ProgressPercent = 0;
        StatusText = "Rendering...";
        LogSimpleMessage("Rendering...");

        try
        {
            Scene scene = CreateRenderScene();
            SceneSnapshot snapshot = CreateSceneSnapshot();
            using var render = new RenderViewModel(
                scene,
                RenderSettings.Default,
                _renderer,
                _imageExporter
            );
            render.FrameUpdated += (_, _) => ProgressPercent = render.ProgressPercent;
            render.EditSceneRequested += (_, _) => RestoreScene(snapshot);

            LogRenderStarted(RenderWidth, RenderHeight, SamplesPerPixel, MaxRecursionDepth);
            RenderStarted?.Invoke(this, render);

            ClearScene();
            StatusText = "Render started. Import the next model.";

            RenderStatistics statistics = await render.RunAsync();

            RenderResult = render.FrameBuffer;
            ProgressPercent = 100;
            StatusText = $"Render of {Path.GetFileName(snapshot.ModelPath)} finished.";
            LogSimpleMessage("Render finished.");
            LogRenderStatistics(
                statistics.Width,
                statistics.Height,
                statistics.TriangleCount,
                statistics.AccelerationStructureBuildTime.TotalMilliseconds,
                statistics.RenderTime.TotalMilliseconds,
                statistics.RaysPerSecond
            );
        }
        catch (OperationCanceledException)
        {
            ProgressPercent = 0;
            StatusText = "Render cancelled.";
            LogSimpleMessage("Render cancelled.");
        }
        catch (Exception exception)
            when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            LogRenderFailed(exception);
            StatusText = $"Render failed: {exception.Message}";
        }
    }

    /// <summary>
    /// Rotates the camera around its own axes.
    /// </summary>
    /// <param name="horizontalDegrees">The horizontal rotation.</param>
    /// <param name="verticalDegrees">The vertical rotation.</param>
    /// <param name="rollDegrees">The rotation around the viewing axis.</param>
    public void RotateCamera(float horizontalDegrees, float verticalDegrees, float rollDegrees = 0f)
    {
        float radians = MathF.PI / 180f;

        Matrix4x4 rotation =
            Matrix4x4.CreateRotationX(verticalDegrees * radians)
            * Matrix4x4.CreateRotationY(horizontalDegrees * radians)
            * Matrix4x4.CreateRotationZ(rollDegrees * radians);

        Quaternion change = Quaternion.CreateFromRotationMatrix(rotation);

        CameraOrientation = Quaternion.Normalize(CameraOrientation * change);
    }

    /*
        /// <summary>Switches from the result view back to the scene editor.</summary>
        [RelayCommand]
        private void EditScene() => IsResultVisible = false;
    */

    /// <summary>
    /// Restores the initial camera orientation.
    /// </summary>
    [RelayCommand]
    private void ResetCamera()
    {
        CameraOrientation = Quaternion.CreateFromRotationMatrix(
            Matrix4x4.CreateRotationX(-35.26439f * MathF.PI / 180f)
                * Matrix4x4.CreateRotationY(135f * MathF.PI / 180f)
        );
        CameraZoom = 1.0;
    }

    /// <summary>
    /// Adds a white point light near the loaded model.
    /// </summary>
    [RelayCommand]
    private void AddLight()
    {
        if (LoadedModel is null)
        {
            StatusText = "Import a model before adding a light.";
            return;
        }

        if (Lights.Count >= 16)
        {
            StatusText = "A maximum of 16 point lights is supported.";
            return;
        }

        var camera = Camera.FrameBounds(
            LoadedModel.Bounds,
            RenderWidth,
            RenderHeight,
            CameraOrientation,
            (float)CameraZoom
        );

        Vector3 position = Vector3.Lerp(camera.Position, LoadedModel.Bounds.Center, 0.5f);

        var light = new LightViewModel
        {
            Name = $"Light {Lights.Count + 1}",
            PositionX = position.X,
            PositionY = position.Y,
            PositionZ = position.Z,
            Intensity = 1f,
        };

        light.PropertyChanged += LightPropertyChanged;
        Lights.Add(light);
        SelectedLight = light;

        OnPropertyChanged(nameof(HasLights));
        UpdatePreviewLights();

        StatusText = "Point light added.";
    }

    /// <summary>
    /// Removes the current point light.
    /// </summary>
    [RelayCommand]
    private void RemoveLight()
    {
        if (SelectedLight is not LightViewModel light)
        {
            return;
        }
        light.PropertyChanged -= LightPropertyChanged;
        Lights.Remove(light);
        // Update display names to match the remaining lights' order.
        for (int i = 0; i < Lights.Count; i++)
        {
            Lights[i].Name = $"Light {i + 1}";
        }
        SelectedLight = Lights.FirstOrDefault();
        OnPropertyChanged(nameof(HasLights));
        UpdatePreviewLights();
        StatusText = "Point light removed.";
    }

    /// <summary>
    /// Moves the selected light relative to the current camera orientation.
    /// </summary>
    /// <param name="direction">
    /// The movement direction in camera coordinates.
    /// Positive X moves right, positive Y moves up, and negative Z moves forward.
    /// </param>
    private void MoveSelectedLight(Vector3 direction)
    {
        if (SelectedLight is null || LoadedModel is null)
        {
            return;
        }
        float step = MathF.Max(0.001f, LoadedModel.Bounds.Size.Length() * 0.025f);

        Vector3 movement =
            Vector3.Transform(direction, Quaternion.Normalize(CameraOrientation)) * step;

        SelectedLight.PositionX += movement.X;
        SelectedLight.PositionY += movement.Y;
        SelectedLight.PositionZ += movement.Z;
    }

    /// <summary>Moves the selected light left in the camera view.</summary>
    [RelayCommand]
    private void MoveLightLeft() => MoveSelectedLight(-Vector3.UnitX);

    /// <summary>Moves the selected light right in the camera view.</summary>
    [RelayCommand]
    private void MoveLightRight() => MoveSelectedLight(Vector3.UnitX);

    /// <summary>Moves the selected light up in the camera view.</summary>
    [RelayCommand]
    private void MoveLightUp() => MoveSelectedLight(Vector3.UnitY);

    /// <summary>Moves the selected light down in the camera view.</summary>
    [RelayCommand]
    private void MoveLightDown() => MoveSelectedLight(-Vector3.UnitY);

    /// <summary>Moves the selected light forward, away from the camera.</summary>
    [RelayCommand]
    private void MoveLightForward() => MoveSelectedLight(-Vector3.UnitZ);

    /// <summary>Moves the selected light backward, toward the camera.</summary>
    [RelayCommand]
    private void MoveLightBackward() => MoveSelectedLight(Vector3.UnitZ);

    /// <summary>
    /// Refreshes the preview light after an editor value changes.
    /// </summary>
    /// <param name="sender">The edited light.</param>
    /// <param name="e">The changed property.</param>
    private void LightPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        UpdatePreviewLights();
    }

    /// <summary>
    /// Publishes valid light values or reports invalid input.
    /// </summary>
    private void UpdatePreviewLights()
    {
        try
        {
            PreviewLights = Lights.Select(light => light.ToPointLight()).ToArray();
            StatusText = "Lights updated";
        }
        catch (ArgumentException exception)
        {
            StatusText = $"Invalid light: {exception.Message}";
        }
    }

    /*
        /// <summary>Switches to the last render result.</summary>
        [RelayCommand]
        private void ShowResult() => IsResultVisible = true;
    */

    /// <summary>Logs the start of a render run.</summary>
    /// <param name="width">The image width in pixels.</param>
    /// <param name="height">The image height in pixels.</param>
    /// <param name="samples">The samples per pixel.</param>
    /// <param name="depth">The maximum recursion depth.</param>
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Render started: {Width}x{Height}, {Samples} samples, max depth {Depth}"
    )]
    private partial void LogRenderStarted(int width, int height, int samples, int depth);

    /// <summary>Logs the key figures of a finished render.</summary>
    /// <param name="width">The image width.</param>
    /// <param name="height">The image height.</param>
    /// <param name="triangles">The number of triangles.</param>
    /// <param name="accelerationStructureMilliseconds">The acceleration structure build time in milliseconds.</param>
    /// <param name="renderMilliseconds">The render time in milliseconds.</param>
    /// <param name="raysPerSecond">The primary rays per second.</param>
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Render statistics: {Width}x{Height}, {Triangles} triangles, AccelerationStructure build {AccelerationStructureMilliseconds:F1} ms, render {RenderMilliseconds:F1} ms, {RaysPerSecond:F0} rays/s"
    )]
    private partial void LogRenderStatistics(
        int width,
        int height,
        int triangles,
        double accelerationStructureMilliseconds,
        double renderMilliseconds,
        double raysPerSecond
    );

    /*
        /// <summary>
        /// Saves the last render result as PNG.
        /// </summary>
        /// <param name="path">The target file path.</param>
        /// <returns>A task that finishes when the file is saved.</returns>
        public async Task SavePngAsync(string path)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(path);
    
            if (_imageExporter is null)
            {
                throw new InvalidOperationException("No image exporter available.");
            }
    
            if (RenderResult is null)
            {
                throw new InvalidOperationException("There is no render result to save.");
            }
    
            StatusText = "Saving PNG...";
    
            await _imageExporter.ExportPngAsync(RenderResult, path);
    
            StatusText = $"Saved {Path.GetFileName(path)}.";
        }
    */

    /// <summary>Prevents the fields and the camera from updating each other in a loop.</summary>
    private bool _isSyncingCamera;

    /// <summary>
    /// Updates the camera input fields when the camera is rotated.
    /// </summary>
    /// <param name="value">The new camera orientation.</param>
    partial void OnCameraOrientationChanged(Quaternion value)
    {
        if (!_isSyncingCamera)
        {
            UpdateCameraAngles();
        }

        UpdateCameraFields();
    }

    /// <summary>Rotates the camera when the yaw slider moves.</summary>
    /// <param name="value">The new yaw in degrees.</param>
    partial void OnCameraYawChanged(double value) => ApplyCameraAngles();

    /// <summary>Rotates the camera when the pitch slider moves.</summary>
    /// <param name="value">The new pitch in degrees.</param>
    partial void OnCameraPitchChanged(double value) => ApplyCameraAngles();

    /// <summary>Rotates the camera when the roll slider moves.</summary>
    /// <param name="value">The new roll in degrees.</param>
    partial void OnCameraRollChanged(double value) => ApplyCameraAngles();

    /// <summary>Sets the camera orientation from yaw, pitch and roll.</summary>
    private void ApplyCameraAngles()
    {
        if (_isSyncingCamera)
        {
            return;
        }

        float radians = MathF.PI / 180f;

        Matrix4x4 rotation =
            Matrix4x4.CreateRotationZ((float)CameraRoll * radians)
            * Matrix4x4.CreateRotationX(-(float)CameraPitch * radians)
            * Matrix4x4.CreateRotationY((float)CameraYaw * radians);

        _isSyncingCamera = true;
        try
        {
            CameraOrientation = Quaternion.CreateFromRotationMatrix(rotation);
        }
        finally
        {
            _isSyncingCamera = false;
        }
    }

    /// <summary>
    /// Updates the camera input fields when the camera is zoomed.
    /// </summary>
    /// <param name="value">The new zoom factor.</param>
    partial void OnCameraZoomChanged(double value) => UpdateCameraFields();

    /// <summary>Writes the current camera position, target and up vector into the input fields.</summary>
    private void UpdateCameraFields()
    {
        if (LoadedModel is null || RenderWidth <= 0 || RenderHeight <= 0)
        {
            return;
        }

        Camera camera = Camera.FrameBounds(
            LoadedModel.Bounds,
            RenderWidth,
            RenderHeight,
            CameraOrientation,
            (float)CameraZoom
        );
        Vector3 target = LoadedModel.Bounds.Center;

        _isSyncingCamera = true;
        try
        {
            CameraPosX = Round(camera.Position.X);
            CameraPosY = Round(camera.Position.Y);
            CameraPosZ = Round(camera.Position.Z);
            TargetPosX = Round(target.X);
            TargetPosY = Round(target.Y);
            TargetPosZ = Round(target.Z);
            UpPosX = Round(camera.Up.X);
            UpPosY = Round(camera.Up.Y);
            UpPosZ = Round(camera.Up.Z);
        }
        finally
        {
            _isSyncingCamera = false;
        }
    }

    /// <summary>Rounds a coordinate for display.</summary>
    /// <param name="value">The coordinate to round.</param>
    /// <returns>The coordinate rounded to three decimal places.</returns>
    private static float Round(float value) => MathF.Round(value, 3);

    /// <summary>Calculates yaw, pitch and roll from the camera orientation for the sliders.</summary>
    private void UpdateCameraAngles()
    {
        Matrix4x4 m = Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(CameraOrientation));
        var up = new Vector3(m.M21, m.M22, m.M23);
        var back = new Vector3(m.M31, m.M32, m.M33);

        float pitch = MathF.Asin(Math.Clamp(back.Y, -1f, 1f));
        float yaw = MathF.Atan2(back.X, back.Z);

        Matrix4x4 withoutRoll = Matrix4x4.CreateRotationX(-pitch) * Matrix4x4.CreateRotationY(yaw);
        var rightWithoutRoll = new Vector3(withoutRoll.M11, withoutRoll.M12, withoutRoll.M13);
        var upWithoutRoll = new Vector3(withoutRoll.M21, withoutRoll.M22, withoutRoll.M23);
        float roll = MathF.Atan2(
            -Vector3.Dot(up, rightWithoutRoll),
            Vector3.Dot(up, upWithoutRoll)
        );

        float degrees = 180f / MathF.PI;

        _isSyncingCamera = true;
        try
        {
            CameraYaw = MathF.Round(yaw * degrees, 1);
            CameraPitch = MathF.Round(pitch * degrees, 1);
            CameraRoll = MathF.Round(roll * degrees, 1);
        }
        finally
        {
            _isSyncingCamera = false;
        }
    }

    /// <summary>Logs a failed render operation.</summary>
    /// <param name="exception">The exception that caused the failure.</param>
    [LoggerMessage(Level = LogLevel.Error, Message = "Rendering failed.")]
    private partial void LogRenderFailed(Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "Loading model {path}")]
    private partial void LogLoadingModelPath(string path);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Loaded {path}: {triangleCount} triangles."
    )]
    private partial void LogLoadedModel(string path, int triangleCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "{message}")]
    private partial void LogSimpleMessage(string message);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{warning}")]
    private partial void LogLoadedModelWarning(string warning);

    [LoggerMessage(Level = LogLevel.Error, Message = "{exception}")]
    private partial void LogLoadingModelException(string exception);
}
