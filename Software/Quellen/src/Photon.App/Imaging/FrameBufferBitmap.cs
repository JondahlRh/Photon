// -----------------------------------------------------------------------------
// Author:        BrackyDayn, Luca Lengl, XISander, inspiration from https://github.com/AvaloniaUI/Avalonia/blob/main/samples/RenderDemo/Pages/WriteableBitmapPage.cs
// AI Assistance: ChatGPT Codex for bitmap conversion and tests; Claude for Information, Bugs, Warnings and tile copying
// -----------------------------------------------------------------------------
using System;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Photon.Core.Imaging;

namespace Photon.App.Imaging;

/// <summary>
/// Converts render buffers into displayable images.
/// </summary>
internal static class FrameBufferBitmap
{
    /// <summary>
    /// Creates a bitmap from a completed render buffer.
    /// </summary>
    /// <param name="buffer">The completed render buffer.</param>
    /// <returns>A bitmap that the caller must dispose when no longer needed.</returns>
    public static WriteableBitmap Create(FrameBuffer buffer)
    {
        ArgumentNullException.ThrowIfNull(buffer);

        if (!buffer.IsComplete)
        {
            throw new ArgumentException("The render buffer must be complete.", nameof(buffer));
        }

        var bitmap = CreateBitmap(buffer);

        try
        {
            byte[] row = new byte[checked(buffer.Width * 4)];
            using var destination = bitmap.Lock();

            for (int y = 0; y < buffer.Height; y++)
            {
                WritePixels(destination, buffer.GetRow(y), row, 0, y);
            }

            return bitmap;
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Creates an opaque black bitmap in the size of a render buffer, for showing a render
    /// while it runs.
    /// </summary>
    /// <param name="buffer">The render buffer, which may still be incomplete.</param>
    /// <returns>A bitmap that the caller must dispose when no longer needed.</returns>
    public static WriteableBitmap CreateEmpty(FrameBuffer buffer)
    {
        ArgumentNullException.ThrowIfNull(buffer);

        var bitmap = CreateBitmap(buffer);

        try
        {
            // New bitmaps are not guaranteed to be cleared, so start with opaque black.
            byte[] row = new byte[checked(buffer.Width * 4)];
            for (int offset = 3; offset < row.Length; offset += 4)
            {
                row[offset] = 255;
            }

            using var destination = bitmap.Lock();

            for (int y = 0; y < buffer.Height; y++)
            {
                CopyBytes(destination, row, row.Length, 0, y);
            }

            return bitmap;
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Copies the tiles that were completed since the last call into the bitmap.
    /// </summary>
    /// <param name="bitmap">The bitmap created with <see cref="CreateEmpty"/>.</param>
    /// <param name="buffer">The render buffer, which may still be incomplete.</param>
    /// <param name="copiedTiles">One flag per tile; set for every tile that is already copied.</param>
    /// <returns>The number of newly copied tiles.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown if the bitmap does not match the buffer size or there is not one flag per tile.
    /// </exception>
    public static int CopyCompletedTiles(
        WriteableBitmap bitmap,
        FrameBuffer buffer,
        bool[] copiedTiles
    )
    {
        ArgumentNullException.ThrowIfNull(bitmap);
        ArgumentNullException.ThrowIfNull(buffer);
        ArgumentNullException.ThrowIfNull(copiedTiles);

        if (bitmap.PixelSize != new PixelSize(buffer.Width, buffer.Height))
        {
            throw new ArgumentException("The bitmap must match the buffer size.", nameof(bitmap));
        }

        if (copiedTiles.Length != buffer.TileCount)
        {
            throw new ArgumentException(
                "There must be one flag per buffer tile.",
                nameof(copiedTiles)
            );
        }

        byte[] row = new byte[checked(buffer.TileWidth * 4)];
        int copiedCount = 0;

        using var destination = bitmap.Lock();

        for (int index = 0; index < buffer.TileCount; index++)
        {
            if (copiedTiles[index] || !buffer.IsTileCompleted(index))
            {
                continue;
            }

            Tile tile = buffer.GetTile(index);
            for (int y = tile.Y; y < tile.Y + tile.Height; y++)
            {
                var source = buffer.GetRow(y).Slice(tile.X, tile.Width);
                WritePixels(destination, source, row, tile.X, y);
            }

            copiedTiles[index] = true;
            copiedCount++;
        }

        return copiedCount;
    }

    /// <summary>
    /// Creates an empty bitmap in the size and pixel format used for render results.
    /// </summary>
    /// <param name="buffer">The render buffer that sets the size.</param>
    /// <returns>A bitmap that the caller must dispose when no longer needed.</returns>
    private static WriteableBitmap CreateBitmap(FrameBuffer buffer)
    {
        return new WriteableBitmap(
            new PixelSize(buffer.Width, buffer.Height),
            new Vector(96, 96),
            PixelFormat.Bgra8888,
            AlphaFormat.Opaque
        );
    }

    /// <summary>
    /// Converts horizontally adjacent linear colors to sRGB bytes and writes them into a locked
    /// bitmap.
    /// </summary>
    /// <param name="destination">The locked bitmap.</param>
    /// <param name="source">The linear colors, from left to right.</param>
    /// <param name="row">A reusable buffer with at least four bytes per source pixel.</param>
    /// <param name="x">The column of the first pixel.</param>
    /// <param name="y">The row to write.</param>
    private static void WritePixels(
        ILockedFramebuffer destination,
        ReadOnlySpan<System.Numerics.Vector3> source,
        byte[] row,
        int x,
        int y
    )
    {
        for (int i = 0; i < source.Length; i++)
        {
            var color = source[i];
            int offset = i * 4;

            row[offset] = SrgbConverter.ToByte(color.Z);
            row[offset + 1] = SrgbConverter.ToByte(color.Y);
            row[offset + 2] = SrgbConverter.ToByte(color.X);
            row[offset + 3] = 255;
        }

        CopyBytes(destination, row, source.Length * 4, x, y);
    }

    /// <summary>
    /// Copies prepared BGRA bytes into part of one row of a locked bitmap.
    /// </summary>
    /// <param name="destination">The locked bitmap.</param>
    /// <param name="bytes">The BGRA bytes to copy.</param>
    /// <param name="length">The number of bytes to copy from the start of <paramref name="bytes"/>.</param>
    /// <param name="x">The column of the first pixel.</param>
    /// <param name="y">The row to write.</param>
    private static void CopyBytes(
        ILockedFramebuffer destination,
        byte[] bytes,
        int length,
        int x,
        int y
    )
    {
        Marshal.Copy(
            bytes,
            0,
            IntPtr.Add(destination.Address, checked((y * destination.RowBytes) + (x * 4))),
            length
        );
    }

    /// <summary>
    /// Converts a linear colour channel into an sRGB byte.
    /// </summary>
    /// <param name="linear">The linear colour channel.</param>
    /// <returns>The display channel from 0 to 255.</returns>
    private static byte ToSrgbByte(float linear)
    {
        float value = Math.Clamp(linear, 0f, 1f);

        float srgb =
            value <= 0.0031308f ? value * 12.92f : (1.055f * MathF.Pow(value, 1f / 2.4f)) - 0.055f;

        return (byte)MathF.Round(srgb * 255f);
    }
}
