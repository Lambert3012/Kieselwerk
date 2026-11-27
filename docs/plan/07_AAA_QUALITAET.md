# AAA-Qualität

Die Browser-Fassung war ein Prototyp für Mechanik und Balance. Die Unity-Fassung soll
sich anfühlen und aussehen wie ein AAA-Spiel. Dieses Dokument legt fest, was das konkret
heißt, und ist für alle anderen Planungsdokumente verbindlich.

## Was „AAA“ für Kieselwerk bedeutet

AAA heißt hier **AAA-Qualität in einem bewusst begrenzten Umfang**: ein Ort (das Kieswerk),
ein Hauptgegenstand (der Berg), dafür jedes Detail auf höchstem Niveau. Kein offenes
Riesen-Universum, sondern ein perfekt gemachter Sandkasten.

Vorbilder für die Qualität einzelner Bereiche:
- **Material und Licht:** realistische Fotogrammetrie-Oberflächen, wie man sie aus modernen
  Unreal- und HDRP-Produktionen kennt
- **Schüttgut-Physik:** Teardown (Zerstörung), Hydroneer und Satisfactory (Abbau und Logistik)
- **Maschinen:** realistische Baumaschinen mit Hydraulik wie in modernen Bausimulationen
- **Spielgefühl beim Abbau:** jede Aktion mit Gewicht, Ton und Reaktion der Welt

## Qualitätsmaßstab je Bereich

| Bereich | Prototyp | AAA-Ziel |
|---|---|---|
| Rendering | einfache Formen, Lambert-Licht | HDRP, physikalisch korrektes Licht, volumetrischer Nebel und Staub, physikalischer Himmel mit Wolken, Ray-Traced Ambient Occlusion und Reflexionen (optional), TAA/DLSS/FSR |
| Kies | Textur + Höhenfeld | Fotogrammetrie-Kiesel (mehrere Dutzend gescannte Steinformen), Gelände mit Displacement/Tessellation, Kiesel-Detailschicht in der Nähe, Nässe, Staub-Ablagerungen |
| Lose Steine | 900 Kugeln, Boden-Kollision | 100.000–1.000.000 GPU-Steine mit echten Formen, Stein-zu-Stein-Kollision, Stapeln, Rollen, Rutschen; Brocken mit Fragmentierung |
| Maschinen | Klötze | Detailgetreue Modelle (60–150k Dreiecke), PBR-Materialien mit Verschleiß, Hydraulik-Rigs mit IK, Ketten- und Radphysik, Abgas, Lichter, Kabinen-Ansicht |
| Spieler | Kamera + Stiel | Animierte Arme und Hände mit Handschuhen, Werkzeug-Modelle, Gewicht beim Schaufeln, Kamera-Rückstoß, Atmung |
| Effekte | Sprites | VFX Graph: Staubwolken mit Licht, Funken, Sprengungen mit Druckwelle, Steinschlag, Regen mit Spritzern, Laserstrahl mit Hitzeflimmern |
| Audio | synthetische Töne | FMOD oder Wwise, aufgenommene Kies-Geräusche (Foley), Maschinen-Motorsimulation nach Drehzahl, Hall je Umgebung, dynamische Mischung, eigens komponierte Musik |
| UI | HTML-Panels | Professionelles UI-Design mit Animationen, Bewegungsgrafik, Sounddesign für jede Interaktion, voll lokalisiert |
| Leistung | Browser | 60 FPS bei 1440p auf RTX 3060 mit DLSS/FSR Qualität; 1080p/60 auf GTX 1070 mit niedrigeren Stufen |
| Stabilität | – | Keine Abstürze, keine Spielstandverluste, automatische Absturzberichte |
| Barrierefreiheit | Kamerawackeln aus | Volle Tastenbelegung, Untertitel, Farbsehschwäche-Modi, Textgröße, Bewegungsunschärfe aus, Haltefunktionen |

## Technische Entscheidungen

