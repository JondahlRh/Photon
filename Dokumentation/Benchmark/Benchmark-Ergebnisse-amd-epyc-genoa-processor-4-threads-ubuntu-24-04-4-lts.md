# Benchmark-Ergebnisse

<!-- Automatisch aus artifacts/benchmarks/benchmark-results.json generiert. -->

## Umgebung

| Merkmal | Wert |
|---|---|
| Zeitpunkt (UTC) | 2026-12-09T09:36:49.5870074+00:00 |
| Prozessor | AMD EPYC-Genoa Processor (4 logische Prozessoren) |
| Betriebssystem | Ubuntu 24.04.4 LTS |
| .NET | .NET 10.0.11 |
| Bildgröße | 1920 × 1080 |
| Läufe pro Fall | 10 |
| Gesamtdauer | 1104.58 s |

## Alle Messungen

| Modell | Dreiecke | Parallel | Beschleunigungsstruktur | Kachelung | Aufbau (ms) | Median (ms) | Mittelwert (ms) | Stdabw. (ms) | Mrays/s |
|---|---:|:---:|---|---|---:|---:|---:|---:|---:|
| Cube on plane | 12 | Nein | BVH | Rows (1920 × 1) | 0.035 | 155.65 | 154.9 | 8.19 | 13.39 |
| Cube on plane | 12 | Nein | BVH | Tiles 8x8 (8 × 8) | 0.0165 | 169.29 | 167.13 | 4.86 | 12.41 |
| Cube on plane | 12 | Nein | BVH | Tiles 16x16 (16 × 16) | 0.012 | 167.44 | 166.34 | 6.38 | 12.47 |
| Cube on plane | 12 | Nein | BVH | Tiles 32x32 (32 × 32) | 0.0125 | 164.62 | 164.09 | 9.24 | 12.64 |
| Cube on plane | 12 | Nein | BVH | Tiles 64x64 (64 × 64) | 0.0088 | 175.18 | 172.36 | 4.75 | 12.03 |
| Cube on plane | 12 | Nein | BVH | Tiles 128x128 (128 × 128) | 0.009 | 169.94 | 168.71 | 6.56 | 12.29 |
| Cube on plane | 12 | Nein | Brute Force | Rows (1920 × 1) | 0.0057 | 245.85 | 247.25 | 6.08 | 8.39 |
| Cube on plane | 12 | Nein | Brute Force | Tiles 8x8 (8 × 8) | 0.0058 | 243.57 | 247.31 | 6.81 | 8.38 |
| Cube on plane | 12 | Nein | Brute Force | Tiles 16x16 (16 × 16) | 0.0062 | 249.77 | 248.18 | 5.66 | 8.36 |
| Cube on plane | 12 | Nein | Brute Force | Tiles 32x32 (32 × 32) | 0.0064 | 248.13 | 248.16 | 8.15 | 8.36 |
| Cube on plane | 12 | Nein | Brute Force | Tiles 64x64 (64 × 64) | 0.0048 | 248.72 | 248.92 | 6.41 | 8.33 |
| Cube on plane | 12 | Nein | Brute Force | Tiles 128x128 (128 × 128) | 0.003 | 249.38 | 249.4 | 6.3 | 8.31 |
| Cube on plane | 12 | Ja | BVH | Rows (1920 × 1) | 0.0077 | 48.93 | 49.65 | 2.12 | 41.77 |
| Cube on plane | 12 | Ja | BVH | Tiles 8x8 (8 × 8) | 0.008 | 45.16 | 46.16 | 4.72 | 44.92 |
| Cube on plane | 12 | Ja | BVH | Tiles 16x16 (16 × 16) | 0.0094 | 44.67 | 45.58 | 3.2 | 45.49 |
| Cube on plane | 12 | Ja | BVH | Tiles 32x32 (32 × 32) | 0.0077 | 44.52 | 45.13 | 1.62 | 45.95 |
| Cube on plane | 12 | Ja | BVH | Tiles 64x64 (64 × 64) | 0.0077 | 48.31 | 48.53 | 2.86 | 42.73 |
| Cube on plane | 12 | Ja | BVH | Tiles 128x128 (128 × 128) | 0.008 | 60.67 | 58.1 | 6.29 | 35.69 |
| Cube on plane | 12 | Ja | Brute Force | Rows (1920 × 1) | 0.0027 | 62.83 | 65.43 | 6.3 | 31.69 |
| Cube on plane | 12 | Ja | Brute Force | Tiles 8x8 (8 × 8) | 0.0024 | 74.61 | 76.66 | 15.16 | 27.05 |
| Cube on plane | 12 | Ja | Brute Force | Tiles 16x16 (16 × 16) | 0.0022 | 67.53 | 66.71 | 5.78 | 31.09 |
| Cube on plane | 12 | Ja | Brute Force | Tiles 32x32 (32 × 32) | 0.0024 | 64.95 | 66.27 | 3.7 | 31.29 |
| Cube on plane | 12 | Ja | Brute Force | Tiles 64x64 (64 × 64) | 0.0029 | 68.68 | 67.73 | 3 | 30.61 |
| Cube on plane | 12 | Ja | Brute Force | Tiles 128x128 (128 × 128) | 0.0026 | 72.16 | 72.71 | 7.65 | 28.52 |
| Rocket | 84 | Nein | BVH | Rows (1920 × 1) | 0.0585 | 196.27 | 196.78 | 8.07 | 10.54 |
| Rocket | 84 | Nein | BVH | Tiles 8x8 (8 × 8) | 0.0644 | 200.04 | 201.3 | 3.5 | 10.3 |
| Rocket | 84 | Nein | BVH | Tiles 16x16 (16 × 16) | 0.0571 | 200.03 | 199.95 | 1.86 | 10.37 |
| Rocket | 84 | Nein | BVH | Tiles 32x32 (32 × 32) | 0.0822 | 197.47 | 197.2 | 1.28 | 10.52 |
| Rocket | 84 | Nein | BVH | Tiles 64x64 (64 × 64) | 0.0583 | 200.75 | 199.78 | 2.39 | 10.38 |
| Rocket | 84 | Nein | BVH | Tiles 128x128 (128 × 128) | 0.062 | 199.23 | 199.21 | 1.07 | 10.41 |
| Rocket | 84 | Nein | Brute Force | Rows (1920 × 1) | 0.0033 | 1211.13 | 1215.83 | 20.14 | 1.71 |
| Rocket | 84 | Nein | Brute Force | Tiles 8x8 (8 × 8) | 0.004 | 1203.85 | 1205.28 | 8.82 | 1.72 |
| Rocket | 84 | Nein | Brute Force | Tiles 16x16 (16 × 16) | 0.0032 | 1204.94 | 1206.67 | 13.96 | 1.72 |
| Rocket | 84 | Nein | Brute Force | Tiles 32x32 (32 × 32) | 0.0033 | 1215.84 | 1216.93 | 9.12 | 1.7 |
| Rocket | 84 | Nein | Brute Force | Tiles 64x64 (64 × 64) | 0.0032 | 1214.1 | 1217.28 | 18.72 | 1.7 |
| Rocket | 84 | Nein | Brute Force | Tiles 128x128 (128 × 128) | 0.0032 | 1206.06 | 1209.86 | 18.93 | 1.71 |
| Rocket | 84 | Ja | BVH | Rows (1920 × 1) | 0.0608 | 59.02 | 59.43 | 2.87 | 34.89 |
| Rocket | 84 | Ja | BVH | Tiles 8x8 (8 × 8) | 0.0562 | 55.52 | 58.46 | 6.62 | 35.47 |
| Rocket | 84 | Ja | BVH | Tiles 16x16 (16 × 16) | 0.0591 | 58.79 | 58.81 | 3.16 | 35.26 |
| Rocket | 84 | Ja | BVH | Tiles 32x32 (32 × 32) | 0.0603 | 88.56 | 82.38 | 17.62 | 25.17 |
| Rocket | 84 | Ja | BVH | Tiles 64x64 (64 × 64) | 0.0587 | 60.67 | 63.44 | 7.44 | 32.68 |
| Rocket | 84 | Ja | BVH | Tiles 128x128 (128 × 128) | 0.0567 | 68.3 | 67.96 | 4.67 | 30.51 |
| Rocket | 84 | Ja | Brute Force | Rows (1920 × 1) | 0.0026 | 337.83 | 342.16 | 29 | 6.06 |
| Rocket | 84 | Ja | Brute Force | Tiles 8x8 (8 × 8) | 0.0026 | 320.69 | 320.14 | 7.94 | 6.48 |
| Rocket | 84 | Ja | Brute Force | Tiles 16x16 (16 × 16) | 0.003 | 311.99 | 313.32 | 7.44 | 6.62 |
| Rocket | 84 | Ja | Brute Force | Tiles 32x32 (32 × 32) | 0.0029 | 329.93 | 342.92 | 41.55 | 6.05 |
| Rocket | 84 | Ja | Brute Force | Tiles 64x64 (64 × 64) | 0.0032 | 335.29 | 336.5 | 10.55 | 6.16 |
| Rocket | 84 | Ja | Brute Force | Tiles 128x128 (128 × 128) | 0.0028 | 332.01 | 336.89 | 18.33 | 6.16 |
| Shuttle | 616 | Nein | BVH | Rows (1920 × 1) | 0.7762 | 228.42 | 230.21 | 6.31 | 9.01 |
| Shuttle | 616 | Nein | BVH | Tiles 8x8 (8 × 8) | 0.7714 | 228.99 | 232.08 | 7.39 | 8.93 |
| Shuttle | 616 | Nein | BVH | Tiles 16x16 (16 × 16) | 0.7694 | 225.09 | 228.87 | 8.58 | 9.06 |
| Shuttle | 616 | Nein | BVH | Tiles 32x32 (32 × 32) | 0.7756 | 227.43 | 229 | 6.19 | 9.05 |
| Shuttle | 616 | Nein | BVH | Tiles 64x64 (64 × 64) | 0.772 | 224.58 | 226.19 | 5.13 | 9.17 |
| Shuttle | 616 | Nein | BVH | Tiles 128x128 (128 × 128) | 0.7705 | 222.77 | 226.69 | 6.54 | 9.15 |
| Shuttle | 616 | Nein | Brute Force | Rows (1920 × 1) | 0.0091 | 8988.6 | 8974.44 | 47.26 | 0.23 |
| Shuttle | 616 | Nein | Brute Force | Tiles 8x8 (8 × 8) | 0.0097 | 8905.6 | 8915.89 | 62.12 | 0.23 |
| Shuttle | 616 | Nein | Brute Force | Tiles 16x16 (16 × 16) | 0.0115 | 8923.55 | 8942.88 | 64.1 | 0.23 |
| Shuttle | 616 | Nein | Brute Force | Tiles 32x32 (32 × 32) | 0.0102 | 8663.68 | 8721.16 | 135.18 | 0.24 |
| Shuttle | 616 | Nein | Brute Force | Tiles 64x64 (64 × 64) | 0.0135 | 8649.4 | 8655.19 | 35.63 | 0.24 |
| Shuttle | 616 | Nein | Brute Force | Tiles 128x128 (128 × 128) | 0.0101 | 8663.21 | 8667.16 | 42.18 | 0.24 |
| Shuttle | 616 | Ja | BVH | Rows (1920 × 1) | 0.7855 | 69.73 | 72.9 | 7.67 | 28.44 |
| Shuttle | 616 | Ja | BVH | Tiles 8x8 (8 × 8) | 0.9062 | 70.78 | 71.7 | 3.28 | 28.92 |
| Shuttle | 616 | Ja | BVH | Tiles 16x16 (16 × 16) | 0.7738 | 68.47 | 68.64 | 2.71 | 30.21 |
| Shuttle | 616 | Ja | BVH | Tiles 32x32 (32 × 32) | 0.788 | 69.3 | 70.02 | 3.53 | 29.61 |
| Shuttle | 616 | Ja | BVH | Tiles 64x64 (64 × 64) | 0.7769 | 76.2 | 76.88 | 4.83 | 26.97 |
| Shuttle | 616 | Ja | BVH | Tiles 128x128 (128 × 128) | 0.7939 | 98.45 | 96.38 | 10.4 | 21.51 |
| Shuttle | 616 | Ja | Brute Force | Rows (1920 × 1) | 0.0086 | 2284.12 | 2283.29 | 19.45 | 0.91 |
| Shuttle | 616 | Ja | Brute Force | Tiles 8x8 (8 × 8) | 0.0053 | 2231.3 | 2234.23 | 21.21 | 0.93 |
| Shuttle | 616 | Ja | Brute Force | Tiles 16x16 (16 × 16) | 0.0072 | 2259.72 | 2291.2 | 126.09 | 0.91 |
| Shuttle | 616 | Ja | Brute Force | Tiles 32x32 (32 × 32) | 0.0083 | 2245.85 | 2250.92 | 28.79 | 0.92 |
| Shuttle | 616 | Ja | Brute Force | Tiles 64x64 (64 × 64) | 0.0091 | 2240.55 | 2253.48 | 33.08 | 0.92 |
| Shuttle | 616 | Ja | Brute Force | Tiles 128x128 (128 × 128) | 0.0107 | 2305.48 | 2311.3 | 44.6 | 0.9 |

