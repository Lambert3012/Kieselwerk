# Architektur (Unity)

## Rendering (URP, stilisiert)

- URP mit eigenem Stil-Shader (Shader Graph): weiche Licht-Übergänge, farbige Schatten,
  Rand-Licht, Vertex-Farben für Kiesel-Variation
- Screen Space Ambient Occlusion, weiche Schatten, Bloom, Farbkorrektur je Tageszeit
- Höhendunst und Wolkenschatten als eigener Effekt, stilisierter Himmel mit Farbverläufen
- GPU Resident Drawer und Occlusion Culling für viele Maschinen und Steine
- Upscaling: STP, FSR, DLSS; eigene Grafikstufe für das Steam Deck
- Staub als weiche Partikelwolken (VFX Graph), die vom Licht eingefärbt werden

## Überblick

```
┌──────────────────────────────────────────────────────────────┐
│ Spielzustand (GameState)  ◄──── Speichern/Laden, Steam Cloud │
│  Kasse, Upgrades, Maschinen, Statistik, Aktien, Erfolge      │
└──────┬───────────────┬──────────────────┬────────────────────┘
       │               │                  │
┌──────▼─────┐  ┌──────▼───────┐  ┌───────▼─────────┐
│ Welt       │  │ Wirtschaft   │  │ Präsentation    │
│ Höhenfeld  │  │ Preise       │  │ UI Toolkit      │
│ Rutschen   │  │ Skilltree    │  │ Audio, VFX      │
│ Lose Steine│  │ Aufträge     │  │ Tag/Nacht/Wetter│
│ Maschinen  │  │ Prestige     │  │ Kamera-Feel     │
│ Bänder     │  │ Erfolge      │  │                 │
└────────────┘  └──────────────┘  └─────────────────┘
```

Die Systeme sprechen über einen zentralen `GameState` und Ereignisse (C#-Events bzw. ein
kleiner Event-Bus), nicht direkt miteinander.

## Projektstruktur

```
Assets/
  _Project/
    Scripts/
      Core/          GameState, Events, Save, Zeit, Einstellungen
      World/         Heightfield, Chunks, Granular (Rutschen), LooseStones (GPU)
      Player/        Ego-Controller, Werkzeuge, Interaktion
      Machines/      Maschinen-Definitionen, Platzierung, Arbeit, Animation
      Logistics/     Förderbänder, Ladungen, Silo, Lkw
      Economy/       Preise, Skilltree, Aufträge, Prestige, Glitzerkiesel
      Meta/          Erfolge, Statistik, Steam
      UI/            HUD, Menüs, Skilltree-Ansicht, Baucontainer
      Audio/         Sound-Pools, Musik
    Data/            ScriptableObjects: Maschinen, Fähigkeiten, Schaufeln, Behälter, Funde
    Shaders/         Stil-Shader (Shader Graph), Gelände, Kiesel-Instancing, Compute (Steine, Rutschen)
    Audio/FMOD/      FMOD-Projekt und Banks
    Art/  Audio/  Prefabs/  Scenes/
  Tests/             Edit-Mode- und Play-Mode-Tests
tools/               Balance-Simulation, Datenexport
```

## Welt: der Kiesberg

### Höhenfeld (feste Masse)
- Raster 1 m, Fläche 256 × 256 m (Prototyp: 200 × 200). Pro Zelle eine Kieselzahl `uint`.
- Höhe = Kieselzahl / 600 (600 Kiesel = 1 m), wie im Prototyp.
- **Chunks** von 32 × 32 Zellen, je ein eigenes Mesh. Nur geänderte Chunks werden neu
  gebaut; Vertex-Updates über `Mesh.SetVertexBufferData` mit Teilbereichen.
- **LOD:** ferne Chunks mit halber oder Viertel-Auflösung, Nähte über Skirts.
- Gelände-Shader im Stil-Guide: weiche Farbverläufe, handgemalte Detail-Textur, Rand-Licht
  an Hängen, Glanz bei Regen.

### Rutschen (Schüttwinkel)
- Zellulärer Automat wie im Prototyp: Ist eine Zelle mehr als 0,72 m höher als ein Nachbar,
  rutscht der Überschuss ab.
