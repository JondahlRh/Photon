// -----------------------------------------------------------------------------
// Author:        Jondahl Rhenius, Luca Lengl
// AI Assistance: Copilot for information & documentation, Claude for information, bugs and warnings
// -----------------------------------------------------------------------------

using Photon.Core.Mathematics;
using Photon.Core.Scenes;

namespace Photon.Core.Rendering;

/// <summary>
/// Represents a flat, axis-aligned bounding volume hierarchy using median splits.
/// </summary>
public sealed class Bvh : BvhBase
{
    /// <summary>
    /// Initializes a new median-split bounding volume hierarchy for the specified scene.
    /// </summary>
    /// <param name="scene">The scene whose objects are queried.</param>
    public Bvh(Scene scene)
        : base(scene)
    {
        Build();
    }

    /// <inheritdoc/>
    protected override int SplitPrimitives(
        int start,
        int count,
        Aabb parentBounds,
        Aabb centroidBounds
    )
    {
        return SplitAtMedian(start, count, centroidBounds);
    }
}