## Modellvergleich

Renderzeit in Millisekunden. Jede Zeile vergleicht Modelle bei gleicher Parallelisierung, Beschleunigungsstruktur und Kachelung. Die Dreieckszahl steht im Spaltenkopf.

| Parallel | Beschleunigungsstruktur | Kachelung | Cube on plane (12) | Rocket (84) | Shuttle (616) |
|---|---|---|---:|---:|---:|
| Nein | BVH | Rows (1920 × 1) | 155.65 | 196.27 | 228.42 |
| Nein | BVH | Tiles 8x8 (8 × 8) | 169.29 | 200.04 | 228.99 |
| Nein | BVH | Tiles 16x16 (16 × 16) | 167.44 | 200.03 | 225.09 |
| Nein | BVH | Tiles 32x32 (32 × 32) | 164.62 | 197.47 | 227.43 |
| Nein | BVH | Tiles 64x64 (64 × 64) | 175.18 | 200.75 | 224.58 |
| Nein | BVH | Tiles 128x128 (128 × 128) | 169.94 | 199.23 | 222.77 |
| Nein | Brute Force | Rows (1920 × 1) | 245.85 | 1211.13 | 8988.6 |
| Nein | Brute Force | Tiles 8x8 (8 × 8) | 243.57 | 1203.85 | 8905.6 |
| Nein | Brute Force | Tiles 16x16 (16 × 16) | 249.77 | 1204.94 | 8923.55 |
| Nein | Brute Force | Tiles 32x32 (32 × 32) | 248.13 | 1215.84 | 8663.68 |
| Nein | Brute Force | Tiles 64x64 (64 × 64) | 248.72 | 1214.1 | 8649.4 |
| Nein | Brute Force | Tiles 128x128 (128 × 128) | 249.38 | 1206.06 | 8663.21 |
| Ja | BVH | Rows (1920 × 1) | 48.93 | 59.02 | 69.73 |
| Ja | BVH | Tiles 8x8 (8 × 8) | 45.16 | 55.52 | 70.78 |
| Ja | BVH | Tiles 16x16 (16 × 16) | 44.67 | 58.79 | 68.47 |
| Ja | BVH | Tiles 32x32 (32 × 32) | 44.52 | 88.56 | 69.3 |
| Ja | BVH | Tiles 64x64 (64 × 64) | 48.31 | 60.67 | 76.2 |
| Ja | BVH | Tiles 128x128 (128 × 128) | 60.67 | 68.3 | 98.45 |
| Ja | Brute Force | Rows (1920 × 1) | 62.83 | 337.83 | 2284.12 |
| Ja | Brute Force | Tiles 8x8 (8 × 8) | 74.61 | 320.69 | 2231.3 |
| Ja | Brute Force | Tiles 16x16 (16 × 16) | 67.53 | 311.99 | 2259.72 |
| Ja | Brute Force | Tiles 32x32 (32 × 32) | 64.95 | 329.93 | 2245.85 |
| Ja | Brute Force | Tiles 64x64 (64 × 64) | 68.68 | 335.29 | 2240.55 |
| Ja | Brute Force | Tiles 128x128 (128 × 128) | 72.16 | 332.01 | 2305.48 |