- Läuft als **Burst-Job** nur auf einer „aktiven Liste“ (geänderte Zellen und Nachbarn),
  mit Budget pro Frame. Ganzer Berg bei Spielstart einmal stabilisiert (Ladebildschirm).
- Abgerutschte Mengen erzeugen Anfragen an das System für lose Steine.

### Lose Steine (Physik nur außen)
- **GPU-Partikel-Physik** per Compute-Shader (vereinfachtes DEM): Kugeln mit Radius,
  Schwerkraft, Kollision gegen das Höhenfeld (als Textur), Stein-zu-Stein-Kollision über
  ein räumliches Hash-Gitter, Reibung, Rollwiderstand, Einschlafen.
- Darstellung mit `Graphics.RenderMeshIndirect` (ein Draw-Call für alle Steine, mehrere
  Stein-Formen über Varianten).
- **Einschlafen:** Steine, die eine Weile ruhen, werden auf der GPU markiert, beim nächsten
  Rücklesen (asynchron, `AsyncGPUReadback`) dem Höhenfeld gutgeschrieben und gelöscht.
  Die Kieselzahl bleibt exakt.
- Budget nach Grafikstufe: 30.000 (Steam Deck) / 60.000 / 120.000 / 200.000 aktive Steine (Ziel nach Messung in der Vorproduktion).
- Handmodellierte Kiesel-Formen statt Kugeln: Kollision als Kugel-Cluster, Darstellung mit 3 LODs.
- Ein loser Stein kann für mehrere Kiesel stehen (Gewicht), wenn das Budget voll ist
  (Brocken-Bündelung).

### Funde und Diamant
- Pro Zelle optional ein Fund. Wird die Zelle leer, erscheint der Fund als Objekt.
- Der Diamant wird wie im Prototyp gewichtet nach Kieselmenge platziert.

## Spieler
- Ego-Controller mit Character Controller, Beschleunigung, Kopfwippen, Landen, Sprinten.
- Werkzeug-Ansicht als eigene Kamera-Ebene; Schaufel-Animationen per Animator.
- Graben: Raycast gegen Höhenfeld, Kieselentnahme im Radius, Effekte.
- Neues Input System (Tastatur/Maus, Gamepad, Steam Deck).

## Maschinen und Logistik
- Maschinendaten als ScriptableObjects (Tempo, Menge, Reichweite, Preis, Wachstum).
- **Simulation getrennt von Darstellung:** Maschinen arbeiten in einem festen Takt
  (z. B. 10 Hz) als Burst-Job; Animationen nur in Sichtweite.
- Ferne Maschinen arbeiten gebündelt (wie im Prototyp).
- Förderbänder als Raster-Graph; Ladungen als Datenstrom, Darstellung per Instancing.
- Offline-Fortschritt: Zeit seit dem letzten Speichern × Leistung, begrenzt durch Nachtschicht.

## Wirtschaft
- Alle Zahlen aus ScriptableObjects; Export als JSON für `tools/balance-sim.js`.
- Preis pro Kiesel = Grundpreis × Faktoren (Veredelung, Händler, Aktien, Regen, Kiesrausch).
- Große Zahlen: `double` reicht bis ca. 1e15 sicher; Anzeige mit Mio./Mrd./Bio.

## Speichern
- JSON (komprimiert) im persistenten Datenpfad, automatisch alle 30 s und beim Beenden.
- Höhenfeld als komprimiertes Binärfeld (Run-Length + Deflate).
- Steam Cloud für den Spielstand-Ordner.
- Versionsfeld und Migrationen zwischen Spielstand-Versionen.

## UI
- UI Toolkit (UXML/USS) für HUD, Menüs, Skilltree (Zoom/Verschieben), Baucontainer.
- Gamepad-Navigation in allen Menüs.
- Lokalisierung mit dem Unity Localization Package (DE/EN).

## Leistungsbudget (Ziel GTX 1060, 1080p, 60 FPS = 16,6 ms)

| Bereich | Budget |
|---|---|
| Gelände (Rendern + Updates) | 3 ms |
| Lose Steine (Compute + Rendern) | 3 ms |
| Schatten | 2,5 ms |
| Maschinen, Bänder, Wirtschaft | 1,5 ms |
| Rutsch-Simulation | 1 ms |
| UI, Audio, Rest | 2 ms |
| Reserve | 3,6 ms |
