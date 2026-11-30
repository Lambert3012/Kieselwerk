# Qualitätsmaßstab: hochwertiges Indie-Spiel

> **Entscheidung 2026-11-30:** Richtung ist **„liebevoll realistisch“** – glaubwürdige, realistische Details und Materialien (Abnutzung, Kleinteile, echte Proportionen), dabei warme Farben und weiche Formen; kein Fotorealismus. Wo unten „stilisiert“ steht, gilt das für Licht/Farbe, nicht für Formen und Details. Siehe [13_GESAMTKONZEPT.md](13_GESAMTKONZEPT.md).

Die Browser-Fassung war ein Prototyp für Mechanik und Balance. Die Unity-Fassung wird ein
**Indie-Spiel mit hoher Qualität**: kleiner, klarer Umfang, stilisierter und entspannter Look,
aber sorgfältig verarbeitet, mit gutem Licht, gutem Ton und einem Spielgefühl, das sich
wertig anfühlt. Dieses Dokument ist für alle anderen Planungsdokumente verbindlich.

## Was „gute Qualität“ für Kieselwerk bedeutet

Vorbild sind erfolgreiche Indie-Spiele, die mit kleinem Team sehr hochwertig wirken.
Kein Fotorealismus und kein AAA-Aufwand, sondern ein eigener, stimmiger Stil.
Ein Ort (das Kieswerk), ein Hauptgegenstand (der Berg), jedes Detail mit Sorgfalt gemacht:
weiches Licht, klare Formen, angenehme Farben, viel Bewegung und Reaktion. Das Spiel soll
aussehen wie ein liebevoll gebautes Modell-Kieswerk, in dem man stundenlang entspannt arbeitet.

## Art Direction: „gemütliche Baustelle“

### Stil-Säulen
1. **Weich statt scharf:** abgerundete Kanten, leicht überzeichnete Proportionen, keine harten
   Kontraste. Kiesel sind rundliche, freundliche Formen.
2. **Licht macht die Stimmung:** warmes Sonnenlicht, weiche Schatten, farbige Dämmerung,
   leichter Dunst in der Ferne. Licht ist die wichtigste Zutat des Looks.
3. **Wenige, harmonische Farben:** sandige Beige- und Ockertöne, warmes Grau für Kies,
   Sicherheitsgelb und Signalorange als Akzente, Himmel in sanftem Blau bis Pfirsich.
4. **Lesbarkeit zuerst:** Maschinen haben klare Silhouetten, man erkennt jede auf einen Blick.
5. **Alles lebt:** wippende Maschinen, rieselnder Kies, Staubwölkchen, Vögel, Wolkenschatten.

### Vorbilder (für Stimmung und Verarbeitung, nicht zum Kopieren)
- **Tiny Glade, Townscaper:** weiches Licht, gemütliche Stimmung, hochwertige Verarbeitung
- **Astroneer:** freundliche, stilisierte Formen, formbares Gelände
- **Satisfactory:** stilisierte, aber glaubwürdige Industrie-Maschinen
- **Hydroneer:** Abbau und Fließbänder in entspannter Atmosphäre

### Formen und Materialien
- Kiesel: 30–50 handmodellierte, leicht abgerundete Formen in 3–4 Größen, Farbvariation über
  Vertex-Farben statt Fototexturen.
- Gelände: weiche Farbverläufe, feine handgemalte Detail-Textur, Kanten und Hänge mit
  hellerem „Rand-Licht“.
- Maschinen: vereinfachte, aber stimmige Mechanik (sichtbare Hydraulik, Ketten, Räder),
  große Formen, wenig Kleinteile, leichte Gebrauchsspuren als gemalte Kanten statt Rost-Scans.
- Shading: URP Lit mit eigenem Stil-Shader (weiche Licht-Übergänge, farbige Schatten,
  Rand-Licht), keine harten Umrisslinien.

### Was wir nicht wollen
- Fotorealismus, Fototexturen, grauer „Realismus-Look“
- Comic mit dicken Umrisslinien oder Kinder-Optik
- Billiger Low-Poly-Look mit flachen Farben ohne Licht

## Qualitätsmaßstab je Bereich

| Bereich | Prototyp | Ziel (hochwertiges Indie-Spiel) |
|---|---|---|
| Rendering | einfache Formen, Lambert-Licht | URP mit eigenem Stil-Shader, weiche Schatten, Ambient Occlusion, farbiger Höhendunst, Bloom, Farbkorrektur je Tageszeit, Wolkenschatten |
| Kies | Textur + Höhenfeld | handmodellierte Kiesel-Formen, Detailschicht in der Nähe, nasser Kies glänzt bei Regen |
| Lose Steine | 900 Kugeln, Boden-Kollision | 30.000–200.000 GPU-Steine mit Kiesel-Formen, Stein-zu-Stein-Kollision, Stapeln, Rollen |
| Maschinen | Klötze | stilisierte Modelle mit klaren Silhouetten, sichtbare Hydraulik mit IK, wippende Arbeitsanimationen, Lichter |
| Spieler | Kamera + Stiel | stilisierte Arme mit Handschuhen, Werkzeuge mit Charakter, Gewicht beim Schaufeln |
| Effekte | Sprites | weiche Staubwolken, Funken, Sprengungen mit Druckwelle, Laser, Münzen, alles im gleichen Stil |
| Audio | synthetische Töne | FMOD, aufgenommene Kies-Geräusche, Maschinen nach Drehzahl, entspannte eigene Musik |
| UI | HTML-Panels | eigenes UI-Design passend zum Stil, Animationen, UI-Sounds, voll lokalisiert |
| Leistung | Browser | 60 FPS bei 1080p auf GTX 1060, 1440p/60 auf RTX 3060, Steam Deck 40 FPS |
| Stabilität | – | Keine Abstürze, keine Spielstandverluste, automatische Absturzberichte |
| Barrierefreiheit | Kamerawackeln aus | Tastenbelegung ändern, Untertitel für wichtige Geräusche, Textgröße, Kamerawackeln aus |

