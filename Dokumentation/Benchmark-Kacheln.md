# Benchmark: Kacheln statt Zeilen

Ticket: [#240 Kacheln statt Zeilen](https://github.com/JondahlRh/Photon/issues/240)
Autor: XISander (mit Unterstützung von Claude)

Die Markdown-Berichte werden standardmäßig unter
`Dokumentation/Benchmark/Benchmark-Ergebnisse-<CPU>-<Threads>-<Betriebssystem>.md`
gespeichert. Zum Aktualisieren im Repository-Ordner
`./scripts/generate_benchmark_report.sh` ausführen; dafür muss `jq` installiert sein.

## Fragestellung

Bisher wurde das Bild zeilenweise parallel gerendert: Jeder Arbeitsschritt war eine ganze
Bildzeile. Das Ticket fragt, ob eine Aufteilung in rechteckige Kacheln durch bessere
Cache-Nutzung messbar schneller ist. Die Idee dahinter: Benachbarte Strahlen einer Kachel
treffen ähnliche Teile der Szene und damit dieselben BVH-Knoten und Dreiecke, die dann noch im
Cache liegen.

## Umsetzung

- `Tile` beschreibt ein Rechteck im Bild.
- `FrameBuffer` teilt das Bild in Kacheln auf, merkt sich pro Kachel, ob sie fertig ist, und
  berechnet den Fortschritt über fertige Pixel. Kacheln am rechten und unteren Rand werden
  kleiner, wenn die Bildgröße kein Vielfaches der Kachelgröße ist.
- `RayTracer` verteilt die Kacheln mit `Parallel.For` auf alle Kerne.
- Das Renderfenster zeigt fertige Kacheln sofort an.
- Zeilen sind ein Sonderfall: Kacheln mit Bildbreite × 1 Pixel. Damit lassen sich beide
  Varianten mit demselben Code vergleichen.
- Der Standard ist `FrameBuffer.DefaultTileSize = 16`, also 16 × 16 Pixel (siehe Entscheidung).

## Messaufbau

| | |
|---|---|
| Prozessor | AMD Ryzen 7 9800X3D (8 Kerne, 16 Threads, 96 MB L3-Cache) |
| System | Windows 11, .NET 10.0.13, Release-Build |
| Bildgröße | 1920 × 1080 |
| Läufe | 10 gemessene Läufe pro Fall, vorher mindestens 3 Renders und 1 s Aufwärmen |
| Szene | Kamera `Camera.FrameBounds`, ein Punktlicht über der Kamera (mit Schattenstrahlen) |
| Kennzahl | Median der Renderzeit (ohne Aufbau der Beschleunigungsstruktur) |

Modelle:

| Modell | Dreiecke | Quelle |
|---|---:|---|
| Cube on plane | 12 | `examples/cube-on-plane.obj` |
| Rocket | 84 | `examples/rocket.obj` |
| Shuttle | 616 | `examples/shuttle.obj` |
| al26 | 1 643 970 | nicht im Repository (141 MB), als Argument übergeben |

Brute Force wurde nur für Modelle bis 10 000 Dreiecke gemessen.

## Ergebnisse

Median der Renderzeit in ms mit BVH, in Klammern die Abweichung gegenüber Zeilen:

| Modell | Zeilen | 8 × 8 | 16 × 16 | 32 × 32 | 64 × 64 | 128 × 128 |
|---|---:|---:|---:|---:|---:|---:|
| Cube on plane | 12,8 | 12,2 (−5 %) | 13,4 (+5 %) | 15,2 (+19 %) | 15,8 (+23 %) | 18,9 (+48 %) |
| Rocket | 15,5 | 16,6 (+7 %) | 14,7 (−5 %) | 18,1 (+17 %) | 16,1 (+4 %) | 23,1 (+49 %) |
| Shuttle | 17,4 | 15,6 (−10 %) | 16,0 (−8 %) | 17,9 (+3 %) | 20,7 (+19 %) | 30,0 (+72 %) |
| al26 | 67,0 | 62,4 (−7 %) | **61,0 (−9 %)** | 65,6 (−2 %) | 96,9 (+45 %) | 124,1 (+85 %) |

Standardabweichung bei al26: Zeilen 5,3 ms, 8 × 8 11,7 ms, 16 × 16 8,0 ms, 32 × 32 1,6 ms.

Mit Brute Force waren 8 × 8 Kacheln bei allen drei kleinen Modellen 4–13 % schneller als
Zeilen; Kacheln ab 64 × 64 waren auch hier langsamer.

Ein früherer Lauf ohne al26 ergab für die kleinen Modelle ein ähnliches Bild, mit 8 × 8 und
16 × 16 jeweils 4–15 % vor den Zeilen. Die Unterschiede zwischen kleinen Kacheln und Zeilen
liegen bei den kleinen Modellen also im Bereich der Schwankung zwischen zwei Läufen.

## Auswertung

1. **Kleine Kacheln (8 × 8, 16 × 16) sind etwa gleich schnell oder etwas schneller als
   Zeilen.** Beim großen Modell al26 sind 16 × 16 Kacheln rund 9 % schneller. Die Streuung der
   Einzelläufe ist dort aber fast so groß wie der Unterschied; der Vorteil ist also vorhanden,
   aber knapp.
2. **Ein Cache-Effekt ist nicht eindeutig nachweisbar.** Wäre bessere Cache-Nutzung der
   Hauptgrund, müsste der Vorteil mit der Modellgröße deutlich wachsen. Er ist beim Modell mit
   1,6 Mio. Dreiecken aber ähnlich groß wie bei Modellen mit wenigen hundert Dreiecken, die
   vollständig in den Cache passen.
3. **Große Kacheln sind deutlich langsamer**, bei al26 mit +45 % (64 × 64) und +85 %
   (128 × 128) noch stärker als bei den kleinen Modellen. Die wahrscheinliche Ursache ist eine
   ungleiche Verteilung der Arbeit: Bei 128 × 128 gibt es nur 135 Kacheln für 16 Threads. Die
   teuren Kacheln liegen dort, wo das Modell im Bild ist, und am Ende rechnen nur noch wenige
   Kerne.
4. **Der große L3-Cache des Testrechners schwächt einen möglichen Cache-Effekt ab.** Die
   Daten von al26 (Dreiecke, BVH-Knoten, Eckpunkte) belegen grob geschätzt 200 MB. Der häufig
   benötigte Teil davon passt bei 96 MB L3-Cache aber zu einem großen Teil in den Cache. Auf
   Prozessoren mit 16–36 MB L3-Cache könnte der Vorteil von Kacheln größer ausfallen.

## Einschränkungen

- Gemessen wurde nur auf einem Rechner, und zwar einem mit ungewöhnlich großem Cache.
- Der BVH wird bei jedem Render neu und auf nur einem Kern aufgebaut. Bei al26 dauert das
  jedes Mal etwa 7 s. Die Renderzeit wird getrennt davon gemessen, die Speicherbereinigung nach
  dem Aufbau kann die Messung aber stören und die größere Streuung bei al26 erklären.
- Es wurde nicht getrennt gemessen, welcher Anteil auf den Cache und welcher auf die
  Verteilung der Arbeit auf die Kerne entfällt (etwa mit nur einem Kern).

## Entscheidung

Standard ist **16 × 16 Pixel** (`FrameBuffer.DefaultTileSize`):

- 16 × 16 war beim großen Modell am schnellsten und bei den kleinen Modellen etwa gleichauf
  mit Zeilen.
- 8 × 8 ist im Rahmen der Messgenauigkeit gleich schnell, erzeugt aber viermal so viele
  Kacheln (bei 1920 × 1080: 32 400 statt 8 160).
- Größere Kacheln sind wegen der ungleichen Verteilung der Arbeit deutlich langsamer.

Eine andere Kachelgröße lässt sich weiterhin über
`new FrameBuffer(breite, höhe, kachelBreite, kachelHöhe)` wählen.

## Messung wiederholen

Im Repository-Ordner ausführen. Das Ergebnis steht danach in
`artifacts/benchmarks/benchmark-results.json`.

```powershell
dotnet run --project Software/Quellen/tools/Photon.Benchmarks --configuration Release
```

Mit einem zusätzlichen Modell, das nicht im Repository liegt:

```powershell
dotnet run --project Software/Quellen/tools/Photon.Benchmarks --configuration Release -- examples/al26.obj
```

Für einen Vergleich auf anderen Prozessoren den Benchmark auf weiteren Rechnern ausführen. Die
JSON-Datei enthält den Prozessornamen, die Ergebnisse lassen sich so direkt gegenüberstellen.