## Vergleich der Kachelgrößen

Die Änderung ist relativ zur Zeilenkachelung (`Rows`): negative Werte bedeuten eine kürzere Renderzeit.

| Modell | Dreiecke | Parallel | Beschleunigungsstruktur | Kachelung | Median (ms) | Rows-Median (ms) | Änderung ggü. Rows |
|---|---:|:---:|---|---|---:|---:|---:|
| Cube on plane | 12 | Nein | BVH | Rows (1920 × 1) | 155.65 | 155.65 | 0% |
| Cube on plane | 12 | Nein | BVH | Tiles 8x8 (8 × 8) | 169.29 | 155.65 | +8.77% |
| Cube on plane | 12 | Nein | BVH | Tiles 16x16 (16 × 16) | 167.44 | 155.65 | +7.58% |
| Cube on plane | 12 | Nein | BVH | Tiles 32x32 (32 × 32) | 164.62 | 155.65 | +5.76% |
| Cube on plane | 12 | Nein | BVH | Tiles 64x64 (64 × 64) | 175.18 | 155.65 | +12.55% |
| Cube on plane | 12 | Nein | BVH | Tiles 128x128 (128 × 128) | 169.94 | 155.65 | +9.18% |
| Cube on plane | 12 | Nein | Brute Force | Rows (1920 × 1) | 245.85 | 245.85 | 0% |
| Cube on plane | 12 | Nein | Brute Force | Tiles 8x8 (8 × 8) | 243.57 | 245.85 | -0.93% |
| Cube on plane | 12 | Nein | Brute Force | Tiles 16x16 (16 × 16) | 249.77 | 245.85 | +1.59% |
| Cube on plane | 12 | Nein | Brute Force | Tiles 32x32 (32 × 32) | 248.13 | 245.85 | +0.93% |
| Cube on plane | 12 | Nein | Brute Force | Tiles 64x64 (64 × 64) | 248.72 | 245.85 | +1.17% |
| Cube on plane | 12 | Nein | Brute Force | Tiles 128x128 (128 × 128) | 249.38 | 245.85 | +1.44% |
| Cube on plane | 12 | Ja | BVH | Rows (1920 × 1) | 48.93 | 48.93 | 0% |
| Cube on plane | 12 | Ja | BVH | Tiles 8x8 (8 × 8) | 45.16 | 48.93 | -7.7% |
| Cube on plane | 12 | Ja | BVH | Tiles 16x16 (16 × 16) | 44.67 | 48.93 | -8.71% |
| Cube on plane | 12 | Ja | BVH | Tiles 32x32 (32 × 32) | 44.52 | 48.93 | -9.01% |
| Cube on plane | 12 | Ja | BVH | Tiles 64x64 (64 × 64) | 48.31 | 48.93 | -1.26% |
| Cube on plane | 12 | Ja | BVH | Tiles 128x128 (128 × 128) | 60.67 | 48.93 | +23.99% |
| Cube on plane | 12 | Ja | Brute Force | Rows (1920 × 1) | 62.83 | 62.83 | 0% |
| Cube on plane | 12 | Ja | Brute Force | Tiles 8x8 (8 × 8) | 74.61 | 62.83 | +18.75% |
| Cube on plane | 12 | Ja | Brute Force | Tiles 16x16 (16 × 16) | 67.53 | 62.83 | +7.48% |
| Cube on plane | 12 | Ja | Brute Force | Tiles 32x32 (32 × 32) | 64.95 | 62.83 | +3.37% |
| Cube on plane | 12 | Ja | Brute Force | Tiles 64x64 (64 × 64) | 68.68 | 62.83 | +9.3% |
| Cube on plane | 12 | Ja | Brute Force | Tiles 128x128 (128 × 128) | 72.16 | 62.83 | +14.84% |
| Rocket | 84 | Nein | BVH | Rows (1920 × 1) | 196.27 | 196.27 | 0% |
| Rocket | 84 | Nein | BVH | Tiles 8x8 (8 × 8) | 200.04 | 196.27 | +1.92% |
| Rocket | 84 | Nein | BVH | Tiles 16x16 (16 × 16) | 200.03 | 196.27 | +1.92% |
| Rocket | 84 | Nein | BVH | Tiles 32x32 (32 × 32) | 197.47 | 196.27 | +0.62% |
| Rocket | 84 | Nein | BVH | Tiles 64x64 (64 × 64) | 200.75 | 196.27 | +2.28% |
| Rocket | 84 | Nein | BVH | Tiles 128x128 (128 × 128) | 199.23 | 196.27 | +1.51% |
| Rocket | 84 | Nein | Brute Force | Rows (1920 × 1) | 1211.13 | 1211.13 | 0% |
| Rocket | 84 | Nein | Brute Force | Tiles 8x8 (8 × 8) | 1203.85 | 1211.13 | -0.6% |
| Rocket | 84 | Nein | Brute Force | Tiles 16x16 (16 × 16) | 1204.94 | 1211.13 | -0.51% |
| Rocket | 84 | Nein | Brute Force | Tiles 32x32 (32 × 32) | 1215.84 | 1211.13 | +0.39% |
| Rocket | 84 | Nein | Brute Force | Tiles 64x64 (64 × 64) | 1214.1 | 1211.13 | +0.25% |
| Rocket | 84 | Nein | Brute Force | Tiles 128x128 (128 × 128) | 1206.06 | 1211.13 | -0.42% |
| Rocket | 84 | Ja | BVH | Rows (1920 × 1) | 59.02 | 59.02 | 0% |
| Rocket | 84 | Ja | BVH | Tiles 8x8 (8 × 8) | 55.52 | 59.02 | -5.93% |
| Rocket | 84 | Ja | BVH | Tiles 16x16 (16 × 16) | 58.79 | 59.02 | -0.39% |
| Rocket | 84 | Ja | BVH | Tiles 32x32 (32 × 32) | 88.56 | 59.02 | +50.04% |
| Rocket | 84 | Ja | BVH | Tiles 64x64 (64 × 64) | 60.67 | 59.02 | +2.8% |
| Rocket | 84 | Ja | BVH | Tiles 128x128 (128 × 128) | 68.3 | 59.02 | +15.71% |
| Rocket | 84 | Ja | Brute Force | Rows (1920 × 1) | 337.83 | 337.83 | 0% |
| Rocket | 84 | Ja | Brute Force | Tiles 8x8 (8 × 8) | 320.69 | 337.83 | -5.07% |
| Rocket | 84 | Ja | Brute Force | Tiles 16x16 (16 × 16) | 311.99 | 337.83 | -7.65% |
| Rocket | 84 | Ja | Brute Force | Tiles 32x32 (32 × 32) | 329.93 | 337.83 | -2.34% |
| Rocket | 84 | Ja | Brute Force | Tiles 64x64 (64 × 64) | 335.29 | 337.83 | -0.75% |
| Rocket | 84 | Ja | Brute Force | Tiles 128x128 (128 × 128) | 332.01 | 337.83 | -1.72% |
| Shuttle | 616 | Nein | BVH | Rows (1920 × 1) | 228.42 | 228.42 | 0% |
| Shuttle | 616 | Nein | BVH | Tiles 8x8 (8 × 8) | 228.99 | 228.42 | +0.25% |
| Shuttle | 616 | Nein | BVH | Tiles 16x16 (16 × 16) | 225.09 | 228.42 | -1.46% |
| Shuttle | 616 | Nein | BVH | Tiles 32x32 (32 × 32) | 227.43 | 228.42 | -0.43% |
| Shuttle | 616 | Nein | BVH | Tiles 64x64 (64 × 64) | 224.58 | 228.42 | -1.68% |
| Shuttle | 616 | Nein | BVH | Tiles 128x128 (128 × 128) | 222.77 | 228.42 | -2.47% |
| Shuttle | 616 | Nein | Brute Force | Rows (1920 × 1) | 8988.6 | 8988.6 | 0% |
| Shuttle | 616 | Nein | Brute Force | Tiles 8x8 (8 × 8) | 8905.6 | 8988.6 | -0.92% |
| Shuttle | 616 | Nein | Brute Force | Tiles 16x16 (16 × 16) | 8923.55 | 8988.6 | -0.72% |
| Shuttle | 616 | Nein | Brute Force | Tiles 32x32 (32 × 32) | 8663.68 | 8988.6 | -3.61% |
| Shuttle | 616 | Nein | Brute Force | Tiles 64x64 (64 × 64) | 8649.4 | 8988.6 | -3.77% |
| Shuttle | 616 | Nein | Brute Force | Tiles 128x128 (128 × 128) | 8663.21 | 8988.6 | -3.62% |
| Shuttle | 616 | Ja | BVH | Rows (1920 × 1) | 69.73 | 69.73 | 0% |
| Shuttle | 616 | Ja | BVH | Tiles 8x8 (8 × 8) | 70.78 | 69.73 | +1.49% |
| Shuttle | 616 | Ja | BVH | Tiles 16x16 (16 × 16) | 68.47 | 69.73 | -1.82% |
| Shuttle | 616 | Ja | BVH | Tiles 32x32 (32 × 32) | 69.3 | 69.73 | -0.63% |
| Shuttle | 616 | Ja | BVH | Tiles 64x64 (64 × 64) | 76.2 | 69.73 | +9.27% |
| Shuttle | 616 | Ja | BVH | Tiles 128x128 (128 × 128) | 98.45 | 69.73 | +41.18% |
| Shuttle | 616 | Ja | Brute Force | Rows (1920 × 1) | 2284.12 | 2284.12 | 0% |
| Shuttle | 616 | Ja | Brute Force | Tiles 8x8 (8 × 8) | 2231.3 | 2284.12 | -2.31% |
| Shuttle | 616 | Ja | Brute Force | Tiles 16x16 (16 × 16) | 2259.72 | 2284.12 | -1.07% |
| Shuttle | 616 | Ja | Brute Force | Tiles 32x32 (32 × 32) | 2245.85 | 2284.12 | -1.68% |
| Shuttle | 616 | Ja | Brute Force | Tiles 64x64 (64 × 64) | 2240.55 | 2284.12 | -1.91% |
| Shuttle | 616 | Ja | Brute Force | Tiles 128x128 (128 × 128) | 2305.48 | 2284.12 | +0.94% |

