// -----------------------------------------------------------------------------
// Author:        Luca Lengl
// AI Assistance: Claude for Information, Bug and Warning; Claude for tile rendering
// -----------------------------------------------------------------------------

using System.Numerics;

namespace Photon.Core.Imaging;

/// <summary>
/// Holds the rendered image as linear RGB color values. The image is divided into
/// <see cref="Tile">tiles</see>, and the buffer tracks which tiles are finished.
/// </summary>
/// <remarks>
/// Tiles are numbered row by row, from the top left to the bottom right. Tiles at the right
/// and bottom edge are smaller if the image size is not a multiple of the tile size.
/// </remarks>
public sealed class FrameBuffer
{
    /// <summary>
    /// The pixel colors in row-major order (index = y * width + x).
    /// </summary>
    private readonly Vector3[] _pixels;

    /// <summary>
    /// One flag per tile: 0 while the tile is being rendered, 1 once it is completed.
    /// </summary>
    private readonly int[] _completedTiles;

    /// <summary>
    /// The number of tiles marked as completed.
    /// </summary>
    private int _completedTileCount;

    /// <summary>
    /// The number of pixels in all tiles marked as completed.
    /// </summary>
    private int _completedPixelCount;

    /// <summary>
    /// Initializes a new frame buffer filled with black, in which every row is one tile.
    /// </summary>
    /// <param name="width">The image width in pixels; must be greater than zero.</param>
    /// <param name="height">The image height in pixels; must be greater than zero.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown if <paramref name="width"/> or <paramref name="height"/> is zero or negative.
    /// </exception>
    /// <exception cref="OverflowException">Thrown if the total number of pixels is too large.</exception>
    public FrameBuffer(int width, int height)
        : this(width, height, width, 1) { }

