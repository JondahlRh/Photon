// -----------------------------------------------------------------------------
// Author:        Luca Lengl, Jondahl Rhenius, XISander, Florian Hipp
// AI Assistance: Claude for Information, Bug, Warning, parallel and tile rendering tests
// -----------------------------------------------------------------------------

using System.Numerics;
using Photon.Core.Imaging;
using Photon.Core.InputOutput;
using Photon.Core.Mathematics;
using Photon.Core.Rendering;
using Photon.Core.Scenes;

namespace Photon.Core.Tests.Rendering;

public sealed class RayTracerTests
{
    private const int Size = 10;

    private const float ColorTolerance = 1e-4f;

    private static readonly Vector3 _background = new(0.1f, 0.2f, 0.3f);

    private static readonly RenderSettings _settings = new(_background);

    [Fact]
    public void CenterPixelShowsTriangleNormalAsColor()
    {
        FrameBuffer target = Render(CreateScene(CreateTriangle(-10f, Vector3.UnitZ)));

        // Normal (0, 0, 1) remapped from [-1, 1] to [0, 1].
        AssertColor(new Vector3(0.5f, 0.5f, 1f), target.GetPixel(Size / 2, Size / 2));
    }

    [Fact]
    public void CornerPixelShowsBackground()
    {
        FrameBuffer target = Render(CreateScene(CreateTriangle(-10f, Vector3.UnitZ)));

        AssertColor(_background, target.GetPixel(0, 0));
    }

    [Fact]
    public void AllTilesAreCompleted()
    {
        FrameBuffer target = Render(CreateScene(CreateTriangle(-10f, Vector3.UnitZ)));

        Assert.True(target.IsComplete);
    }

    [Fact]
    public void NearestTriangleWins()
    {
        // The far triangle comes first, so the renderer must not stop at the first hit.
        Scene scene = CreateScene(
            CreateTriangle(-10f, Vector3.UnitZ),
            CreateTriangle(-5f, Vector3.UnitX)
        );

        FrameBuffer target = Render(scene);

        AssertColor(new Vector3(1f, 0.5f, 0.5f), target.GetPixel(Size / 2, Size / 2));
    }

