#!/usr/bin/env bash
# -----------------------------------------------------------------------------
# AI Assistance: Generated with AI assistance
# -----------------------------------------------------------------------------
# Generates a Markdown report from the latest benchmark JSON output.
# -----------------------------------------------------------------------------
set -euo pipefail

script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
repository_root="$(cd -- "${script_dir}/.." && pwd)"

if [[ $# -gt 2 ]]; then
  echo "Usage: $0 [benchmark-results.json] [output.md]" >&2
  exit 2
fi

input_file="${1:-${repository_root}/artifacts/benchmarks/benchmark-results.json}"

if ! command -v jq >/dev/null 2>&1; then
  echo "Error: jq is required to generate the benchmark report." >&2
  exit 1
fi

if [[ ! -f "${input_file}" ]]; then
  echo "Error: benchmark results not found: ${input_file}" >&2
  exit 1
fi

if ! jq -e '
  (.Environment.RunAtUtc | type == "string")
  and (.Environment.Framework | type == "string")
  and (.Environment.OperatingSystem | type == "string")
  and (.Environment.ProcessorName | type == "string")
  and (.Environment.ProcessorCount | type == "number")
  and (.Summary.ImageWidth | type == "number")
  and (.Summary.ImageHeight | type == "number")
  and (.Summary.RunsPerCase | type == "number")
  and (.Summary.DurationMilliseconds | type == "number")
  and (.Models | type == "array" and length > 0)
  and all(
    .Models[];
    (.ModelName | type == "string")
    and (.TriangleCount | type == "number")
    and (.ParallelRendering | type == "boolean")
    and (.Results | type == "array")
    and all(
      .Results[];
      (.AccelerationStructureName | type == "string")
      and (.TilingName | type == "string")
      and (.TileWidth | type == "number")
      and (.TileHeight | type == "number")
      and (.AverageAccelerationStructureBuildMilliseconds | type == "number")
      and (.AverageRenderMilliseconds | type == "number")
      and (.MedianRenderMilliseconds | type == "number")
      and (.StandardDeviationRenderMilliseconds | type == "number")
      and (.PrimaryRaysPerSecond | type == "number")
    )
  )
' "${input_file}" >/dev/null; then
  echo "Error: benchmark results have an invalid or unsupported format: ${input_file}" >&2
  exit 1
fi

if [[ $# -eq 2 ]]; then
  output_file="$2"
else
  environment_slug="$(
    jq -r '
      [
        .Environment.ProcessorName,
        "\(.Environment.ProcessorCount)-threads",
        .Environment.OperatingSystem
      ]
      | map(ascii_downcase | gsub("[^a-z0-9]+"; "-") | gsub("(^-|-$)"; ""))
      | join("-")
    ' "${input_file}"
  )"
  environment_slug="${environment_slug:-unknown-environment}"
  output_file="${repository_root}/Dokumentation/Benchmark/Benchmark-Ergebnisse-${environment_slug}.md"
fi

output_directory="$(dirname -- "${output_file}")"
mkdir -p -- "${output_directory}"
temporary_file="$(mktemp "${output_file}.tmp.XXXXXX")"
trap 'rm -f -- "${temporary_file}"' EXIT

jq -r '
  def markdown_text: tostring | gsub("[\r\n]"; " ") | gsub("\\|"; "/");
  def two_decimals: ((. * 100 | round) / 100 | tostring);
  def four_decimals: ((. * 10000 | round) / 10000 | tostring);
  def percentage($value):
    (if $value > 0 then "+" else "" end) + ($value | two_decimals) + "%";

  def cases:
    [
      .Models[] as $model
      | $model.Results[] as $result
      | {
          model: $model.ModelName,
          triangles: $model.TriangleCount,
          parallel: $model.ParallelRendering,
          acceleration: $result.AccelerationStructureName,
          tiling: $result.TilingName,
          tileWidth: $result.TileWidth,
          tileHeight: $result.TileHeight,
          buildMs: $result.AverageAccelerationStructureBuildMilliseconds,
          averageMs: $result.AverageRenderMilliseconds,
          medianMs: $result.MedianRenderMilliseconds,
          deviationMs: $result.StandardDeviationRenderMilliseconds,
          raysPerSecond: $result.PrimaryRaysPerSecond
        }
    ];

  def model_headers:
    reduce .Models[] as $model
      ([];
        if any(.[]; .name == $model.ModelName) then .
        else . + [{name: $model.ModelName, triangles: $model.TriangleCount}]
        end
      );

  def ordered_comparison_configs($cases):
    reduce $cases[] as $case
      ([];
        ([
          $case.parallel,
          $case.acceleration,
          $case.tiling,
          $case.tileWidth,
          $case.tileHeight
        ]) as $key
        | if any(.[]; .key == $key) then .
          else
            . + [
              {
                key: $key,
                parallel: $case.parallel,
                acceleration: $case.acceleration,
                tiling: $case.tiling,
                tileWidth: $case.tileWidth,
                tileHeight: $case.tileHeight
              }
            ]
          end
      );

  def model_comparison_rows($cases; $models):
    [
      ordered_comparison_configs($cases)[]
      | . as $config
      | "| \(if $config.parallel then "Ja" else "Nein" end) | \($config.acceleration | markdown_text) | \($config.tiling | markdown_text) (\($config.tileWidth) × \($config.tileHeight)) | "
        + ([
            $models[] as $model
            | (
                $cases
                | map(
                    select(
                      .model == $model.name
                      and .parallel == $config.parallel
                      and .acceleration == $config.acceleration
                      and .tiling == $config.tiling
                      and .tileWidth == $config.tileWidth
                      and .tileHeight == $config.tileHeight
                    )
                  )
                | .[0]
              ) as $case
            | if $case == null then "—" else ($case.medianMs | two_decimals) end
          ] | join(" | "))
        + " |"
    ]
    | join("\n");

  def tile_comparison_rows($cases):
    [
      $cases[] as $baseline
      | select($baseline.tiling == "Rows")
      | $cases[] as $result
      | select(
          $result.model == $baseline.model
          and $result.parallel == $baseline.parallel
          and $result.acceleration == $baseline.acceleration
        )
      | "| \($result.model | markdown_text) | \($result.triangles) | \(if $result.parallel then "Ja" else "Nein" end) | \($result.acceleration | markdown_text) | \($result.tiling | markdown_text) (\($result.tileWidth) × \($result.tileHeight)) | \($result.medianMs | two_decimals) | \($baseline.medianMs | two_decimals) | \(percentage((($result.medianMs - $baseline.medianMs) / $baseline.medianMs) * 100)) |"
    ]
    | if length == 0 then "Keine Messungen mit `Rows` als Referenz vorhanden." else join("\n") end;

  def parallel_comparison_rows($cases):
    [
      $cases[] as $single
      | select($single.parallel == false)
      | (
          $cases
          | map(
              select(
                .parallel == true
                and .model == $single.model
                and .triangles == $single.triangles
                and .acceleration == $single.acceleration
                and .tiling == $single.tiling
                and .tileWidth == $single.tileWidth
                and .tileHeight == $single.tileHeight
              )
            )
          | .[0]
        ) as $parallel
      | select($parallel != null)
      | "| \($single.model | markdown_text) | \($single.triangles) | \($single.acceleration | markdown_text) | \($single.tiling | markdown_text) (\($single.tileWidth) × \($single.tileHeight)) | \($single.medianMs | two_decimals) | \($parallel.medianMs | two_decimals) | \(if $parallel.medianMs > 0 then (($single.medianMs / $parallel.medianMs) | two_decimals) + "×" else "n/a" end) |"
    ]
    | if length == 0 then "Keine passenden seriellen und parallelen Messpaare vorhanden." else join("\n") end;

  . as $report
  | ($report | cases) as $cases
  | ($report | model_headers) as $models
  | "# Benchmark-Ergebnisse\n\n"
    + "<!-- Automatisch aus artifacts/benchmarks/benchmark-results.json generiert. -->\n\n"
    + "## Umgebung\n\n"
    + "| Merkmal | Wert |\n"
    + "|---|---|\n"
    + "| Zeitpunkt (UTC) | \($report.Environment.RunAtUtc | markdown_text) |\n"
    + "| Prozessor | \($report.Environment.ProcessorName | markdown_text) (\($report.Environment.ProcessorCount) logische Prozessoren) |\n"
    + "| Betriebssystem | \($report.Environment.OperatingSystem | markdown_text) |\n"
    + "| .NET | \($report.Environment.Framework | markdown_text) |\n"
    + "| Bildgröße | \($report.Summary.ImageWidth) × \($report.Summary.ImageHeight) |\n"
    + "| Läufe pro Fall | \($report.Summary.RunsPerCase) |\n"
    + "| Gesamtdauer | \((($report.Summary.DurationMilliseconds / 1000) | two_decimals)) s |\n\n"
    + "## Alle Messungen\n\n"
    + "| Modell | Dreiecke | Parallel | Beschleunigungsstruktur | Kachelung | Aufbau (ms) | Median (ms) | Mittelwert (ms) | Stdabw. (ms) | Mrays/s |\n"
    + "|---|---:|:---:|---|---|---:|---:|---:|---:|---:|\n"
    + ([
        $cases[]
        | "| \(.model | markdown_text) | \(.triangles) | \(if .parallel then "Ja" else "Nein" end) | \(.acceleration | markdown_text) | \(.tiling | markdown_text) (\(.tileWidth) × \(.tileHeight)) | \(.buildMs | four_decimals) | \(.medianMs | two_decimals) | \(.averageMs | two_decimals) | \(.deviationMs | two_decimals) | \((.raysPerSecond / 1000000) | two_decimals) |"
      ] | join("\n"))
    + "\n\n## Modellvergleich\n\n"
    + "Renderzeit in Millisekunden. Jede Zeile vergleicht Modelle bei gleicher Parallelisierung, Beschleunigungsstruktur und Kachelung. Die Dreieckszahl steht im Spaltenkopf.\n\n"
    + "| Parallel | Beschleunigungsstruktur | Kachelung | "
    + ([$models[] | "\(.name | markdown_text) (\(.triangles))"] | join(" | "))
    + " |\n|---|---|---|"
    + ([$models[] | "---:"] | join("|"))
    + "|\n"
    + model_comparison_rows($cases; $models)
    + "\n\n## Vergleich der Kachelgrößen\n\n"
    + "Die Änderung ist relativ zur Zeilenkachelung (`Rows`): negative Werte bedeuten eine kürzere Renderzeit.\n\n"
    + "| Modell | Dreiecke | Parallel | Beschleunigungsstruktur | Kachelung | Median (ms) | Rows-Median (ms) | Änderung ggü. Rows |\n"
    + "|---|---:|:---:|---|---|---:|---:|---:|\n"
    + tile_comparison_rows($cases)
    + "\n\n## Vergleich der Parallelisierung\n\n"
    + "Speed-up = serieller Median / paralleler Median. Werte über 1 bedeuten, dass paralleles Rendering schneller war.\n\n"
    + "| Modell | Dreiecke | Beschleunigungsstruktur | Kachelung | Seriell (ms) | Parallel (ms) | Speed-up |\n"
    + "|---|---:|---|---|---:|---:|---:|\n"
    + parallel_comparison_rows($cases)
    + "\n"
' "${input_file}" >"${temporary_file}"

mv -- "${temporary_file}" "${output_file}"
trap - EXIT

echo "Benchmark report written to ${output_file}"
