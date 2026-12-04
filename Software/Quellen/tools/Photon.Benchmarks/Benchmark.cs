// -----------------------------------------------------------------------------
// Author:        Jondahl Rhenius
// AI Assistance: Copilot for information & documentation
// -----------------------------------------------------------------------------

using System.Numerics;
using Photon.Core.Imaging;
using Photon.Core.InputOutput;
using Photon.Core.Rendering;
using Photon.Core.Scenes;

namespace Photon.Benchmarks;

/// <summary>
/// Runs performance benchmarks for Photon rendering acceleration structures.
/// </summary>
public static class Benchmark
{
    /// <summary>
    /// The paths to the OBJ files used for benchmarking.
    /// </summary>
    private static readonly (string Name, string Path)[] _models =
    [
        ("Cube on plane", "examples/cube-on-plane.obj"),
        ("Cube", "examples/cube.obj"),
        ("Rocket", "examples/rocket.obj"),
    ];

    /// <summary>
    /// The acceleration structure implementations to benchmark.
    /// </summary>
    private static readonly (
        string Name,
        Func<Scene, IAccelerationStructure> CreateAccelerationStructure
    )[] _accelerationStructures =
    [
        ("BVH", AccelerationStructureFactory.CreateBvh),
        ("Brute Force", AccelerationStructureFactory.CreateBruteForce),
    ];

    /// <summary>
    /// Runs benchmarks for every configured model and acceleration structure.
    /// </summary>
    public static BenchmarkReport RunAll()
    {
        var modelResults = new List<ModelBenchmarkResult>(_models.Length);
        string repositoryRoot = RepositoryPaths.FindRoot();

        foreach ((string modelName, string relativeModelPath) in _models)
        {
            string modelPath = Path.Combine(repositoryRoot, relativeModelPath);
            Model model = ObjMtlImporter.Load(modelPath).Model;

            var modelBenchmarkResult = RunModel(modelName, model);
            modelResults.Add(modelBenchmarkResult);
        }

        return new BenchmarkReport(modelResults);
    }

    /// <summary>
    /// Runs benchmarks for the specified model and configured acceleration structures.
    /// </summary>
    /// <param name="modelName">The display name of the model.</param>
    /// <param name="model">The model to render.</param>
    private static ModelBenchmarkResult RunModel(string modelName, Model model)
    {
        var camera = Camera.FrameBounds(model.Bounds, 1920, 1080);
        var lighting = new Lighting(new Vector3(0.1f, 0.1f, 0.1f), []);
        var scene = new Scene(model, lighting, camera);
        var renderSettings = new RenderSettings(new Vector3(0.5f, 0.5f, 0.5f));
        var frameBuffer = new FrameBuffer(scene.Camera.Width, scene.Camera.Height);

        var accelerationStructureResults = new List<BenchmarkResult>(
            _accelerationStructures.Length
        );
        foreach (
            (
                string accelerationStructureName,
                Func<Scene, IAccelerationStructure> createAccelerationStructure
            ) in _accelerationStructures
        )
        {
            var benchmarkResult = BenchmarkRunner.Run(
                accelerationStructureName,
                createAccelerationStructure,
                scene,
                renderSettings,
                frameBuffer
            );
            accelerationStructureResults.Add(benchmarkResult);
        }

        return new ModelBenchmarkResult(modelName, accelerationStructureResults);
    }
}
