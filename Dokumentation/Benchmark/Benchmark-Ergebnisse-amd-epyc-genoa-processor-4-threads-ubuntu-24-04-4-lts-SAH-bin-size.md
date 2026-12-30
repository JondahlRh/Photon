# Benchmark-Ergebnisse

<!-- Automatisch aus artifacts/benchmarks/benchmark-results.json generiert. -->

## Umgebung

| Merkmal | Wert |
|---|---|
| Zeitpunkt (UTC) | 2026-12-21T02:21:28.9812612+00:00 |
| Prozessor | AMD EPYC-Genoa Processor (4 logische Prozessoren) |
| Betriebssystem | Ubuntu 24.04.4 LTS |
| .NET | .NET 10.0.11 |
| Bildgröße | 1920 × 1080 |
| Läufe pro Fall | 10 |
| Gesamtdauer | 190.68 s |

## Alle Messungen

| Modell | Dreiecke | Parallel | Beschleunigungsstruktur | Kachelung | Aufbau (ms) | Median (ms) | Mittelwert (ms) | Stdabw. (ms) | Mrays/s |
|---|---:|:---:|---|---|---:|---:|---:|---:|---:|
| Cube on plane | 12 | Nein | BVH | Tiles 16x16 (16 × 16) | 0.0376 | 171.71 | 173.15 | 11.09 | 11.98 |
| Cube on plane | 12 | Nein | BVH SAH 4 | Tiles 16x16 (16 × 16) | 0.0318 | 148.07 | 148.63 | 6.02 | 13.95 |
| Cube on plane | 12 | Nein | BVH SAH 8 | Tiles 16x16 (16 × 16) | 0.0225 | 150.4 | 148.27 | 7.11 | 13.99 |
| Cube on plane | 12 | Nein | BVH SAH 12 | Tiles 16x16 (16 × 16) | 0.0199 | 146.03 | 145.2 | 6.51 | 14.28 |
| Cube on plane | 12 | Nein | BVH SAH 16 | Tiles 16x16 (16 × 16) | 0.0189 | 146.49 | 147.49 | 8.34 | 14.06 |
| Cube on plane | 12 | Nein | BVH SAH 32 | Tiles 16x16 (16 × 16) | 0.0179 | 148.7 | 148.26 | 6.91 | 13.99 |
| Cube on plane | 12 | Ja | BVH | Tiles 16x16 (16 × 16) | 0.0099 | 53.96 | 55.31 | 4.81 | 37.49 |
| Cube on plane | 12 | Ja | BVH SAH 4 | Tiles 16x16 (16 × 16) | 0.0151 | 44.18 | 45.39 | 3.8 | 45.68 |
| Cube on plane | 12 | Ja | BVH SAH 8 | Tiles 16x16 (16 × 16) | 0.0205 | 45.2 | 44.77 | 2.3 | 46.32 |
| Cube on plane | 12 | Ja | BVH SAH 12 | Tiles 16x16 (16 × 16) | 0.0243 | 45.48 | 45.57 | 3.38 | 45.5 |
| Cube on plane | 12 | Ja | BVH SAH 16 | Tiles 16x16 (16 × 16) | 0.0229 | 42.8 | 44.85 | 5.18 | 46.24 |
| Cube on plane | 12 | Ja | BVH SAH 32 | Tiles 16x16 (16 × 16) | 0.0289 | 46.12 | 46.98 | 2.49 | 44.14 |
| Rocket | 84 | Nein | BVH | Tiles 16x16 (16 × 16) | 0.0743 | 207.09 | 207.92 | 5.19 | 9.97 |
| Rocket | 84 | Nein | BVH SAH 4 | Tiles 16x16 (16 × 16) | 0.078 | 167.12 | 165.53 | 6.67 | 12.53 |
| Rocket | 84 | Nein | BVH SAH 8 | Tiles 16x16 (16 × 16) | 0.0758 | 163.57 | 164.28 | 6.16 | 12.62 |
| Rocket | 84 | Nein | BVH SAH 12 | Tiles 16x16 (16 × 16) | 0.0791 | 168.1 | 166.2 | 6.85 | 12.48 |
| Rocket | 84 | Nein | BVH SAH 16 | Tiles 16x16 (16 × 16) | 0.0836 | 167.48 | 165.15 | 6.84 | 12.56 |
| Rocket | 84 | Nein | BVH SAH 32 | Tiles 16x16 (16 × 16) | 0.0969 | 165.86 | 164.21 | 6.72 | 12.63 |
| Rocket | 84 | Ja | BVH | Tiles 16x16 (16 × 16) | 0.0665 | 54.54 | 55.8 | 3.18 | 37.16 |
| Rocket | 84 | Ja | BVH SAH 4 | Tiles 16x16 (16 × 16) | 0.0719 | 45.63 | 45.45 | 1.24 | 45.63 |
| Rocket | 84 | Ja | BVH SAH 8 | Tiles 16x16 (16 × 16) | 0.077 | 45.77 | 45.35 | 2.35 | 45.73 |
| Rocket | 84 | Ja | BVH SAH 12 | Tiles 16x16 (16 × 16) | 0.082 | 46.69 | 49.36 | 5.36 | 42.01 |
| Rocket | 84 | Ja | BVH SAH 16 | Tiles 16x16 (16 × 16) | 0.0867 | 51.62 | 51.14 | 4.12 | 40.55 |
| Rocket | 84 | Ja | BVH SAH 32 | Tiles 16x16 (16 × 16) | 0.0926 | 44.29 | 45.61 | 2.83 | 45.47 |
| Shuttle | 616 | Nein | BVH | Tiles 16x16 (16 × 16) | 0.8747 | 230.03 | 233.12 | 7.41 | 8.89 |
| Shuttle | 616 | Nein | BVH SAH 4 | Tiles 16x16 (16 × 16) | 0.8496 | 187.05 | 186.9 | 6.13 | 11.09 |
| Shuttle | 616 | Nein | BVH SAH 8 | Tiles 16x16 (16 × 16) | 0.8593 | 188.76 | 188.58 | 5.37 | 11 |
| Shuttle | 616 | Nein | BVH SAH 12 | Tiles 16x16 (16 × 16) | 0.884 | 184.08 | 186.15 | 7.54 | 11.14 |
| Shuttle | 616 | Nein | BVH SAH 16 | Tiles 16x16 (16 × 16) | 0.9547 | 190.47 | 189.42 | 4.06 | 10.95 |
| Shuttle | 616 | Nein | BVH SAH 32 | Tiles 16x16 (16 × 16) | 1.0518 | 190.32 | 189.15 | 5.21 | 10.96 |
| Shuttle | 616 | Ja | BVH | Tiles 16x16 (16 × 16) | 0.9181 | 62.73 | 63.36 | 4.63 | 32.73 |
| Shuttle | 616 | Ja | BVH SAH 4 | Tiles 16x16 (16 × 16) | 0.832 | 52.07 | 53.84 | 4.9 | 38.51 |
| Shuttle | 616 | Ja | BVH SAH 8 | Tiles 16x16 (16 × 16) | 0.8507 | 53.95 | 53.38 | 4.17 | 38.84 |
| Shuttle | 616 | Ja | BVH SAH 12 | Tiles 16x16 (16 × 16) | 0.8668 | 50.54 | 50.65 | 1.8 | 40.94 |
| Shuttle | 616 | Ja | BVH SAH 16 | Tiles 16x16 (16 × 16) | 0.9183 | 51.61 | 51.11 | 1.75 | 40.57 |
| Shuttle | 616 | Ja | BVH SAH 32 | Tiles 16x16 (16 × 16) | 1.7673 | 54.88 | 57.28 | 5.38 | 36.2 |
| Shuttle | 128480 | Nein | BVH | Tiles 16x16 (16 × 16) | 705.2381 | 593.14 | 597.62 | 18.47 | 3.47 |
| Shuttle | 128480 | Nein | BVH SAH 4 | Tiles 16x16 (16 × 16) | 348.2774 | 452.24 | 453.57 | 11.68 | 4.57 |
| Shuttle | 128480 | Nein | BVH SAH 8 | Tiles 16x16 (16 × 16) | 349.5333 | 418.6 | 422.3 | 11.42 | 4.91 |
| Shuttle | 128480 | Nein | BVH SAH 12 | Tiles 16x16 (16 × 16) | 355.3061 | 438.63 | 441.19 | 16.2 | 4.7 |
| Shuttle | 128480 | Nein | BVH SAH 16 | Tiles 16x16 (16 × 16) | 368.6697 | 430.13 | 430.92 | 9.76 | 4.81 |
| Shuttle | 128480 | Nein | BVH SAH 32 | Tiles 16x16 (16 × 16) | 390.7281 | 433.66 | 441.87 | 22.17 | 4.69 |
| Shuttle | 128480 | Ja | BVH | Tiles 16x16 (16 × 16) | 691.824 | 171.3 | 177.44 | 20.43 | 11.69 |
| Shuttle | 128480 | Ja | BVH SAH 4 | Tiles 16x16 (16 × 16) | 340.7584 | 140.3 | 141.63 | 9.57 | 14.64 |
| Shuttle | 128480 | Ja | BVH SAH 8 | Tiles 16x16 (16 × 16) | 343.1052 | 125.62 | 126.04 | 13.32 | 16.45 |
| Shuttle | 128480 | Ja | BVH SAH 12 | Tiles 16x16 (16 × 16) | 351.9065 | 130 | 131.07 | 7.39 | 15.82 |
| Shuttle | 128480 | Ja | BVH SAH 16 | Tiles 16x16 (16 × 16) | 354.9754 | 124.48 | 123.84 | 5.77 | 16.74 |
| Shuttle | 128480 | Ja | BVH SAH 32 | Tiles 16x16 (16 × 16) | 385.4528 | 133.37 | 135.15 | 7.23 | 15.34 |

