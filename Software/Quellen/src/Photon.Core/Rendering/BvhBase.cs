// -----------------------------------------------------------------------------
// Author:        Jondahl Rhenius
// AI Assistance: Copilot for information & documentation
// -----------------------------------------------------------------------------

using System.Numerics;
using Photon.Core.Mathematics;
using Photon.Core.Scenes;

namespace Photon.Core.Rendering;

/// <summary>
/// Provides shared storage, construction, and traversal for bounding volume hierarchies.
/// </summary>
public abstract class BvhBase : IAccelerationStructure
{
    /// <summary>
    /// The largest number of primitives stored in a leaf node.
    /// </summary>
    private const int MaxPrimitivesPerLeaf = 4;

    /// <summary>
    /// Contains the primitives stored in this bounding volume hierarchy.
    /// </summary>
    private readonly IPrimitive[] _primitives;

    /// <summary>
    /// Gets the primitives being arranged in the hierarchy.
    /// </summary>
    protected IPrimitive[] Primitives => _primitives;

    /// <summary>
    /// Stores the nodes of this bounding volume hierarchy.
    /// </summary>
    private Node[] _nodes = [];

    /// <summary>
    /// Contains the index of the root node, or <c>-1</c> for an empty hierarchy.
    /// </summary>
    private int _rootNodeIndex = -1;

    /// <summary>
    /// Stores the bounds and either the child indices or primitive range for one BVH node.
    /// </summary>
    private readonly struct Node(
        Aabb bounds,
        int leftChildIndex,
        int rightChildIndex,
        int firstPrimitiveIndex,
        int primitiveCount
    )
    {
        /// <summary>
        /// Gets the bounding box enclosing this node.
        /// </summary>
        public Aabb Bounds { get; } = bounds;

        /// <summary>
        /// Gets the left child index, or -1 when this node is a leaf.
        /// </summary>
        public int LeftChildIndex { get; } = leftChildIndex;

        /// <summary>
        /// Gets the right child index, or -1 when this node is a leaf.
        /// </summary>
        public int RightChildIndex { get; } = rightChildIndex;

        /// <summary>
        /// Gets the first primitive index stored in this leaf.
        /// </summary>
        public int FirstPrimitiveIndex { get; } = firstPrimitiveIndex;

        /// <summary>
        /// Gets the number of primitives stored in this leaf; zero for an inner node.
        /// </summary>
        public int PrimitiveCount { get; } = primitiveCount;
    }

    /// <summary>
    /// Specifies the coordinate axis used to split a BVH node.
    /// </summary>
    protected enum SplitAxis
    {
        /// <summary>
        /// The X axis.
        /// </summary>
        X,

        /// <summary>
        /// The Y axis.
        /// </summary>
        Y,

        /// <summary>
        /// The Z axis.
        /// </summary>
        Z,
    }

    /// <summary>
    /// Gets the coordinate of the specified vector along the given axis.
    /// </summary>
    /// <param name="value">The vector whose component is read.</param>
    /// <param name="axis">The coordinate axis.</param>
    /// <returns>The vector component for the axis.</returns>
    protected static float GetComponent(Vector3 value, SplitAxis axis)
    {
        return axis switch
        {
            SplitAxis.X => value.X,
            SplitAxis.Y => value.Y,
            SplitAxis.Z => value.Z,
            _ => throw new InvalidOperationException("Unknown BVH split axis."),
        };
    }

    /// <summary>
    /// Sorts the specified primitive range along its largest centroid axis and splits it in half.
    /// </summary>
    /// <param name="start">The index of the first primitive in the range.</param>
    /// <param name="count">The number of primitives in the range.</param>
    /// <param name="centroidBounds">The bounds of primitive centers in the range.</param>
    /// <returns>The number of primitives assigned to the left partition.</returns>
    protected int SplitAtMedian(int start, int count, Aabb centroidBounds)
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
            _primitives,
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

    /// <summary>
    /// Computes the primitive bounds and centroid bounds for a range of primitives.
    /// </summary>
    /// <param name="start">The index of the first primitive in the range.</param>
    /// <param name="count">The number of primitives in the range.</param>
    /// <returns>The combined primitive bounds and the bounds of their centers.</returns>
    private (Aabb PrimitiveBounds, Aabb CentroidBounds) ComputeRangeBounds(int start, int count)
    {
        Aabb primitiveBounds = Aabb.Empty;
        Aabb centroidBounds = Aabb.Empty;

        for (int i = start; i < start + count; i++)
        {
            primitiveBounds = primitiveBounds.Include(_primitives[i].Bounds);
            centroidBounds = centroidBounds.Include(_primitives[i].Bounds.Center);
        }

        return (primitiveBounds, centroidBounds);
    }

    /// <summary>
    /// Partitions the specified primitive range and returns the number of primitives in its
    /// left partition.
    /// </summary>
    /// <param name="start">The index of the first primitive in the range.</param>
    /// <param name="count">The number of primitives in the range.</param>
    /// <param name="parentBounds">The bounds of all primitives in the range.</param>
    /// <param name="centroidBounds">The bounds of the primitive centers in the range.</param>
    /// <returns>The number of primitives assigned to the left child.</returns>
    protected abstract int SplitPrimitives(
        int start,
        int count,
        Aabb parentBounds,
        Aabb centroidBounds
    );

