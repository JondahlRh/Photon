using System.Numerics;
using Photon.Core.Imaging;
using Photon.Core.InputOutput;
using Photon.Core.Rendering;
using Photon.Core.Scenes;

// load cube-on-plane.obj
string objPath = Path.GetFullPath("examples/cube-on-plane.obj");
var result = ObjMtlImporter.Load(objPath);
var model = result.Model;

// create objects
var camera = Camera.FrameBounds(model.Bounds, 1920, 1080);
var lighting = new Lighting(new Vector3(0.1f, 0.1f, 0.1f), []);
var scene = new Scene(model, lighting, camera);
var renderSettings = new RenderSettings(new Vector3(0.5f, 0.5f, 0.5f));
var frameBuffer = new FrameBuffer(scene.Camera.Width, scene.Camera.Height);

// render
var renderer = new RayTracer(AccelerationStructureFactory.CreateBvh);

// Warm up the renderer so JIT compilation does not affect the measured runs.
renderer.Render(scene, renderSettings, frameBuffer, CancellationToken.None);

var maxRuns = 10;

var totalRuntimeAccelerationStructure = 0.0;
var totalRuntimeRender = 0.0;
long totalRayCount = 0;
for (int i = 0; i < maxRuns; i++)
{
    var statistics = renderer.Render(scene, renderSettings, frameBuffer, CancellationToken.None);

    totalRuntimeAccelerationStructure += statistics
        .AccelerationStructureBuildTime
        .TotalMilliseconds;
    totalRuntimeRender += statistics.RenderTime.TotalMilliseconds;
    totalRayCount += statistics.RayCount;
}

var averageRuntimeAccelerationStructure = totalRuntimeAccelerationStructure / maxRuns;
var averageRuntimeRender = totalRuntimeRender / maxRuns;
var raysPerSecond = totalRuntimeRender > 0 ? totalRayCount / (totalRuntimeRender / 1000.0) : 0.0;

// log metrics
Console.WriteLine($"Scene: {Path.GetFileName(objPath)}");
Console.WriteLine($"Resolution: {camera.Width}x{camera.Height}");
Console.WriteLine($"Triangles: {model.TriangleCount}");
Console.WriteLine($"Measured runs: {maxRuns} (after one warm-up)");
Console.WriteLine(
    $"Average AccelerationStructure build: {averageRuntimeAccelerationStructure:F2} ms"
);
Console.WriteLine($"Average render: {averageRuntimeRender:F2} ms");
Console.WriteLine($"Aggregate primary rays/s: {raysPerSecond:F0}");
Console.WriteLine(
    $"Total AccelerationStructure runtime: {totalRuntimeAccelerationStructure:F2} ms"
);
Console.WriteLine($"Total render runtime: {totalRuntimeRender:F2} ms");
