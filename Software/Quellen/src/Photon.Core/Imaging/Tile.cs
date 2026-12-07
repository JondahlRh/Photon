// -----------------------------------------------------------------------------
// Author:        XISander
// AI Assistance: Claude for tile rendering
// -----------------------------------------------------------------------------

namespace Photon.Core.Imaging;

/// <summary>
/// A rectangular part of the image that is rendered and completed as one unit.
/// </summary>
/// <param name="X">The left column of the tile.</param>
/// <param name="Y">The top row of the tile.</param>
/// <param name="Width">The width in pixels; tiles at the right edge may be narrower.</param>
/// <param name="Height">The height in pixels; tiles at the bottom edge may be lower.</param>
public readonly record struct Tile(int X, int Y, int Width, int Height)
{
    /// <summary>
    /// Gets the number of pixels in the tile.
    /// </summary>
    public int PixelCount => Width * Height;
}
