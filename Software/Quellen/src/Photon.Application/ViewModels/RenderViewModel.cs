// -----------------------------------------------------------------------------
// Author:        Luca Lengl, XISander, Florian Hipp
// AI Assistance: Claude for Information, Bug and Warning, elapsed time and window lifetime
// -----------------------------------------------------------------------------

using System.Diagnostics;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Photon.Application.Services;
using Photon.Core.Imaging;
using Photon.Core.Rendering;
using Photon.Core.Scenes;

namespace Photon.Application.ViewModels;

/// <summary>
/// Provides data for the window of one render. Reads the progress, the elapsed time and the
/// finished tiles of its <see cref="RenderJob"/> in a fixed interval while the render runs.
/// </summary>
/// <remarks>
/// The window that shows the render owns it and disposes it when it closes.
/// </remarks>
public sealed partial class RenderViewModel : ObservableObject, IDisposable
{
    /// <summary>Renders the image.</summary>
    private readonly IRenderer _renderer;

    /// <summary>The share of finished pixels in percent, from 0 to 100.</summary>
    [ObservableProperty]
    private double _progressPercent;

    /// <summary>A short description of the current state.</summary>
    [ObservableProperty]
    private string _statusText = "Waiting...";

    /// <summary>Whether the render is still running.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CancelCommand))]
    private bool _isRunning;

    /// <summary>Saves the finished image as PNG; <c>null</c> if saving is unavailable.</summary>
    private readonly IImageExporter? _imageExporter;

    /// <summary>Whether the render finished, so the image can be saved.</summary>
    [ObservableProperty]
    private bool _isFinished;

    /// <summary>The time the render has been running so far.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ElapsedText))]
    private TimeSpan _elapsed;

    /// <summary>Measures the time from the start to the end of the render.</summary>
    private readonly Stopwatch _stopwatch = new();

    /// <summary>Whether <see cref="Dispose"/> was called.</summary>
    private bool _isDisposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="RenderViewModel"/> class with a new render job.
    /// </summary>
    /// <param name="scene">The immutable scene to render.</param>
    /// <param name="settings">The immutable render settings.</param>
    /// <param name="renderer">The rendering method.</param>
    /// <param name="imageExporter">Saves the finished image as PNG; optional.</param>
    /// <exception cref="ArgumentNullException">Thrown if an argument is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown if the camera width or height is zero or negative.
    /// </exception>
    /// <exception cref="OverflowException">Thrown if the image has too many pixels.</exception>
    public RenderViewModel(
        Scene scene,
        RenderSettings settings,
        IRenderer renderer,
        IImageExporter? imageExporter = null
    )
    {
        ArgumentNullException.ThrowIfNull(renderer);

        Job = new RenderJob(scene, settings);
        _renderer = renderer;
        _imageExporter = imageExporter;
    }

    /// <summary>
    /// Raised on the thread that called <see cref="RunAsync"/> whenever new tiles may be finished.
    /// </summary>
    public event EventHandler? FrameUpdated;

    /// <summary>Raised when the user wants to edit the scene of this render again.</summary>
    public event EventHandler? EditSceneRequested;

    /// <summary>Raised when the window of this render should close.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>
    /// Gets the interval in which progress and finished tiles are read.
    /// </summary>
    public static TimeSpan RefreshInterval { get; } = TimeSpan.FromMilliseconds(100);

    /// <summary>
    /// Gets the render job shown by this view model.
    /// </summary>
    public RenderJob Job { get; }

    /// <summary>
    /// Gets the buffer that receives the image; only completed tiles may be read.
    /// </summary>
    public FrameBuffer FrameBuffer => Job.FrameBuffer;

    /// <summary>
    /// Gets the elapsed time for display, as minutes, seconds and tenths of a second, or as
    /// hours, minutes and seconds for long renders.
    /// </summary>
    public string ElapsedText =>
        Elapsed.TotalHours >= 1
            ? Elapsed.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture)
            : Elapsed.ToString(@"mm\:ss\.f", CultureInfo.InvariantCulture);

    /// <summary>
    /// Runs the render job and updates the progress every <see cref="RefreshInterval"/>.
    /// </summary>
    /// <returns>The key figures of the finished render.</returns>
    /// <exception cref="InvalidOperationException">Thrown if the render was already started.</exception>
    /// <exception cref="OperationCanceledException">Thrown if the render was cancelled.</exception>
    public async Task<RenderStatistics> RunAsync()
    {
        IsRunning = true;
        StatusText = "Rendering...";
        _stopwatch.Start();
        Task<RenderStatistics> renderTask = Job.RunAsync(_renderer);

        try
        {
            using (var timer = new PeriodicTimer(RefreshInterval))
            {
                // Wake up on every tick and once more as soon as the render ends.
                while (
                    await Task.WhenAny(renderTask, timer.WaitForNextTickAsync().AsTask())
                    != renderTask
                )
                {
                    Refresh();
                }
            }

            RenderStatistics statistics = await renderTask;
            StatusText = "Render finished.";
            IsFinished = true;
            return statistics;
        }
        catch (OperationCanceledException)
        {
            StatusText = "Render cancelled.";
            throw;
        }
        catch
        {
            StatusText = "Render failed.";
            throw;
        }
        finally
        {
            _stopwatch.Stop();
            IsRunning = false;
            Refresh();

            // The window was closed while the render was running.
            if (_isDisposed)
            {
                Job.Dispose();
            }
        }
    }

    /// <summary>
    /// Saves the finished image as PNG.
    /// </summary>
    /// <param name="path">The target file path.</param>
    /// <returns>A task that finishes when the file is saved.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown if no exporter is available or the render did not finish.
    /// </exception>
    public async Task SavePngAsync(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (_imageExporter is null)
        {
            throw new InvalidOperationException("No image exporter available.");
        }

        if (Job.Status != RenderJobStatus.Completed)
        {
            throw new InvalidOperationException("Only a finished render can be saved.");
        }

        StatusText = "Saving PNG...";
        await _imageExporter.ExportPngAsync(FrameBuffer, path);
        StatusText = $"Saved {Path.GetFileName(path)}.";
    }

    /// <summary>
    /// Releases the render job. A running render is cancelled first and its job is released as
    /// soon as the render has stopped.
    /// </summary>
    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;

        if (IsRunning)
        {
            Job.Cancel();
            return;
        }

        Job.Dispose();
    }

    /// <summary>
    /// Reads the progress and the elapsed time and tells the view to show new tiles.
    /// </summary>
    private void Refresh()
    {
        ProgressPercent = FrameBuffer.Progress * 100d;
        Elapsed = _stopwatch.Elapsed;
        FrameUpdated?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Requests the cancellation of the running render. The job then gets the status
    /// <see cref="RenderJobStatus.Cancelled"/>.
    /// </summary>
    [RelayCommand(CanExecute = nameof(IsRunning))]
    private void Cancel()
    {
        StatusText = "Cancelling...";
        Job.Cancel();
    }

    /// <summary>Asks the main window to load the scene of this render again.</summary>
    [RelayCommand]
    private void EditScene() => EditSceneRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Cancels a running render and asks the window to close.</summary>
    [RelayCommand]
    private void Exit()
    {
        if (IsRunning)
        {
            Job.Cancel();
        }

        CloseRequested?.Invoke(this, EventArgs.Empty);
    }
}
