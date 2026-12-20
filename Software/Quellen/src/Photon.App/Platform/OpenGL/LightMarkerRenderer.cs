// -----------------------------------------------------------------------------
// Author:        ChatGPT Codex, BrackyDayn
// AI Assistance: Written entirely by ChatGPT Codex for point-light markers using my existing TriangleRenderer.
// -----------------------------------------------------------------------------
// Reference (sphere geometry): https://www.songho.ca/opengl/gl_sphere.html

using System;
using System.Collections.Generic;
using System.Numerics;
using OpenTK.Graphics.ES30;
using Photon.Core.Scenes;

namespace Photon.App.Platform.OpenGL;

/// <summary>
/// Draws spheres representing point lights in the OpenGL preview.
/// </summary>
internal sealed class LightMarkerRenderer
{
    /// <summary>The number of floats per vertex: position, normal, and color.</summary>
    private const int FloatsPerVertex = 9;

    /// <summary>The triangle vertices and outward normals of a reusable unit sphere.</summary>
    private static readonly Vector3[] _sphereNormals = CreateSphereNormals();

    /// <summary>The vertex array containing the marker vertex layout.</summary>
    private int _vao;

    /// <summary>The vertex buffer containing the marker geometry.</summary>
    private int _vbo;

    /// <summary>
    /// Creates marker GPU resources while an OpenGL context is current.
    /// </summary>
    public void Initialize()
    {
        try
        {
            _vao = GL.GenVertexArray();
            GL.BindVertexArray(_vao);

            _vbo = GL.GenBuffer();
            GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);

            int stride = FloatsPerVertex * sizeof(float);

            for (int attribute = 0; attribute < 3; attribute++)
            {
                GL.VertexAttribPointer(
                    attribute,
                    3,
                    VertexAttribPointerType.Float,
                    false,
                    stride,
                    new IntPtr(attribute * 3 * sizeof(float))
                );
                GL.EnableVertexAttribArray(attribute);
            }
        }
        catch
        {
            Deinitialize();
            throw;
        }
        finally
        {
            GL.BindVertexArray(0);
            GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
        }
    }

    /// <summary>
    /// Draws a sphere at each light position using the active preview shader and camera matrix.
    /// The caller enables the shader's marker mode before drawing.
    /// </summary>
    /// <param name="lights">The lights whose positions are displayed.</param>
    /// <param name="markerRadius">The sphere radius in world units.</param>
    public void Render(IReadOnlyList<PointLight> lights, float markerRadius)
    {
        ArgumentNullException.ThrowIfNull(lights);

        if (lights.Count == 0)
        {
            return;
        }

        var vertices = new List<float>(lights.Count * _sphereNormals.Length * FloatsPerVertex);

        foreach (PointLight light in lights)
        {
            float strongestChannel = MathF.Max(
                light.Intensity.X,
                MathF.Max(light.Intensity.Y, light.Intensity.Z)
            );
            Vector3 color =
                strongestChannel > 0f
                    ? light.Intensity / strongestChannel
                    : new Vector3(1f, 0.85f, 0.1f);

            foreach (Vector3 normal in _sphereNormals)
            {
                AppendVertex(vertices, light.Position + normal * markerRadius, normal, color);
            }
        }

        float[] vertexData = vertices.ToArray();

        GL.BindVertexArray(_vao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
        GL.BufferData(
            BufferTarget.ArrayBuffer,
            vertexData.Length * sizeof(float),
            vertexData,
            BufferUsageHint.DynamicDraw
        );

        GL.DrawArrays(PrimitiveType.Triangles, 0, vertexData.Length / FloatsPerVertex);

        GL.BindVertexArray(0);
        GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
    }

    /// <summary>
    /// Releases marker GPU resources while an OpenGL context is current.
    /// </summary>
    public void Deinitialize()
    {
        if (_vao != 0)
        {
            GL.DeleteVertexArray(_vao);
            _vao = 0;
        }

        if (_vbo != 0)
        {
            GL.DeleteBuffer(_vbo);
            _vbo = 0;
        }
    }

    /// <summary>
    /// Builds the outward normals of the triangles forming a unit sphere.
    /// </summary>
    /// <returns>The sphere's triangle vertices, each also serving as its surface normal.</returns>
    private static Vector3[] CreateSphereNormals()
    {
        const int stacks = 8;
        const int slices = 16;
        var normals = new List<Vector3>();

        for (int stack = 0; stack < stacks; stack++)
        {
            float polar0 = MathF.PI * stack / stacks;
            float polar1 = MathF.PI * (stack + 1) / stacks;

            for (int slice = 0; slice < slices; slice++)
            {
                float azimuth0 = 2f * MathF.PI * slice / slices;
                float azimuth1 = 2f * MathF.PI * (slice + 1) / slices;

                Vector3 normal00 = SphereNormal(polar0, azimuth0);
                Vector3 normal01 = SphereNormal(polar0, azimuth1);
                Vector3 normal10 = SphereNormal(polar1, azimuth0);
                Vector3 normal11 = SphereNormal(polar1, azimuth1);

                // Each pole needs only one triangle per slice.
                if (stack > 0)
                {
                    normals.Add(normal00);
                    normals.Add(normal01);
                    normals.Add(normal10);
                }

                if (stack < stacks - 1)
                {
                    normals.Add(normal01);
                    normals.Add(normal11);
                    normals.Add(normal10);
                }
            }
        }

        return normals.ToArray();
    }

    /// <summary>
    /// Calculates an outward normal and position on a unit sphere.
    /// </summary>
    /// <param name="polarAngle">The angle from the positive Y axis, in radians.</param>
    /// <param name="azimuth">The angle around the Y axis, in radians.</param>
    /// <returns>A unit vector from the sphere center to its surface.</returns>
    private static Vector3 SphereNormal(float polarAngle, float azimuth)
    {
        float ringRadius = MathF.Sin(polarAngle);

        return new Vector3(
            ringRadius * MathF.Cos(azimuth),
            MathF.Cos(polarAngle),
            ringRadius * MathF.Sin(azimuth)
        );
    }

    /// <summary>
    /// Appends a marker vertex's position, normal, and color to the upload data.
    /// </summary>
    /// <param name="vertices">The destination vertex data.</param>
    /// <param name="position">The world-space vertex position.</param>
    /// <param name="normal">The outward sphere normal.</param>
    /// <param name="color">The marker color.</param>
    private static void AppendVertex(
        List<float> vertices,
        Vector3 position,
        Vector3 normal,
        Vector3 color
    )
    {
        vertices.Add(position.X);
        vertices.Add(position.Y);
        vertices.Add(position.Z);
        vertices.Add(normal.X);
        vertices.Add(normal.Y);
        vertices.Add(normal.Z);
        vertices.Add(color.X);
        vertices.Add(color.Y);
        vertices.Add(color.Z);
    }
}
