// -----------------------------------------------------------------------------
// Author:        Jondahl Rhenius
// AI Assistance: Copilot for information & documentation
// -----------------------------------------------------------------------------

using Photon.Core.Mathematics;
using Photon.Core.Scenes;

namespace Photon.Core.Rendering;

/// <summary>
/// Represents a bounding volume hierarchy built using the surface-area heuristic.
/// </summary>
public sealed class SurfaceAreaHeuristicBvh : BvhBase
{
    /// <summary>
    /// The number of bins used to evaluate candidate split positions.
    /// </summary>
    private const int BinCount = 12;

    /// <summary>
    /// Stores the primitive count and combined bounds for a group of primitive centers.
    /// </summary>
    private struct Bin
    {
        /// <summary>
        /// Stores the number of primitives in the bin.
        /// </summary>
        public int PrimitiveCount;

        /// <summary>
        /// Stores the combined bounds of the primitives in the bin.
        /// </summary>
        public Aabb Bounds;
    }

    /// <summary>
    /// Initializes a new surface-area heuristic bounding volume hierarchy for the scene.
    /// </summary>
    /// <param name="scene">The scene whose objects are queried.</param>
    public SurfaceAreaHeuristicBvh(Scene scene)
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
        var parentSurfaceArea = CalculateSurfaceArea(parentBounds);
        if (!float.IsFinite(parentSurfaceArea) || parentSurfaceArea <= 0f)
        {
            return SplitAtMedian(start, count, centroidBounds);
        }

        var bestCost = float.PositiveInfinity;
        var bestAxis = SplitAxis.X;
        var bestSplitBin = -1;

        for (int axisIndex = 0; axisIndex < 3; axisIndex++)
        {
            var axis = axisIndex switch
            {
                0 => SplitAxis.X,
                1 => SplitAxis.Y,
                2 => SplitAxis.Z,
                _ => throw new InvalidOperationException("Unknown BVH split axis."),
            };

            var centroidMin = GetComponent(centroidBounds.Min, axis);
            var centroidExtent = GetComponent(centroidBounds.Max, axis) - centroidMin;

            if (!float.IsFinite(centroidExtent) || centroidExtent <= 0f)
            {
                continue;
            }

            var bins = new Bin[BinCount];
            for (int binIndex = 0; binIndex < BinCount; binIndex++)
            {
                bins[binIndex].Bounds = Aabb.Empty;
            }

            for (int primitiveIndex = start; primitiveIndex < start + count; primitiveIndex++)
            {
                var primitive = Primitives[primitiveIndex];
                var binIndex = GetBinIndex(
                    GetComponent(primitive.Bounds.Center, axis),
                    centroidMin,
                    centroidExtent
                );
                bins[binIndex].PrimitiveCount++;
                bins[binIndex].Bounds = bins[binIndex].Bounds.Include(primitive.Bounds);
            }

            // Precompute right-side bounds and counts so each split candidate can be evaluated
            // in constant time instead of rescanning all bins to its right.
            var suffixBounds = new Aabb[BinCount];
            var suffixCounts = new int[BinCount];
            var rightBounds = Aabb.Empty;
            var rightCount = 0;
            for (int binIndex = BinCount - 1; binIndex >= 0; binIndex--)
            {
                rightBounds = rightBounds.Include(bins[binIndex].Bounds);
                rightCount += bins[binIndex].PrimitiveCount;
                suffixBounds[binIndex] = rightBounds;
                suffixCounts[binIndex] = rightCount;
            }

            // Grow the left prefix one bin at a time and score each valid boundary against
            // the precomputed right suffix.
            var leftBounds = Aabb.Empty;
            var leftCount = 0;
            for (int splitBin = 0; splitBin < BinCount - 1; splitBin++)
            {
                leftBounds = leftBounds.Include(bins[splitBin].Bounds);
                leftCount += bins[splitBin].PrimitiveCount;

                var splitRightCount = suffixCounts[splitBin + 1];
                if (leftCount == 0 || splitRightCount == 0)
                {
                    continue;
                }

                // Weight each child by the probability that a ray intersects its bounds.
                var cost =
                    1f
                    + (
                        CalculateSurfaceArea(leftBounds) * leftCount
                        + CalculateSurfaceArea(suffixBounds[splitBin + 1]) * splitRightCount
                    ) / parentSurfaceArea;

                if (cost < bestCost)
                {
                    bestCost = cost;
                    bestAxis = axis;
                    bestSplitBin = splitBin;
                }
            }
        }

        // Fall back to a median split when no valid SAH boundary exists.
        if (bestSplitBin < 0)
        {
            return SplitAtMedian(start, count, centroidBounds);
        }

        var bestCentroidMin = GetComponent(centroidBounds.Min, bestAxis);
        var bestCentroidExtent = GetComponent(centroidBounds.Max, bestAxis) - bestCentroidMin;
        int left = start;
        int right = start + count - 1;
        while (left <= right)
        {
            var binIndex = GetBinIndex(
                GetComponent(Primitives[left].Bounds.Center, bestAxis),
                bestCentroidMin,
                bestCentroidExtent
            );
            if (binIndex <= bestSplitBin)
            {
                left++;
            }
            else
            {
                (Primitives[left], Primitives[right]) = (Primitives[right], Primitives[left]);
                right--;
            }
        }

        if (left == start || left == start + count)
        {
            return SplitAtMedian(start, count, centroidBounds);
        }

        return left - start;
    }

    /// <summary>
    /// Calculates the surface area of an axis-aligned bounding box.
    /// </summary>
    /// <param name="bounds">The bounding box whose surface area is calculated.</param>
    /// <returns>The surface area of the bounding box.</returns>
    private static float CalculateSurfaceArea(Aabb bounds)
    {
        var size = bounds.Size;
        return 2f * (size.X * size.Y + size.Y * size.Z + size.Z * size.X);
    }

    /// <summary>
    /// Maps a centroid coordinate to one of the configured bins.
    /// </summary>
    /// <param name="centroid">The centroid coordinate to map.</param>
    /// <param name="centroidMin">The minimum centroid coordinate on the axis.</param>
    /// <param name="centroidExtent">The centroid range on the axis.</param>
    /// <returns>The index of the bin containing the centroid.</returns>
    private static int GetBinIndex(float centroid, float centroidMin, float centroidExtent)
    {
        var normalizedPosition = (centroid - centroidMin) / centroidExtent;
        return Math.Clamp((int)(normalizedPosition * BinCount), 0, BinCount - 1);
    }

    /// <summary>
    /// Calculates the median split on the axis with the largest centroid extent.
    /// </summary>
    /// <param name="start">The index of the first primitive in the range.</param>
    /// <param name="count">The number of primitives in the range.</param>
    /// <param name="centroidBounds">The bounds of primitive centers in the range.</param>
    /// <returns>The number of primitives assigned to the left child.</returns>
    private int SplitAtMedian(int start, int count, Aabb centroidBounds)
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
