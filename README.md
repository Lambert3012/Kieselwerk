# Kieselwerk

Ein Incremental-Spiel in Ego-Sicht: Neben dem Hof eines Kieswerks ragt ein Berg aus
25 Millionen Kieseln auf, jeder bringt 5 Cent. Alles ist von Anfang an kaufbar, nur eben teuer. Am Anfang sammelst du jeden einzeln mit der Hand, später graben
Greifarme, Bagger und Förderbänder für dich und werden mit jeder Technik-Stufe stärker.
Irgendwo im Kies liegt ein einziger Diamant.

Die ausführliche Beschreibung mit allen Phasen, Preisen und Systemen steht in
[SPIELBESCHREIBUNG.md](SPIELBESCHREIBUNG.md).

## Dateien

| Datei | Inhalt |
|---|---|
| `index.html` | 3D-Version in Ego-Sicht (three.js r128, ohne Build direkt im Browser) |
| `kieswerk-2d.html` | früher 2D-Prototyp von oben (noch mit Euro-Preisen statt Cent) |
| `SPIELBESCHREIBUNG.md` | ausführliche Beschreibung des Spiels |
| `CHANGELOG.md` | Änderungen pro Version |
| `docs/plan/` | Projektplan für die Unity- und Steam-Fassung: hochwertiges Indie-Spiel (Vision, Art Direction, Architektur, Roadmap, Steam, Risiken) |
| `tools/balance-sim.js` | Wirtschafts-Simulation zum Abstimmen der Preise (`node tools/balance-sim.js`) |
| `tools/` | Weitere Werkzeuge: Berg-Messung, Screenshots, GitHub-Skripte (siehe `tools/README.md`) |
| `docs/screenshots/` | Bilder des aktuellen Stands |
| `archive/` | Ältere Zwischenstände des Prototyps und der Balance-Simulation |

Beide Dateien laufen für sich allein. Die 3D-Version lädt three.js beim Start von cdnjs,
braucht also eine Internetverbindung. Der Spielstand wird im Browser (localStorage) gespeichert.

## 3D-Version

**Steuerung**

| Taste | Aktion |
|---|---|
| W A S D | laufen, mit Shift rennen |
| Maus | umsehen |
| Linksklick | graben (gedrückt halten) |
| E | am Silo verkaufen, Baucontainer öffnen, Kram sortieren, Bagger umsetzen |
| T | Skilltree öffnen |
| Esc | Pause-Menü |
| B | Förderband-Modus: Klick baut in Blickrichtung, Rechtsklick entfernt |
| Q | per Funk verkaufen (wenn gekauft) |
| Leertaste | springen |

Auf dem Handy: linke Bildschirmhälfte laufen, rechte umsehen, tippen zum Graben.

**Inhalt**

- Hof mit 5.000 Kieseln und ein riesiges Kiesberg-Massiv (drei Gipfel, über 50 m hoch, gut 200 m breit) aus 25 Mio. Kieseln mit Hang-Physik:
  Kies rutscht nach, nur die losgelösten Steine rollen mit echter Physik
- Jeder Kiesel bringt 5 Cent, Anlagen und Händler erhöhen den Preis
- Keine Freischaltungen: alles ist sofort kaufbar, die Preise steigen mit jeder Stufe
- Skilltree mit 46 Fähigkeiten in 7 Zweigen (Werkzeug, Körper, Automatik, Betrieb, Veredelung, Handel, Entdecker)
- 10 Maschinen: Greifarm, Saugrohr, Minibagger, Bagger, Radlader, Großbagger, Seilbagger,
  Schaufelradbagger, Sprengstelle, Abbau-Laser
- Preise mit einer Simulation abgestimmt (`tools/balance-sim.js`), Tempo siehe Spielbeschreibung
- Hauptmenü, Pause (Esc), Einstellungen (Lautstärke, Maus, Sichtfeld, Grafik), Statistik
- Tag-und-Nacht-Wechsel, Regenschauer (+20 % Preis), Gamepad-Steuerung
- Musik, Spielstand-Export und -Import, Kaufhinweis, Shift-Mehrfachkauf im Skilltree, Maschinen-Infos
- 29 Erfolge, 19 Aufträge zum Einstieg, Glitzerkiesel-Ereignisse mit Geldregen oder Kiesrausch
- Prestige: neues Werk gründen, Werks-Aktien geben dauerhaft +10 % pro Aktie
- 8 Schaufeln von den Händen bis zur Goldschaufel, 12 Behälter vom Eimer bis zum Goldbunker
- Upgrades für dich: Armkraft, Lange Arme, Stiefel, Sprungfedern, Kieselmagnet, Detektor, Funkgerät
- Greifarm, Bagger, Großbagger, Schaufelradbagger: graben selbst, Lkw-Abholung für 50 %,
  über ein Förderband zum Silo für den vollen Preis; Technik-Stufen machen jede Maschinenart stärker
- Maschinen arbeiten bis zu 4 Stunden weiter, während das Spiel geschlossen ist
- Förderbänder mit automatischen Kurven, Ring am Silo als Abladestelle
- Sieb, Rüttelanlage, Presse und Händler erhöhen den Preis pro Kiesel
- Kram (Schrott, Glas, Muscheln, Fossilsplitter) am Sortiertisch trennen, später Sortieranlage
- 74 versteckte Funde mit Metalldetektor, dazu der eine Diamant, den kein Detektor findet
- Effekte: Schatten, Himmel, Staub, fliegende Steine, Münzregen beim Verkaufen,
  hochzählende Kasse, Geräusche über die Web Audio API
- Passt sich langsamen Geräten an (geringere Auflösung, notfalls ohne Schatten)

## 2D-Version

Karte von oben mit Zoom. Kiesel per Klick sammeln, dann Förderbänder, Greifarme, Bagger,
Siebe, Rüttler und Pressen auf dem Raster bauen. Der Prototyp hat noch 15 Millionen Kiesel und Freischaltungen.
