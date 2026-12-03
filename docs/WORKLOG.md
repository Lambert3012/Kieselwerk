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

### ▶▶ NÄCHSTES MAL HIER STARTEN (Stand 2026-12-03 abends, Design-Pass Teil 4 bis 20c351d; davor 2026-12-02 abends; Tests dotnet 141/141, Unity EditMode 141 + PlayMode 13 grün)
**03.12. nachts DESIGN-PASS (Nutzer: „mach das gesamte Design 100x cooler und geiler“), alles gepusht (294c8b2 … 7da7638):**
- Licht/Grade: wärmere, stärkere Sonne gegen kühl-blauen Schatten, weniger Dunst, Kontrast 22, Weißabgleich kühler (vorher milchig-beige). Hofboden = Poly Haven `gravelly_sand` (KW_Gravel `_SandTint/_SandPatches`), Fernboden passend.
- Halle: Petrol-Wandband (`Hall_Accent`, AlbedoMix 0.15!) mit gelber Kante, gemalter KIESELWERK-Schriftzug über dem Tor, Zonenbuchstaben A–H, Warnstreifen an allen Stützen (`tools/textures/hall_graphics.py` → `Resources/Decals`, `Decals.World`).
- **Boden** (`World/FloorPaint.cs`, Bänder folgen `PebbleField.Ground`): Radlader-Reifenspuren (weich überblendet, `M_Decal_tracks` transparent), gelber Doppel-Gehweg an beiden Längswänden, Parkbuchten rechts vom Tor, Sperrfläche am Tor.
- UI: HUD v3 „Werksschild“ (Petrol-Platten, gelbe Geld-Plakette, Tastenkappen); Baucontainer/Menü/Karte im selben Look; **Fuhrpark mit gerenderten 3/4-Porträts** (`AgentScripts/FleetPortraits.cs` + `tools/textures/fleet_crop.py` → `Resources/Fleet/<id>.png`, gesperrt = Silhouette; Importer NPOT=None!); **Hauptmenü filmisch** (Verlauf `UI/T_MenuFade.png`, Logo-Bild, große Knöpfe).
- Werkzeuge: `AgentScripts/DesignShots.cs` (`Fresh`, `View(0–7)`, `At(x,z,yaw,pitch)`, `DesignUi.Show(tab)`, `DesignUnlock.Go`), `AgentScripts/TopView.cs` (Draufsicht unter dem Dach).
- **Teil 2 (danach, Nutzer: „arbeite autonom non stop“, „Design, Features, Aussehen, Grafik, Effekte noch viel geiler“):** Außenanlage vor dem Tor (`World/Surroundings.cs`: Schotterstraße + Spuren, 10 Produkthalden Kies/Sand/Splitt mit Gravel-Shader, Mastleuchten, Nadelwald-Gürtel hinter ±161; das Tor ist bei z −42 abgesperrt → zählt der Blick von innen) · Feld-Leiste segmentiert + Mini-Balken „FELDER x / 108“ (alte `.sector`-Regeln überschrieben Farbe) · vier Stoffbanner KIES/SAND/SPLITT/KW unter dem Dach (wehen, `BannerSway`) · **Tageszeit** (`World/DayCycle.cs`, 16 min: Morgen → Mittag → goldene Stunde → Abendrot → Nacht mit 63 Flutlichtern (Forward+) → Morgen; Toasts beim Wechsel; `AgentScripts/DayShot.cs` Go(t)/Run; Himmel/Lampen-Material werden zur Laufzeit kopiert).
- **Teil 3 (b559f8a … 1db71b2):** **Goldene Stunde mit Spielwirkung** (jeder Stein ×1,25, `DayCycle.GoldenMultiplier`; `Economy.Boost` = Kiesrausch × Gold, jetzt zentral in `GameRoot` nach `Treasures.Tick` – vorher in `TreasureView`, lief dort nicht jeden Frame) + HUD-Abzeichen „☀ GOLDENE STUNDE · ×1,25“ + Toasts Beginn/Ende · **Kieselbuch** als Sammelkarten im Werks-Look (Petrol, runder Teller, seltene Goldrahmen + SELTEN, Silhouette) · **Auspuffrauch** an Diesel-Maschinen (Drehturm hinten oben, `Fx.Smoke` eigenes System, nur < 55 m; Elektro/Servo raucht nicht) · Hallenstrahler gehen abends **reihenweise vom Tor nach hinten** an, mit Flackern · Skilltree-Startzoom 0,88 · `DesignUi.Show("Menu")` repariert (war Testskript) · Grab-Effekte geprüft (ok: Staub, Steine fliegen in die Schaufel, +1). · **Mitarbeiter-Autos** (`World/StaffCars.cs`, Blender `tools/blender/build_car.py` → `Resources/Models/Car.fbx`: je 2 Maschinen ein Auto, max. 8 in den gemalten Buchten rechts vom Tor, neues Auto fährt durchs Tor an der Frontwand entlang und parkt vorwärts ein; Nase per Scheinwerfer-Material erkannt; Lack je Auto) · **Sternenhimmel** (`Shaders/KW_Stars.shader` + `Resources/M_Stars.mat`, 1600 funkelnde Sterne, nebelfrei, folgt der Kamera) · **Straßen-Mastleuchten** leuchten nachts (Spots, Gain 0,22, gehen als erste an).
- **Werksarbeiter** (15e05e9, Blender `tools/blender/build_worker.py` → `Resources/Models/Worker.fbx`, Teile Torso/Head/ArmL/R/LegL/R; `StaffCars.Walker`): bis 3, steigen aus geparkten Autos, laufen Runden zwischen Container/Silo/Lager/Parkplatz/Tor (Ziel nur auf flachem, freiem Boden mit freiem Weg per CapsuleCast), prozeduraler Gang, schauen sich um, warten vor dem Spieler; Kapsel-Collider.
- **Teil 4 (03.12. abends, Nutzer: „so hochwertig/umfangreich wie das Meteoriten-Spiel von Trymacs“ – vermutlich *No Asteroids*, Ego-Incremental „5 Mio. m³ Asteroid abbauen“; Maßstab, nicht kopieren):** Arbeitstag der Mitarbeiter (Feierabend: zu den Autos, Autos setzen aus der Bucht zurück und fahren heim, morgens zurück; `AgentScripts/ShiftCheck.cs`) · Eckstützen schließen Lichtspalt in den Hallenecken · Büro-Erfolge sortiert + „fast geschafft“ türkis · Arbeiter-Tätigkeiten (Vorarbeiter Klemmbrett, Schaufler gräbt mit Staub; Blender-Teile Clipboard/Shovel; `AgentScripts/WorkerPose.cs`) · Auspuff am echten Rohrende · **SPRENGLADUNGEN** (`World/Blasting.cs`, Taste G/LB, ab erster Maschine, 3 Ladungen à 75 s): Blender `build_dynamite.py`, Zündschnur-Funken + Piepen, Blitz, Feuerball `Shaders/KW_FireAdd` + `Resources/M_Fire`, Staubwalze/Pilz `Shaders/KW_Cloud` + `Resources/M_Cloud` über `Fx.Cloud` (Billboard! KW/Cloud ohne Pro-Vertex-Seed), Krater ≥ 5000 Steine (`GameSession.Blast`, ~63 Steine je Meter Zellhöhe), Felsbrocken (Helden-Kiesel, eigene Höhenfeld-Physik, 3 Schaufelschläge → `GameSession.BreakBoulder`), HUD-Stangen + Taste G. Tests: `AgentScripts/BlastTest.cs` (Plant, BoulderTest.Look/Hit), Zeitlupe per `Time.timeScale=0.05`. Ungehört: Knall/Piepen synthetisch.
- **TO-DO Qualitätsziel „No Asteroids“ (Nutzer 03.12. abends: „stop und pack auf die To-do-Liste“) – hier weitermachen:**
  1. [ ] **Werksdrohnen** (angefangen): Modell fertig (`tools/blender/build_drone.py` → `Resources/Models/Drone.fbx`, Teile Body/Rotor0–3/Laser, Materialien Drone_NavRed/NavGreen/Strobe), `KW/FireAdd` hat `_Line` für Laserstrahlen (LineRenderer), `Blasting.Claim(from)` + `Blasting.Break(b, byHand)` + `Boulder.Claimed` sind da. **Fehlt `World/Drones.cs`:** 1 Drohne ab 2 Maschinen, 2 ab 6; Patrouille 7–12 m hoch (Boden per SampleHeight, Dach ≤ 18 m), fliegt zu ruhenden Felsbrocken, schwebt 2,5 m darüber, Laser 3,5 s mit Funken/Staub → `Break(b,false)`, bringt Ladung zum Silo (Klappen auf, Staubpuff), zurück; Rotoren drehen (Space.Self up), Neigung nach Beschleunigung, Positionslichter blinken, Brummen synthetisch (3D-Loop). In GameRoot nach `Blast` anlegen, Screenshot-Test mit `BlastTest.Plant` + Zeitlupe.
  2. [ ] Sprengung: Brandfleck/Rußdecal im Krater; Knall + Piepen anhören (synthetisch, ungehört); Ladungen evtl. als Kauf/Skill statt nur Nachladen; Balance (5000 Steine = 250 € bei 0,05 €/Stein) mit Bot prüfen.
  3. [ ] Meilenstein-Münzen wirken grünlich/flach (CoinMat) – im Licht prüfen, ggf. Gold-Material.
  4. [ ] Weitere „No Asteroids“-Größe: Frist/Ziel sichtbar machen (Countdown-Gefühl), größere Abbrüche (ganze Hangstücke rutschen sichtbar als Brocken), Fahrzeug-/Geschütz-Moment, Koop später.
  5. [ ] Maschinen-Porträts nach Modelländerung neu rendern (`FleetPortraits.Go(215,22)` + `fleet_crop.py`).
- **Hof-Schild „KIESWERK“ ist Absicht** (Betriebsart, Büro sagt „Ruf des Kieswerks“).
- **Design offen (nächste Schritte):** Meilenstein-Münzen wirken grünlich/flach (CoinMat); Sprengung: Brandfleck im Krater, Drohnen; Arbeiter tun noch nichts Sichtbares (z. B. Klemmbrett, Schaufel, an Maschinen stehen); abends heimfahren/morgens kommen; Autos/Arbeiter werden bei Maschinen-Verkauf nicht weniger; (erledigt: fahrende Autos halten vor dem Spieler, nachts Scheinwerfer); Hof-Schild sagt „KIESWERK“ (Absicht? sonst KIESELWERK); Auspuff sitzt nicht exakt am Rohr des Modells (Turm-Bounds hinten rechts); Büro-Erfolge-Raster wirkt grau/gleichförmig; Maschinen-Porträts nach Modelländerung neu rendern (`FleetPortraits.Go(215,22)` im Play + `fleet_crop.py`). Unverfolgt: `Assets/Kieswerk.unity` (falsche Szene, nicht committen). Achtung Agent-Tests: nach Play-Neustart lädt das Spiel den echten Spielstand – **immer zuerst `DesignShots.Fresh`** (schaltet Speichern ab).

