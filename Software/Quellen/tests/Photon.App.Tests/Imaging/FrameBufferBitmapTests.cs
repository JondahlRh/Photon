// -----------------------------------------------------------------------------
// Author:        ChatGPT Codex, Luca Lengl, XISander
// AI Assistance: ChatGPT Codex for bitmap conversion regression tests; Claude for Information, Bugs, Warnings and tile tests
// -----------------------------------------------------------------------------

using System.Numerics;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Photon.App.Imaging;
using Photon.Core.Imaging;

namespace Photon.App.Tests.Imaging;

public sealed class FrameBufferBitmapTests : IClassFixture<AvaloniaFixture>
{
    [Fact]
    public void NullBufferIsRejected()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => FrameBufferBitmap.Create(null!));

        Assert.Equal("buffer", exception.ParamName);
    }

    [Fact]
    public void PartlyRenderedBufferIsRejected()
    {
        var buffer = new FrameBuffer(3, 2, 3, 1);
        buffer.MarkTileCompleted(0);

        var exception = Assert.Throws<ArgumentException>(() => FrameBufferBitmap.Create(buffer));

        Assert.Equal("buffer", exception.ParamName);
    }

    [Fact]
    public void BitmapPreservesPixelOrderAcrossNonSquareRows()
    {
        var buffer = new FrameBuffer(3, 2, 3, 1);
        buffer.SetPixel(0, 0, Vector3.UnitX);
        buffer.SetPixel(1, 0, Vector3.UnitY);
        buffer.SetPixel(2, 0, Vector3.UnitZ);
        buffer.SetPixel(0, 1, Vector3.One);
        buffer.SetPixel(1, 1, Vector3.Zero);
        buffer.SetPixel(2, 1, new Vector3(1f, 1f, 0f));
        buffer.MarkTileCompleted(0);
        buffer.MarkTileCompleted(1);

        using var bitmap = FrameBufferBitmap.Create(buffer);

        Assert.Equal(new PixelSize(3, 2), bitmap.PixelSize);
        Assert.Equal(PixelFormat.Bgra8888, bitmap.Format);
        Assert.Equal(AlphaFormat.Opaque, bitmap.AlphaFormat);
        Assert.Equal(
            new byte[] { 0, 0, 255, 255, 0, 255, 0, 255, 255, 0, 0, 255 },
            ReadRow(bitmap, 0)
        );
        Assert.Equal(
            new byte[] { 255, 255, 255, 255, 0, 0, 0, 255, 0, 255, 255, 255 },
            ReadRow(bitmap, 1)
        );
    }

    [Fact]
    public void EmptyBitmapIsOpaqueBlack()
    {
        var buffer = new FrameBuffer(2, 1);

        using var bitmap = FrameBufferBitmap.CreateEmpty(buffer);

        Assert.Equal(new PixelSize(2, 1), bitmap.PixelSize);
        Assert.Equal(new byte[] { 0, 0, 0, 255, 0, 0, 0, 255 }, ReadRow(bitmap, 0));
    }

    [Fact]
    public void OnlyNewlyCompletedRowsAreCopied()
    {
        var buffer = new FrameBuffer(1, 2, 1, 1);
        buffer.SetPixel(0, 0, Vector3.One);
        buffer.SetPixel(0, 1, Vector3.One);
        buffer.MarkTileCompleted(0);
        var copiedTiles = new bool[2];
        using var bitmap = FrameBufferBitmap.CreateEmpty(buffer);

        int firstCopy = FrameBufferBitmap.CopyCompletedTiles(bitmap, buffer, copiedTiles);

        Assert.Equal(1, firstCopy);
        Assert.Equal(new byte[] { 255, 255, 255, 255 }, ReadRow(bitmap, 0));
        Assert.Equal(new byte[] { 0, 0, 0, 255 }, ReadRow(bitmap, 1));

        buffer.MarkTileCompleted(1);
        int secondCopy = FrameBufferBitmap.CopyCompletedTiles(bitmap, buffer, copiedTiles);
        int thirdCopy = FrameBufferBitmap.CopyCompletedTiles(bitmap, buffer, copiedTiles);

        Assert.Equal(1, secondCopy);
        Assert.Equal(0, thirdCopy);
        Assert.Equal(new byte[] { 255, 255, 255, 255 }, ReadRow(bitmap, 1));
    }

    [Fact]
    public void CompletedTileIsCopiedOnlyIntoItsArea()
    {
        // 3 x 2 pixels in 2 x 2 tiles: tile 0 covers columns 0-1, tile 1 covers column 2.
        var buffer = new FrameBuffer(3, 2, 2, 2);
        for (int y = 0; y < 2; y++)
        {
            for (int x = 0; x < 3; x++)
            {
                buffer.SetPixel(x, y, Vector3.One);
            }
        }

        var copiedTiles = new bool[2];
        using var bitmap = FrameBufferBitmap.CreateEmpty(buffer);
        buffer.MarkTileCompleted(1);

        int firstCopy = FrameBufferBitmap.CopyCompletedTiles(bitmap, buffer, copiedTiles);

        Assert.Equal(1, firstCopy);
        Assert.False(copiedTiles[0]);
        Assert.True(copiedTiles[1]);
        byte[] onlyRightPixel = [0, 0, 0, 255, 0, 0, 0, 255, 255, 255, 255, 255];
        Assert.Equal(onlyRightPixel, ReadRow(bitmap, 0));
        Assert.Equal(onlyRightPixel, ReadRow(bitmap, 1));

        buffer.MarkTileCompleted(0);
        int secondCopy = FrameBufferBitmap.CopyCompletedTiles(bitmap, buffer, copiedTiles);

        Assert.Equal(1, secondCopy);
        byte[] allWhite = [255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255];
        Assert.Equal(allWhite, ReadRow(bitmap, 0));
        Assert.Equal(allWhite, ReadRow(bitmap, 1));
    }

    [Fact]
    public void TileFlagsMustMatchTileCount()
    {
        var buffer = new FrameBuffer(2, 2);
        using var bitmap = FrameBufferBitmap.CreateEmpty(buffer);

        var exception = Assert.Throws<ArgumentException>(() =>
            FrameBufferBitmap.CopyCompletedTiles(bitmap, buffer, new bool[buffer.TileCount + 1])
        );

        Assert.Equal("copiedTiles", exception.ParamName);
    }

    [Fact]
    public void BitmapMustMatchBufferSize()
    {
        var buffer = new FrameBuffer(2, 2);
        using var bitmap = FrameBufferBitmap.CreateEmpty(new FrameBuffer(3, 2));

        var exception = Assert.Throws<ArgumentException>(() =>
            FrameBufferBitmap.CopyCompletedTiles(bitmap, buffer, new bool[buffer.TileCount])
        );

        Assert.Equal("bitmap", exception.ParamName);
    }

    [Theory]
    [InlineData(-1f, 0)]
    [InlineData(0f, 0)]
    [InlineData(0.001f, 3)]
    [InlineData(0.0031308f, 10)]
    [InlineData(0.18f, 118)]
    [InlineData(0.5f, 188)]
    [InlineData(1f, 255)]
    [InlineData(2f, 255)]
    public void LinearColorsAreEncodedAsSrgbAndClamped(float linear, int expected)
    {
        var buffer = new FrameBuffer(1, 1);
        buffer.SetPixel(0, 0, new Vector3(linear));
        buffer.MarkTileCompleted(0);

        using var bitmap = FrameBufferBitmap.Create(buffer);

        byte channel = (byte)expected;
        Assert.Equal(new byte[] { channel, channel, channel, 255 }, ReadRow(bitmap, 0));
    }

    private static byte[] ReadRow(WriteableBitmap bitmap, int y)
    {
        using var frame = bitmap.Lock();
        byte[] row = new byte[bitmap.PixelSize.Width * 4];
        Marshal.Copy(IntPtr.Add(frame.Address, y * frame.RowBytes), row, 0, row.Length);
        return row;
    }
}
