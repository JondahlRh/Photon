// -----------------------------------------------------------------------------
// Author:        Jondahl Rhenius
// AI Assistance: Copilot for information & documentation
// -----------------------------------------------------------------------------

using System.Text.Json;
using Photon.Benchmarks;

/// <summary>Provides the benchmark application entry point.</summary>
internal static partial class Program
{
    /// <summary>
    /// The JSON settings used to format benchmark reports.
    /// </summary>
    private static readonly JsonSerializerOptions _jsonSerializerOptions = new()
    {
        WriteIndented = true,
    };

    /// <summary>Runs all benchmarks.</summary>
    /// <param name="args">Command-line arguments.</param>
    public static void Main(string[] args)
    {
        BenchmarkReport report = Benchmark.RunAll();

        string json = JsonSerializer.Serialize(report, _jsonSerializerOptions);
        string outputPath = Path.Combine(RepositoryPaths.FindRoot(), "benchmark-results.json");
        File.WriteAllText(outputPath, json);
        Console.WriteLine($"Benchmark report written to {outputPath}");
    }
}