## Vergleich der Parallelisierung

Speed-up = serieller Median / paralleler Median. Werte über 1 bedeuten, dass paralleles Rendering schneller war.

| Modell | Dreiecke | Beschleunigungsstruktur | Kachelung | Seriell (ms) | Parallel (ms) | Speed-up |
|---|---:|---|---|---:|---:|---:|
| Cube on plane | 12 | BVH | Rows (1920 × 1) | 155.65 | 48.93 | 3.18× |
| Cube on plane | 12 | BVH | Tiles 8x8 (8 × 8) | 169.29 | 45.16 | 3.75× |
| Cube on plane | 12 | BVH | Tiles 16x16 (16 × 16) | 167.44 | 44.67 | 3.75× |
| Cube on plane | 12 | BVH | Tiles 32x32 (32 × 32) | 164.62 | 44.52 | 3.7× |
| Cube on plane | 12 | BVH | Tiles 64x64 (64 × 64) | 175.18 | 48.31 | 3.63× |
| Cube on plane | 12 | BVH | Tiles 128x128 (128 × 128) | 169.94 | 60.67 | 2.8× |
| Cube on plane | 12 | Brute Force | Rows (1920 × 1) | 245.85 | 62.83 | 3.91× |
| Cube on plane | 12 | Brute Force | Tiles 8x8 (8 × 8) | 243.57 | 74.61 | 3.26× |
| Cube on plane | 12 | Brute Force | Tiles 16x16 (16 × 16) | 249.77 | 67.53 | 3.7× |
| Cube on plane | 12 | Brute Force | Tiles 32x32 (32 × 32) | 248.13 | 64.95 | 3.82× |
| Cube on plane | 12 | Brute Force | Tiles 64x64 (64 × 64) | 248.72 | 68.68 | 3.62× |
| Cube on plane | 12 | Brute Force | Tiles 128x128 (128 × 128) | 249.38 | 72.16 | 3.46× |
| Rocket | 84 | BVH | Rows (1920 × 1) | 196.27 | 59.02 | 3.33× |
| Rocket | 84 | BVH | Tiles 8x8 (8 × 8) | 200.04 | 55.52 | 3.6× |
| Rocket | 84 | BVH | Tiles 16x16 (16 × 16) | 200.03 | 58.79 | 3.4× |
| Rocket | 84 | BVH | Tiles 32x32 (32 × 32) | 197.47 | 88.56 | 2.23× |
| Rocket | 84 | BVH | Tiles 64x64 (64 × 64) | 200.75 | 60.67 | 3.31× |
| Rocket | 84 | BVH | Tiles 128x128 (128 × 128) | 199.23 | 68.3 | 2.92× |
| Rocket | 84 | Brute Force | Rows (1920 × 1) | 1211.13 | 337.83 | 3.59× |
| Rocket | 84 | Brute Force | Tiles 8x8 (8 × 8) | 1203.85 | 320.69 | 3.75× |
| Rocket | 84 | Brute Force | Tiles 16x16 (16 × 16) | 1204.94 | 311.99 | 3.86× |
| Rocket | 84 | Brute Force | Tiles 32x32 (32 × 32) | 1215.84 | 329.93 | 3.69× |
| Rocket | 84 | Brute Force | Tiles 64x64 (64 × 64) | 1214.1 | 335.29 | 3.62× |
| Rocket | 84 | Brute Force | Tiles 128x128 (128 × 128) | 1206.06 | 332.01 | 3.63× |
| Shuttle | 616 | BVH | Rows (1920 × 1) | 228.42 | 69.73 | 3.28× |
| Shuttle | 616 | BVH | Tiles 8x8 (8 × 8) | 228.99 | 70.78 | 3.24× |
| Shuttle | 616 | BVH | Tiles 16x16 (16 × 16) | 225.09 | 68.47 | 3.29× |
| Shuttle | 616 | BVH | Tiles 32x32 (32 × 32) | 227.43 | 69.3 | 3.28× |
| Shuttle | 616 | BVH | Tiles 64x64 (64 × 64) | 224.58 | 76.2 | 2.95× |
| Shuttle | 616 | BVH | Tiles 128x128 (128 × 128) | 222.77 | 98.45 | 2.26× |
| Shuttle | 616 | Brute Force | Rows (1920 × 1) | 8988.6 | 2284.12 | 3.94× |
| Shuttle | 616 | Brute Force | Tiles 8x8 (8 × 8) | 8905.6 | 2231.3 | 3.99× |
| Shuttle | 616 | Brute Force | Tiles 16x16 (16 × 16) | 8923.55 | 2259.72 | 3.95× |
| Shuttle | 616 | Brute Force | Tiles 32x32 (32 × 32) | 8663.68 | 2245.85 | 3.86× |
| Shuttle | 616 | Brute Force | Tiles 64x64 (64 × 64) | 8649.4 | 2240.55 | 3.86× |
| Shuttle | 616 | Brute Force | Tiles 128x128 (128 × 128) | 8663.21 | 2305.48 | 3.76× |

