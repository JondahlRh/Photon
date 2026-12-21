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
        var size = centroidBounds.Size;
        SplitAxis axis;
        if (size.X > size.Y && size.X > size.Z)
        {
            axis = SplitAxis.X;
        }
        else if (size.Y > size.Z)
        {
            axis = SplitAxis.Y;
        }
        else
        {
            axis = SplitAxis.Z;
        }

        Array.Sort(
            Primitives,
            start,
            count,
            Comparer<IPrimitive>.Create(
                (left, right) =>
                    GetComponent(left.Bounds.Center, axis)
                        .CompareTo(GetComponent(right.Bounds.Center, axis))
            )
        );

        return count / 2;
    }
}
