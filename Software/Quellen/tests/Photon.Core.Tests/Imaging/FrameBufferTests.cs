// -----------------------------------------------------------------------------
// Author:        Luca Lengl
// AI Assistance: Claude for Information, Bug and Warning; Claude for tile tests
// -----------------------------------------------------------------------------

using System.Numerics;
using Photon.Core.Imaging;
using Photon.Core.Mathematics;

namespace Photon.Core.Tests.Imaging;

public sealed class FrameBufferTests
{
    [Fact]
    public void ConstructorSetsSizeAndStartsBlack()
    {
        var buffer = new FrameBuffer(4, 3);

        Assert.Equal(4, buffer.Width);
        Assert.Equal(3, buffer.Height);
        Assert.Equal(Vector3.Zero, buffer.GetPixel(0, 0));
        Assert.Equal(Vector3.Zero, buffer.GetPixel(3, 2));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, 1)]
    [InlineData(1, -1)]
    public void ConstructorRejectsInvalidSize(int width, int height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FrameBuffer(width, height));
    }

    [Fact]
    public void SetPixelStoresColor()
    {
        var buffer = new FrameBuffer(4, 3);
        var color = new Vector3(0.25f, 0.5f, 1.5f);

        buffer.SetPixel(2, 1, color);

        Assert.Equal(color, buffer.GetPixel(2, 1));
        Assert.Equal(Vector3.Zero, buffer.GetPixel(1, 2));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(4, 0)]
    [InlineData(0, -1)]
    [InlineData(0, 3)]
    public void PixelAccessOutsideImageThrows(int x, int y)
    {
        var buffer = new FrameBuffer(4, 3);

        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.SetPixel(x, y, Vector3.One));
        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.GetPixel(x, y));
    }

    [Fact]
    public void GetRowReturnsPixelsLeftToRight()
    {
        var buffer = new FrameBuffer(3, 2);
        buffer.SetPixel(0, 1, Vector3.UnitX);
        buffer.SetPixel(1, 1, Vector3.UnitY);
        buffer.SetPixel(2, 1, Vector3.UnitZ);

        var row = buffer.GetRow(1).ToArray();

        Assert.Equal(new[] { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ }, row);
    }

    [Fact]
    public void NewBufferHasNoCompletedTiles()
    {
        var buffer = new FrameBuffer(2, 4);

        Assert.Equal(0, buffer.CompletedTileCount);
        Assert.True(FloatComparison.NearlyEqual(0f, buffer.Progress));
        Assert.False(buffer.IsComplete);
        Assert.False(buffer.IsTileCompleted(0));
        Assert.False(buffer.IsRowCompleted(0));
    }

    [Fact]
    public void DefaultTilesAreRows()
    {
        var buffer = new FrameBuffer(5, 3);

        Assert.Equal(5, buffer.TileWidth);
        Assert.Equal(1, buffer.TileHeight);
        Assert.Equal(3, buffer.TileCount);
        Assert.Equal(new Tile(0, 2, 5, 1), buffer.GetTile(2));
    }

    [Fact]
    public void TilesAtTheEdgesAreClipped()
    {
        // 10 x 7 pixels in 4 x 4 tiles: 3 columns and 2 rows of tiles.
        var buffer = new FrameBuffer(10, 7, 4, 4);

        Assert.Equal(3, buffer.TileColumns);
        Assert.Equal(2, buffer.TileRows);
        Assert.Equal(6, buffer.TileCount);
        Assert.Equal(new Tile(0, 0, 4, 4), buffer.GetTile(0));
        Assert.Equal(new Tile(8, 0, 2, 4), buffer.GetTile(2));
        Assert.Equal(new Tile(4, 4, 4, 3), buffer.GetTile(4));
        Assert.Equal(new Tile(8, 4, 2, 3), buffer.GetTile(5));
    }

    [Fact]
    public void TilesCoverEveryPixelExactlyOnce()
    {
        var buffer = new FrameBuffer(37, 23, 16, 8);
        var covered = new int[37, 23];

        for (int index = 0; index < buffer.TileCount; index++)
        {
            Tile tile = buffer.GetTile(index);
            for (int y = tile.Y; y < tile.Y + tile.Height; y++)
            {
                for (int x = tile.X; x < tile.X + tile.Width; x++)
                {
                    covered[x, y]++;
                }
            }
        }

        Assert.All(covered.Cast<int>(), count => Assert.Equal(1, count));
    }

    [Fact]
    public void TileLargerThanImageIsReduced()
    {
        var buffer = new FrameBuffer(3, 2, 64, 64);

        Assert.Equal(3, buffer.TileWidth);
        Assert.Equal(2, buffer.TileHeight);
        Assert.Equal(1, buffer.TileCount);
        Assert.Equal(new Tile(0, 0, 3, 2), buffer.GetTile(0));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, 1)]
    [InlineData(1, -1)]
    public void ConstructorRejectsInvalidTileSize(int tileWidth, int tileHeight)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new FrameBuffer(4, 4, tileWidth, tileHeight)
        );
    }

    [Fact]
    public void MarkTileCompletedUpdatesProgressByPixels()
    {
        // 6 x 4 pixels in 4 x 4 tiles: one tile with 16 pixels and one with 8 pixels.
        var buffer = new FrameBuffer(6, 4, 4, 4);

        buffer.MarkTileCompleted(1);

        Assert.True(buffer.IsTileCompleted(1));
        Assert.False(buffer.IsTileCompleted(0));
        Assert.Equal(1, buffer.CompletedTileCount);
        Assert.True(FloatComparison.NearlyEqual(8f / 24f, buffer.Progress));
        Assert.False(buffer.IsComplete);

        buffer.MarkTileCompleted(0);

        Assert.True(FloatComparison.NearlyEqual(1f, buffer.Progress));
        Assert.True(buffer.IsComplete);
    }

    [Fact]
    public void RowIsCompletedWhenAllItsTilesAreCompleted()
    {
        // 4 x 4 pixels in 2 x 2 tiles: tiles 0 and 1 cover rows 0 and 1.
        var buffer = new FrameBuffer(4, 4, 2, 2);

        buffer.MarkTileCompleted(0);

        Assert.False(buffer.IsRowCompleted(0));

        buffer.MarkTileCompleted(1);

        Assert.True(buffer.IsRowCompleted(0));
        Assert.True(buffer.IsRowCompleted(1));
        Assert.False(buffer.IsRowCompleted(2));
    }

    [Fact]
    public void MarkingTileTwiceCountsOnce()
    {
        var buffer = new FrameBuffer(2, 4);

        buffer.MarkTileCompleted(2);
        buffer.MarkTileCompleted(2);

        Assert.Equal(1, buffer.CompletedTileCount);
        Assert.True(FloatComparison.NearlyEqual(0.25f, buffer.Progress));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void RowAccessOutsideImageThrows(int y)
    {
        var buffer = new FrameBuffer(2, 4);

        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.IsRowCompleted(y));
        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.GetRow(y).Length);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void TileAccessOutsideImageThrows(int index)
    {
        // 4 x 4 pixels in 2 x 2 tiles: tiles 0 to 3.
        var buffer = new FrameBuffer(4, 4, 2, 2);

        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.GetTile(index));
        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.MarkTileCompleted(index));
        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.IsTileCompleted(index));
    }

    [Fact]
    public void ParallelTilesAreAllCompleted()
    {
        const int width = 100;
        const int height = 70;
        var buffer = new FrameBuffer(width, height, 16, 16);

        Parallel.For(
            0,
            buffer.TileCount,
            index =>
            {
                Tile tile = buffer.GetTile(index);
                for (int y = tile.Y; y < tile.Y + tile.Height; y++)
                {
                    for (int x = tile.X; x < tile.X + tile.Width; x++)
                    {
                        buffer.SetPixel(x, y, new Vector3(x, y, 1f));
                    }
                }

                buffer.MarkTileCompleted(index);
            }
        );

        Assert.True(buffer.IsComplete);
        Assert.True(FloatComparison.NearlyEqual(1f, buffer.Progress));
        Assert.Equal(new Vector3(99f, 69f, 1f), buffer.GetPixel(99, 69));
    }
}
