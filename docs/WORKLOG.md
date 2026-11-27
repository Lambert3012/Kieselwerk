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
- [x] **Ton in Testläufen** behoben: `BatchMute.cs` (vor dem Szenenladen) + `KW_MUTE=1` in `tools/unity.ps1`, Log zeigt `[KW] audio muted`. Alte Notiz: Batch-/Beleg-Läufe haben Sounds über die Lautsprecher abgespielt (Nutzer gestört). Fix im Code: `GameRoot.Awake` setzt im Batchmode `AudioListener.volume = 0` – **noch nicht getestet/committet geprüft**; vor dem nächsten Lauf kurz verifizieren (z. B. Log-Zeile) und zusätzlich `-nosound`/Audio-Abschaltung in `tools/unity.ps1` prüfen.
- [ ] Windows-Build (gebaut, liegt in Kieselwerk-SpielNITY-VERTICALSLICE) IM FENSTER selbst anspielen: Steuerung, Graben, Verkaufen, Shop, Speichern/Laden.
- [x] Licht wärmer, tiefe Seitensonne, weniger Ambient (2026-11-27 abends). Rest: Hangschatten am Hauptgipfel noch schwach – weiter gegen Zielbild 1 abgleichen.
- [x] Ego-Ansicht aus Blender (`tools/blender/build_viewmodel.py`): Arm mit Warnjacke + Lederhandschuh im Griff, 7 Schaufeln, Eimer/Großer Eimer/Wanne mit Kies-Füllung. Offen: Schaufelblätter größer, Zähne der Baggerschaufel schweben, Behälter ab Stufe 3 (Schubkarre …) nicht von Hand tragbar → eigenes Konzept.
- [x] Wolken (Shader `KW/Clouds` auf Himmelskuppel), Hügel mit Sandtextur. Offen: Büsche/Bäume am Horizont.
- [x] 3D-Kiesel-Streuung `PebbleScatter` sichtbar und gut (9 je Feld). Alte Notiz: (771–2.831 Instanzen, 4 Farbvarianten) – **Belegbild noch nicht angesehen** (`docs/screenshots/unity-02-graben.png`); prüfen, ob sie sichtbar sind und gut aussehen. Kachelung in der Ferne weiter beobachten.
- [x] Fernboden feiner gekachelt (1600×), Normal Map schwächer. Übergang Gelände ↔ FarGround noch prüfen.
- [x] „+N“-Popups werden bei schnellem Graben zusammengefasst und leicht versetzt.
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
