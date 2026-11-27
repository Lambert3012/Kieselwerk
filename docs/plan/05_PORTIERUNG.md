# Portierung vom Browser-Prototyp

Der Prototyp (`index.html`, Version 1.4) ist die Referenz. Diese Tabelle zeigt, was 1:1
übernommen wird und was sich in Unity ändert.

| System | Prototyp | Unity |
|---|---|---|
| Welt | Höhenfeld 201×201, ein Mesh | 256×256 in 32er-Chunks mit LOD |
| Kiesel pro Meter | 600 | 600 |
| Schüttwinkel | 0,72 m Höhenunterschied | gleich, als Burst-Job |
| Lose Steine | 250–900, nur Boden-Kollision | 30.000–200.000, GPU, Stein-zu-Stein |
| Maschinen | 10, einfache Formen | 10, stilisierte Modelle mit Hydraulik-Rigs |
| Förderbänder | 1-m-Raster, Ladungen | gleich, Instancing |
| Wirtschaft | Werte im Code | ScriptableObjects + JSON-Export |
| Skilltree | 46 Fähigkeiten, HTML | gleiche Daten, UI Toolkit mit Zoom |
| Speichern | localStorage, Export als Text | Datei + Steam Cloud |
| Erfolge | 29, im Spiel | Steam-Erfolge |
| Tag/Nacht, Wetter | ja | ja, mit nassem Kies im Shader |
| Gamepad | Grundsteuerung | vollständig inkl. Menüs |

## Quelle der Zahlen
Alle Werte aus `SPIELBESCHREIBUNG.md` und `tools/balance-params.js` werden in M0 in
ScriptableObjects übertragen. Ab dann ist Unity die Quelle, und die Simulation liest den
JSON-Export.
