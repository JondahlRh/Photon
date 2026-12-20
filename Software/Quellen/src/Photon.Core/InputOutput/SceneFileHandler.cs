// -----------------------------------------------------------------------------
// Author:        MJZgh
// AI Assistance: Claude for code documentation and Code feedback
// -----------------------------------------------------------------------------

using System.Numerics;
using System.Text.Json;
using Photon.Core.Mathematics;
using Photon.Core.Rendering;
using Photon.Core.Scenes;

namespace Photon.Core.InputOutput;

/// <summary>
/// Loads scene.json files of the scene format, version 1. Nothing is written.
/// </summary>
/// <remarks>
/// Structural errors (invalid JSON, wrong types of top-level fields, unsupported version) throw a
/// <see cref="FormatException"/>. Unknown, unsupported or invalid fields are skipped and reported
/// as warnings, in the same way as <see cref="ObjMtlImporter"/> reports them.
/// </remarks>
public static class SceneFileHandler
{
    /// <summary>The ambient light used when the file has no lights field.</summary>
    private static readonly Vector3 _defaultAmbient = new(0.15f);

    /// <summary>The default look-at point of the format.</summary>
    private static readonly Vector3 _defaultLookAt = new(0f, 0f, -1f);

    /// <summary>
    /// Loads a scene file. Relative model paths are resolved against the folder of the file.
    /// </summary>
    /// <param name="path">The path of the scene.json file.</param>
    /// <param name="width">The image width in pixels; used for the camera.</param>
    /// <param name="height">The image height in pixels; used for the camera.</param>
    /// <returns>The scene, the render settings and the warnings.</returns>
    /// <exception cref="FormatException">Thrown for invalid JSON or invalid top-level structure.</exception>
    /// <exception cref="IOException">Thrown when the file cannot be read.</exception>
    public static SceneImportResult Load(string path, int width, int height)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        string directory = Path.GetDirectoryName(Path.GetFullPath(path)) ?? string.Empty;
        var warnings = new List<string>();

