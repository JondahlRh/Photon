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
    /// Initializes a new surface-area heuristic bounding volume hierarchy for the scene.
    /// </summary>
    /// <param name="scene">The scene whose objects are queried.</param>
    public SurfaceAreaHeuristicBvh(Scene scene)
        : base(scene)
    {
        Build();
    }

    /// <inheritdoc/>
    protected override int SplitPrimitives(int start, int count, Aabb centroidBounds)
    {
        throw new NotImplementedException();
    }
}
