# Roadmap

Der Plan folgt den Produktionsphasen aus [07_AAA_QUALITAET.md](07_AAA_QUALITAET.md).
Aufwand in Personenmonaten (PM) für Variante A (1 Entwickler Vollzeit + externe Assets).
Mit einem Kernteam (Variante B) verkürzt sich die Dauer etwa um 40 %.

| Phase | Meilenstein | Ziel | Aufwand | Summe |
|---|---|---|---|---|
| Vorproduktion | M0 Projektgrundlage | Projekt, HDRP-Look-Ziel, Technik-Prototypen, Pipeline | 3 PM | 3 |
| Vertical Slice | M1 Vertical Slice (AAA-Qualität) | Hof, Graben, Verkaufen in finaler Qualität | 4 PM | 7 |
| Vertical Slice | M2 Der Kiesberg | Berg, Rutschen, GPU-Steine mit echten Formen | 5 PM | 12 |
| Produktion | M3 Maschinen und Logistik | 10 Maschinen mit Rigs, Bänder | 6 PM | 18 |
| Produktion | M4 Wirtschaft und Fortschritt | Skilltree, Aufträge, Prestige | 3 PM | 21 |
| Produktion | M5 Atmosphäre | Tag/Nacht, Wetter, FMOD-Audio, Musik, VFX | 4 PM | 25 |
| Produktion | M6 UI/UX und Optionen | UI-Design, Optionen, Barrierefreiheit, DE/EN | 3 PM | 28 |
| Beta | M7 Steam-Integration | Steamworks, Erfolge, Cloud, Builds | 1 PM | 29 |
| Beta | M8 Feinschliff und QA | Optimierung, Playtests, Fehler | 4 PM | 33 |
| Release | M9 Release | Store, Trailer, Demo, Launch | 2 PM | 35 |

Etwa 3 Jahre bis zum Release bei Variante A. Die Store-Seite geht nach dem Vertical Slice
(M2) online, wenn es präsentierbare AAA-Bilder gibt.

## M0 – Projektgrundlage
**Ziel:** Ein leeres, aber sauber aufgesetztes Projekt, in dem alle weiteren Arbeiten landen.
- Unity 6 LTS + HDRP, FMOD, Ordnerstruktur, Assembly Definitions
- Art Direction und Target Renders (wie soll das fertige Spiel aussehen)
- Technik-Prototypen: GPU-Steine, Gelände mit Displacement, HDRP-Look
- Git LFS, `.gitignore`, Branch-Regeln, CI-Build (GitHub Actions + GameCI)
- Datenmodell: ScriptableObjects für Maschinen, Fähigkeiten, Schaufeln, Behälter
- Export der Daten nach JSON für die Balance-Simulation
**Abnahme:** Leere Szene baut automatisch auf CI, Daten lassen sich exportieren.

## M1 – Vertical Slice (AAA-Qualität)
**Ziel:** Die ersten 10 Minuten des Spiels in finaler AAA-Qualität: Bild, Ton, Gefühl.
- Ego-Controller mit gutem Bewegungsgefühl
- Hof mit Silo, Baucontainer, Sortiertisch in finaler Qualität
- Kleines Höhenfeld mit Kieshaufen, Graben per Hand, Eimer, Verkaufen am Silo
- Grund-HUD (Kasse, Behälter), Verkaufs-Effekte, Sound
- Speichern/Laden
**Abnahme:** Testspieler versteht ohne Erklärung, was zu tun ist; Verkauf fühlt sich gut an.

## M2 – Der Kiesberg
**Ziel:** Der Berg als Hauptfigur.
- Höhenfeld in Chunks mit LOD, Gelände-Shader
- Rutsch-Simulation als Burst-Job
- GPU-Physik für lose Steine mit Stein-zu-Stein-Kollision, Einschlafen, Rückführung
- Funde und Diamant
- Lawinen-Audio, Kamerawackeln
**Abnahme:** 25 Mio. Kiesel, stabil beim Start, Lawinen mit 300.000 gescannten Steinen bei
60 FPS auf Zielhardware (RTX 3060, 1440p, Upscaling Qualität).

## M3 – Maschinen und Logistik
**Ziel:** Vom Handwerk zur Fabrik.
- Platzierungssystem (Vorschau, Pfeil, Umsetzen)
- 10 Maschinen mit Modellen und Animationen
- Förderbänder (Bauen, Kurven, Ladungen), Silo-Ring, Lkw-Abholung
- Gebündelte Simulation ferner Maschinen, Offline-Fortschritt
**Abnahme:** 200 Maschinen und 2.000 m Band bei 60 FPS; Offline-Ergebnis stimmt mit der
Online-Leistung überein.

## M4 – Wirtschaft und Fortschritt
**Ziel:** Langzeitmotivation.
- Skilltree (7 Zweige, 46+ Fähigkeiten) mit eigener Ansicht
- Veredelung, Händler, Sortieren und Kram
- Lieferaufträge, Glitzerkiesel, Kiesrausch
- Prestige mit Werks-Aktien und Startbonus, wechselnde Werke
- Erfolge und Statistik
- Balance gegen die Simulation geprüft
**Abnahme:** Simulation und echtes Spiel liegen beim Tempo höchstens 20 % auseinander.

## M5 – Atmosphäre
- Tag-und-Nacht, Sterne, Flutlicht, Maschinenlichter
- Regen (mit Preisbonus), nasser Kies im Shader
- Sound-Design: Graben, Rutschen, Maschinen, Münzen; Musik
- Partikel: Staub, Funken, Sprengungen, Laser
**Abnahme:** Blind-Test: Spieler beschreiben die Stimmung als „gemütlich“ und „befriedigend“.

## M6 – UI/UX und Optionen
- HUD, Kompass, Auftragsanzeige, Hinweise
- Hauptmenü, Pause, Einstellungen (Grafik, Ton, Steuerung, Barrierefreiheit)
- Gamepad überall, Steam-Deck-Layout
- Lokalisierung DE/EN
- Geführter Einstieg (Aufträge als Tutorial)
**Abnahme:** Komplett mit Gamepad spielbar, alle Texte in beiden Sprachen.

## M7 – Steam-Integration
- Steamworks.NET, App-ID, Erfolge, Statistiken, Cloud-Speicher, Rich Presence
- Build-Pipeline mit Depots (Windows, Linux), Beta-Zweige
**Abnahme:** Erfolge und Cloud funktionieren in einem Steam-Testbuild.

## M8 – Feinschliff und QA
- Balance-Durchläufe, Playtests (geschlossen, dann offen über Steam Playtest)
- Leistungsoptimierung auf Zielhardware und Steam Deck
- Fehlerbehebung, Absturzberichte
**Abnahme:** Keine bekannten Absturzfehler, Zielwerte aus 00_UEBERSICHT erreicht.

## M9 – Early-Access-Release
- Store-Seite final, Trailer, Screenshots, Pressemappe
- Demo für das Steam Next Fest
- Launch, Patch-Plan für die ersten Wochen
