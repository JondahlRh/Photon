// -----------------------------------------------------------------------------
// Author:        Jondahl Rhenius, Luca Lengl, XISander
// AI Assistance: Claude for Information, Bug and Warning
// -----------------------------------------------------------------------------

using System.Numerics;

namespace Photon.Core.Rendering;

/// <summary>
/// Immutable settings for one render.
/// </summary>
/// <param name="BackgroundColor">Linear RGB color for rays that hit nothing.</param>
/// <param name="MaxDepth">Maximum recursion depth for reflection and refraction.</param>
/// <param name="MaxDegreeOfParallelism">
/// Maximum number of tiles rendered at the same time: -1 uses all available cores,
/// otherwise the value must be greater than zero.
/// </param>
public sealed record RenderSettings(
    Vector3 BackgroundColor,
    int MaxDepth = 5,
    int MaxDegreeOfParallelism = -1
)
{
    /// <summary>
    /// Gets default settings with a black background.
    /// </summary>
    public static RenderSettings Default { get; } = new(Vector3.Zero);
}