| Frage | Entscheidung | Begründung |
|---|---|---|
| Render-Pipeline | **HDRP** | Volumetrik, physikalischer Himmel, Ray Tracing, Area Lights – für AAA-Optik nötig |
| Steam Deck | **kein Startziel**, später mit eigener Stufe prüfen | HDRP ist auf dem Deck sehr schwer; AAA-Optik hat Vorrang |
| Upscaling | DLSS, FSR, Unity STP | Leistungsreserve für Physik und Effekte |
| Audio-Middleware | **FMOD** | Etabliert, gute Unity-Anbindung, Indie-Lizenz bezahlbar |
| Steine | eigene GPU-Simulation (Compute) + `RenderMeshIndirect` | Kein fertiges System schafft diese Mengen |
| Maschinen-Animation | Animation Rigging (IK) + prozedurale Hydraulik | Glaubwürdige Bewegung bei jeder Pose |
| Assets | Fab/Megascans-Lizenz, Outsourcing für Maschinen | Zeit und Qualität |

## Asset-Pipeline

1. **Kies:** 40–80 gescannte Steinformen (eigene Scans oder Megascans), je 3 LOD-Stufen,
   gemeinsamer Textur-Atlas; Gelände-Materialien für Kies, Sand, nassen Kies, Staub.
2. **Maschinen:** Konzeptbild → Hard-Surface-Modell (extern) → Rig mit Hydraulik → Materialien
   mit Verschleiß → Animation → Ton. Ein Maschinensatz von 10 Maschinen ist der größte
   Einzelposten.
3. **Umgebung:** Hof, Silo, Gebäude, Vegetation am Rand, Hintergrund-Gebirge.
4. **Audio:** Foley-Aufnahmen (Kies schütten, schaufeln, rutschen), Maschinen-Samples,
   Musik von einem Komponisten.
5. **Qualitätskontrolle:** Jedes Asset durchläuft eine Prüfung (Maßstab, Dreiecke,
   Texturgröße, LODs, Kollision) per Editor-Skript.

## Team und Budget (Schätzung)

AAA-Qualität ist nicht allein in Teilzeit zu schaffen. Realistische Varianten:

| Variante | Team | Dauer | Budget (grob) |
|---|---|---|---|
| A – Solo + Zukauf | 1 Entwickler Vollzeit, Assets und Audio extern | 2,5–3,5 Jahre | 60.000–150.000 € für Assets, Audio, Musik, Trailer |
| B – Kleines Kernteam | 3–5 Personen (Code, Technical Art, 3D, Design/Produktion, Audio teilweise) | 2–2,5 Jahre | 400.000–900.000 € |
| C – Mit Publisher | 6–12 Personen | 2 Jahre | 1–3 Mio. € |

Größte Kostenposten: Maschinenmodelle mit Rigs (10 Maschinen à 3.000–10.000 €),
Audio und Musik (15.000–60.000 €), Trailer (5.000–25.000 €), Lokalisierung, QA.

## Produktionsphasen

| Phase | Inhalt | Ergebnis |
|---|---|---|
| Vorproduktion | Technik-Prototypen (GPU-Steine, Gelände, HDRP-Look), Art Direction, Pipeline | „Grauer Kasten“ + Look-Ziele (Target Renders) |
| Vertical Slice | Hof + Ausschnitt des Berges + 2 Maschinen in finaler AAA-Qualität | Präsentierbar für Publisher und Community |
| Produktion | Alle Maschinen, Systeme, Inhalte | Alpha (alles drin, noch roh) |
| Beta | Feinschliff, Optimierung, Playtests | Inhaltlich fertig |
| Release | Zertifizierung Steam, Marketing | Early Access oder 1.0 |

## Qualitäts-Tore

Ein Meilenstein gilt erst als fertig, wenn:
- er auf der Zielhardware die Leistungsziele erfüllt,
- jedes neue Asset die Asset-Prüfung bestanden hat,
- ein Playtest ohne Erklärung funktioniert,
- Ton und Effekte für jede neue Interaktion vorhanden sind,
- keine bekannten Fehler der Stufe „Absturz“ oder „Datenverlust“ offen sind.
