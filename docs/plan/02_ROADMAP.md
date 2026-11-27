# Roadmap

> **Ohne Kosten:** Alle Meilensteine bleiben, Release kostenlos auf itch.io, Steam fertig vorbereitet. Qualität bleibt gleich:
> Modelle, Musik und Effekte entstehen selbst oder aus CC0-Quellen, dadurch eher 24–28 Monate. Ohne Termindruck. Siehe [09_ENTSCHEIDUNGEN.md](09_ENTSCHEIDUNGEN.md).

Der Plan folgt den Produktionsphasen aus [07_QUALITAET.md](07_QUALITAET.md).
Aufwand in Personenmonaten (PM) für Variante B (1 Entwickler Vollzeit, einzelne Assets,
Musik und Trailer extern). Bei Teilzeit (~15 Std./Woche) etwa die doppelte Dauer.

| Phase | Meilenstein | Ziel | Aufwand | Summe |
|---|---|---|---|---|
| Vorproduktion | M0 Projektgrundlage | Projekt, Art Direction, Technik-Prototypen, Pipeline | 2 PM | 2 |
| Vertical Slice | M1 Vertical Slice | Hof, Graben, Verkaufen in finaler Qualität | 2,5 PM | 4,5 |
| Vertical Slice | M2 Der Kiesberg | Berg, Rutschen, GPU-Steine | 3 PM | 7,5 |
| Produktion | M3 Maschinen und Logistik | 10 Maschinen mit Rigs, Bänder | 3,5 PM | 11 |
| Produktion | M4 Wirtschaft und Fortschritt | Skilltree, Aufträge, Prestige | 2 PM | 13 |
| Produktion | M5 Atmosphäre | Tag/Nacht, Wetter, Audio, Musik, Effekte | 2 PM | 15 |
| Produktion | M6 UI/UX und Optionen | UI-Design, Optionen, Gamepad, DE/EN | 2 PM | 17 |
| Beta | M7 Steam-Integration | Steamworks, Erfolge, Cloud, Builds | 0,5 PM | 17,5 |
| Beta | M8 Feinschliff und QA | Optimierung, Playtests, Fehler | 2 PM | 19,5 |
| Release | M9 Release | Store, Trailer, Demo, Launch | 1,5 PM | 21 |

Etwa 21 Monate Vollzeit bis zum Release (Early Access). Die Store-Seite geht nach dem
Vertical Slice (M2) online.

## M0 – Projektgrundlage
**Ziel:** Ein leeres, aber sauber aufgesetztes Projekt, in dem alle weiteren Arbeiten landen.
- Unity 6 LTS + URP, FMOD, Ordnerstruktur, Assembly Definitions
- Art Direction „gemütliche Baustelle“ und Target Renders
- Technik-Prototypen: GPU-Steine, Stil-Shader, Gelände mit Kiesel-Detailschicht
- Git LFS, `.gitignore`, Branch-Regeln, CI-Build (GitHub Actions + GameCI)
- Datenmodell: ScriptableObjects für Maschinen, Fähigkeiten, Schaufeln, Behälter
- Export der Daten nach JSON für die Balance-Simulation
**Abnahme:** Leere Szene baut automatisch auf CI, Daten lassen sich exportieren.

## M1 – Vertical Slice
**Ziel:** Die ersten 10 Minuten des Spiels in finaler Qualität: Bild, Ton, Gefühl.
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
**Abnahme:** 25 Mio. Kiesel, stabil beim Start, Lawinen mit 60.000 Steinen bei 60 FPS
auf GTX 1060 und 30.000 Steinen bei 40 FPS auf dem Steam Deck.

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