    /// <summary>
    /// Builds a node for the specified primitive range.
    /// </summary>
    /// <param name="nodes">The list of nodes being built.</param>
    /// <param name="start">The index of the first primitive in the range.</param>
    /// <param name="count">The number of primitives in the range.</param>
    /// <returns>The index of the newly built node.</returns>
    private int BuildNode(List<Node> nodes, int start, int count)
    {
        (Aabb bounds, Aabb centroidBounds) = ComputeRangeBounds(start, count);

        if (count <= MaxPrimitivesPerLeaf)
        {
            nodes.Add(new Node(bounds, -1, -1, start, count));
            return nodes.Count - 1;
        }

        var leftCount = SplitPrimitives(start, count, bounds, centroidBounds);
        if (leftCount <= 0 || leftCount >= count)
        {
            throw new InvalidOperationException("A BVH split must produce two non-empty ranges.");
        }

        var leftChild = BuildNode(nodes, start, leftCount);
        var rightChild = BuildNode(nodes, start + leftCount, count - leftCount);

        var node = new Node(bounds, leftChild, rightChild, -1, 0);
        nodes.Add(node);

        return nodes.Count - 1;
    }

    /// <summary>
    /// Initializes a new bounding volume hierarchy for the specified scene.
    /// </summary>
    /// <param name="scene">The scene whose objects are queried.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="scene"/> is <see langword="null"/>.</exception>
    protected BvhBase(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);

        _primitives = scene.Model.Primitives.ToArray();
    }

    /// <summary>
    /// Builds the hierarchy after the derived type has been initialized.
    /// </summary>
    protected void Build()
    {
        var nodes = new List<Node>();
        if (_primitives.Length > 0)
        {
            _rootNodeIndex = BuildNode(nodes, 0, _primitives.Length);
        }

        _nodes = nodes.ToArray();
    }

    /// <summary>
    /// Finds the closest primitive intersection within the specified distance range.
    /// </summary>
    /// <param name="ray">The ray to test.</param>
    /// <param name="minDistance">The minimum distance along the ray to consider.</param>
    /// <param name="maxDistance">The maximum distance along the ray to consider.</param>
    /// <param name="hit">Receives information about the closest hit, if one is found.</param>
    /// <returns><see langword="true"/> if the ray intersects the hierarchy; otherwise, <see langword="false"/>.</returns>
    public bool Intersect(in Ray ray, float minDistance, float maxDistance, out HitInfo hit)
    {
        hit = default;

        if (
            _rootNodeIndex == -1
            || !float.IsFinite(minDistance)
            || !float.IsFinite(maxDistance)
            || minDistance < 0f
            || maxDistance < 0f
            || minDistance > maxDistance
        )
        {
            return false;
        }

        var inverseDirection = Vector3.One / ray.Direction;
        var closestDistance = maxDistance;
        var foundHit = false;

        var nodesToVisit = new Stack<int>();
        nodesToVisit.Push(_rootNodeIndex);

        while (nodesToVisit.Count > 0)
        {
            var node = _nodes[nodesToVisit.Pop()];

            var intersectsBounds = node.Bounds.Intersects(
                ray,
                inverseDirection,
                minDistance,
                closestDistance
            );

            if (!intersectsBounds)
            {
                continue;
            }

            if (node.PrimitiveCount == 0)
            {
                if (node.LeftChildIndex != -1)
                {
                    nodesToVisit.Push(node.LeftChildIndex);
                }

                if (node.RightChildIndex != -1)
                {
                    nodesToVisit.Push(node.RightChildIndex);
                }

                continue;
            }

            var start = node.FirstPrimitiveIndex;
            var end = node.FirstPrimitiveIndex + node.PrimitiveCount;

            for (int i = start; i < end; i++)
            {
                var intersectsPrimitive = _primitives[i]
                    .Intersect(ray, minDistance, closestDistance, out HitInfo primitiveHit);

                if (!intersectsPrimitive)
                {
                    continue;
                }

                closestDistance = primitiveHit.Distance;
                hit = primitiveHit;
                foundHit = true;
            }
        }

        return foundHit;
    }

    /// <inheritdoc/>
    public bool IsOccluded(in Ray ray, float minDistance, float maxDistance)
    {
        if (
            _rootNodeIndex == -1
            || !float.IsFinite(minDistance)
            || !float.IsFinite(maxDistance)
            || minDistance < 0f
            || maxDistance < 0f
            || minDistance > maxDistance
        )
        {
            return false;
        }

        var inverseDirection = Vector3.One / ray.Direction;

        var nodesToVisit = new Stack<int>();
        nodesToVisit.Push(_rootNodeIndex);

        while (nodesToVisit.Count > 0)
        {
            var node = _nodes[nodesToVisit.Pop()];

            if (!node.Bounds.Intersects(ray, inverseDirection, minDistance, maxDistance))
            {
                continue;
            }

            if (node.PrimitiveCount == 0)
            {
                if (node.LeftChildIndex != -1)
                {
                    nodesToVisit.Push(node.LeftChildIndex);
                }

                if (node.RightChildIndex != -1)
                {
                    nodesToVisit.Push(node.RightChildIndex);
                }

                continue;
            }

            var start = node.FirstPrimitiveIndex;
            var end = node.FirstPrimitiveIndex + node.PrimitiveCount;

            for (int i = start; i < end; i++)
            {
                // Any hit blocks the ray, so the search can stop at the first one.
                if (_primitives[i].Intersect(ray, minDistance, maxDistance, out _))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