    /// <summary>
    /// Checks that BVH rendering matches brute-force rendering for every pixel.
    /// </summary>
    [Fact]
    public void BvhMatchesBruteForcePixels()
    {
        Scene scene = CreateScene(
            CreateTriangle(-10f, Vector3.UnitZ),
            CreateTriangle(-7f, Vector3.UnitX),
            CreateTriangle(-4f, -Vector3.UnitZ),
            CreateTriangle(-12f, Vector3.UnitY),
            CreateTriangle(-2f, -Vector3.UnitX)
        );

        FrameBuffer bvhBuffer = Render(scene, AccelerationStructureFactory.CreateBvh);
        FrameBuffer bruteForceBuffer = Render(scene, AccelerationStructureFactory.CreateBruteForce);

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                AssertColor(bruteForceBuffer.GetPixel(x, y), bvhBuffer.GetPixel(x, y));
            }
        }
    }

    [Fact]
    public void BufferSizeMismatchThrows()
    {
        Scene scene = CreateScene(CreateTriangle(-10f, Vector3.UnitZ));
        var target = new FrameBuffer(Size + 1, Size);

        Assert.Throws<ArgumentException>(() =>
            new RayTracer(AccelerationStructureFactory.CreateBvh).Render(
                scene,
                _settings,
                target,
                TestContext.Current.CancellationToken
            )
        );
    }

    [Fact]
    public void CancelledRenderThrowsAndCompletesNoTile()
    {
        Scene scene = CreateScene(CreateTriangle(-10f, Vector3.UnitZ));
        var target = new FrameBuffer(Size, Size);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            new RayTracer(AccelerationStructureFactory.CreateBvh).Render(
                scene,
                _settings,
                target,
                cancellation.Token
            )
        );
        Assert.Equal(0, target.CompletedTileCount);
    }

    [Fact]
    public void ExampleCubeRendersAndIsExported()
    {
        const int imageSize = 64;
        Model model = ObjMtlImporter
            .Load(Path.Combine(FindRepositoryRoot(), "examples", "cube.obj"))
            .Model;

        // Image plane at z = 5 spans 4 units; the projection center lies 4 units in front of it.
        Matrix4x4 viewToWorld =
            Matrix4x4.CreateScale(4f / imageSize) * Matrix4x4.CreateTranslation(0f, 0f, 5f);
        var camera = new Camera(viewToWorld, imageSize, imageSize, new Vector3(0f, 0f, imageSize));
        var scene = new Scene(model, new Lighting(Vector3.Zero, []), camera);
        var target = new FrameBuffer(imageSize, imageSize);

        new RayTracer(AccelerationStructureFactory.CreateBvh).Render(
            scene,
            _settings,
            target,
            TestContext.Current.CancellationToken
        );

        Assert.True(target.IsComplete);
        Assert.True(
            Vector3.Distance(_background, target.GetPixel(imageSize / 2, imageSize / 2))
                > ColorTolerance
        );
        AssertColor(_background, target.GetPixel(0, 0));

        string path = Path.Combine(AppContext.BaseDirectory, "photon-cube.ppm");
        PpmWriter.Write(target, path);
        Assert.True(File.Exists(path));
    }

    [Fact]
    public void DefaultRayTracerShadesWithPhongLighting()
    {
        var material = new Material(
            "Diffuse",
            Vector3.Zero,
            new Vector3(0.2f, 0.4f, 0.6f),
            Vector3.Zero
        );
        var mesh = new Mesh(
            [new Vector3(-3f, -3f, -10f), new Vector3(3f, -3f, -10f), new Vector3(0f, 3f, -10f)],
            [Vector3.UnitZ, Vector3.UnitZ, Vector3.UnitZ],
            [0, 1, 2],
            material
        );
        var camera = new Camera(Matrix4x4.Identity, Size, Size, new Vector3(0f, 0f, 10f));
        var scene = new Scene(new Model([mesh]), new Lighting(new Vector3(0.5f), []), camera);
        var target = new FrameBuffer(Size, Size);

        new RayTracer(AccelerationStructureFactory.CreateBvh).Render(
            scene,
            _settings,
            target,
            TestContext.Current.CancellationToken
        );

        // Without light sources only the ambient term Kd * Ia remains.
        AssertColor(new Vector3(0.1f, 0.2f, 0.3f), target.GetPixel(Size / 2, Size / 2));
    }

    [Fact]
    public void NullLightingModelThrows()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new RayTracer(null!, AccelerationStructureFactory.CreateBvh)
        );
    }

    [Fact]
    public void NullAccelerationStructureFactoryThrows()
    {
        Assert.Throws<ArgumentNullException>(() => new RayTracer(new NormalColorLighting(), null!));
    }

    [Fact]
    public void AccelerationStructureFactoryReceivesSceneBeingRendered()
    {
        Scene scene = CreateScene(CreateTriangle(-10f, Vector3.UnitZ));
        Scene? receivedScene = null;
        var renderer = new RayTracer(renderScene =>
        {
            receivedScene = renderScene;
            return AccelerationStructureFactory.CreateBruteForce(renderScene);
        });
        var target = new FrameBuffer(Size, Size);

        renderer.Render(scene, _settings, target, TestContext.Current.CancellationToken);

        Assert.Same(scene, receivedScene);
    }

    [Fact]
    public void ParallelRenderMatchesSingleThreadPixels()
    {
        const int imageSize = 64;
        Scene scene = CreateLitCubeScene(imageSize);
        var singleThreadTarget = new FrameBuffer(imageSize, imageSize);
        var parallelTarget = new FrameBuffer(imageSize, imageSize);

        new RayTracer(AccelerationStructureFactory.CreateBvh).Render(
            scene,
            _settings with
            {
                MaxDegreeOfParallelism = 1,
            },
            singleThreadTarget,
            TestContext.Current.CancellationToken
        );
        new RayTracer(AccelerationStructureFactory.CreateBvh).Render(
            scene,
            _settings with
            {
                MaxDegreeOfParallelism = -1,
            },
            parallelTarget,
            TestContext.Current.CancellationToken
        );

        Assert.True(parallelTarget.IsComplete);

        // Every pixel runs through the same code, so the results must be bit-identical.
        for (int y = 0; y < imageSize; y++)
        {
            for (int x = 0; x < imageSize; x++)
            {
                Assert.Equal(singleThreadTarget.GetPixel(x, y), parallelTarget.GetPixel(x, y));
            }
        }
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(8, 8)]
    [InlineData(16, 4)]
    [InlineData(64, 64)]
    public void TileRenderMatchesRowRenderPixels(int tileWidth, int tileHeight)
    {
        // 37 is no multiple of the tile sizes, so the tiles at the edges are clipped.
        const int imageSize = 37;
        Scene scene = CreateLitCubeScene(imageSize);
        var rowTarget = new FrameBuffer(imageSize, imageSize, imageSize, 1);
        var tileTarget = new FrameBuffer(imageSize, imageSize, tileWidth, tileHeight);
        var renderer = new RayTracer(AccelerationStructureFactory.CreateBvh);

        renderer.Render(scene, _settings, rowTarget, TestContext.Current.CancellationToken);
        renderer.Render(scene, _settings, tileTarget, TestContext.Current.CancellationToken);

        Assert.True(tileTarget.IsComplete);
        Assert.Equal(tileTarget.TileCount, tileTarget.CompletedTileCount);

        // Every pixel runs through the same code, so the results must be bit-identical.
        for (int y = 0; y < imageSize; y++)
        {
            for (int x = 0; x < imageSize; x++)
            {
                Assert.Equal(rowTarget.GetPixel(x, y), tileTarget.GetPixel(x, y));
            }
        }
    }

    [Fact]
    public void CancelledTileRenderCompletesNoTile()
    {
        Scene scene = CreateScene(CreateTriangle(-10f, Vector3.UnitZ));
        var target = new FrameBuffer(Size, Size, 4, 4);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            new RayTracer(AccelerationStructureFactory.CreateBvh).Render(
                scene,
                _settings,
                target,
                cancellation.Token
            )
        );
        Assert.Equal(0, target.CompletedTileCount);
    }

    [Fact]
    public void CancellationIsCheckedBeforeEachRow()
    {
        Scene scene = CreateScene(CreateTriangle(-10f, Vector3.UnitZ));
        var target = new FrameBuffer(Size, Size);
        using var cancellation = new CancellationTokenSource();
        var lighting = new CancellingLighting(cancellation);

        Assert.Throws<OperationCanceledException>(() =>
            new RayTracer(lighting, AccelerationStructureFactory.CreateBvh).Render(
                scene,
                _settings with
                {
                    MaxDegreeOfParallelism = 1,
                },
                target,
                cancellation.Token
            )
        );

        Assert.InRange(lighting.CallCount, 1, Size);
        Assert.Equal(0, target.CompletedTileCount);
    }

    [Fact]
    public void ErrorInWorkerIsRethrownWithoutAggregateException()
    {
        Scene scene = CreateScene(CreateTriangle(-10f, Vector3.UnitZ));
        var target = new FrameBuffer(Size, Size);

        Assert.Throws<InvalidOperationException>(() =>
            new RayTracer(new FailingLighting(), AccelerationStructureFactory.CreateBvh).Render(
                scene,
                _settings,
                target,
                TestContext.Current.CancellationToken
            )
        );
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void InvalidDegreeOfParallelismThrows(int maxDegreeOfParallelism)
    {
        Scene scene = CreateScene(CreateTriangle(-10f, Vector3.UnitZ));
        var target = new FrameBuffer(Size, Size);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new RayTracer(AccelerationStructureFactory.CreateBvh).Render(
                scene,
                _settings with
                {
                    MaxDegreeOfParallelism = maxDegreeOfParallelism,
                },
                target,
                TestContext.Current.CancellationToken
            )
        );
    }

    private static FrameBuffer Render(Scene scene)
    {
        return Render(scene, AccelerationStructureFactory.CreateBvh);
    }

    private static FrameBuffer Render(
        Scene scene,
        AccelerationStructureCreator createAccelerationStructure
    )
    {
        var target = new FrameBuffer(Size, Size);
        new RayTracer(new NormalColorLighting(), createAccelerationStructure).Render(
            scene,
            _settings,
            target,
            TestContext.Current.CancellationToken
        );
        return target;
    }

    private static Scene CreateScene(params Mesh[] meshes)
    {
        var camera = new Camera(Matrix4x4.Identity, Size, Size, new Vector3(0f, 0f, 10f));
        return new Scene(new Model(meshes), new Lighting(Vector3.Zero, []), camera);
    }

    private static Scene CreateLitCubeScene(int imageSize)
    {
        Model model = ObjMtlImporter
            .Load(Path.Combine(FindRepositoryRoot(), "examples", "cube.obj"))
            .Model;

        // Same view as the example cube test, lit from the upper right so shadows appear.
        Matrix4x4 viewToWorld =
            Matrix4x4.CreateScale(4f / imageSize) * Matrix4x4.CreateTranslation(0f, 0f, 5f);
        var camera = new Camera(viewToWorld, imageSize, imageSize, new Vector3(0f, 0f, imageSize));
        var light = new PointLight(new Vector3(3f, 4f, 6f), Vector3.One);
        return new Scene(model, new Lighting(new Vector3(0.1f), [light]), camera);
    }

    private static Mesh CreateTriangle(float z, Vector3 normal)
    {
        return new Mesh(
            [new Vector3(-3f, -3f, z), new Vector3(3f, -3f, z), new Vector3(0f, 3f, z)],
            [normal, normal, normal],
            [0, 1, 2],
            Material.Default
        );
    }

    private static void AssertColor(Vector3 expected, Vector3 actual)
    {
        Assert.True(
            Vector3.Distance(expected, actual) < ColorTolerance,
            $"Expected {expected}, got {actual}."
        );
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (
            directory is not null && !File.Exists(Path.Combine(directory.FullName, "Photon.slnx"))
        )
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new DirectoryNotFoundException("Photon.slnx was not found.");
    }

    /// <summary>
    /// Fails for every hit, so tests can check how errors of the workers are reported.
    /// </summary>
    private sealed class FailingLighting : ILightingModel
    {
        public Vector3 Shade(
            in Ray ray,
            in HitInfo hit,
            Lighting lighting,
            IAccelerationStructure occluders
        )
        {
            throw new InvalidOperationException("Shading failed.");
        }
    }

    /// <summary>
    /// Shows the shading normal as color, so tests can check which surface a pixel shows.
    /// </summary>
    private sealed class NormalColorLighting : ILightingModel
    {
        public Vector3 Shade(
            in Ray ray,
            in HitInfo hit,
            Lighting lighting,
            IAccelerationStructure occluders
        )
        {
            // Remap the normalized normal from [-1, 1] to RGB values in [0, 1].
            return (hit.ShadingNormal + Vector3.One) * 0.5f;
        }
    }

    private sealed class CancellingLighting : ILightingModel
    {
        private readonly CancellationTokenSource _cancellation;

        public CancellingLighting(CancellationTokenSource cancellation) =>
            _cancellation = cancellation;

        public int CallCount { get; private set; }

        public Vector3 Shade(
            in Ray ray,
            in HitInfo hit,
            Lighting lighting,
            IAccelerationStructure occluders
        )
        {
            CallCount++;
            _cancellation.Cancel();
            return Vector3.Zero;
        }
    }
}