    /// <summary>
    /// Initializes a new frame buffer filled with black and divided into tiles of the given size.
    /// </summary>
    /// <param name="width">The image width in pixels; must be greater than zero.</param>
    /// <param name="height">The image height in pixels; must be greater than zero.</param>
    /// <param name="tileWidth">
    /// The tile width in pixels; must be greater than zero. Values above <paramref name="width"/>
    /// are reduced to the image width.
    /// </param>
    /// <param name="tileHeight">
    /// The tile height in pixels; must be greater than zero. Values above <paramref name="height"/>
    /// are reduced to the image height.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if any size is zero or negative.</exception>
    /// <exception cref="OverflowException">Thrown if the total number of pixels is too large.</exception>
    public FrameBuffer(int width, int height, int tileWidth, int tileHeight)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tileWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tileHeight);

        Width = width;
        Height = height;
        _pixels = new Vector3[checked(width * height)];

        TileWidth = Math.Min(tileWidth, width);
        TileHeight = Math.Min(tileHeight, height);

        // Rounded-up division written so that it cannot overflow for large images.
        TileColumns = ((width - 1) / TileWidth) + 1;
        TileRows = ((height - 1) / TileHeight) + 1;
        _completedTiles = new int[TileColumns * TileRows];
    }

    /// <summary>
    /// Gets the image width in pixels.
    /// </summary>
    public int Width { get; }

    /// <summary>
    /// Gets the image height in pixels.
    /// </summary>
    public int Height { get; }

    /// <summary>
    /// Gets the width of a full tile in pixels.
    /// </summary>
    public int TileWidth { get; }

    /// <summary>
    /// Gets the height of a full tile in pixels.
    /// </summary>
    public int TileHeight { get; }

    /// <summary>
    /// Gets the number of tiles next to each other in one tile row.
    /// </summary>
    public int TileColumns { get; }

    /// <summary>
    /// Gets the number of tile rows from top to bottom.
    /// </summary>
    public int TileRows { get; }

    /// <summary>
    /// Gets the total number of tiles.
    /// </summary>
    public int TileCount => _completedTiles.Length;

    /// <summary>
    /// Gets the number of tiles that are marked as completed.
    /// </summary>
    public int CompletedTileCount => Volatile.Read(ref _completedTileCount);

    /// <summary>
    /// Gets the share of completed pixels, from 0 (nothing rendered) to 1 (image complete).
    /// </summary>
    /// <remarks>
    /// Counts pixels instead of tiles, because tiles at the edges can be smaller.
    /// </remarks>
    public float Progress => (float)Volatile.Read(ref _completedPixelCount) / _pixels.Length;

    /// <summary>
    /// Gets a value indicating whether all tiles are marked as completed.
    /// </summary>
    public bool IsComplete => CompletedTileCount == TileCount;

    /// <summary>
    /// Gets the area of a tile.
    /// </summary>
    /// <param name="index">The tile number, from 0 to <see cref="TileCount"/> - 1.</param>
    /// <returns>The tile, clipped to the image.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="index"/> is not a tile number.</exception>
    public Tile GetTile(int index)
    {
        ValidateTile(index);

        int x = index % TileColumns * TileWidth;
        int y = index / TileColumns * TileHeight;
        return new Tile(x, y, Math.Min(TileWidth, Width - x), Math.Min(TileHeight, Height - y));
    }

    /// <summary>
    /// Sets the color of a single pixel.
    /// </summary>
    /// <param name="x">The column, from 0 (left) to <see cref="Width"/> - 1.</param>
    /// <param name="y">The row, from 0 (top) to <see cref="Height"/> - 1.</param>
    /// <param name="color">The linear RGB color.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if the coordinates are outside the image.</exception>
    public void SetPixel(int x, int y, Vector3 color)
    {
        _pixels[GetIndex(x, y)] = color;
    }

    /// <summary>
    /// Gets the color of a single pixel.
    /// </summary>
    /// <param name="x">The column, from 0 (left) to <see cref="Width"/> - 1.</param>
    /// <param name="y">The row, from 0 (top) to <see cref="Height"/> - 1.</param>
    /// <returns>The linear RGB color of the pixel.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if the coordinates are outside the image.</exception>
    public Vector3 GetPixel(int x, int y)
    {
        return _pixels[GetIndex(x, y)];
    }

    /// <summary>
    /// Gets all pixels of one row without copying them.
    /// </summary>
    /// <param name="y">The row, from 0 (top) to <see cref="Height"/> - 1.</param>
    /// <returns>The colors of the row from left to right.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="y"/> is outside the image.</exception>
    /// <remarks>Only read rows for which <see cref="IsRowCompleted"/> returns <c>true</c>.</remarks>
    public ReadOnlySpan<Vector3> GetRow(int y)
    {
        ValidateRow(y);
        return _pixels.AsSpan(y * Width, Width);
    }

    /// <summary>
    /// Marks a tile as completed so readers may use its pixels. Marking a tile twice has no
    /// further effect.
    /// </summary>
    /// <param name="index">The tile number, from 0 to <see cref="TileCount"/> - 1.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="index"/> is not a tile number.</exception>
    public void MarkTileCompleted(int index)
    {
        ValidateTile(index);

        // Exchange publishes the pixel writes of this tile before the flag becomes visible
        // and tells us whether the tile was already marked, so the counters stay correct.
        if (Interlocked.Exchange(ref _completedTiles[index], 1) == 0)
        {
            Interlocked.Add(ref _completedPixelCount, GetTile(index).PixelCount);
            Interlocked.Increment(ref _completedTileCount);
        }
    }

    /// <summary>
    /// Determines whether a tile is marked as completed.
    /// </summary>
    /// <param name="index">The tile number, from 0 to <see cref="TileCount"/> - 1.</param>
    /// <returns><c>true</c> if the tile is completed; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="index"/> is not a tile number.</exception>
    public bool IsTileCompleted(int index)
    {
        ValidateTile(index);
        return Volatile.Read(ref _completedTiles[index]) == 1;
    }

    /// <summary>
    /// Determines whether every tile that covers a row is marked as completed.
    /// </summary>
    /// <param name="y">The row, from 0 (top) to <see cref="Height"/> - 1.</param>
    /// <returns><c>true</c> if the whole row is completed; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="y"/> is outside the image.</exception>
    public bool IsRowCompleted(int y)
    {
        ValidateRow(y);

        int firstTile = y / TileHeight * TileColumns;
        for (int index = firstTile; index < firstTile + TileColumns; index++)
        {
            if (Volatile.Read(ref _completedTiles[index]) == 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Converts pixel coordinates into the index of <see cref="_pixels"/>.
    /// </summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The index <c>y * Width + x</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if the coordinates are outside the image.</exception>
    private int GetIndex(int x, int y)
    {
        // Unsigned comparison checks both "< 0" and ">= size" in one step.
        if ((uint)x >= (uint)Width)
        {
            throw new ArgumentOutOfRangeException(nameof(x), x, "Column is outside the image.");
        }

        ValidateRow(y);
        return (y * Width) + x;
    }

    /// <summary>
    /// Ensures that a row index lies inside the image.
    /// </summary>
    /// <param name="y">The row to check.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="y"/> is outside the image.</exception>
    private void ValidateRow(int y)
    {
        if ((uint)y >= (uint)Height)
        {
            throw new ArgumentOutOfRangeException(nameof(y), y, "Row is outside the image.");
        }
    }

    /// <summary>
    /// Ensures that a tile number exists.
    /// </summary>
    /// <param name="index">The tile number to check.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="index"/> is not a tile number.</exception>
    private void ValidateTile(int index)
    {
        if ((uint)index >= (uint)TileCount)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "Tile does not exist.");
        }
    }
}
