// -----------------------------------------------------------------------------
// Author:        Luca Lengl, XISander
// AI Assistance: Claude for Information, Bug and Warning
// -----------------------------------------------------------------------------

namespace Photon.Application.Services;

/// <summary>
/// The state of a <see cref="RenderJob"/>.
/// </summary>
public enum RenderJobStatus
{
    /// <summary>The job was created but has not started yet.</summary>
    Created,

    /// <summary>The image is being rendered.</summary>
    Running,

    /// <summary>All rows were rendered.</summary>
    Completed,

    /// <summary>The render was cancelled; finished tiles stay in the frame buffer.</summary>
    Cancelled,

    /// <summary>The render stopped because of an error.</summary>
    Failed,
}