**02.12. abends erledigt (Block F Rollen, Teil 1):** **Gelände-Rollen** (`Machines.GroundAt/GroundFactor`): Saugrohr flacher Kies ×1,6 / Hang ×0,6, Mini/Bagger/Großbagger Hang ×1,5 / flach ×0,75; Info-Zeile an der Maschine („löst Hänge · Hang ×1,5“) + Rolle auf der Fuhrpark-Karte (unity-87) · Grundraten Mini 18→13, Bagger 40→30, Großbagger 240→180 · Fix: `StoneSlotsTests` kompilierte unter Unity nicht (`Does.Not.Contain(int)` → `Has.No.Member`). Bot 2 h (`docs/balance/2026-12-02-bot-rollen.txt`): Anteil **52 / 72 / 79 %** (30/60/90 min), längste Pause 49 s, **Berg nach 2 h 99 %** → kein 120-min-Messpunkt.
Verworfen am selben Tag: Greifarm-Sortieren + Sortierkiste (war gebaut, Blender-Kiste + Unity), weil der Nutzer am 02.12. „Greifarm sortiert nicht“ entschieden hat (parallele Sitzung, PR #88) → vollständig zurückgebaut.
Figma: Starter-Limit weiter gesperrt → Board-Skript `tools/figma/stage_board.js` (ein Aufruf).
**PR #88 in Unity geprüft (02.12. abends):** Szene neu gebaut (SliceBuilder per CLI), neue Metas/Hero-Materialien mitcommittet. Loses Bett am Hang: dicht und gut (Beleg `Screenshots/bed-hang.png` lokal). Befund 1: Alltags-Kiesel waren kühl-neutralgrau mit großem Hell/Dunkel-Sprung → „Ostereier“ neben dem warmen Berg → **Farbkorrektur `tools/textures/grade_hero.py`** (nach `build_hero_pebbles.py` laufen lassen; idempotent über PNG-Text `kw_graded`; seltene Quarz/Achat/Ammonit bleiben unverändert). Befund 2 (geklärt): die „Steinscheibe“ um den Spieler am Start ist ein echter Kieshaufen (Gegenprobe von der Seite, `AgentScripts/CellDump.cs`), kein Mitwander-Effekt. Trotzdem: Ring 2 zeichnet dünne Zellen (≤ 3 Lagen) jetzt wie das Nahbett (`PebbleScatter.ThinLayers`), damit dünne Haufen nah und fern gleich aussehen.

**03.12. Plan 18 weiter:** Steinrutsch als großer Moment (Top 2, unity-97: Lawinen-Erkennung ab 600 Steinbewegungen in ~1,5 s → Grollen, Staubwolke, Wackeln, rollende Steine, Meldung; `AgentScripts/SlideProbe.cs`) · **Kieselbuch** (Top 4, unity-98: `Core/Economy/Album.cs` im `Meta`, Sorte aus `M_Hero_<id>` beim Aufheben, Erstfund-Toast + Konfetti, 7 Alltagssorten +10 % Handwert, alle 10 nochmal +10 %; Reiter „Kieselbuch“ Taste 5; Bilder `build_slot_machine.py --album` → `Resources/Kiesel`) · **Klang je Sorte** (Top 3: Tonhöhe/Lautstärke/glasiges Klingeln je Sorte; **ungehört**, bitte anhören). **Steine aufschlagen** (H / rechter Stick, ab Spaten: Druse 6 % ×20, Goldader 1,5 % ×60, Ammonit 0,6 % ×120, sonst grau; Blender `build_crack.py` → `Resources/Models/CrackHalves.fbx`, `Feedback/CrackView.cs`, unity-99). **Krähe** (Blender `build_crow.py` → `Resources/Models/Crow.fbx`, `World/Crow.cs`: alle ~2–4 min landet sie 5–12 m vom Spieler auf einem Bandrahmen, pickt, klaut nach 6 s einen Stein und fliegt nach 9,5 s weg; Wurftreffer oder Hingehen (<3,2 m) verscheucht sie, ein geklauter Stein fällt zurück aufs Band; Krächzen synthetisch; unity-100). Wurfweite 14 m/s (~10 m). **Radlader verschüttet** (Plan 18 Top 5: Querbeschleunigung > 3,2 m/s² oder Bodenschlag → Steine fallen heraus und liegen wieder auf dem Boden, `WheelLoader.Spill`, gehobene Schaufel verschüttet mehr; Fahrtest: geradeaus 0, Vollgas-Kurve ~6 % der Ladung; `AgentScripts/SpillCheck.cs`). Bandstufen kosten nur noch 0,5/2/8 €/m (nur Tempo). **Werkshund** (Blender `build_dog.py` → `Resources/Models/Dog.fbx`, `World/Dog.cs`: liegt beim Container, folgt dir, apportiert danebengeworfene Steine (12 % bringt er „etwas Glänzendes“ = 25 × Handstein), Streicheln mit E nur beim Anschauen; prozeduraler Trab/Kopf/Schwanz, synthetisches Bellen; unity-101). **Fotomodus** (P: Zeit steht, HUD/Arme weg, freie Kamera WASD/Maus/Q/E/Shift, P/Esc zurück). **Fix** großes braunes X im Hauptmenü (Ego-Arme im Bild der Menü-Kamera). Befund Übersicht: große leere Sandflächen in der Halle → „Hof-Stufen“/mehr Leben. **Hof-Stufen Teil 1** (`World/YardGrowth.cs`, Blender `build_bigbag.py` → `BigBag.fbx`, `FlagPole.fbx`): Big Bags auf Paletten im Lager neben dem Silo, Anzahl 3 je Verdopplung der verkauften Steine (ab 500, max 48, freie Plätze per Kollisionsprüfung, Ploppen beim Erscheinen); drei wehende Fahnen am Tor ab Meilenstein 1 (unity-102/103). Offen: weitere Hof-Stufen (Schotterwege, Lichterketten, Mitarbeiter-Autos), Aufschlag-Funde ins Kieselbuch, Regen/goldene Stunde.

**03.12. Förderbänder komplett neu (Nutzer: „neu, sinnvoller, angenehmer, nicht so fett, smoother, mehr Laufleistung bzw. infinity“):**
- Kern `BeltNetwork`: Bänder stauen nie – ein Bandstein steht für so viele Steine, wie Zufluss + Rückstau brauchen (Stufe drosselt nicht mehr); volle Station → Rest läuft unverarbeitet weiter (`StationRecord.passed`, `BeltLine.Bypassed`). Stufen I–IV = nur noch Tempo. Tests umgeschrieben (146 grün).
- Optik `BeltView`: gemuldeter Laufgurt (eigenes Mesh, 24°-Muldung, Fischgrät-Textur zur Laufzeit erzeugt, läuft mit Bandtempo, Randstreifen = Stufe), keine Mitnehmer; Rahmen aus schlanken verzinkten U-Profilen, 3-Rollen-Tragstationen alle 1,2 m, Rücklaufgurt + -rollen, Rohrstützen mit Kreuzverband, Kopf mit Trommel/Haube/Getriebe/Motor, Trichter als Pyramidenstumpf auf Rohrbeinen mit feinem Rost, Übergabe an Ecken prozedural und schlank. **Kein Laufsteg/Leiter mehr** (Band so breit wie der Gurt; Mitfahren auf dem Gurt geht weiter). Belege unity-90…95.
- Texte: Bandwaage „Stufe I · x Steine/s · 1,4 m/s“; volle Station = Hinweis statt „STAU“.
- Bot danach: Maschinen-Anteil 64 % (30 min) / 76 % (60), Berg bei 80 min schon 68 % weg → **Werk noch schneller** (TO-DO 3b).
- Offen: Stationsbänder (Brecher → …) im Bild prüfen; `Models/BeltTransfer.fbx` wird nicht mehr benutzt (löschen?); Bandstufen-Preise neu bewerten (nur noch Tempo); Ton der Bänder (Rattern je Stufe) zum neuen Look passend.

**03.12. Steine werfen (Plan 18 Top 1) fertig:** Rechtsklick/LT halten = Bogen (gold, wenn er trifft), loslassen = Wurf. Ziel: ganzes Silo, Trichtermund (1,2 m), jeder Gurt (`BeltSurface`). Im Spiel: Silo 6/6, Trichter 5/5, Band 5/5, Combo ×10 mit Fanfare; daneben springt der Stein in den Eimer zurück. Wurfstein mit konvexem Stein-Collider. Kern `GameSession.TakeThrow/ThrowLanded`, `ThrowTests`. Offen: Tastenhinweis/Lernziel „RMB werfen“, Krähe/Hund als Wurfziele (Plan 18).

**TO-DO in dieser Reihenfolge:**
1. [ ] Figma: Board „Maschinen-Stufen I/II/III (Block F)“ ist **halbfertig**; Starter-Limit auch am 02.12. noch gesperrt. **Fertiges Skript liegt bereit: `tools/figma/stage_board.js`** (löscht StageCard + Instanzen, baut 3 Karten ohne Instanzen) → nach Reset `create_session` + EIN `use_figma` mit dem Dateiinhalt.
2. [~] Block F: eigene Rolle je Maschine – Saugrohr flach / Bagger Hang **erledigt** (02.12.). Offen: **Greifarm = Aufräumer für lose Steine** (Nutzer 02.12.; **sortiert nicht**) – braucht zuerst lose Steine als echte Spielobjekte (heute rein optisch, `LooseStones` versinkt nach 6 s; Kern zählt sie schon als gegraben) → Idee: Steine, die vom Band/Steinrutsch lose liegen bleiben, als Kern-Haufen führen, Greifarm im Umkreis legt sie aufs Band. Radlader/Seilbagger/Sprengstelle/Laser ohne Rolle (Kernfels fehlt). Saugrohr sucht nicht gezielt flache Stellen (gräbt höchste Zelle) – im Spiel prüfen, ob „×0,6 am Hang“ verständlich ist.
3. [ ] Block F Ziel 90 % Maschinen-Anteil nach 120 min (jetzt ~80 %): späte Hand-Arbeit auf Leseband/Funde/Kernfels verlagern + Sammelbefehle im Fuhrpark.
3b. [ ] **Tempo des Werks**: Berg nach 2 h zu 99 % weg (Ziel ~2,5–3 h, Akt 7). Bot zeigt jetzt je 10 min „mountain x % gone, stage II/III“ und am Ende „Fleet“ mit Amortisation. Gemessen 02.12. (Berg weg bei 60/80/90/100 min): Standard 13/38/56/88 % · Stufe II ×1,5/III ×2,2 + Preis ×1,5/×3: 14/38/58/95 % · Preisanstieg je Maschine 1,30: 15/38/53/94 % · 1,35: 13/34/52/91 % · Disponent 60k/150k: 13/38/56/87 % → **kein einzelner Hebel**, sondern allgemeines exponentielles Wachstum (×1,5–2 je 10 min ab 60 min; Amortisation neuer Maschinen 2 s – 8 min). Nächste Ideen: Trichter-Mannschaft (10) / Bandkapazität als harte Decke je Linie, Bandpreis je Meter (TO-DO 5), Feld-/Meilenstein-Prämien (75-%-Meilenstein 5 Mio. €) kleiner, oder Ziel überdenken (5 Mio. Steine in ~2 h ist für ein Incremental evtl. ok, Prestige danach).
4. [x] Stufe III: Bot-Check war zu streng (Endstufen-Bänder bündeln); III jetzt 2× Preis, bleibt Endspiel-Option (Bericht docs/balance/2026-12-01-bot-stufe3.txt).
5. [ ] Bauwerkzeug Schritt 6: Bandpreis je Meter statt je Band + Bot (Vorsicht: erstes Band 12 € ist frühe Balance-Stütze).
6. [ ] Ältere Punkte weiter unten (1.6 Rest, 1.7 Rest, Phase 4 GPU-Puffer, Credits, Issues schließen, Ton selbst anhören).
7. [ ] `Assets/_Game/Models/Yard/Props/WheelLoader.fbx` ist nach einem headless-Lauf von `build_yard.py --only loader` binär verändert (gleicher Inhalt) – nicht committen oder bewusst neu bauen.
8. [ ] Ideen „was das Spiel geiler macht“: **`docs/plan/18_VERBESSERUNGEN.md`** (zweite Fassung, Top 5: Werfen, Steinrutsch, Klang je Sorte + Pick-Rhythmus, Kieselbuch + Aufschlagen, Radlader mit losen Steinen).
9. [ ] **Lose Steine im Spiel prüfen (PC):** `StoneSlots` + loses Steinbett (`PebbleScatter.LooseBed`, Shader `_KW_BedSink`) sind ungetestet in Unity. Prüfen: Stein unter dem Fadenkreuz verschwindet einzeln, nichts sinkt nach; Übergang bei NearRadius; Spieler-Füße vs. Steinlage; Leistung. Abschalten zum Vergleich: `PebbleScatter.LooseBed = false`.
10. [ ] **10 Hero-Kiesel im Spiel (PC prüfen, Szene neu bauen):** eingebaut 02.12.: im losen Bett ist normaler Kies eine Mischung aus Granit/Kalk/Sandstein/Basalt/Gneis/Feuerstein/Schiefer (30/20/15/10/10/8/7, `PebbleScatter.HeroMeshes`), nah voller Mesh (920 Dreiecke), ab Ring 1 `PebblesHeroLow.fbx` (200); 3 sichtbare Lagen, untere zusammengerückt (`LayerPack` 0,45), Boden 1,5 Lagen tiefer (`GroundSink`); Vorschau `docs/art/kiesel/steinbett_vorschau.png`. Prüfen: Übergang zu den alten Kieseln ab NearRadius (6–9 m) – Review 02.12.: ein Ring-1-Chunk (4 m) reicht über den Absenk-Radius des Bodens hinaus, dort können lose Steine im Boden stecken (Lösung je nach Bild: lose je Zelle nach Abstand oder Absenk-Radius für Ring 1 weiten), Leistung (Dreiecke), Helligkeit gegen den dunklen Boden, Mesh-Namen der FBX (`Hero_xx`/`HeroLow_xx`, sonst Reihenfolge). Offen: neue Meta-Dateien (FBX, Texturen, `Resources/Slots`) beim ersten Öffnen in Unity mitcommitten. Alt: Renders in `docs/art/kiesel/`. Neu bauen: `python tools/blender/build_hero_pebbles.py -- . --render` (pip-Modul `bpy`) oder `blender -b -P …`.
11. [ ] **Seltene Sorten liegen sichtbar im Berg (PC prüfen):** jeder Stein hat seine Sorte fest (`StoneSlots.SortAt`, gleiche Chancen wie vorher), Quarz/Achat/Ammonit im losen Bett mit Hero-Modell + Material (`SliceBuilder.HeroMat`, Szene neu bauen), Fadenkreuz darauf: goldenes Leuchten + „Achat aufheben · 15-facher Wert“; bezahlt wird genau der gegriffene Stein (`ScoopPicked`).
12. [x] **Geprüft 02.12. abends** (Automat zeigte mit der Rückseite in den Hof → 270°; Leiter davor versetzt; Trommeln mit echten Symbol-Aufklebern `Sym_<id>` statt Farbklötzchen, drehen um die echte Achse, rasten ein und zeigen das Ergebnis der Container-Seite; Walzen auf der Seite ohne Namen, volle Mittelreihe + halbe Symbole; Diamant-Symbol neu (Brillant-Seitenansicht + `tools/textures/sparkle_icon.py`)). Offen: Herbert-Anruf, „Pausenraum-Spiele ausblenden“, Blackjack. Alt: **Spielautomat „Steinreich“ (PC prüfen):** Kern `SlotMachine` + `GameSession.Spin` (echtes Spielgeld, Auszahlung 94,0 % (bei Paar + Diamant zählt der höhere Gewinn), jede 5. Drehung gewinnt, eigener Zufall je Start (`GameSession.SlotRng`), Jackpot 3 Diamanten ×1000 = 1 zu 32.768; Werte in economy.json `slots`), Reiter „Automat“ im Baucontainer (Taste 4, Leertaste dreht, ← → Einsatz) + Automat an der Stirnwand des Containers (E). Modell `Models/Yard/SlotMachine.fbx`, Symbole `Resources/Slots/`, Bild `docs/art/automat.png`, Skript `tools/blender/build_slot_machine.py`. Prüfen: Standort/Drehrichtung neben dem Container (`SliceBuilder`, -17.4/-15.75, 90°), Hebel-Richtung, Walzen drehen, Speichern nach jedem Dreh. Offen: Herbert-Anruf nach großem Gewinn/Verlust, Einstellung „Pausenraum-Spiele ausblenden“, Blackjack.
13. [ ] **Belohnungs-Klänge + Saft (PC anhören/ansehen):** `JuiceSounds` (Tastatur-„Thock“: Steine aufheben klettert eine Pentatonik hoch = Kette, HUD „×12“ neben dem Fadenkreuz, alle 25 ein Lauf + Pop; Maschine leeren = Pop; Verkauf = Kasse „Ka-ching“, jede Münze in den Zähler ein Ton höher; jedes „Buy“ bekommt den Doppel-Thock darunter; Maschinen beim Graben = leises Tippen in der Nähe) + `SlotSounds` (Hebel-Ratsche, Walzen-Rattern als Schleife, Walzen-Stopp, Spannungs-Ton, Gewinn-Glocken, Münzregen, Zähl-Ticks, Jackpot-Glocke, Fanfare, „Wah-wah“). Automat-Seite neu: echte Walzenbänder mit Ausholen/Unschärfe/Nachfedern, Lauflichter, 3. Walze zögert bei zwei Gleichen, Gewinn zählt hoch, Münzfontäne, Wackeln, Blitz, Banner „GROSSER/MEGA-GEWINN“/„JACKPOT“ (Regenbogen), Licht am Automaten in der Welt + Münzen aus der Schale. Alle Klänge außerhalb von Unity anhören: `dotnet run --project tools/audio/RenderSounds -- <ordner>` (WAV). Prüfen: Lautstärken im Mix, Thock nicht zu nervig bei schnellem Graben, Automat-Animationen.
14. [ ] **Animationen fürs ganze Spiel (PC ansehen):** Squash & Stretch (`Feedback/Squash.cs`) nur bei eigenen Handlungen: Silo beim Verkauf, Maschine leeren/aufstellen/ausbauen, Sortiertisch, Silo bei erfülltem Auftrag. Konfetti im HUD (`Hud.Confetti`) nur bei großen Momenten: Meilenstein (90), Feld geräumt (60), Auftrag (45), Erfolg (40), Maschinen-Ausbau (30/50), Kette ×25 (18), Achat (14), Fossil (50). Bewusst nicht: Maschinen-Graben (zu häufig), Trichter (ein gemeinsames Mesh), Skilltree (hat schon Pop + Funken). Prüfen: Stärke der Wackler, Konfetti-Menge, Leistung bei vielen Teilchen.
Agent-Skripte neu: `AgentScripts/InfoShot.cs` (InfoShot, FleetShot, HopperFullShot, StageShot), `PileShot.cs`. Frische Welt im Editor: `GameRoot.SavesDisabled = true` + `NewGame` per Reflection.
Hinweis: Unity-Play verändert `Assets/_Game/Materials/M_*.mat` und `docs/screenshots/unity-0x…` – nicht mitcommitten.
(Ältere Zeilen darunter: Stand 01.12. vormittags.)
Erledigt heute: Phase 0 komplett · Phase 1 (1.1–1.8) bis auf Kleinigkeiten · 2.4 Band-Stufen I–IV (sichtbar, Bot 611k € / 2 h) ·
Silo-LED-Tafel · Mitfahren · Stau-Lampe/Bunker · Bandwaage · Trichter umsetzen · Wünschelrute · Fund-Drohne · tote Skills gesperrt ·
**Als Nächstes: Bauwerkzeug Schritt 2 nach `docs/plan/17_BAUWERKZEUG.md`** (Bericht `docs/balance/2026-11-30-bot-bandnetz.txt`). Details: `docs/plan/16_UMSETZUNG.md` unter Phase 0/1.

**Offen – in dieser Reihenfolge:**
- [x] 1.6 (30.11.): Eimer am Band kippen (Steine rieseln um die Blickstelle ein, `BeltNetwork.InsertAt`), E am Band mit leerem Eimer = einen Stein herunternehmen (`TakeAt`, von Bündeln einzeln), Bündel als größere Brocken; Test + `AgentScripts/BeltHandCheck.cs` (Drift 0), Beleg unity-69.
- [x] Mitfahren (30.11.): Gurt-Kollider tragen `BeltSurface`, der Controller nimmt die Bandgeschwindigkeit mit (`AgentScripts/RideCheck.cs`: 3,31 m in 3,01 s = Bandtempo).
- [ ] 1.6 Rest: loser Physik-Stein, der auf dem Gurt liegen bleibt, wird Bandstein (`LooseStones` → `InsertAt`); „×k“ zusätzlich als Zahl/kleiner Haufen; Funde/Glitzer auf dem Band erkennbar machen; am Bandkopf nicht ins Silo „fallen“ (Spieler wird heute über den Kopf hinausgetragen).
- [x] 1.7 (30.11.): Steine fallen am Bandkopf sichtbar herunter (Fx), Silo-Einnahmen fliegen als Münzen in den Zähler.
- [x] 1.7 (30.11.): LED-Anzeigetafel am Silo (€/min, Steine/min, 7-Segment, `SiloBoard` + `tools/ui/build_silo_board.py`), Beleg unity-70.
- [ ] 1.7 Rest: Klang je Stein im Silo zusammengefasst prüfen (Ton selbst anhören); Tafel-Sprache EN (Beschriftung ist deutsch im Bild).
- [x] Radlader: Kippen am Trichter fährt übers Band (`WheelLoader.TipInto`, Test), Kippen am Silo bleibt sofort – 30.11.
- [x] Stationsbunker füllt sich sichtbar (Haufen im Trichter), rote Stau-Lampe auf Mast blinkt bei vollem Bunker (30.11., Beleg unity-71).
- [x] Stau-Lernhinweis (30.11.): voller Bunker → Meldung „STAU: Brecher schafft nur N Steine/s · ausbauen (E) oder Trichter mit B direkt ins Silo“ (höchstens alle 5 min).
- [x] Altlast entfernt (30.11.): `Stations.Load/Deliver/Flow/Tick` weg, Fluss nur noch im `BeltNetwork`; `StationRecord.passed` bleibt im Spielstand lesbar.
- [x] 2.4 Band-Stufen I–IV (30.11.): je Band, U/Steuerkreuz → am Band oder Trichter, 2/8/30 €/m, „Bandmotoren“ schaltet frei (Skill auf 4 Stufen gekürzt, vorher wirkungslos), Spuren sichtbar; Bündelung erst jenseits Stufe IV; Bot 432k € / 2 h, Ziele erfüllt.
- [x] Stufe sichtbar (30.11., Beleg unity-72): Mitnehmer je Stufe schwarz/orange/blau/rot, breiter, laufen mit dem Bandtempo (waren vorher nie sichtbar: KW/Prop ohne Instancing).
- [x] Band-Ton je Stufe (30.11.): Rollen rasseln schneller, höher, kräftiger (ungehört – Ton selbst prüfen).
- [ ] Wünschelrute umgesetzt (30.11., Beleg unity-73: Feldkarte markiert 7×7/5×5/3×3-Suchgebiet um den Diamanten, versetzt); Fund-Drohne umgesetzt (30.11.: holt freiliegende Funde und bringt sie zu dir, `AgentScripts/DroneCheck.cs`); Bandsieb/Festgeld sind als „geplant“ gesperrt (vorher käuflich ohne Wirkung; Bot 2 h danach 611k €) → umsetzen oder streichen.
- [x] 2.5 Bandwaage (30.11.): jedes Band misst seinen Durchsatz, Band-/Trichter-Hinweis zeigt „Stufe I · 3,7/3,7 Steine/s · U → II: Preis“.
- [x] Trichter umsetzen (30.11.): R / Steuerkreuz ← am Trichter, Platzierungs-Geist, kostenlos, Band wird von der neuen Stelle neu gebaut, Bandsteine bleiben (`AgentScripts/HopperMoveCheck.cs`, Drift 0).
- [ ] Phase 2.1–2.3: Bauwerkzeug – **Bauplan mit Code-Stellen: `docs/plan/17_BAUWERKZEUG.md`** (6 Schritte; Schritt 1 `path`-Feld erledigt; Schritt 2 Linienzug erledigt (unity-74); Schritt 3 Werkzeug „Band verlegen“ (G am Trichter, Ecken per Klick, Strg+Rad Höhe, 0,50 €/m, rastet am Ziel ein) erledigt 01.12. (unity-75, `AgentScripts/RouteCheck.cs`); Ecken mit Übergabestation aus Blender (`build_transfer`, unity-76); Schritt 4 Abbauen (E halten am Trichter, Preis zurück, Steine laufen ins Ziel ab) erledigt; Schritt 5 ergibt sich (Trichter umsetzen behält die Ecken, der erste Abschnitt folgt); offen: 6 Bandpreis je Meter statt je Band + Bot, Stations-Bänder verlegen, Ende neu ziehen (R am Band)); Bandwaage zusätzlich als kleines Display am Band (Welt statt Hinweiszeile).
- [ ] Phase 4 Leistung: Bandsteine und Steinbett auf GPU-Puffer (`RenderMeshIndirect`) – Benchmark `-kwbench` erneut laufen lassen.
- [ ] Figma: Starter-Plan-Aufruflimit seit 30.11. erreicht (auch 01.12. noch gesperrt) → UI-Entwürfe lokal per Chrome-Rendering; Figma-Plan prüfen (Nutzer).
- [ ] Credits: 2 Poly-Haven-Slugs nachtragen (`docs/CREDITS.md`).
- [ ] GitHub: 27 umgesetzte Issues schließen (#6–12, 16, 19, 21–24, 26–28, 30–34, 42, 43, 45, 46, 60, 80) – braucht Freigabe für `gh issue close`.
- [ ] Nutzer: Ton/Musik einmal selbst anhören (Tests laufen stumm), alte Test-Spielstände in `AppData\LocalLow\Kieselwerk` löschen.
Agent-Werkzeuge: `SiloCheck` (Geld/Ledger im Spiel, tickt die Session direkt), `Bench` / `-kwbench`, `JumpProbe`, `StairProto`, `MachineShot`, `StationCheck`.
Hinweis: Editor im Hintergrund drosselt die Spielzeit → Session direkt ticken statt warten. Unity-Play schreibt manchmal Material-Keywords (`M_T_*`, `M_Light_Emissive`) → vor Commit `git checkout -- Assets/_Game/Materials/`.

### ▶ Planung 2026-11-30 (abgeschlossen)
Fahrplan: **`docs/plan/16_UMSETZUNG.md`** (Phase 0 Prototypen → Phase 1 Weg bis ins Silo → … → Phase 6). Konzept: `13_GESAMTKONZEPT.md`, Ideen mit Urteil: `15_IDEEN_NETZ.md`. Die Blöcke A–L unten sind die abhakbare Liste dazu.
Bauen braucht eine Sitzung mit verbundenem PC (Unity/Blender/Figma). Reine Cloud-Sitzung: nur Kern-Schritte, vorher `dotnet` einrichten.

### ▶ NEU 2026-11-30: Gestapelter Steinberg + Bänder wie Moon Sweepers (Spec `docs/plan/12_STEINBERG_UND_BAENDER.md`)
**Gesamtkonzept + Phasen-Reihenfolge: `docs/plan/13_GESAMTKONZEPT.md` („Der Weg des Steins“) – dort steht, welcher Block wann dran ist (Spiel-Spur A→B→C→E/F→D→Logistik→Prestige-Geologien, Kunst-Spur G/H parallel).**
Nutzer 30.11.: „schreibe nie Code, sondern leg das Ganze auf eine To-do-Liste im Repo ab“ → diese Sitzung nur geplant, nichts umgesetzt.
Entschieden: Stein bleibt gut 20 cm (64 je m³, 5 Mio.), jeder Stein braucht gleich viel Platz; spät steht ein Bandstein für mehrere + Bandstufen. Entschieden 30.11.: **Silo verkauft sofort** (kein Füllstand, kein Lkw-Zwang; Lkw bleibt Kulisse für Aufträge) · **Skilltree als Bauplan** (Blaupausen-Look).

**A – Verkauf nur im Silo** (geht ohne Unity) · 30.11.: `BeltNetwork` verdrahtet (d272be3 + Folge-Commit), Bündelung ×2…×1000 bei Rückstau als Übergang bis Band-Stufen; Bandinhalte überleben das Speichern als Summe (`beltPending`) bis Spielstand v4 · im Spiel bestätigt (SiloCheck) · Bot 2 h (docs/balance/2026-11-30-bot-bandnetz.txt): Tempo wie vorher (1,09 Mio. € vs. 1,12 Mio., Berg 40 % vs. 38 %, keine Pause > 180 s), weil der Bot Ketten nur so weit belegt, wie die langsamste Station schafft, und Rest direkt ins Silo lenkt · Radlader kippt am Trichter noch direkt
- [x] Trichter verkauft nicht mehr; Geld erst, wenn ein Stein in den Silo-Einlass fällt (Hand-Verkauf direkt am Silo bleibt)
- [x] Jeder Bandstein trägt seinen Wert (Grundpreis × Faktoren der durchlaufenen Stationen)
- [ ] Maschinen legen über eine Schurre aufs Band, wenn ein Band an ihrem Ausgang eingerastet ist; sonst Mulde von Hand leeren
- [x] Kern `BeltNetwork` (reines C#): Abschnitte, Stein-Warteschlangen, Tick, Ereignis „im Silo angekommen“
- [ ] Nachtschicht/Offline: Durchsatz = min(Zufluss, Bandkapazität, Stationsdurchsatz)
- [x] Spielstand v4 (30.11.): Bandinhalte je Linie + Stationsbunker gespeichert (Anzahl, Wert, Maschinen-Anteil), v3 lädt weiter, Rundlauf-Test; alte Trichter → Trichter + Abschnitt(e) zum alten Ziel
- [x] Tests: Geld erst bei Ankunft, Stau ohne Verlust, Kette multipliziert, Laden/Speichern mit vollen Bändern (BeltNetworkTests, 30.11.)
- [ ] dotnet in der Cloud-Umgebung einrichten (fehlt dort), damit Tests auch ohne PC laufen

**B – Einzelsteine auf dem Band** (braucht Unity)
- [x] (30.11., Beleg unity-68) Bandsteine als Einzelstücke aus dem Kern (`BeltView` zeigt die Netz-Steine, Länge = echtes Band, Stau steht sichtbar): Abstand 0,3 m, Tempo 1,1 m/s (≈ 3,7 Steine/s je Band Stufe 1)
- [ ] Werfen aufs Band: loser Stein, der auf dem Gurt liegt, wird Bandstein; Eimer über dem Band kippen = Steine rieseln einzeln
- [ ] Stau: Steine rücken auf und bleiben stehen, staut bis zum Trichter zurück; rotes Licht + „Stau: Waschanlage voll“ (ersetzt „Rest läuft unverarbeitet durch“)
- [ ] E am Band: einen Stein herunternehmen (Funde/Glitzerkiesel aussortieren)
- [ ] Spieler wird auf dem Band mitgetragen
- [ ] **Bänder upgraden** (Nutzer 30.11.: „fassen mehr und laufen schneller“): Ausbaustufen je Band(abschnitt), Vorschlag
  Stufe I 1,1 m/s · 1 Spur · Abstand 0,3 m (~3,7 Steine/s) → II 1,6 m/s · Abstand 0,25 m (~6,4/s) → III 2,2 m/s · 2 Spuren (~17/s) → IV 3,0 m/s · 3 Spuren (~36/s);
  Preis je Meter × Stufenfaktor; Upgrade am Band mit Blick + Taste (Vorschau: neues Tempo/Kapazität, Preis), oder ganze Linie auf einmal;
  sichtbar: breiterer Gurt, andere Gurtfarbe/Seitenbleche, schnellere Rollen, lauterer Motor; Stufen werden im Skilltree (Bauplan) freigeschaltet;
  gemischte Stufen in einer Linie → langsamster Abschnitt ist der Engpass (Display zeigt ihn)
- [ ] Spät zusätzlich: ein sichtbarer Stein steht für k Steine (Anzeige „×10“), wenn auch Stufe IV nicht reicht
- [ ] Ankunft im Silo: Steine fallen sichtbar ein, Münzen fliegen vom Silo zum Geldzähler, Klang zusammengefasst

**C – Bänder bauen (Bauwerkzeug)** (braucht Unity)
- [ ] Bauwerkzeug im Fuhrpark (frei ab erster Maschine), Preis pro Meter (Start 0,50 €/m)
- [ ] Klick Start (rastet an Ausgang/Trichter/Bandende ein oder frei) → ziehen → Klick Ende (rastet an Einlass/Silo ein oder weiterbauen), Abschnitt ≤ 30 m, Ecken automatisch
- [ ] Höhe mit Strg+Mausrad (0,5-m-Schritte), Steigung ≤ 20°
- [ ] Geist grün/rot, Länge + Preis am Cursor, laufende Richtungspfeile
- [ ] Stützen automatisch (≤ 6 m Abstand), Laufsteg optional
- [ ] E abbauen (Preis zurück, Steine fallen runter), F Richtung drehen, R Ende neu ziehen
- [ ] Bänder leicht verlängern/umsetzen (Abbaukante wandert weg; Trichter umsetzen nimmt erstes Stück mit)
- [ ] Kreise erlauben (Sperre entfällt)
- [ ] Später: Weiche (abwechselnd / nach Sorte) + Zusammenführung, je ~5 €; mit Silo-Ring je Sorte ein Silo

**D – Berg aus gestapelten Einzelsteinen** (braucht Unity, größter Umbau, eigener Zweig)
- [ ] Jeder gezählte Stein = ein sichtbarer Stein: Säule 1 × 1 m, Stein k in Lage k/16 (4 × 4 je Lage), Lage/Form/Farbe aus Hash(Säule, k), nichts extra gespeichert
- [ ] Nur Sichtbares zeichnen: oberste 2 Lagen + Seitensteine an Lochwänden/Kanten; Gelände-Shader nur noch als Fugen
- [ ] Greifen nimmt den Stein unter dem Fadenkreuz; Steine darüber rutschen eine Lage nach
- [ ] Rutschen steinweise: oberster Stein kippt in die Nachbarsäule (0,3–1 m kullern, einrasten), Schüttwinkel ~40°, nur wenige je Griff
- [ ] Funde + Diamant in einem bestimmten Stein → glitzern, sobald er frei liegt
- [ ] Maschinen (Greifarm-Kralle) greifen echte freiliegende Steine
- [ ] Ferne > ~30 m: vereinfachte Darstellung aus denselben Steinen, weicher Übergang
- [ ] Leistung: Nahbereich ~70k Instanzen (heute ~47k), Ziel 60 FPS auf „mittel“, „niedrig“ nur oberste Lage; im Windows-Build messen

**E – Steinsorten statt Größen** (Nutzer 30.11.: „jeder Stein braucht gleich viel Platz, dann sind einige Probleme gelöst“ → Größen-Entwurf mit ½/2/8 Plätzen verworfen)
- [ ] Jeder Stein = genau 1 Platz überall: im Berg (4 × 4 je Lage), auf dem Band (fester Abstand), im Behälter, in der Mulde, im Silo; Zählung 5 Mio. bleibt 1:1
- [ ] Größe nur noch Optik: Form und Größe schwanken innerhalb des Platzes (~15–25 cm), damit der Berg lebendig aussieht
- [x] Sorten im Kern (01.12.): Quarz 4 % ×3, Achat 0,8 % ×15, Fossil 0,1 % ×100 werden beim Graben/Entladen per Hand gewürfelt, Aufschlag sofort mit Popup/Meldung; Handstein-Grundpreis = Silopreis / Sortenschnitt → im Mittel neutral (Test, Bot 628k €). Werte in economy.json `sorts`.
- [ ] Sorten sichtbar im Berg (Glanz/Bänderung/Abdruck) und auf dem Band herauspickbar; eigene Klänge (3.2)
- [ ] Seltene Sorten erkennbar: Glanz/Farbe im Berg, eigener Ton beim Greifen, Popup „Achat! +6,00 €“, auf dem Band herauspickbar
- [ ] Kernfels: unterste Lagen hart (dunkel, rissig) – erst nach Sprengen/Laser greifbar → Sprengstelle und Laser bekommen eine Rolle
- [ ] Brecher: macht aus 1 Stein 1 Splitt-Stein (gleicher Platz, mehr wert); Sieb sortiert nach Sorte statt Größe → je Sorte ein Silo
- [ ] Popup/HUD zeigt Sorte, HUD zählt weiter „Steine“
- [ ] Balance-Bot mit Sortenmix

**F – Maschinen nützlicher** (Nutzer 30.11.: „die Maschinen sollten nützlicher sein“; Bot: nach 2 h Hand 1,25 Mio. vs. Maschinen 0,78 Mio.)
- [x] Messen (01.12.): Bot-Bericht zeigt „Machine share of income“ je 10 min. Erste Runde Balance: Maschinen-Raten ×4, späte Schaufeln flacher (Großschaufel 20, Eimer 30, Motor 45, Gold 70) → 2 h: 973k € (vorher 628k), Berg 47 % (28 %), erstes Band 13,7 min, längste Pause 79 s; Maschinen-Anteil 25 % (30 min) / 32 % (60) / 68 % (90) – **Ziel 50/75/90 noch nicht erreicht** (`docs/balance/2026-12-01-bot-maschinen.txt`).
- [x] Runde 2 (01.12., Bericht `docs/balance/2026-12-01-bot-pendeln.txt`): Diagnose je Trichterlinie im Bot-Bericht zeigte, dass **nicht das Band**, sondern **leergegrabene Trichter-Umkreise** die Maschinen stilllegen (13 von 15 Linien Fluss 0). Umgesetzt:
  - **Pendelbetrieb** (`Machines.StartShuttle/GoHome/DriveHome`, `MachineRecord.shuttle/hx/hz`): Bandmaschine ohne Kies im Einzugskreis fährt bis 28 m hinaus (2,6 m/s), gräbt die Mulde voll, fährt zurück und kippt sie in ~4 s ins Band; gehört dabei weiter zum Trichter (`HopperOf`, kein „!“). Hinweis an der Maschine „pendelt zum Trichter · Mulde x/y“.
  - **Trichter umsetzen nimmt die Maschinen mit** (`GameSession.MoveHopper`, `Machines.Relocate`): alle Maschinen des Trichters fahren als Kolonne hinterher und behalten ihren Platz; Meldung „N Maschinen fahren mit“.
  - **Bündelung nach Bedarf**: Maschinen an einem vollen Trichter melden ihren Bedarf (`BeltNetwork.Offer`) → Bündel wachsen über das hinaus, was der volle Trichter einlässt (vorher Selbstbremse, Mulden-Rückstau 480k → 46k).
  - **Per Hand entladene Maschinensteine bleiben Maschinensteine** (`Economy.AddMachineStones`, `State.bagMachine`; zählen nicht mehr doppelt als Handarbeit; gemischter Eimer behält den Anteil auf dem Band).
  - Bot wie ein Spieler: setzt Maschinen auch auf leergegrabenen Grund neben einen Trichter (Kies in Pendelweite), setzt Trichter mit stillstehender Mannschaft um (30 s), leitet bei roter Stau-Lampe die Trichter neu auf die Linien; Meilenstein-/Feldprämien aus dem Anteil herausgerechnet (der 75-%-Meilenstein zahlt 5 Mio. €).
  - Zahlen: Handarbeit-Skill +10 %/Stufe (war 20), Greifarm/Saugrohr/Minibagger 3 / 7,2 / 18 Steine/s (Runde 1: 2/4,8/12), Band Stufe I 1,4 m/s bei 0,22 m Abstand (6,4 statt 3,7 Steine/s). Bot 2 h: 2,94 Mio. € (Runde 1: 0,97), **Berg 73 %** (Werk dauert damit ~2,5–3 h, passt zu Akt 7), längste Pause 91 s, Mulden warten 25k.
- [x] Runde 3 (01.12. abends, `docs/balance/2026-12-01-bot-umsetzen.txt`): Bot-Bericht mit 10-min-Tabelle (Maschinen still/Mulde voll/pendelnd, Maschinen-€ vs. Rest) und Aufschlüsselung (Schrott, seltene Sorten, Eimer+Funde). Befund: ab 70 min standen 65–104 Maschinen still, weil sie ohne Band am Fuß standen und nie umgesetzt wurden. Bot setzt jetzt still stehende Maschinen an Trichter mit Kies (höchstens 10 je Trichter, 5 s je Maschine) und kauft das Band sofort bei voller Mulde; Bot kennt die Silo-Lage (14, −15). Spiel: Maschinen geben die Hälfte ihres Schrotts mit aufs Band (`Economy.MachineJunkPerStone`), erstes Band 12 € statt 25 € (kommt bei 8,4 statt 14,9 min). Ergebnis: Anteil **14 / 67 / 71 / 78 %**, 2 h 2,53 Mio. €, Berg 70 %, längste Pause 80 s.
- [x] Disponent (01.12., Beleg unity-78, `docs/balance/2026-12-01-bot-disponent.txt`): neuer Skill „Disponent“ (Betrieb, Platz des nie gebauten „Bandsieb“, 20.000 €, 1 Stufe): Maschinen ohne Kies in Pendelweite fahren selbst zum nächsten Trichter mit Kies und freiem Platz (höchstens 10 je Trichter, `Machines.Dispatch`). Bot kauft ihn bei ~103 min; 2 h: Anteil 14/67/71/**81 %**, Berg 87 %, 8,4 Mio. € (inkl. 75-%-Meilenstein). Bei 800 € (53 min) war der Berg nach 2 h zu 99 % weg → zu schnell. Handarbeit-Text zeigt jetzt den echten Wert (+10 %/Stufe).
- [ ] Maschinen-Anteil früh (30 min: 14 %) bleibt niedrig: ein frühes Band verkürzt auch die Hand-Wege (Kippen am Trichter am Fuß) → Hand profitiert mehr; Stufe I (6,4/s) begrenzt 10 Greifarme (30/s). Ideen: „Bandmotoren 1“ früher, Greifarm-Mulde direkt am Band; 120 min: 78 % (Ziel 90) – Spieler-Umsetzen ist im Spiel noch Einzelarbeit (R je Maschine) → Sammel-Umsetzen „alle stillen Maschinen an diesen Trichter“ prüfen.
- [ ] (alt) Maschinen-Anteil (ohne Prämien) Runde 2: **28 / 67 / 35 / 60 %** bei 30/60/90/120 min – Ziel 50/75/90 noch nicht; schwankt stark (Meilenstein-Geld wird in Hand-Skills gesteckt). Nächste Hebel: Fundsachen/Seltene Sorten/Schrott sind reine Hand-Einnahmen → auch Maschinen finden lassen (~~Greifarm sortiert vom Band~~ gestrichen 02.12., Block F „Rolle je Maschine“); früh: erstes Band erst bei 13–14 min, Greifarm 7,9 min → Band billiger/früher; Hand-Bonus „Massenware“ (bulk) prüfen.
- [ ] Hand-Kurve spät abflachen (Goldschaufel/große Behälter: kleinerer Zuwachs, längere Abklingzeit) statt Hand stärker als Maschinen
- [ ] Weniger Babysitten: Mulde ~40 s → größer; Mulde voll = Hinweis im HUD, nicht nur „!“ an der Maschine (Pendeln + Kolonne erledigt, s. o.)
- [~] Maschinen fahren der Abbaukante selbst nach: erledigt durch Pendelbetrieb (bis 28 m) + Kolonne beim Trichter-Umsetzen; offen: im Spiel ansehen (fahren sie sichtbar sinnvoll, rückwärts/drehen?), Radlader-Sonderrolle
- [ ] Eigene Rolle je Maschine statt nur „mehr Steine/s“ (mit E): Greifarm räumt lose Steine zurück aufs Band (Sortieren gestrichen 02.12.), Saugrohr schnell an flachen Stellen, Bagger löst Hänge (Rutschen bringt Steine nach unten), Radlader = Transport großer Mengen zum Trichter, Seilbagger erreicht weit entfernte Felder, Sprengstelle und Laser lösen den Kernfels
- [ ] Ausbau je Maschine (Stufe I–III wie Mk I/II in Moon Sweepers): Tempo, Mulde, Reichweite; sichtbar (größere Schaufel, anderer Lack)
- [ ] Maschinen helfen dem Spieler: Bagger/Radlader füllt die Schubkarre/den Eimer, wenn man daneben steht
- [ ] Maschinen-Info (E/Blick): gegraben, €/min, Auslastung, Wartegrund („Mulde voll“, „Band staut“, „kein Kies in Reichweite“); Fuhrpark zeigt Anteil am Einkommen
- [ ] Nachtschicht/Offline bleibt nur Maschinen-Leistung → macht Maschinen wertvoller
- [ ] Keine Pflichtarbeit (kein Tanken/Reparieren)

**G – Handgemachter Look statt „KI/Paint“** (Nutzer 30.11.: „weniger nach KI, liebevoll und detailliert wie von Menschenhand; Radlader ist nur ein gelber Block mit Schaufel, kein Auspuff, keine Schläuche“) – Spec Teil G
- [ ] Referenz zuerst: je Asset ein Figma-Board mit echten Fotos (Radlader, Bagger, Silo, Baucontainer, Förderband; ohne Markenlogos) + Szenen aus Vorbildspielen (PowerWash Simulator, Satisfactory, Hydroneer, Baumaschinen-Simulatoren) – Proportionen und Details daraus ableiten
- [ ] Detail-Checkliste je Maschine, erst fertig, wenn abgehakt: Auspuff (Ruß, Hitzeflimmern, Rauchstoß beim Gasgeben), Hydraulikschläuche mit Schellen, Zylinder mit Chromstange, Lüftungsgitter, Geländer/Haltegriffe, Trittstufen, Spiegel, Rundumleuchte, Arbeitsscheinwerfer, Scheibenwischer, Tankdeckel, Gegengewicht, Schrauben/Schweißnähte, Warnstreifen, Typenschild/Aufkleber, Reifen mit Profil und Schlamm
- [ ] Keine harten Kisten-Kanten: Fasen (Bevel) an allen Kanten, gebackene Normal-/AO-/Krümmungs-Karten in Blender
- [ ] Abnutzung erzählt Geschichte: Schmutz von unten nach oben, Staub auf Oberseiten, Lack an Kanten abgeplatzt, Rost an Nähten, Ölflecken unter Maschinen, verblasste Aufkleber, Schlamm im Profil
- [ ] Reihenfolge Überarbeitung: 1. Radlader (fahrbar, nah dran) 2. Greifarm/Minibagger (erste Maschinen) 3. Förderband + Stationen 4. Silo + Baucontainer 5. Bagger/Großbagger 6. Rest
- [ ] Lebendige Welt: Kaffeebecher/Thermoskanne auf der Containerstufe, Warnweste am Haken, Kabeltrommel, Pfützen, Reifenspuren im Sand, Unkraut am Zaun, Krähen auf dem Silo, Windsack, Fahne, Radio im Container, Whiteboard mit Schichtplan, Kalender, Lkw-Fahrer winkt
- [ ] Bewegung mit Liebe: Rauch beim Anfahren, Federung wippt, Rundumleuchte dreht, Rückfahrpiepen, Kabine schaukelt, Schaufel schüttelt Steine ab, Band-Rollen drehen sichtbar
- [ ] Horizont: Bäume, Nachbar-Gewerbe, Strommasten, Hügel mit Feldern
- [ ] Vorher/Nachher-Belege je Asset neben dem Referenzfoto (`docs/screenshots`)
- [ ] Haupt-Assets (Radlader, Bagger, Silo): kostenlose Vorlagen prüfen (Poly Haven, Kenney, Quaternius CC0; Sketchfab nur CC0/CC-BY) oder eigene Blender-Modelle nach Checkliste – Budget 0 € (09_ENTSCHEIDUNGEN.md), also mehr Zeit statt Kauf

**H – Hochwertige UI** (Nutzer 30.11.: „die UI sollte auch hochwertiger aussehen“) – Spec Teil H
Befund (`UI/Hud.uss`): überall gleiche dunkle, abgerundete Pillen (radius 22–40 px, 82 % Schwarz), Türkis/Gold-Akzente, eine Schrift (Archivo) → wirkt wie ein generisches Web-Dashboard, nicht wie ein Kieswerk.
- [ ] Referenz-Board in Figma: UI aus Vorbildspielen (Satisfactory, PowerWash Simulator, Hydroneer, Baumaschinen-Simulatoren) + echte Baustellen-Grafik (Typenschilder, Warnschilder, Lieferscheine, Klemmbretter, Bauzaun-Banner)
- [ ] Eigene Formensprache „Werk“: Stahlblech-Platten mit Fase und Nieten, Warnband-Kanten (gelb/schwarz) nur für Wichtiges, gestempelte Etiketten, Papier/Klemmbrett für Aufträge, Typenschild-Look für Maschinenwerte; 9-Slice-Grafiken aus Figma statt nur Farbflächen
- [ ] Schriften: kräftige schmale Industrie-Schrift für Titel (OFL, z. B. Barlow Condensed/Oswald – prüfen), ruhige Textschrift, Ziffern mit fester Breite für Geld/Zähler (springen nicht)
- [ ] Design-Tokens in `KWTheme.tss`: Farben, Abstände (8-px-Raster), Schriftgrößen-Stufen, Radien – keine Einzelwerte mehr in `Hud.uss`
- [ ] Teilweise in der Welt statt als Overlay: Aufträge auf dem Klemmbrett/Whiteboard im Container, Funkgerät zeigt Meldungen, Anzeigetafel am Silo (Verkauft heute), Displays an Stationen (Last/Stau)
- [ ] Shop/Fuhrpark: Karten mit gerenderten 3D-Vorschaubildern der echten Modelle (dreht sich beim Hover) statt Vektor-Icons; Vergleich „+35 % ggü. jetzt“, gesperrt = verblasst mit Schloss-Etikett
- [ ] Bewegung: einheitliche Kurven (Ease-out rein, Ease-in raus), gestaffeltes Einblenden, Zähler rollen hoch, Hover/Drücken mit Tiefe + Klang, nichts springt
- [ ] Icons: ein einheitlicher Satz (gleiche Strichstärke/Perspektive), eher detaillierte Piktogramme wie auf Baustellenschildern
- [ ] HUD aufräumen: nur Geld, Behälter, aktueller Auftrag dauerhaft; Rest erscheint bei Bedarf und blendet aus
- [ ] Skilltree als Bauplan (Nutzer 30.11.): Blaupausen-Papier mit Raster, weiße Strichzeichnungen der Werkzeuge/Maschinen statt Glyphen, Äste als Leitungen/Bemaßungslinien, gekaufte Knoten werden „ausgeführt“ (Farbe, Stempel „FREIGEGEBEN“), Pan/Zoom bleibt, Notizen am Rand mit Handschrift-Schrift
- [ ] Hauptmenü mit 3D-Hintergrund (Hof im Abendlicht, Kamera fährt langsam)
- [ ] Qualität: UI-Skalierung (1080p–4K, 16:10/21:9), Gamepad-Fokus sichtbar, Kontrast prüfen, Farbenblind-tauglich (Status nicht nur über Farbe)
- [ ] Vorher/Nachher-Belege je Bildschirm (HUD, Shop, Fuhrpark, Büro, Skilltree, Menü)

**I – Aus dem Gesamtkonzept** (13_GESAMTKONZEPT.md)
- [ ] Geologie in Schichten: oben heller Flusskies, Mitte mehr Quarz, unten Achat-Adern, Kern = Kernfels mit Fossilien + Funden
- [ ] Prestige: jedes Werk eine andere Geologie (Flusskies, Kalkstein, Granit, Marmor) mit eigener Optik/Mischung
- [ ] Sorten-Aufträge auf dem Klemmbrett („40 Quarz gewaschen“) → eigene Linien
- [ ] Ton je Sorte (Quarz hell klingend, Kernfels dumpf), auch auf dem Band
- [ ] Silo als Bühne: Anzeigetafel (heute verkauft, Rekord, Strom/min)
- [ ] Maschinen als Kollegen: Fahrer-Name am Typenschild, Funkspruch bei Stillstand
- [ ] Lernziele erzählen den Weg (Stein ins Silo → aufs Band werfen → Weg bauen)
- [ ] Erfolge am Weg orientiert (eigene Namen)
- [ ] Spielstand v4 als eine Umstellung für alles
- [ ] Liste „Bildmomente“ für Trailer/Store führen
- [ ] Korrektur Block G: nur kostenlose Assets (0-€-Entscheidung), kein Kauf/Artist
- [ ] Radlader-Schaufel: ~40 echte Steine statt 1.200
- [ ] Körnungen durch Sorten ersetzen (Sieb trennt nach Sorte)
- [x] Entschieden 30.11.: Silo verkauft sofort, Skilltree als Bauplan
- [x] Entschieden 30.11.: Stil „liebevoll realistisch“ (echte Details/Materialien, warme Farben, weiche Formen)
- [ ] Offen: Sorten-Mischung/Geologien je Werk

**J – Risiken zuerst klären** (13_GESAMTKONZEPT.md Abschnitt 9) – vor dem großen Umbau kleine Prototypen
- [x] Prototyp Treppen: Säulen-Stapel auf 0,72-m-Stufen vs. Steine auf geglätteter Oberfläche vs. 0,5-m-Raster – Bilder vergleichen → **Variante B (geglättete Fläche)**, Säulen nur Buchführung; Belege unity-61…63, `AgentScripts/StairProto.cs` – 30.11.
- [x] Prototyp Springen: Nachrücken weich animieren → `PebbleScatter` blendet Neubauten 0,22 s über (Sprung 1,6–4,6 cm gemessen, kein FPS-Verlust), `AgentScripts/JumpProbe.cs` – 30.11.
- [x] Buchführung „unterwegs“: `KW.Core.StoneLedger` (Berg/Hand/Mulden/Radlader/Band/Station/unterwegs/verkauft) + `StoneLedgerTests` (Summe konstant über Hand, Maschinen, Entladen, Radlader, Rutschen) – 30.11.
- [x] Leistungs-Prototyp: 70k Steine + 3.000 Bandsteine + 50 Maschinen → `Benchmark.cs` (`-kwbench`); Build: Hoch 57 FPS (1 % low 44) schon bei 39k → Entscheidung GPU-Puffer/`RenderMeshIndirect` für Phase 4 und Bandsteine (Tabelle in 16) – 30.11.
- [x] Gamepad-/Tastenbelegung für Bau-Modus festlegen → Tabelle in 12 Teil C; dazu Gamepad-Lücken geschlossen (Karte View, Funk ↓, Umsetzen ←) + Eingabe-Symbole in den Prompts – 30.11.
- [x] Spielstand-v4-Umwandlung beschreiben → 12 Teil A „Spielstand v3 → v4“ – 30.11.
- [x] Credits-/Lizenzliste für freie Assets anlegen → `docs/CREDITS.md` (2 Slugs nachtragen) – 30.11.
- [x] 04_RISIKEN.md um diese Punkte ergänzen – 30.11.

**K – Mehr Upgrades/Möglichkeiten/Features** (Nutzer 30.11.; Katalog `docs/plan/14_UPGRADES_UND_FEATURES.md`)
Regel: jedes neue Upgrade ändert ein Verb, eine Entscheidung oder das Bild/den Ton – keine reinen Prozent-Boni mehr (nur noch als kleine Zwischenknoten).
- [ ] Wurfarm (Steine mit Bogen-Vorschau aufs Band werfen) + Schubkarre kippt ans Band
- [ ] Teleskop-Ende jeder Linie (folgt der Abbaukante) + Bauen rückgängig
- [ ] Bandwaage (Strom/Wert je min am Display) + Leseband (seltene Sorten von Hand herauspicken, später Sortieranlage)
- [ ] Arbeitsbereich für Maschinen auf der Karte zeichnen
- [ ] Vitrine/Sammlung im Container (Sets → Ruf/Boni) + Sonderaufträge mit Geschichte (Kunde fährt vor)
- [ ] Ausbau danach (A, Urteile in 15_IDEEN_NETZ.md): Werkzeuggürtel mit Lupe/Hammer/Greifzange, Steinsäge, Anbaugeräte (Sortiergreifer oder Hammer), Bagger selbst steuern, Werkstatt als Einbau-Ort, Tag/Nacht, Zeitraffer-Kamera, Werks-Statistik, Sammler-Besuch, Druse, Mini-Lawine
- [ ] Großes Ziel je Werk: Renaturierung zum Baggersee als Finale vor dem Prestige + Werks-Rückblick
- [ ] Bestehende Prozent-Skills im Bauplan-Skilltree zu Zwischenknoten machen bzw. durch Verb-Upgrades ersetzen
- [ ] Jede Idee vor der Umsetzung: Abnahme-Satz + erwartete Wirkung im Bot

**L – Ideen-Netz** (Nutzer 30.11.: „alle Ideen überarbeiten, auf Sinn prüfen, wie eine Mindmap weiter verzweigen“) → `docs/plan/15_IDEEN_NETZ.md` (Mindmap + Querverbindungen, Urteile ✅🔀✏️⏸❌). Gilt vor Block K, wo sie sich widersprechen.
- [ ] Sorten trennen: Massenware (Quarz/Achat/Fossilstein, über Bänder/Silos) vs. Sammelstücke (wenige Dutzend je Werk, aus den 68 Bergfunden, Vitrine)
- [ ] Druse statt Kristallhöhle (Säulen-Modell kennt keine Hohlräume)
- [ ] Sortier-Leiter: Leseband → Sortieranlage + Weiche nach Sorte; Magnet nur für Kram (Sortier-Greifarm gestrichen 02.12.)
- [ ] Kernfels-Leiter: Hand-Hammer → Bagger-Anbaugerät → Sprengstelle → Laser
- [ ] Werkzeuggürtel (Schaufel/Hammer/Greifzange/Lupe), Mausrad im Bau-Modus = Bau
- [ ] Teleskop-Ende jeder Linie statt eigenem Teleskopband
- [ ] Funde zuerst in die Kramtasche → Vitrine oder Verkauf
- [ ] Werkstatt = Ort zum sichtbaren Einbauen, kein zweiter Laden
- [ ] Skilltree-Äste nach dem Weg des Steins (Berg, Spieler, Transport, Verarbeitung, Maschinen, Verkauf)
- [ ] Gestrichen: Kiepe, Lorenbahn, Abdeckhaube, Personal-System, Dumper; Wetter ohne Gratis-Wäsche

**Danach**
- [ ] Balance-Bot neu (Geld verzögert, Stau, Bandkosten je Meter): erstes Band < 15 min, längste Kaufpause Stunde 1 ≤ 300 s
- [ ] Lernziele/Tutorial an Bauwerkzeug und Silo-Verkauf anpassen
- [ ] 11_VERARBEITUNG.md anpassen (Engpass → Stau, Kreise erlaubt)

### ▶ NÄCHSTES MAL HIER STARTEN (Stand 2026-11-29 abends, Sitzung „Audio smooth + Grafik“, alles gepusht)
Zustand: Unity-Editor offen (Play Mode evtl. an), Blender offen (minimiert, MCP verbunden; Addon-Protokoll 16 statt 17 – `uvx mcp-for-blender install-addon` wäre ein Update, läuft aber). Vor Editor-Tests: `GameRoot.SavesDisabled = true` + `EditorUtility.audioMasterMute = true` (nach jedem Play-Start neu). `AssetDatabase.Refresh()` im Play Mode kompiliert → erst Play stoppen. Neue Agent-Skripte: `AgentScripts/FeelTest.cs` (Walk/DigHold mit simulierten Eingaben + Messwerten), `AudioDump.cs` (alle Clips als WAV + Klick-Bericht nach `Screenshots/audio`).
Nutzer-Auftrag (Dauer): „mach immer wieder autonom 100x cooler – Animationen, Effekte, satisfying, Texturen“.

- [x] 29.11. abends (f775da8): lose Steine – 1,9× Schwerkraft, Reibung, Rollwiderstand, konvexe Kollider (nach ~2 s still, Ø 0,9 m Weg); 12 Formen `Rocks.fbx`; Shader `KW/Stone` (Körnung, Tönung je Stein, Adern, Poren, Staub). Test `AgentScripts/StoneDrop.cs`.
- [x] 29.11. spät (e9aac79, ac43d32, ca925d3): ganzer Berg aus Einzelsteinen (4. Ring bis 48 m) · volumetrisches Sonnenlicht `KW/Volumetric` (Raymarch Schattenkarte, `HallAtmosphere`) · Schwebstaub `KW/Motes` (leuchtet nur im Licht) · Münzen fliegen in den Geldzähler, +N elastischer Pop, Zähler schwillt · FOV-Feder (Graben rein, Verkauf raus) · Eimer taucht bei jedem Stein ab + HUD-Eimer pumpt, voller Eimer = großer Ruck · Arme mit Leder-/Stoff-Scans (Poly Haven brown_leather/stretch_poplin) · Schattenkarte 4096 · Hallenwände dick. Test `AgentScripts/Juice.cs` (Dig, Sell mit Zeitlupe, Normal).

- [x] 29.11. abends (a9bbead … d551fa6) – Nutzer: „Audio smooth, Gameplay smooth, Animationen/Texturen/Grafik/Effekte, live Unity + Blender, alle MCP (z. B. Figma)“:
  - **Audio v2** (`SoundKit`, `AudioMaster`): Master-Kompressor + Soft-Limiter, Hallenhall (ReverbZone am Listener), 32 Stimmen mit leisem Stimmenklau, gleiche Clips < 70 ms leiser, alle One-Shots klickfrei (Fades), Loops nahtlos (Equal-Power), Schritte je Untergrund (Kies/Beton/Stahl) + Landung + Sprung, voller Eimer rasselt beim Gehen, Schaufel-Schwung-Whoosh, Raumton + Dachknacken, Ducking bei Diamant/Feld, Zeitlupe senkt Tonhöhe, UI-Klänge trocken, Positions-Panning. Maschinen: eigener 3D-Motor je Maschine (Diesel 28 Takte/s, Servo, Sauggebläse), folgt der Bewegung, Leerlauf bei voller Mulde.
  - **Spielgefühl**: Kamera folgt Stufen weich, Feder-Landung, Seitenneigung beim Strafen, Sprint-FOV +4°, Bob blendet aus; Grabzyklus phasengleich mit dem Grab-Takt (Fehler Ø 17 ms); Hit-Stop bei 100+ Steinen.
  - **Effekte**: Sand rieselt vom beladenen Blatt, Funken bei Stahlschaufeln, fliegende Steine mit `KW/Stone` + echten Formen, feste Tönung für bewegte Steine (`StoneSeed`, kein Farbflackern mehr).
  - **Blender live**: Greifarm neu (verjüngter gebogener Ausleger, 3 Hydraulikzylinder, Schläuche, gekrümmte Krallen), Wanne neu (konisch-oval, Rand, Rippen, Griffe) + Gummi-Scan-Material.
  - **Figma**: Board „Decals – Welt“ in der Art-Direction-Datei (Logo, Schwenkbereich, Typenschild, Kein Zutritt) → gealtert per `tools/figma/weather_decals.py` → `Resources/Decals`, platziert durch `World/Decals.cs`.
  - **Wand-Striche behoben**: war Kanten-Aliasing dünner Rippen → 4× MSAA (niedrig 1×/mittel 2×, −4 % FPS) + Specular-AA im `KW/Prop`.
  - Tests: EditMode 75/75, PlayMode 13/13.

- [x] 29.11. spät – Nutzer: „Fortschritt wie bei berühmten Spielen“, „anfangs nur einen Stein, direkt verkaufen, später Eimer“, „jeden Stein einzeln, Steine lose“, „mehr Förderbänder, Maschinen verbinden → Steine weiterverarbeiten, mehr wert“, „autonom abarbeiten, auf Sinn prüfen“:
  - (49f5554) Start: Hand fasst 1 Stein (genau der unter dem Fadenkreuz, leuchtet), Hosentaschen 3 (0,10 €), Eimer 10 (0,40 €); gegriffene Steine verschwinden aus dem Bett, Nachbarn rollen los; erste Maschine erst nach dem Spaten. Bot: erster Kauf 24 s, Maschine 7,3 min, Band 11,4 min.
  - (731022b + Folge) Verarbeitungskette Kern: Backenbrecher ×1,3, Waschanlage ×1,3, Polieranlage ×1,5, Durchsatz + 20-s-Bunker, Engpass → Rest unverarbeitet, Ausbau, Kreise verboten; Bot baut Ketten + zweite Linien (Stationen nach 25/57/76 min). Spec `docs/plan/11_VERARBEITUNG.md`.
  - [x] (55466a0, a7fec97, 536a1e0, d4dce64) Stationen im Spiel: Blender-Modelle, Kauf + Platzieren im Fuhrpark, Bänder Station → Station/Silo (`BeltView.BuildStation/Rebuild`, `StationViews`), **B** am Trichter/an der Station = Band umlenken, **E** an der Station = ausbauen, Last/Durchsatz/ENGPASS im Prompt, Animation + Ton + Staub/Sprühnebel, Lernziele. Agent-Test `AgentScripts/StationCheck.cs` (Chain/Info).
  - [x] (20e64f2 + Folge) verarbeitete Steine sehen je Stufe anders aus, kein Bandstein-Flackern, Stationen nicht quer auf Bändern, Gamepad Steuerkreuz-hoch = Band umlenken.
  - [ ] **WEITER HIER (Limit erreicht 29.11.)**: Bandkopf-Steilheit Station → Silo prüfen · Polieranlage im Spiel ansehen · Belege `docs/screenshots` für die Kette · Bot: Handarbeit spät zu stark · Ton selbst anhören.
  - Sinn-Hinweis aus dem Bot: Handarbeit bleibt nach 2 h stärker als Maschinen (1,25 Mio. vs. 0,78 Mio.) – späte Handwerkzeuge/Behälter abschwächen oder Maschinen stärken (alter offener Punkt).

**Offen aus dieser Sitzung:**
- [ ] Ton SELBST anhören (alles in Tests stumm): Mix-Lautstärken (Schritte 0,16–0,34, Motoren, Hall-Anteil `AudioMaster.BuildReverb` room −1300), ggf. nachregeln. WAVs liegen in `Screenshots/audio`.
- [~] Aufkleber: Greifarm + Minibagger fertig; Bagger/Großbagger (build_excavator, skaliert) noch ohne.
- [ ] Bandsteine (instanziert, `BeltView`) flackern evtl. noch in der Tönung (Positions-Hash) – Instanz-Property oder feste Seeds je Instanz.
- [ ] Partikel-Kiesel (`Fx.PebbleBurst`) noch mit `M_Pebble`.
- [ ] Saugrohr/Seilbagger/Schaufelrad ebenfalls in Blender verfeinern (Greifarm ist das Muster: `taper_beam`, `hydraulic`, `hose` in `build_machines.py`).

**Halb angefangen / ungeprüft (zuerst):**
- [ ] Alles Neue einmal SELBST spielen und anhören (Ton war in Tests stumm): Münz-Klingeln steigend, Eimer-Ruck, voller-Eimer-Klang (`Crunch[0]` Pitch 0,7), Kamera-Punch (nur mit „Kamerawackeln“ an).
- [x] Wand-Striche: Kanten-Aliasing der Rippen → 4× MSAA (d551fa6).
- [ ] Volumetrie feinjustieren: Gegenlicht Richtung Sonne leicht milchig, Blick durchs Tor wäscht den Himmel aus; ggf. `_MaxDist`, Höhenabfall unter dem Dach, Rauschen (Jitter) bei Bewegung prüfen; Grafikstufe „niedrig“ schaltet sie ab – testen.
- [ ] Leistung messen: Fernring (bis 48 m) + Volumetrie + Schattenkarte 4096 auf „niedrig/mittel“ und im Windows-Build (Editor „hoch“: 150–226 FPS je Ort).
- [ ] Arm-Texturen: Warnjacken-Stoff von Natur aus glatt → Wirkung dezent; nächster Schritt Abnutzung/Schmutz (objektfest, nicht Welt-Rauschen, sonst wandert der Dreck), Falten-Normalmap.
- [x] Fly-Steine nutzen `KW/Stone` (a9bbead). Offen: Partikel-Kiesel.
- [ ] Lose Steine im echten Spiel anfühlen (graben am Hang, Lawine) – `LooseStones` Konstanten ggf. nachstellen; bei Lawinen am Gipfel Leistung + Klack-Lautstärke prüfen.
- [ ] Radlader im Balance-Bot: Bot kennt den Radlader nicht. 2.500 € + 1.200 Steine/Schaufel könnten Hand-Phase und Maschinen überspringen → Bot-Strategie „kauft Radlader“, dann `loaderCost`/`loaderBucket`/`loaderDigRate` nachziehen.
- [ ] Radlader-Gefühl live anspielen: Schaufel-Füllung, Kippen am Silo/Trichter, Gegendruck, Prompts, Kabinen-Sitz bei großen Steigungen.
- [ ] Ego-Posen: Sandschaufel und „nur Hände“ prüfen (`AgentScripts/SideCam.cs`, `ToolPose.cs`); Grabzyklus mit allen 7 Schaufeln ansehen.
- [ ] Windows-Build neu bauen (`AgentScripts/BuildGame.cs`) – letzter Build ist vor Radlader-Kauf/Einzelsteinen/Licht.
- [ ] Weitere „satisfying“-Ideen: Fund-/Feld-Moment mit Münzen zum Zähler koppeln, Verkauf am Trichter ebenso, Hit-Stop (2–3 Frames) bei großen Griffen, Schaufelblatt-Abdruck im Kies, Funken beim Graben mit Metallschaufel.

**Offen (Look & Feel, Ziel Moon Sweepers / Potato Please / Find The Needle):**
- [ ] Figma live nutzen (diese Sitzung nicht geschafft): Radlader-HUD/Schaufel-Anzeige, Kauf-Karte Radlader im Fuhrpark.
- [ ] Musik von einem Menschen anhören lassen (generative Musik e8d3297).
- [ ] Maschinen-Modelle Greifarm/Saugrohr/Seilbagger/Schaufelrad überarbeiten (Formen klotzig); Maschinen-Geräusche (Hydraulik, Diesel), Kran-Geräusch/Warnhupe.
- [ ] Benannte Großbereiche (Westhang, Gipfel …) mit eigenem Abschluss; Karte mit Maschinen-Symbolen; Fahnenstoff feiner.
- [ ] Kunden-Lkw holt an Halden ab, Serien-Bonus, Halden-Schilder.
- [ ] Prompt-Tastenkappe je Aktion (Leiter zeigt noch „E“); Kram-Anteil im Eimer-Balken farbig.
- [ ] Wünschelrute / Fund-Drohne; eigene Diamant-Musik.
- [ ] Balance: Laser erst Werk 4, Spätmaschinen-Kosten mit 5 Mio. Steinen, Goldschaufel spät zu stark; Bot kennt Förderbänder nicht.
- [ ] Kleinkram: orange Linie am Horizont (Editor), Büsche/Bäume am Horizont, Dixi-Tür, Werkzeug aufheben, Schaufelrad-Abspannseil, Radlader-Maschine fährt durch andere Maschinen.
- [ ] Alte Spielstand-Testdateien in `%USERPROFILE%\AppData\LocalLow\Kieselwerk\Kieselwerk\` löschen (Nutzer).

### 🎯 GROSSES ZIEL (Nutzer, 2026-11-28)
- [x] Spieler-Falle aus dem Bot (Kram füllt den Eimer unbemerkt) → eigene Meldung „Eimer voller Kram · erst zum Sortiertisch“. Offen: Kram-Anteil im Eimer-Balken farbig zeigen.
> „arbeite autonom, bis mein Spiel auch so ausschaut und sich vom Spielen her auch so hochwertig anfühlt wie diese Spiele“ (Moon Sweepers, Potato Please, Find The Needle). Details beachten, Bewährtes übernehmen, MCP/Websuche nutzen, Schritt für Schritt.
- Analyse + Reihenfolge: `docs/plan/10_VORBILDER.md` → „Lehren aus Spielerkritiken“.
- Arbeitsweise: ab ~97 % Stundenlimit aufhören, alles Offene hier eintragen; nach dem Reset hier weitermachen.
- Nutzer 2026-11-28 abends: „5 Mio. einzelne Steine, anfangs nur einen aufheben, später immer mehr“ · „Förderbänder etc.“ · „mehr Features, nimm dir Beispiele“ · „Skilltree sieht scheiße aus, 1000× cooler“ · „ganzes Spiel 1000× cooler“ · „Unity/Blender/Figma nutzen, live in Unity arbeiten“.
- [x] **5 Mio. Steine** (a646ea0): Berg ×0,585 (32 m, 109 Felder à 9 m, Namen ab A1), Spielstand v2 (alter 25-Mio.-Stand wird beiseitegelegt), bis 12 Steine pro Griff fliegt jeder Stein einzeln in den Eimer, HUD „N Steine pro Griff“. Bot: 2 h → 20,6 % Berg, 30 Felder.
- [x] **Skilltree neu** (1908bae): Sternbaum mit 7 farbigen Ästen, Pan/Zoom, ~45 Vektor-Icons (`SkillGlyphs`), Stufenringe, Puls, Nebel-Knoten, leuchtende Linien mit Energiepunkten, Funken beim Kauf, Infokarte; Reiter Skilltree | Fuhrpark | Büro (Tasten 1/2/3, F).
- [x] **Förderbänder #24** (1908bae): Trichter im Fuhrpark kaufen + platzieren, Band auf Stahlstützen bis aufs Silodach, E am Trichter kippt den Eimer, Maschinen ≤ 9 m liefern zum vollen Preis, Steine + Mitnehmer laufen (instanziert).
- [x] **HUD v2** (42efccb) nach Figma „HUD v2 – Spielansicht“ (`docs/art/ui-hud-v2.jpg`).
- [x] **Maschinen-Mulden** (24c415d, Nutzer: „Minibagger/Saugrohr müssen von Hand oder Förderband entladen werden, dann erst verkauft“): Maschine gräbt in die eigene Mulde (~40 s), voll = Stillstand + „!“, E leert in den Eimer, R setzt um, Trichter ≤ 11 m leert automatisch zum vollen Preis; Skill „Große Mulden“ statt Lkw; Band 25 €. Bot: 241 Käufe in 2 h, keine Pause > 3 min (`docs/balance/2026-11-28-bot-mulden.txt`).
- [x] **Leitern benutzbar** (17c9f59, Nutzer: „alles benutzbar, was man sieht“): Silo (Aussicht) + Siebanlage, Empties aus Blender, Klettern im Controller.
- [x] **Lagerhalle** (6b41815, Nutzer: „in eine Lagerhalle packen, nicht so leer, hochwertiges Steam-Spiel“): `HallView` 156 × 156 m, Lichtbänder, Fensterband, Rolltor, Strahler, Innenlicht.
- [x] 2026-11-29 (Nacht): Hallenblech mit Poly-Haven-Scan (b0e13e5), Kunden-Lkw aus Blender zu Aufträgen (7e7c007), Physik-Requisiten + Dixi/Kompressor (2d8e836), Texte „Steine“ + Mulden-Haufen (d7c4483), Band-Geräusche (43d09af), begehbarer Band-Laufsteg mit Leiter (5b0d142), Balance ganzer Berg: Maschinen rücken nach, Spätmaschinen stärker/billiger, 24 Bänder (20fed4b; Bot 8 h: Berg leer nach ~3,5 h, Maschinen 38 %).
- [x] 2026-11-29 (später): Hallenkran (24f4c96), Baucontainer detailliert (f16fe03), Silo detailliert (eef3126), Flutlicht schaltbar (c39cb9e), Windows-Build aus dem offenen Editor → `C:\Projekte\Kieselwerk-Spiel\Unity-VerticalSlice\Kieselwerk.exe` (29.11. 00:14).
- [x] Prestige-Kreislauf geprüft (09e7f06): Bot spielt 3 Werke (`KW_BOT_RUNS=3`), Werk 2 Schaufelrad, Werk 3 Sprengstelle, Laser = Werk 4. Generative Musik (e8d3297). Build 29.11. 00:21.
- [x] 29.11. (später): Bagger/Großbagger als echte Kettenbagger (76dc661), Container-Tür geht auf (f5787d0), Silo-Ring #25 (56f6dac), Radlader fahrbar ab Radlader-Technik (67fb380). Build neu.
- [x] 29.11. (Tag): Radlader-Hubarme als eigener Teil (7af5e4b) · Radlader für Geld 2.500 € ab der ersten Maschine, LMB senkt / RMB hebt die Schaufel, in den Berg fahren füllt 1.200 Steine, E am Silo/Trichter kippt aus, 15 m/s, drückt sich in steile Hänge, Einzelsteine in der Schaufel (9923c8b) · Funde als Blender-Modelle (`tools/blender/build_finds.py`) · Berg aus losen Einzelsteinen: Steinbett 3 Lagen/3 Ringe, Shader-Fugen, lose Physik-Steine beim Graben/Rutschen (b4b253d, 0e4c5a0) · Arme/Handschuh/7 Schaufeln neu + Feder-Grabzyklus (7b08c0f) · Eimerfüllung als Einzelsteine + HUD zeigt Radlader-Schaufel (7525265).
- [ ] Offen danach: Radlader-Balance im Bot (Radlader kennt der Bot nicht; 1.200 Steine/Schaufel könnte die Hand-Phase überspringen), Steinbett-Leistung auf schwacher Grafikstufe messen (47k Instanzen bei „hoch“), Fernbereich des Bergs (> 22 m) noch Textur, Sandschaufel/Hände-Pose prüfen, Musik von einem Menschen anhören lassen, Laser erst in Werk 4.
- Hinweis Editor-Tests: Unity liest bei „Run in Background“ die echte Maus mit (Kamera dreht, Klicks graben) – nicht wundern; Spieler-Teleports nur, wenn der Nutzer nicht spielt.
- [ ] Nächste Ideen: Silo-Ring #25 (mehrere Silos), Prestige-Läufe im Bot, Container-Tür öffnet sich (Shop im Inneren?), Radlader fahrbar, Kran-Geräusch/Warnhupe, Maschinen-Modelle Bagger/Großbagger detaillierter (Blender), Musik.
- [ ] Balance offen: Schaufelrad/Sprengung/Laser erst im 2. Werk (Prestige) – Bot mit Prestige-Läufen prüfen; Hand ist spät noch stark (Goldschaufel 200/Griff bei kurzer Abklingzeit).
- [ ] Weiter „alles benutzbar“: Dixi-Klo-Tür, Container-Tür (öffnet), Radlader fahren?, Kompressor/Werkzeug aufheben, Band-Laufsteg begehbar, Hallen-Kran (Laufbahn ist schon da) als Upgrade.
- [ ] Prompt-Tastenkappe je Aktion (Leiter zeigt noch „E“).
- [ ] „Materie/Materialien“ (Nutzer): Hallenblech/Beton mit echten Poly-Haven-Scans (Blender-MCP: Poly Haven ist nach Neustart AUS – im Addon wieder einschalten), Maschinen-Mulden sichtbar gefüllt.
- [ ] Offen danach: Balance mit 5 Mio. (Spätmaschinen Sprengstelle 42 Mio. / Laser 320 Mio. in einem Berg unerreichbar → Kosten senken, Bot mit `KW_BOT_HOURS=8` – 10-h-Lauf hing, Ursache prüfen), Bot kennt Förderbänder noch nicht, Texte „Kiesel“ → „Steine“ vereinheitlichen, Trichter umsetzen (E), Band-Geräusch, Kunden-Lkw (Blender), Container/Silo-Details (Blender), Silo-Ring #25.
- [x] M4-Teil: Prestige (Ruf-Sterne, Werk verkaufen mit Halten), 28 Erfolge, Büro-Reiter im Baucontainer (Figma-Entwurf `docs/art/ui-buero.jpg`), Tests dotnet 48 / EditMode 48.
- [x] 1. Nahsicht Kies: Poly-Haven-Scan „Ganges River Pebbles“ (CC0, via Blender-MCP) + Triplanar-Projektion + Rauheit/AO aus der Textur; Beleg `unity-31-wand-nah.jpg`.
- [x] 1b. Dunkle eckige Bänder im Sand = FarGround-Platte stach bei y −0,04 durchs Gelände → auf −0,35; Frisch-gegraben-Rand verrauscht; dünner Kies als Höhen-Überblendung (einzelne Kiesel statt Tönung). Beleg `unity-32-grabflecken.jpg`.
- [x] 1c. Grabwände: Sand ebenfalls triplanar, Projektionsgewichte aus der Flächennormale (keine Streifen am Wandfuß), steile Flächen mit Kies zeigen Kiesel (Abbruchkante). Beleg `unity-41-abbruchkante.jpg`.
- [ ] 1c. Orange Linie am Horizont (Editor-Ansicht).
- [x] 2. Berg-Felder (#81): 13×13-m-Raster (140 Felder, Name „L14“), live gezählt in PebbleField, geräumt bei ≤ 3 % Rest → Belohnung (25 % des Grundwerts × Ruf), Fahne aus Blender (weht, wächst aus dem Kies), Kies-/Münzregen, Fanfare, HUD-Block „Feld L14 · 73 %“ + „Felder geräumt“, 3 neue Erfolge; Hinweis-Warteschlange (Gold-Meldungen werden nicht mehr überschrieben). Beleg `unity-33-feld-geraeumt.jpg`.
  - [x] Feld-Karte (Taste M): Felder von oben (gold/grün/dunkel), Hof-Rahmen, Spieler mit Blickrichtung, Diamant-Zeile „in einem von N Feldern“; jedes geräumte Feld meldet „Kein Diamant in L14 · noch N Felder“ (Nadel-im-Heuhaufen-Spannung). Beleg `unity-36-feldkarte.jpg`.
  - [x] Zwischenmeldungen je Feld (50 / 75 / 90 %), nur für das Feld unter dem Blick, kein Nachmelden alter Stände.
  - [ ] Offen: benannte Großbereiche (Westhang, Gipfel …) mit eigenem Abschluss, Fahnen-Stoff feiner (Treppenmuster), Karte mit Maschinen-Symbolen.
- [~] 3. Hof-Modelle: Shader `KW/Prop` (Triplanar im Objektraum, Poly-Haven-Scans Lack/Beton/Holz, Palettenfarbe, Sandstaub-Rand unten) für alle Palettenmaterialien – Belege `unity-34/35`. Ehrliche Bewertung: Materialien besser, aber Formen bleiben klotzig.
  - [x] Radlader neu in Blender (`build_wheel_loader`, 15k Dreiecke): Profilreifen mit Stollen, Felgen mit Bolzen, Kotflügel, Haube mit Gittern, Gegengewicht, Kabine mit Rahmen/Glas/Arbeitsleuchten, Aufstieg, Hubarme mit Zylindern, Schaufel mit Zähnen. Lack-Shader mittelt jetzt am Scan-Durchschnitt (kein Braunstich).
  - [x] Torschild mit Aufschrift „KIESWERK · Kies · Sand · Splitt“ (beidseitig).
  - [ ] Container mit Wellblech, Stufen, Fensterrahmen; Silo-Details; Zaun mit Planen/Bannern.
  - [x] Poly-Haven-Kleinteile (CC0) im Hof: Kompressor, Sackkarre, Leiter, Vorschlaghammer, Metalldetektor (`Models/Yard/Scan`, `PlaceScan` + `ScanMat`: Albedo/Normal/MetalGloss, Kollider). Beleg `unity-37-hof-details.jpg`. Weitere Kandidaten: Schubkarre, Kanister, Werkzeugkiste, Holzkisten, Kabeltrommel.
  - [ ] Maschinen (Bagger, Greifarm …) gleich überarbeiten.
- [x] 3b. Lieferaufträge nach dem Tutorial (Kern `Orders.cs`): 8 Kunden, Menge nach Spieltempo (Behälter + Maschinen, 2,5–5,5 min), Bonus auf den Verkaufspreis, Zählung über Silo-, Funk- und Lkw-Lieferungen, verpasst = kein Abzug; HUD-Auftragsfeld mit Restzeit; 2 Erfolge. Beleg `unity-38-lieferauftrag.jpg`.
  - [x] Neuer Auftrag klingelt (prozedurales Zwei-Glocken-Telefon) + Meldung.
  - [ ] Offen: Kunden-Lkw fährt vor, Serien-Bonus, Aufträge für bestimmte Körnungen (mit 4.).
- [~] 4. Siebanlage + Körnungen: Blender-Modell `build_screen_plant` am Silo (Trichter, Siebdeck, 4 Schurren, Laufsteg, Leiter), mit Skill „Sieb“ wird jeder Verkauf exakt in Sand/Feinkies/Grobkies/Zierkiesel geteilt (42/31/21/6 %, Restübertrag), vier Halden im Kies-Shader wachsen (log), Kiesel fliegen aus den Schurren, Deck rüttelt; Hinweis an der Anlage. Wirtschaft unverändert (Sieb ×2 bleibt). Beleg `unity-39-siebanlage.jpg`.
  - [x] Körnungs-Aufträge: mit Sieb will jeder 2. Kunde eine Körnung, bedient aus der Halde (schrumpft), Bonus ×2,2 (Zierkiesel ×4).
  - [ ] Offen: Förderband Silo → Anlage (#24), Silo-Ring (#25), Halden-Schilder, Kunden-Lkw holt an der Halde ab.
- [~] 5. Diamant als „Nadel im Heuhaufen“: Suchgebiet schrumpft mit jedem Feld (Karte + Meldung); Fund-Moment: 150-m-Lichtstrahl (additiv, blüht), Zeitlupe, Kamerawackeln, hoher Akkord; beim Aufheben erneut Zeitlupe + Münzregen. Beleg `unity-40-diamant-strahl.jpg`. Offen: Wünschelrute (zeigt das Feld), Diamant-Modell aus Blender (geschliffen), eigene Musik.
- [ ] Spielstand-Testdateien `%USERPROFILE%\AppData\LocalLow\Kieselwerk\Kieselwerk\kieselwerk_save.json(.bak)` stammen aus einem Agent-Test (Löschen war gesperrt) → Nutzer löscht sie oder neues Spiel. Editor nutzt jetzt `kieselwerk_save_editor.json`.

### Sofort (Qualität Vertical Slice)
- [x] **Ton in Testläufen** behoben: `BatchMute.cs` (vor dem Szenenladen) + `KW_MUTE=1` in `tools/unity.ps1`, Log zeigt `[KW] audio muted`. Alte Notiz: Batch-/Beleg-Läufe haben Sounds über die Lautsprecher abgespielt (Nutzer gestört). Fix im Code: `GameRoot.Awake` setzt im Batchmode `AudioListener.volume = 0` – **noch nicht getestet/committet geprüft**; vor dem nächsten Lauf kurz verifizieren (z. B. Log-Zeile) und zusätzlich `-nosound`/Audio-Abschaltung in `tools/unity.ps1` prüfen.
- [ ] Windows-Build (gebaut, liegt in Kieselwerk-SpielNITY-VERTICALSLICE) IM FENSTER selbst anspielen: Steuerung, Graben, Verkaufen, Shop, Speichern/Laden.
- [x] Licht wärmer, tiefe Seitensonne, weniger Ambient (2026-11-27 abends). Rest: Hangschatten am Hauptgipfel noch schwach – weiter gegen Zielbild 1 abgleichen.
- [x] Ego-Ansicht aus Blender (`tools/blender/build_viewmodel.py`): Arm mit Warnjacke + Lederhandschuh im Griff, 7 Schaufeln, Eimer/Großer Eimer/Wanne mit Kies-Füllung. Offen: Schaufelblätter größer, Zähne der Baggerschaufel schweben, Behälter ab Stufe 3 (Schubkarre …) nicht von Hand tragbar → eigenes Konzept.
- [x] Wolken (Shader `KW/Clouds` auf Himmelskuppel), Hügel mit Sandtextur. Offen: Büsche/Bäume am Horizont.
- [x] 3D-Kiesel-Streuung `PebbleScatter` sichtbar und gut (9 je Feld). Alte Notiz: (771–2.831 Instanzen, 4 Farbvarianten) – **Belegbild noch nicht angesehen** (`docs/screenshots/unity-02-graben.png`); prüfen, ob sie sichtbar sind und gut aussehen. Kachelung in der Ferne weiter beobachten.
- [x] Fernboden feiner gekachelt (1600×), Normal Map schwächer. Übergang Gelände ↔ FarGround noch prüfen.
- [x] „+N“-Popups werden bei schnellem Graben zusammengefasst und leicht versetzt.
- [x] Hauptmenü, Pause (Esc), Einstellungen: Maus, Sichtfeld, Lautstärke (gesamt/Effekte/Umgebung), Grafikstufe, Maus-Y, Kamerawackeln, Sprache (#43).
- [x] Deutsch/Englisch umschaltbar, alle Spieltexte über `Texts.L(de, en)` (#45).
- [ ] Unity CLI installieren lassen (`! irm https://unity.com/install.ps1 | iex`), damit der Agent den offenen Editor steuern kann.

- [ ] Schaufelhaltung: Blatt wirkt von der Seite flach → Neigung 17° gesetzt, im Beleg `unity-08-werkzeug.jpg` prüfen.
- [ ] Belege: Meilensteine nur nach Graben geprüft (Field.Take im Test löst keinen aus) – ok, aber Beleg für Meilenstein-Meldung fehlt.

### Spiel (laut Roadmap)
- [x] Sortiertisch + Kram (#30), Glitzerkiesel + Kiesrausch (#32). Offen: Teelöffel als Startwerkzeug (#82, Balance prüfen).
- [x] Wirkung: Magnet, Kramtasche, Funkgerät (Q), Glücksgriff, Detektor, Sortieranlage, Schatzsucher, Kram-Händler (#28). Offen: Glitzerjäger-Belohnung prüfen, Wünschelrute, Fund-Drohne, Festgeld, Maschinen-Skills.
- [x] 74 Funde + Diamant (#19), Berg-Meilensteine 0,001 % … 100 % (#80). Offen: Berg-Abschnitte (#81), Fund-Modelle in Blender statt Primitiven.
- [ ] M2: Burst-Job fürs Rutschen, LOD-Chunks, GPU-Steine (#13–#18), Lawinen-Audio (#20).
- [x] **M3 Maschinen – spielbar (2026-11-27 abends):** Kern `Machines.cs` + Freischaltung über die Technik der Vorgänger-Maschine; `GameRoot` tickt die Maschinen (auch bei offenem Shop); Shop-Karten in Automatik (Anzahl, Kiesel/s, Reichweite, Preis/„braucht …“/„kommt bald“); Platzierungsmodus (Geist grün/rot + Reichweiten-Ring, Hangprüfung, Abstand je Typ, LMB setzen, Shift = weiter setzen, RMB/Esc abbrechen); E an Maschine = umsetzen; Geld-Popups beim Abliefern; Nachtschicht = Offline-Fortschritt (2 h je Stufe, `GameSession.RunOffline`).
  - Blender `tools/blender/build_machines.py`: Greifarm (3 Finger), Saugrohr (Zyklon + Wellschlauch), Minibagger (Ketten, Kabine, Anhänger) als getrennte Teile mit Gelenk-Ursprüngen + Empties `BinPoint`/`ClawTip`/`Vacuum`/`Curl`.
  - `ArmRig`: Turm-Drehung + 2-Gelenk-IK, Zyklus Greifen → zum Behälter → Abwerfen; Saugrohr bleibt am Kies und saugt (Kiesel fliegen in den Zyklon); Baggerschaufel kippt. Belege `unity-14…21`.
  - Tests: dotnet 42, EditMode 42, PlayMode 8 grün (`PlacedGrabberArm_DigsAnimatesAndPays`).
- [x] Alle 10 Maschinen mit Modell + Ablauf (2026-11-27 spät): Bagger/Großbagger (skalierte Minibagger-Rigs), Radlader (fährt Bunker ↔ Kies, `LoaderRig`), Seilbagger (Eimer an Seilen, `DragRig`), Schaufelradbagger (schwenkt, Rad dreht, `WheelRig`), Sprengstelle (bohrt, Countdown, Explosion + Kamerawackeln, `BlastRig`), Abbau-Laser (Strahl, Kiesel fliegen in den Sammler, `LaserRig`). Belege `unity-22…28` (Platz wird automatisch gesucht).
- [ ] **M3 Rest (weiter hier!):** Kamerawinkel der Belege 26/28 verbessern; Schaufelrad-Abspannseil folgt dem Ausleger nicht; Radlader fährt durch andere Maschinen; Lkw-Abholung sichtbar (kleiner Lkw fährt vor) + Förderbänder/Silo-Ring (#24/#25); Maschinen-Geräusche (Servo, Hydraulik, Diesel) statt nur Kiesel-Klackern; Bagger-Schaufel: Zielpunkt mit Kippwinkel abgleichen; Maschinen-Info-Panel (Gegraben, Verdienst/min).
- [~] M4: Prestige (#33) + Erfolge (#34) fertig; **Balance-Bot** (#5/#35) `Tests/EditMode/BalanceSim.cs` (`dotnet test dotnet/KW.Core.Tests --filter Category=Balance`, Bericht `Logs/balance.txt`, Stand `docs/balance/2026-11-28-bot.txt`): 2 h eifriger Spieler → längste Kaufpause 1. Stunde 59 s (Ziel ≤ 300 s), 183 Käufe, erstes Feld nach 6,7 min (vorher 26,6 min → Mindest-Feldgröße 1500 → 300). Offen: Lücke 10–27 min ohne Feld (Zwischenstände 50 % je Feld melden?), Skilltree-Ansicht mit Zoom (#27), Bot-Varianten (sparsamer Spieler, nur Maschinen).
- [ ] M5: Tag/Nacht, Regen, echte Foley statt Synth-Sound (#36–#40, #65), Musik.
- [ ] FMOD bleibt offen (Download nur mit fmod.com-Konto) – bis dahin Unity-Audio (#63).
- [ ] CI-Build mit GameCI (#3), Branch-Regeln (#2).
- [ ] GitHub-Issues #1, #4, #6–#12 nach Prüfung abhaken.
