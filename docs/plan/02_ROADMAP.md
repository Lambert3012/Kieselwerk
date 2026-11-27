# Roadmap

Aufwand in Personenwochen (PW) bei ~15 Std./Woche. Jede Phase endet mit einem spielbaren
Build und einer kurzen Abnahme.

| Meilenstein | Ziel | Aufwand | Summe |
|---|---|---|---|
| M0 Projektgrundlage | Unity-Projekt, Struktur, CI, Daten-Pipeline | 2 PW | 2 |
| M1 Spielbarer Kern | Graben, Eimer, Silo, Verkaufen, HUD, Speichern | 4 PW | 6 |
| M2 Der Kiesberg | Höhenfeld-Chunks, Rutschen, GPU-Steine, Funde | 6 PW | 12 |
| M3 Maschinen und Logistik | 10 Maschinen, Bänder, Lkw, Offline | 6 PW | 18 |
| M4 Wirtschaft und Fortschritt | Skilltree, Aufträge, Prestige, Erfolge | 5 PW | 23 |
| M5 Atmosphäre | Tag/Nacht, Wetter, Audio, Musik, Effekte | 4 PW | 27 |
| M6 UI/UX und Optionen | Menüs, Einstellungen, Gamepad, DE/EN, Tutorial | 4 PW | 31 |
| M7 Steam-Integration | Steamworks, Erfolge, Cloud, Builds | 2 PW | 33 |
| M8 Feinschliff und QA | Balance, Leistung, Playtests, Fehler | 5 PW | 38 |
| M9 Early-Access-Release | Store, Trailer, Demo, Launch | 3 PW | 41 |

Grob 9–10 Monate bis Early Access bei Teilzeit. Store-Seite sollte spätestens nach M3
online gehen, damit Wunschlisten gesammelt werden.

## M0 – Projektgrundlage
**Ziel:** Ein leeres, aber sauber aufgesetztes Projekt, in dem alle weiteren Arbeiten landen.
- Unity 6 LTS + URP, Ordnerstruktur, Assembly Definitions
- Git LFS, `.gitignore`, Branch-Regeln, CI-Build (GitHub Actions + GameCI)
- Datenmodell: ScriptableObjects für Maschinen, Fähigkeiten, Schaufeln, Behälter
- Export der Daten nach JSON für die Balance-Simulation
**Abnahme:** Leere Szene baut automatisch auf CI, Daten lassen sich exportieren.

## M1 – Spielbarer Kern (Vertical Slice)
**Ziel:** Die ersten 10 Minuten des Spiels fühlen sich fertig an.
- Ego-Controller mit gutem Bewegungsgefühl
- Hof mit Silo, Baucontainer, Sortiertisch (Platzhalter-Modelle)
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
**Abnahme:** 25 Mio. Kiesel, stabil beim Start, Lawinen mit 30.000 Steinen bei 60 FPS
auf Zielhardware.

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
