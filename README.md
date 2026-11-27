# Kieselwerk

Ein Incremental-Spiel in Ego-Sicht: In einem riesigen Kieswerk liegen 15 Millionen Kiesel,
jeder bringt nur ein paar Cent. Am Anfang sammelst du jeden einzeln mit der Hand, später graben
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
| B | Förderband-Modus: Klick baut in Blickrichtung, Rechtsklick entfernt |
| Q | per Funk verkaufen (wenn gekauft) |
| Leertaste | springen |

Auf dem Handy: linke Bildschirmhälfte laufen, rechte umsehen, tippen zum Graben.

**Inhalt**

- 4 Gruben: Hof (4.000 Kiesel), Nordgrube (100.000), Ostgrube (1,4 Mio.), Großtagebau (13,5 Mio.)
- Jeder Kiesel bringt 2 Cent, Anlagen und Händler erhöhen den Preis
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
Siebe, Rüttler und Pressen auf dem Raster bauen. Gleiches Ziel: 15 Millionen Kiesel.
