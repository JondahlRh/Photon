// -----------------------------------------------------------------------------
// Author: Florian Hipp
// AI Assistance: Claude for Information, Bugs, Warnings
// -----------------------------------------------------------------------------
using System.Numerics;
using Photon.Core.Scenes;

namespace Photon.Application.ViewModels;

/// <summary>
/// The editor state of the main window at the start of a render, so the scene can be edited again.
/// </summary>
/// <param name="Model">The imported model.</param>
/// <param name="ModelPath">The path of the imported model.</param>
/// <param name="CameraOrientation">The camera orientation around the model.</param>
/// <param name="CameraZoom">The camera zoom factor.</param>
/// <param name="RenderWidth">The image width in pixels.</param>
/// <param name="RenderHeight">The image height in pixels.</param>
/// <param name="Lights">Copies of the point lights; later edits do not change them.</param>
public sealed record SceneSnapshot(
    Model Model,
    string ModelPath,
    Quaternion CameraOrientation,
    double CameraZoom,
    int RenderWidth,
    int RenderHeight,
    IReadOnlyList<LightViewModel> Lights
);
