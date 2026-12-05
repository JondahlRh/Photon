// -----------------------------------------------------------------------------
// Author:        Luca Lengl
// AI Assistance: Claude for Information, Bugs and Warnings
// -----------------------------------------------------------------------------
using System;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Media.Imaging;
using Photon.App.Imaging;
using Photon.Application.ViewModels;

namespace Photon.App.Views;

/// <summary>
/// Shows one render: the image with all finished rows and the progress.
/// </summary>
public partial class RenderWindow : Window
{
    /// <summary>The control displaying the image.</summary>
    private readonly Image _image;

    /// <summary>The render shown in this window; <c>null</c> only for the XAML loader.</summary>
    private readonly RenderViewModel? _viewModel;

    /// <summary>One flag per row; set for every row that is already shown.</summary>
    private readonly bool[] _copiedRows = [];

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
        _copiedRows = new bool[viewModel.FrameBuffer.Height];
        DataContext = viewModel;
        _image.Source = FrameBufferBitmap.CreateEmpty(viewModel.FrameBuffer);

        viewModel.FrameUpdated += ViewModelFrameUpdated;
        ViewModelFrameUpdated(viewModel, EventArgs.Empty);
    }

    /// <inheritdoc/>
    protected override void OnClosed(EventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.FrameUpdated -= ViewModelFrameUpdated;
        }

        var bitmap = _image.Source as WriteableBitmap;
        _image.Source = null;
        bitmap?.Dispose();

        base.OnClosed(e);
    }

    /// <summary>
    /// Copies newly finished rows into the displayed bitmap.
    /// </summary>
    /// <param name="sender">The view model reporting the update.</param>
    /// <param name="e">Empty event arguments.</param>
    private void ViewModelFrameUpdated(object? sender, EventArgs e)
    {
        if (_viewModel is null || _image.Source is not WriteableBitmap bitmap)
        {
            return;
        }

        if (FrameBufferBitmap.CopyCompletedRows(bitmap, _viewModel.FrameBuffer, _copiedRows) > 0)
        {
            // The bitmap changed in place, so the image has to be drawn again.
            _image.InvalidateVisual();
        }
    }
}
