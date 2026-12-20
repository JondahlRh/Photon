// -----------------------------------------------------------------------------
// Author:        MJZgh
// AI Assistance: Claude for code documentation and Code feedback
// -----------------------------------------------------------------------------

using Photon.Core.Rendering;
using Photon.Core.Scenes;

namespace Photon.Core.InputOutput;

/// <summary>
/// The scene loaded from a scene.json file and the warnings collected while reading it.
/// </summary>
/// <param name="Scene">The loaded scene.</param>
/// <param name="Settings">The render settings derived from the background.</param>
/// <param name="Warnings">Unknown, unsupported or invalid fields, in file order.</param>
public sealed record SceneImportResult(
    Scene Scene,
    RenderSettings Settings,
    IReadOnlyList<string> Warnings
);
