# Arbeitsprotokoll Kieselwerk (Unity)

## Stand 2026-11-27 – M0 + Vertical Slice (Rohfassung)

**Fertig**
- Unity 6000.3.29f1 (URP, Template „3D URP“), Input System, Werkzeuge aus ROAD TO VACATION übernommen (`tools/setup`, `tools/unity.ps1`).
- `KW.Core` (reines C#, ohne Unity): Kiesel-Höhenfeld 321 × 321 mit exakter Kieselzahl (25.000.000), Rutsch-Simulation (Schüttwinkel), Welterzeugung (Massiv mit 3 Gipfeln, 55 m, 0,9 s), Graben, Wirtschaft (Preise, Behälter, Skilltree mit 36 Fähigkeiten), Speichern mit Version + Prüfsumme.
- Zahlen in einer Quelle: `Assets/_Game/Config/economy.json`.
- Darstellung: eigener URP-Shader `KW/Gravel` (Sand/Kies-Überblendung, zwei Texturgrößen, Makro-Variation), Gelände in Chunks mit Collider, Ego-Steuerung, Werkzeug/Eimer im Bild, Effekte (Kiesel, Staub, Münzen, Flugkiesel), prozedurale Geräusche, HUD + Skilltree-Fenster (UI Toolkit, Archivo-Schrift, Vektor-Icons), 9 Einstiegsaufträge, Kaufhinweis, Autosave.
- Assets per Blender-Skript `tools/blender/build_yard.py` (headless): Kiesel- und Sandtextur, Silo, Baucontainer, Sortiertisch, Flutlichtmast, Zaun, Lkw, Warnschild, 16 Kieselformen, 9 Requisiten (Radlader, Dixi-Klo, Fässer, Paletten, Reifen, Kegel, Sandsäcke, Schubkarre, Torschild).
- Szene per Code: `KW.EditorTools.SliceBuilder` (nie von Hand ändern).
- Figma: Datei „Kieselwerk – Art Direction“ mit 4 Zielbildern (`docs/art/ziel-*.jpg`).
- Tests: dotnet 23/23, Unity EditMode 23/23, PlayMode 4/4. Belege: `docs/screenshots/unity-*.png`.
- Spielbare Fassungen außerhalb des Repos: `C:\Projekte\Kieselwerk-Spiel\` (Browser-v1.5 + Unity-VerticalSlice).

**Befehle**
- `powershell -ExecutionPolicy Bypass -File tools\unity.ps1 scene|test|evidence|build|all` (Editor muss geschlossen sein)
- Assets neu: `blender -b --factory-startup -P tools/blender/build_yard.py -- <repo> [--only textures|models|props] [--preview <dir>]`

## TO-DO

### Sofort (Qualität Vertical Slice)
- [ ] Windows-Build (gebaut, liegt in Kieselwerk-SpielNITY-VERTICALSLICE) IM FENSTER selbst anspielen: Steuerung, Graben, Verkaufen, Shop, Speichern/Laden.
- [ ] Licht: Berg wirkt noch flach und etwas zu grau → Sonne/Ambient/Grading gegen Zielbild 1 (`docs/art/ziel-1-hof-berg.jpg`) abgleichen, wärmer, mehr Hangschatten.
- [ ] Ego-Ansicht: Eimer und Handschuhe sind klobige Primitive → Arme, Handschuhe, Schaufeln (8 Stufen) und Behälter (12 Stufen) in Blender (#64).
- [ ] Hügelring am Horizont einfarbig grau → Farbe/Nebel anpassen, Büsche/Bäume, Wolken (#74).
- [ ] Kiesel-Textur: Kachelung auf weite Entfernung noch sichtbar, Nahbereich zu groß/glatt → 3D-Kiesel-Streuung nahe am Spieler (instanziert, `Pebbles.fbx`) (#66/#67).
- [ ] Ferner Sandboden: fleckige Grit-Flecken, Übergang Gelände ↔ FarGround prüfen.
- [ ] Popup „+N“ stapelt sich bei schnellem Graben → versetzen oder zusammenfassen.
- [ ] Pause-Menü (Esc) mit Einstellungen (Maus, Lautstärke, Grafik), Hauptmenü (#43).
- [ ] Englische Texte (alles liegt in `Texts.cs`/`Goals.cs`) (#45).
- [ ] Unity CLI installieren lassen (`! irm https://unity.com/install.ps1 | iex`), damit der Agent den offenen Editor steuern kann.

### Spiel (laut Roadmap)
- [ ] Sortiertisch + Kram (#30), Teelöffel als Startwerkzeug (#82), Glitzerkiesel (#32).
- [ ] Wirkung der übrigen Skills (Magnet, Kramtasche, Funkgerät, Glücksgriff, Detektor …) (#28).
- [ ] Funde + Diamant im Berg (#19), Berg-Prozent-Meilensteine (#80), Berg-Abschnitte (#81).
- [ ] M2: Burst-Job fürs Rutschen, LOD-Chunks, GPU-Steine (#13–#18), Lawinen-Audio (#20).
- [ ] M3: Maschinen (Greifarm zuerst), Förderbänder, Silo-Ring, Lkw, Offline-Fortschritt (#21–#26); Automatik-Zweig aus der Maschinenliste erzeugen.
- [ ] M4: Skilltree-Ansicht mit Zoom (#27), Prestige (#33), Erfolge (#34), Balance-Sim liest `economy.json` (#5/#35).
- [ ] M5: Tag/Nacht, Regen, echte Foley statt Synth-Sound (#36–#40, #65), Musik.
- [ ] FMOD bleibt offen (Download nur mit fmod.com-Konto) – bis dahin Unity-Audio (#63).
- [ ] CI-Build mit GameCI (#3), Branch-Regeln (#2).
- [ ] GitHub-Issues #1, #4, #6–#12 nach Prüfung abhaken.
