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
    private readonly int _binCount;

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
    /// <param name="binCount">The number of bins used to evaluate candidate split positions; must be at least 2.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="binCount"/> is less than 2.</exception>
    public SurfaceAreaHeuristicBvh(Scene scene, int binCount)
        : base(scene)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(binCount, 2);

        _binCount = binCount;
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

            var bins = new Bin[_binCount];
            for (int binIndex = 0; binIndex < _binCount; binIndex++)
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
            var suffixBounds = new Aabb[_binCount];
            var suffixCounts = new int[_binCount];
            var rightBounds = Aabb.Empty;
            var rightCount = 0;
            for (int binIndex = _binCount - 1; binIndex >= 0; binIndex--)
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
            for (int splitBin = 0; splitBin < _binCount - 1; splitBin++)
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
    private int GetBinIndex(float centroid, float centroidMin, float centroidExtent)
    {
        var normalizedPosition = (centroid - centroidMin) / centroidExtent;
        return Math.Clamp((int)(normalizedPosition * _binCount), 0, _binCount - 1);
    }
}
