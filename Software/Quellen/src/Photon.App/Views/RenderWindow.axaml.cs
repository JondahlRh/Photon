// -----------------------------------------------------------------------------
// Author:        Luca Lengl, XISander, Florian Hipp
// AI Assistance: Claude for Information, Bugs, Warnings, tile display and window lifetime
// -----------------------------------------------------------------------------
using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Photon.App.Imaging;
using Photon.Application.ViewModels;

namespace Photon.App.Views;

/// <summary>
/// Shows one render: the image with all finished tiles, the progress and the elapsed time.
/// </summary>
public partial class RenderWindow : Window
{
    /// <summary>The control displaying the image.</summary>
    private readonly Image _image;

    /// <summary>The render shown in this window; <c>null</c> only for the XAML loader.</summary>
    private readonly RenderViewModel? _viewModel;

    /// <summary>One flag per tile; set for every tile that is already shown.</summary>
    private readonly bool[] _copiedTiles = [];

    /// <summary>
    /// Initializes a new, empty render window. Needed by the XAML loader.
    /// </summary>
    public RenderWindow()
    {
        AvaloniaXamlLoader.Load(this);

        _image =
            this.FindControl<Image>("RenderImage")
            ?? throw new InvalidOperationException("The render image was not found.");
    }

    /// <summary>
    /// Initializes a new render window that shows a render while it runs.
    /// </summary>
    /// <param name="viewModel">The render to show.</param>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="viewModel"/> is null.</exception>
    public RenderWindow(RenderViewModel viewModel)
        : this()
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _viewModel = viewModel;
        _copiedTiles = new bool[viewModel.FrameBuffer.TileCount];
        DataContext = viewModel;
        _image.Source = FrameBufferBitmap.CreateEmpty(viewModel.FrameBuffer);

        viewModel.FrameUpdated += ViewModelFrameUpdated;
        viewModel.CloseRequested += ViewModelCloseRequested;
        ViewModelFrameUpdated(viewModel, EventArgs.Empty);
    }

    /// <inheritdoc/>
    protected override void OnClosed(EventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.FrameUpdated -= ViewModelFrameUpdated;
            _viewModel.CloseRequested -= ViewModelCloseRequested;

            // The window owns the render. Closing it, also with its close button, stops a
            // running render and releases the render job.
            _viewModel.Dispose();
        }

        var bitmap = _image.Source as WriteableBitmap;
        _image.Source = null;
        bitmap?.Dispose();

        base.OnClosed(e);
    }

    /// <summary>
    /// Copies newly finished tiles into the displayed bitmap.
    /// </summary>
    /// <param name="sender">The view model reporting the update.</param>
    /// <param name="e">Empty event arguments.</param>
    private void ViewModelFrameUpdated(object? sender, EventArgs e)
    {
        if (_viewModel is null || _image.Source is not WriteableBitmap bitmap)
        {
            return;
        }

        if (FrameBufferBitmap.CopyCompletedTiles(bitmap, _viewModel.FrameBuffer, _copiedTiles) > 0)
        {
            // The bitmap changed in place, so the image has to be drawn again.
            _image.InvalidateVisual();
        }
    }

    /// <summary>
    /// Closes the window when the view model asks for it.
    /// </summary>
    /// <param name="sender">The view model.</param>
    /// <param name="e">Empty event arguments.</param>
    private void ViewModelCloseRequested(object? sender, EventArgs e) => Close();

    /// <summary>
    /// Opens a save dialog and saves the render result as PNG
    /// </summary>
    /// <param name="sender">The save button.</param>
    /// <param name="e">The button click event arguments.</param>
    private async void SavePngClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button button || _viewModel is not RenderViewModel viewModel)
        {
            return;
        }

        button.IsEnabled = false;

        try
        {
            if (!StorageProvider.CanSave)
            {
                throw new NotSupportedException("Saving files is unavailable on this platform.");
            }

            FilePickerSaveOptions options = new FilePickerSaveOptions
            {
                Title = "Save render result as PNG",
                SuggestedFileName = "render.png",
                DefaultExtension = "png",
                FileTypeChoices = new FilePickerFileType[]
                {
                    new FilePickerFileType("PNG image") { Patterns = new string[] { "*.png" } },
                },
            };

            IStorageFile? file = await StorageProvider.SaveFilePickerAsync(options);

            if (file is null)
            {
                return; // user cancelled
            }

            using (file)
            {
                string? path = file.TryGetLocalPath();

                if (path is null)
                {
                    throw new NotSupportedException("Please select a location on your computer.");
                }

                if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                {
                    path += ".png";
                }

                await viewModel.SavePngAsync(path);
            }
        }
        catch (Exception exception)
            when (exception
                    is IOException
                        or UnauthorizedAccessException
                        or NotSupportedException
                        or InvalidOperationException
                        or ArgumentException
            )
        {
            viewModel.StatusText = $"Save failed: {exception.Message}";
        }
        finally
        {
            button.IsEnabled = true;
        }
    }
}