## Modellvergleich

Renderzeit in Millisekunden. Jede Zeile vergleicht Modelle bei gleicher Parallelisierung, Beschleunigungsstruktur und Kachelung. Die Dreieckszahl steht im Spaltenkopf.

| Parallel | Beschleunigungsstruktur | Kachelung | Cube on plane (12) | Rocket (84) | Shuttle (616) |
|---|---|---|---:|---:|---:|
| Nein | BVH | Tiles 16x16 (16 × 16) | 171.71 | 207.09 | 230.03 |
| Nein | BVH SAH 4 | Tiles 16x16 (16 × 16) | 148.07 | 167.12 | 187.05 |
| Nein | BVH SAH 8 | Tiles 16x16 (16 × 16) | 150.4 | 163.57 | 188.76 |
| Nein | BVH SAH 12 | Tiles 16x16 (16 × 16) | 146.03 | 168.1 | 184.08 |
| Nein | BVH SAH 16 | Tiles 16x16 (16 × 16) | 146.49 | 167.48 | 190.47 |
| Nein | BVH SAH 32 | Tiles 16x16 (16 × 16) | 148.7 | 165.86 | 190.32 |
| Ja | BVH | Tiles 16x16 (16 × 16) | 53.96 | 54.54 | 62.73 |
| Ja | BVH SAH 4 | Tiles 16x16 (16 × 16) | 44.18 | 45.63 | 52.07 |
| Ja | BVH SAH 8 | Tiles 16x16 (16 × 16) | 45.2 | 45.77 | 53.95 |
| Ja | BVH SAH 12 | Tiles 16x16 (16 × 16) | 45.48 | 46.69 | 50.54 |
| Ja | BVH SAH 16 | Tiles 16x16 (16 × 16) | 42.8 | 51.62 | 51.61 |
| Ja | BVH SAH 32 | Tiles 16x16 (16 × 16) | 46.12 | 44.29 | 54.88 |