        using JsonDocument document = ParseDocument(path);
        JsonElement root = document.RootElement;

        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new FormatException($"{path}: The root element must be a JSON object.");
        }

        WarnUnsupportedFields(
            root,
            path,
            ["version", "cameras", "objects", "lights", "background"],
            warnings
        );
        ReadVersion(root, path, warnings);

        Camera camera = ReadCamera(root, path, width, height, warnings);
        List<Mesh> meshes = ReadObjects(root, path, directory, warnings);
        Lighting lighting = ReadLights(root, path, warnings);
        RenderSettings settings = ReadBackground(root, path, warnings);

        var scene = new Scene(new Model(meshes), lighting, camera);
        return new SceneImportResult(scene, settings, warnings);
    }

    /// <summary>Parses the file as JSON; comments and trailing commas are accepted.</summary>
    private static JsonDocument ParseDocument(string path)
    {
        try
        {
            return JsonDocument.Parse(
                File.ReadAllText(path),
                new JsonDocumentOptions
                {
                    CommentHandling = JsonCommentHandling.Skip,
                    AllowTrailingCommas = true,
                }
            );
        }
        catch (JsonException exception)
        {
            throw new FormatException($"{path}: Invalid JSON: {exception.Message}", exception);
        }
    }

    /// <summary>Checks the format version. Only version 1 is supported.</summary>
    private static void ReadVersion(JsonElement root, string path, List<string> warnings)
    {
        if (!root.TryGetProperty("version", out JsonElement element))
        {
            warnings.Add($"{path}: 'version' is missing; version 1 is assumed.");
            return;
        }

        if (!element.TryGetInt32(out int version) || version < 1)
        {
            throw new FormatException($"{path}: 'version' must be an integer of at least 1.");
        }

        if (version > 1)
        {
            throw new FormatException(
                $"{path}: Scene format version {version} is not supported; version 1 is supported."
            );
        }
    }

    /// <summary>Reads the first camera. Without a valid camera the default camera is used.</summary>
    private static Camera ReadCamera(
        JsonElement root,
        string path,
        int width,
        int height,
        List<string> warnings
    )
    {
        if (!root.TryGetProperty("cameras", out JsonElement cameras))
        {
            return CreateDefaultCamera(width, height);
        }

        if (cameras.ValueKind != JsonValueKind.Array)
        {
            throw new FormatException($"{path}: 'cameras' must be an array.");
        }

        int count = cameras.GetArrayLength();

        if (count == 0)
        {
            return CreateDefaultCamera(width, height);
        }

        if (count > 1)
        {
            warnings.Add(
                $"{path}: Only the first camera is loaded; {count - 1} further camera(s) are not supported yet."
            );
        }

        JsonElement camera = cameras[0];
        string location = $"{path}: cameras[0]";

        if (camera.ValueKind != JsonValueKind.Object)
        {
            warnings.Add($"{location}: Camera is not a JSON object; the default camera is used.");
            return CreateDefaultCamera(width, height);
        }

        WarnUnsupportedFields(
            camera,
            location,
            ["look_from", "look_at", "vup", "vfov_degrees"],
            warnings
        );

        Vector3 lookFrom = ReadVector(camera, "look_from", location, warnings) ?? Vector3.Zero;
        Vector3 lookAt = ReadVector(camera, "look_at", location, warnings) ?? _defaultLookAt;
        Vector3 vup = ReadVector(camera, "vup", location, warnings) ?? Vector3.UnitY;
        float fov = ReadNumber(camera, "vfov_degrees", location, warnings) ?? 90f;

        Vector3 backward = lookFrom - lookAt;
        bool valid =
            backward.Length() > FloatComparison.Epsilon
            && Vector3.Cross(vup, backward).Length() > FloatComparison.Epsilon
            && fov > 0f
            && fov < 180f;

        if (!valid)
        {
            warnings.Add($"{location}: Invalid camera; the default camera is used.");
            return CreateDefaultCamera(width, height);
        }

        return CreateCamera(lookFrom, lookAt, vup, fov, width, height);
    }

    /// <summary>Creates the default camera of the format: at the origin, looking along -z.</summary>
    private static Camera CreateDefaultCamera(int width, int height)
    {
        return CreateCamera(Vector3.Zero, _defaultLookAt, Vector3.UnitY, 90f, width, height);
    }

    /// <summary>
    /// Creates a pinhole camera for validated parameters. The view coordinates count pixels,
    /// so the projection center lies at the distance that gives the vertical field of view.
    /// </summary>
    private static Camera CreateCamera(
        Vector3 lookFrom,
        Vector3 lookAt,
        Vector3 vup,
        float fovDegrees,
        int width,
        int height
    )
    {
        Vector3 backward = Vector3.Normalize(lookFrom - lookAt);
        Vector3 right = Vector3.Normalize(Vector3.Cross(vup, backward));
        Vector3 up = Vector3.Cross(backward, right);
        float distance = height * 0.5f / MathF.Tan(fovDegrees * MathF.PI / 360f);
        Vector3 imageCenter = lookFrom - (distance * backward);

        var viewToWorld = new Matrix4x4(
            right.X,
            right.Y,
            right.Z,
            0f,
            up.X,
            up.Y,
            up.Z,
            0f,
            backward.X,
            backward.Y,
            backward.Z,
            0f,
            imageCenter.X,
            imageCenter.Y,
            imageCenter.Z,
            1f
        );

        return new Camera(viewToWorld, width, height, new Vector3(0f, 0f, distance));
    }

    /// <summary>Reads all objects in file order. Unsupported or broken objects are skipped.</summary>
    private static List<Mesh> ReadObjects(
        JsonElement root,
        string path,
        string directory,
        List<string> warnings
    )
    {
        var meshes = new List<Mesh>();

        if (!root.TryGetProperty("objects", out JsonElement objects))
        {
            return meshes;
        }

        if (objects.ValueKind != JsonValueKind.Array)
        {
            throw new FormatException($"{path}: 'objects' must be an array.");
        }

        int index = 0;

        foreach (JsonElement obj in objects.EnumerateArray())
        {
            string location = $"{path}: objects[{index++}]";

            if (obj.ValueKind != JsonValueKind.Object)
            {
                warnings.Add($"{location}: Object is not a JSON object and was skipped.");
                continue;
            }

            string? type = ReadString(obj, "type", location, warnings);

            switch (type)
            {
                case "triangle":
                {
                    Mesh? triangle = ReadTriangle(obj, location, warnings);
                    if (triangle is not null)
                    {
                        meshes.Add(triangle);
                    }

                    break;
                }

                case "model":
                    meshes.AddRange(ReadModel(obj, directory, location, warnings));
                    break;

                case "sphere":
                    warnings.Add(
                        $"{location}: Object type 'sphere' is not supported yet and was skipped."
                    );
                    break;

                case null:
                    warnings.Add($"{location}: 'type' is missing and the object was skipped.");
                    break;

                default:
                    warnings.Add($"{location}: Object type '{type}' is unknown and was skipped.");
                    break;
            }
        }

        return meshes;
    }

    /// <summary>Reads a triangle object as a mesh with one face and the geometric normal.</summary>
    private static Mesh? ReadTriangle(JsonElement obj, string location, List<string> warnings)
    {
        WarnUnsupportedFields(obj, location, ["type", "vertices", "material"], warnings);

        if (
            !obj.TryGetProperty("vertices", out JsonElement vertices)
            || vertices.ValueKind != JsonValueKind.Array
            || vertices.GetArrayLength() != 3
            || !TryParseVector(vertices[0], out Vector3 a)
            || !TryParseVector(vertices[1], out Vector3 b)
            || !TryParseVector(vertices[2], out Vector3 c)
        )
        {
            warnings.Add(
                $"{location}: 'vertices' must be an array of three points; the object was skipped."
            );
            return null;
        }

        Vector3 normal = Vector3.Cross(b - a, c - a);

        if (normal.Length() <= FloatComparison.Epsilon)
        {
            warnings.Add($"{location}: Triangle has no area and was skipped.");
            return null;
        }

        normal = Vector3.Normalize(normal);

        return new Mesh(
            [a, b, c],
            [normal, normal, normal],
            [0, 1, 2],
            ReadMaterial(obj, location, warnings)
        );
    }

    /// <summary>Reads a model object through <see cref="ObjMtlImporter"/> and forwards its warnings.</summary>
    private static IEnumerable<Mesh> ReadModel(
        JsonElement obj,
        string directory,
        string location,
        List<string> warnings
    )
    {
        WarnUnsupportedFields(obj, location, ["type", "name", "path", "transform"], warnings);
        string? relativePath = ReadString(obj, "path", location, warnings);

        if (relativePath is null)
        {
            warnings.Add($"{location}: 'path' is missing; the object was skipped.");
            return [];
        }

        string fullPath = Path.GetFullPath(Path.Combine(directory, relativePath));

        try
        {
            ImportResult result = ObjMtlImporter.Load(fullPath);
            warnings.AddRange(result.Warnings);
            return result.Model.Meshes;
        }
        catch (Exception exception)
            when (exception
                    is IOException
                        or FormatException
                        or ArgumentException
                        or UnauthorizedAccessException
            )
        {
            warnings.Add(
                $"{location}: Model '{relativePath}' could not be loaded and was skipped: {exception.Message}"
            );
            return [];
        }
    }

    /// <summary>Reads a material. Missing values use the defaults of the format.</summary>
    private static Material ReadMaterial(JsonElement owner, string location, List<string> warnings)
    {
        if (!owner.TryGetProperty("material", out JsonElement element))
        {
            return CreateMaterial(new Vector3(0.8f), Vector3.Zero, 0f);
        }

        string materialLocation = $"{location}.material";

        if (element.ValueKind != JsonValueKind.Object)
        {
            warnings.Add(
                $"{materialLocation}: Material is not a JSON object; the default material is used."
            );
            return CreateMaterial(new Vector3(0.8f), Vector3.Zero, 0f);
        }

        WarnUnsupportedFields(
            element,
            materialLocation,
            ["diffuse", "specular", "shininess"],
            warnings
        );

        Vector3 diffuse =
            ReadColor(element, "diffuse", materialLocation, warnings) ?? new Vector3(0.8f);
        Vector3 specular =
            ReadColor(element, "specular", materialLocation, warnings) ?? Vector3.Zero;
        float shininess = ReadNumber(element, "shininess", materialLocation, warnings) ?? 0f;

        if (shininess < 0f)
        {
            warnings.Add($"{materialLocation}: 'shininess' must not be negative and was set to 0.");
            shininess = 0f;
        }

        return CreateMaterial(diffuse, specular, shininess);
    }

    /// <summary>Creates a material. The ambient term is not used by the renderer, so it is zero.</summary>
    private static Material CreateMaterial(Vector3 diffuse, Vector3 specular, float shininess)
    {
        return new Material("scene", Vector3.Zero, diffuse, specular, shininess);
    }

    /// <summary>Reads all lights. A missing field uses ambient light only.</summary>
    private static Lighting ReadLights(JsonElement root, string path, List<string> warnings)
    {
        if (!root.TryGetProperty("lights", out JsonElement lightArray))
        {
            return new Lighting(_defaultAmbient, []);
        }

        if (lightArray.ValueKind != JsonValueKind.Array)
        {
            throw new FormatException($"{path}: 'lights' must be an array.");
        }

        Vector3 ambient = Vector3.Zero;
        var lights = new List<ILightSource>();
        int index = 0;

        foreach (JsonElement light in lightArray.EnumerateArray())
        {
            string location = $"{path}: lights[{index++}]";

            if (light.ValueKind != JsonValueKind.Object)
            {
                warnings.Add($"{location}: Light is not a JSON object and was skipped.");
                continue;
            }

            string? type = ReadString(light, "type", location, warnings);
            Vector3 color = ReadColor(light, "color", location, warnings) ?? Vector3.One;
            float intensity = ReadNumber(light, "intensity", location, warnings) ?? 1f;

            if (intensity < 0f)
            {
                warnings.Add(
                    $"{location}: 'intensity' must not be negative; the light was skipped."
                );
                continue;
            }

            switch (type)
            {
                case "ambient":
                    WarnUnsupportedFields(
                        light,
                        location,
                        ["type", "color", "intensity"],
                        warnings
                    );
                    ambient += color * intensity;
                    break;

                case "point":
                {
                    WarnUnsupportedFields(
                        light,
                        location,
                        ["type", "position", "color", "intensity"],
                        warnings
                    );

                    Vector3? position = ReadVector(light, "position", location, warnings);

                    if (position is null)
                    {
                        warnings.Add($"{location}: 'position' is missing; the light was skipped.");
                        break;
                    }

                    lights.Add(new PointLight(position.Value, color * intensity));
                    warnings.Add(
                        $"{location}: Distance attenuation is not supported yet; the light has a constant intensity."
                    );
                    break;
                }

                case "directional":
                    warnings.Add(
                        $"{location}: Light type 'directional' is not supported yet and was skipped."
                    );
                    break;

                case null:
                    warnings.Add($"{location}: 'type' is missing and the light was skipped.");
                    break;

                default:
                    warnings.Add($"{location}: Light type '{type}' is unknown and was skipped.");
                    break;
            }
        }

        return new Lighting(ambient, lights);
    }

    /// <summary>Reads the background. Only the solid type is supported; everything else uses the default.</summary>
    private static RenderSettings ReadBackground(
        JsonElement root,
        string path,
        List<string> warnings
    )
    {
        if (!root.TryGetProperty("background", out JsonElement background))
        {
            return RenderSettings.Default;
        }

        string location = $"{path}: background";

        if (background.ValueKind != JsonValueKind.Object)
        {
            warnings.Add(
                $"{location}: Background is not a JSON object; the default background is used."
            );
            return RenderSettings.Default;
        }

        string? type = ReadString(background, "type", location, warnings);

        switch (type)
        {
            case "solid":
            {
                WarnUnsupportedFields(background, location, ["type", "color"], warnings);

                Vector3? color = ReadColor(background, "color", location, warnings);

                if (color is null)
                {
                    warnings.Add(
                        $"{location}: 'color' is missing; the default background is used."
                    );
                    return RenderSettings.Default;
                }

                return new RenderSettings(color.Value);
            }

            case "gradient":
            case "environment":
                warnings.Add(
                    $"{location}: Background type '{type}' is not supported yet; the default background is used."
                );
                return RenderSettings.Default;

            case null:
                warnings.Add($"{location}: 'type' is missing; the default background is used.");
                return RenderSettings.Default;

            default:
                warnings.Add(
                    $"{location}: Background type '{type}' is unknown; the default background is used."
                );
                return RenderSettings.Default;
        }
    }

    /// <summary>Adds one warning for every field that is not in the list of supported fields.</summary>
    private static void WarnUnsupportedFields(
        JsonElement element,
        string location,
        string[] supported,
        List<string> warnings
    )
    {
        foreach (JsonProperty property in element.EnumerateObject())
        {
            if (Array.IndexOf(supported, property.Name) < 0)
            {
                warnings.Add(
                    $"{location}: Field '{property.Name}' is not supported yet and was ignored."
                );
            }
        }
    }

    /// <summary>Reads an optional string. Returns null and warns if the value has the wrong type.</summary>
    private static string? ReadString(
        JsonElement element,
        string name,
        string location,
        List<string> warnings
    )
    {
        if (!element.TryGetProperty(name, out JsonElement value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.String)
        {
            return value.GetString();
        }

        warnings.Add($"{location}: Field '{name}' must be a string and was ignored.");
        return null;
    }

    /// <summary>Reads an optional finite number. Returns null and warns if the value is invalid.</summary>
    private static float? ReadNumber(
        JsonElement element,
        string name,
        string location,
        List<string> warnings
    )
    {
        if (!element.TryGetProperty(name, out JsonElement value))
        {
            return null;
        }

        if (value.TryGetSingle(out float number) && float.IsFinite(number))
        {
            return number;
        }

        warnings.Add($"{location}: Field '{name}' must be a finite number and was ignored.");
        return null;
    }

    /// <summary>Reads an optional vec3. Returns null and warns if the value is invalid.</summary>
    private static Vector3? ReadVector(
        JsonElement element,
        string name,
        string location,
        List<string> warnings
    )
    {
        if (!element.TryGetProperty(name, out JsonElement value))
        {
            return null;
        }

        if (TryParseVector(value, out Vector3 result))
        {
            return result;
        }

        warnings.Add(
            $"{location}: Field '{name}' must be an array of three finite numbers and was ignored."
        );
        return null;
    }

    /// <summary>Reads an optional color. Components must not be negative.</summary>
    private static Vector3? ReadColor(
        JsonElement element,
        string name,
        string location,
        List<string> warnings
    )
    {
        Vector3? color = ReadVector(element, name, location, warnings);

        if (color is { } value && (value.X < 0f || value.Y < 0f || value.Z < 0f))
        {
            warnings.Add(
                $"{location}: Field '{name}' must not have negative components and was ignored."
            );
            return null;
        }

        return color;
    }

    /// <summary>Parses an array of three finite numbers.</summary>
    private static bool TryParseVector(JsonElement value, out Vector3 result)
    {
        result = Vector3.Zero;

        if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() != 3)
        {
            return false;
        }

        if (
            !value[0].TryGetSingle(out float x)
            || !value[1].TryGetSingle(out float y)
            || !value[2].TryGetSingle(out float z)
        )
        {
            return false;
        }

        if (!float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(z))
        {
            return false;
        }

        result = new Vector3(x, y, z);
        return true;
    }
}
