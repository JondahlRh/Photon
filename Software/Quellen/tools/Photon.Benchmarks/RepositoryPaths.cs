// -----------------------------------------------------------------------------
// Author:        Jondahl Rhenius
// AI Assistance: Copilot for information & documentation
// -----------------------------------------------------------------------------

namespace Photon.Benchmarks;

/// <summary>
/// Resolves paths relative to the Photon repository root.
/// </summary>
internal static class RepositoryPaths
{
    /// <summary>
    /// Finds the directory containing the Photon solution file.
    /// </summary>
    /// <returns>The absolute path to the Photon repository root.</returns>
    /// <exception cref="DirectoryNotFoundException">Thrown when the repository root cannot be found.</exception>
    internal static string FindRoot()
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
}
