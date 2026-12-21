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
    protected override int SplitPrimitives(int start, int count, Aabb centroidBounds)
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
                {
                    return axis switch
                    {
                        SplitAxis.X => left.Bounds.Center.X.CompareTo(right.Bounds.Center.X),
                        SplitAxis.Y => left.Bounds.Center.Y.CompareTo(right.Bounds.Center.Y),
                        SplitAxis.Z => left.Bounds.Center.Z.CompareTo(right.Bounds.Center.Z),
                        _ => throw new InvalidOperationException("Unknown BVH split axis."),
                    };
                }
            )
        );

        return count / 2;
    }
}
