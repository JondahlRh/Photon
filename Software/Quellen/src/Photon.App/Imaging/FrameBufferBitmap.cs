// -----------------------------------------------------------------------------
// Author:        BrackyDayn, Luca Lengl, inspiration from https://github.com/AvaloniaUI/Avalonia/blob/main/samples/RenderDemo/Pages/WriteableBitmapPage.cs
// AI Assistance: ChatGPT Codex for bitmap conversion and tests; Claude for Information, Bugs and Warnings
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
                WriteRow(destination, buffer.GetRow(y), row, y);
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
                CopyRow(destination, row, y);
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
    /// Copies the rows that were completed since the last call into the bitmap.
    /// </summary>
    /// <param name="bitmap">The bitmap created with <see cref="CreateEmpty"/>.</param>
    /// <param name="buffer">The render buffer, which may still be incomplete.</param>
    /// <param name="copiedRows">One flag per row; set for every row that is already copied.</param>
    /// <returns>The number of newly copied rows.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown if the bitmap or the row flags do not match the buffer size.
    /// </exception>
    public static int CopyCompletedRows(
        WriteableBitmap bitmap,
        FrameBuffer buffer,
        bool[] copiedRows
    )
    {
        ArgumentNullException.ThrowIfNull(bitmap);
        ArgumentNullException.ThrowIfNull(buffer);
        ArgumentNullException.ThrowIfNull(copiedRows);

        if (bitmap.PixelSize != new PixelSize(buffer.Width, buffer.Height))
        {
            throw new ArgumentException("The bitmap must match the buffer size.", nameof(bitmap));
        }

        if (copiedRows.Length != buffer.Height)
        {
            throw new ArgumentException(
                "There must be one flag per buffer row.",
                nameof(copiedRows)
            );
        }

        byte[] row = new byte[checked(buffer.Width * 4)];
        int copiedCount = 0;

        using var destination = bitmap.Lock();

        for (int y = 0; y < buffer.Height; y++)
        {
            if (copiedRows[y] || !buffer.IsRowCompleted(y))
            {
                continue;
            }

            WriteRow(destination, buffer.GetRow(y), row, y);
            copiedRows[y] = true;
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
    /// Converts one row of linear colors to sRGB bytes and writes it into a locked bitmap.
    /// </summary>
    /// <param name="destination">The locked bitmap.</param>
    /// <param name="source">The linear colors of the row.</param>
    /// <param name="row">A reusable buffer with four bytes per pixel.</param>
    /// <param name="y">The row to write.</param>
    private static void WriteRow(
        ILockedFramebuffer destination,
        ReadOnlySpan<System.Numerics.Vector3> source,
        byte[] row,
        int y
    )
    {
        for (int x = 0; x < source.Length; x++)
        {
            var color = source[x];
            int offset = x * 4;

            row[offset] = SrgbConverter.ToByte(color.Z);
            row[offset + 1] = SrgbConverter.ToByte(color.Y);
            row[offset + 2] = SrgbConverter.ToByte(color.X);
            row[offset + 3] = 255;
        }

        CopyRow(destination, row, y);
    }

    /// <summary>
    /// Copies prepared BGRA bytes into one row of a locked bitmap.
    /// </summary>
    /// <param name="destination">The locked bitmap.</param>
    /// <param name="row">The BGRA bytes of the row.</param>
    /// <param name="y">The row to write.</param>
    private static void CopyRow(ILockedFramebuffer destination, byte[] row, int y)
    {
        Marshal.Copy(
            row,
            0,
            IntPtr.Add(destination.Address, checked(y * destination.RowBytes)),
            row.Length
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