## Vergleich der Kachelgrößen

Die Änderung ist relativ zur Zeilenkachelung (`Rows`): negative Werte bedeuten eine kürzere Renderzeit.

| Modell | Dreiecke | Parallel | Beschleunigungsstruktur | Kachelung | Median (ms) | Rows-Median (ms) | Änderung ggü. Rows |
|---|---:|:---:|---|---|---:|---:|---:|
Keine Messungen mit `Rows` als Referenz vorhanden.

## Vergleich der Parallelisierung

Speed-up = serieller Median / paralleler Median. Werte über 1 bedeuten, dass paralleles Rendering schneller war.

| Modell | Dreiecke | Beschleunigungsstruktur | Kachelung | Seriell (ms) | Parallel (ms) | Speed-up |
|---|---:|---|---|---:|---:|---:|
| Cube on plane | 12 | BVH | Tiles 16x16 (16 × 16) | 171.71 | 53.96 | 3.18× |
| Cube on plane | 12 | BVH SAH 4 | Tiles 16x16 (16 × 16) | 148.07 | 44.18 | 3.35× |
| Cube on plane | 12 | BVH SAH 8 | Tiles 16x16 (16 × 16) | 150.4 | 45.2 | 3.33× |
| Cube on plane | 12 | BVH SAH 12 | Tiles 16x16 (16 × 16) | 146.03 | 45.48 | 3.21× |
| Cube on plane | 12 | BVH SAH 16 | Tiles 16x16 (16 × 16) | 146.49 | 42.8 | 3.42× |
| Cube on plane | 12 | BVH SAH 32 | Tiles 16x16 (16 × 16) | 148.7 | 46.12 | 3.22× |
| Rocket | 84 | BVH | Tiles 16x16 (16 × 16) | 207.09 | 54.54 | 3.8× |
| Rocket | 84 | BVH SAH 4 | Tiles 16x16 (16 × 16) | 167.12 | 45.63 | 3.66× |
| Rocket | 84 | BVH SAH 8 | Tiles 16x16 (16 × 16) | 163.57 | 45.77 | 3.57× |
| Rocket | 84 | BVH SAH 12 | Tiles 16x16 (16 × 16) | 168.1 | 46.69 | 3.6× |
| Rocket | 84 | BVH SAH 16 | Tiles 16x16 (16 × 16) | 167.48 | 51.62 | 3.24× |
| Rocket | 84 | BVH SAH 32 | Tiles 16x16 (16 × 16) | 165.86 | 44.29 | 3.75× |
| Shuttle | 616 | BVH | Tiles 16x16 (16 × 16) | 230.03 | 62.73 | 3.67× |
| Shuttle | 616 | BVH SAH 4 | Tiles 16x16 (16 × 16) | 187.05 | 52.07 | 3.59× |
| Shuttle | 616 | BVH SAH 8 | Tiles 16x16 (16 × 16) | 188.76 | 53.95 | 3.5× |
| Shuttle | 616 | BVH SAH 12 | Tiles 16x16 (16 × 16) | 184.08 | 50.54 | 3.64× |
| Shuttle | 616 | BVH SAH 16 | Tiles 16x16 (16 × 16) | 190.47 | 51.61 | 3.69× |
| Shuttle | 616 | BVH SAH 32 | Tiles 16x16 (16 × 16) | 190.32 | 54.88 | 3.47× |
| Shuttle | 128480 | BVH | Tiles 16x16 (16 × 16) | 593.14 | 171.3 | 3.46× |
| Shuttle | 128480 | BVH SAH 4 | Tiles 16x16 (16 × 16) | 452.24 | 140.3 | 3.22× |
| Shuttle | 128480 | BVH SAH 8 | Tiles 16x16 (16 × 16) | 418.6 | 125.62 | 3.33× |
| Shuttle | 128480 | BVH SAH 12 | Tiles 16x16 (16 × 16) | 438.63 | 130 | 3.37× |
| Shuttle | 128480 | BVH SAH 16 | Tiles 16x16 (16 × 16) | 430.13 | 124.48 | 3.46× |
| Shuttle | 128480 | BVH SAH 32 | Tiles 16x16 (16 × 16) | 433.66 | 133.37 | 3.25× |

