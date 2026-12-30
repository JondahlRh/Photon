// -----------------------------------------------------------------------------
// Author:        Jondahl Rhenius
// AI Assistance: Copilot for information & documentation
// -----------------------------------------------------------------------------

using Photon.Core.Scenes;

namespace Photon.Core.Rendering;

/// <summary>
/// Creates an acceleration structure for a scene.
/// </summary>
/// <param name="scene">The scene used to create the acceleration structure.</param>
/// <returns>The created acceleration structure.</returns>
public delegate IAccelerationStructure AccelerationStructureCreator(Scene scene);

/// <summary>
/// Creates an acceleration structure for a scene.
/// </summary>
public class AccelerationStructureFactory
{
    /// <summary>
    /// Creates a brute-force acceleration structure for the specified scene.
    /// </summary>
    /// <param name="scene">The scene whose primitives are used by the acceleration structure.</param>
    /// <returns>A brute-force acceleration structure.</returns>
    public static IAccelerationStructure CreateBruteForce(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        return new BruteForceAccelerationStructure(scene.Model.Primitives);
    }

    /// <summary>
    /// Creates a BVH acceleration structure for the specified scene.
    /// </summary>
    /// <param name="scene">The scene whose primitives are used by the acceleration structure.</param>
    /// <returns>A BVH acceleration structure.</returns>
    public static IAccelerationStructure CreateBvh(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        return new Bvh(scene);
    }

    /// <summary>
    /// Creates a surface-area-heuristic BVH acceleration structure for the specified scene.
    /// </summary>
    /// <param name="scene">The scene whose primitives are used by the acceleration structure.</param>
    /// <returns>A surface-area-heuristic BVH acceleration structure.</returns>
    public static IAccelerationStructure CreateSurfaceAreaHeuristicBvh(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        return new SurfaceAreaHeuristicBvh(scene, 16);
    }

    /// <summary>
    /// Creates a surface-area-heuristic BVH acceleration structure for the specified scene.
    /// </summary>
    /// <param name="scene">The scene whose primitives are used by the acceleration structure.</param>
    /// <param name="binCount">The number of bins used to evaluate splits; must be at least 2. Defaults to 12.</param>
    /// <returns>A surface-area-heuristic BVH acceleration structure.</returns>
    public static IAccelerationStructure CreateSurfaceAreaHeuristicBvh(
        Scene scene,
        int binCount = 16
    )
    {
        ArgumentNullException.ThrowIfNull(scene);
        return new SurfaceAreaHeuristicBvh(scene, binCount);
    }
}