## Technische Entscheidungen

| Frage | Entscheidung | Begründung |
|---|---|---|
| Render-Pipeline | **URP** mit eigenem Stil-Shader | Stilisierter Look braucht kein HDRP; URP skaliert bis zum Steam Deck |
| Steam Deck | **Startziel** mit eigener Grafikstufe | Gemütliche Spiele werden viel auf dem Deck gespielt |
| Upscaling | Unity STP, FSR, DLSS | Reserve für Steinphysik und Effekte |
| Audio-Middleware | **FMOD** (kostenlose Indie-Lizenz) | Etabliert, gute Unity-Anbindung |
| Steine | eigene GPU-Simulation (Compute) + `RenderMeshIndirect` | Kein fertiges System schafft diese Mengen |
| Maschinen-Animation | Animation Rigging (IK) + prozedurale Hydraulik | Lebendige Bewegung bei jeder Pose |
| Assets | selbst gebaut im Stil-Guide, Asset Store gezielt, einzelne Maschinen extern | Einheitlicher Look bei kleinem Budget |

## Asset-Pipeline

1. **Kies:** 30–50 handmodellierte Kiesel-Formen, je 3 LOD-Stufen, Farbe über Vertex-Farben;
   Gelände-Materialien für Kies, Sand, nassen Kies, Staub im Stil-Guide.
2. **Maschinen:** Konzeptbild → Hard-Surface-Modell (extern) → Rig mit Hydraulik → Materialien
   mit Verschleiß → Animation → Ton. Ein Maschinensatz von 10 Maschinen ist der größte
   Einzelposten.
3. **Umgebung:** Hof, Silo, Gebäude, Bäume und Wiesen am Rand, Hintergrund-Hügel, Vögel.
4. **Audio:** Foley-Aufnahmen (Kies schütten, schaufeln, rutschen), Maschinen-Samples,
   Musik von einem Komponisten.
5. **Qualitätskontrolle:** Jedes Asset durchläuft eine Prüfung (Maßstab, Dreiecke,
   Texturgröße, LODs, Kollision) per Editor-Skript.

## Team und Budget (Schätzung)

| Variante | Team | Dauer | Budget |
|---|---|---|---|
| A – Solo | 1 Entwickler, Assets selbst + Asset Store, Musik lizenziert | 18–24 Monate Vollzeit (Teilzeit etwa doppelt) | 2.500–6.000 € (Minimum ab ca. 300 €) |
| B – Solo + Zukauf | 1 Entwickler, Maschinenmodelle, Musik und Trailer extern | 15–20 Monate Vollzeit | 15.000–40.000 € |
| C – Duo | Entwickler + 3D-Künstler/in | 12–18 Monate | je nach Beteiligung |

Details und Budget-Stufen: [08_BUDGET.md](08_BUDGET.md). Größte Kostenposten bei Variante B: Maschinenmodelle (10 × 800–2.500 €), Musik
(2.000–8.000 €), Trailer (1.500–5.000 €), Steam-Gebühr (100 $).

## Produktionsphasen

| Phase | Inhalt | Ergebnis |
|---|---|---|
| Vorproduktion | Technik-Prototypen (GPU-Steine, Gelände, Stil-Shader), Art Direction, Pipeline | „Grauer Kasten“ + Look-Ziele (Zielbilder) |
| Vertical Slice | Hof + Ausschnitt des Berges + 2 Maschinen in finaler Qualität | Präsentierbar für Community, Förderung, Publisher |
| Produktion | Alle Maschinen, Systeme, Inhalte | Alpha (alles drin, noch roh) |
| Beta | Feinschliff, Optimierung, Playtests | Inhaltlich fertig |
| Release | Zertifizierung Steam, Marketing | Early Access oder 1.0 |

## Qualitäts-Tore

Ein Meilenstein gilt erst als fertig, wenn:
- er auf der Zielhardware die Leistungsziele erfüllt,
- jedes neue Asset die Asset-Prüfung bestanden hat,
- ein Playtest ohne Erklärung funktioniert,
- Ton und Effekte für jede neue Interaktion vorhanden sind,
- der Look zur Art Direction passt,
- keine bekannten Fehler der Stufe „Absturz“ oder „Datenverlust“ offen sind.
