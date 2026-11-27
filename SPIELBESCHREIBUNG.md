# Kieselwerk – Spielbeschreibung

## Kurz gesagt

Kieselwerk ist ein Incremental-Spiel in Ego-Sicht. Du stehst in einem riesigen Kieswerk,
in dessen Gruben 15 Millionen Kiesel liegen. Jeder Kiesel bringt am Silo nur ein paar Cent.
Am Anfang hebst du jeden Kiesel einzeln mit der Hand auf. Mit dem verdienten Geld kaufst du
bessere Werkzeuge, Upgrades für dich selbst und für das Werksgelände und schließlich Maschinen:
Greifarme, Bagger und Förderbänder, die den Kies von allein abbauen und zum Silo bringen.
Jede Maschine lässt sich immer weiter verbessern, bis das ganze Werk ohne dich läuft.

Irgendwo im Kies liegt genau ein Diamant. Kein Detektor findet ihn. Man stößt nur darauf,
wenn man die richtige Stelle leer gräbt.

## Genre und Stil

- **Ego-Perspektive** wie in typischen Bau- und Simulationsspielen: Du läufst selbst über
  das Gelände, gräbst mit der Schaufel in der Hand und stellst Maschinen von Hand auf.
- **Incremental-Spiel:** kleine Zahlen am Anfang, ständige kleine Verbesserungen, der
  Fortschritt beschleunigt sich, später arbeiten Maschinen auch, während du nicht spielst.
- **Look:** einfache, klare 3D-Formen in Baustellenfarben (Sicherheitsgelb, Sand, Kiesgrau),
  Schatten, Staub, fliegende Steine und ein Münzregen beim Verkaufen.

## Der Spielablauf in Phasen

### 1. Von Hand (die ersten Minuten)
- Du hast nur deine Hände und einen Eimer für 10 Kiesel.
- Ein Klick hebt genau einen Kiesel auf. Ein voller Eimer bringt am Silo 20 Cent.
- Erstes Ziel: die Sandschaufel für 1 € und ein größerer Behälter.

### 2. Bessere Werkzeuge (Hof)
- Schaufeln greifen mehr Kiesel pro Stich: Sandschaufel 3, Spaten 8, Schaufel 20, Großschaufel 60,
  Baggerschaufel 200, Motorschaufel 800, Goldschaufel 3.000.
- Behälter wachsen vom Eimer über Schubkarre, Kipplore und Container bis zum Goldbunker.
- Upgrades für dich selbst: Armkraft (schneller graben), Lange Arme (mehr Reichweite),
  Sicherheitsstiefel (schneller laufen), Sprungfedern (höher springen).

### 3. Erste Automatik (ab 100 verkauften Kieseln)
- **Greifarm** für 2,50 €: steht am Kieshaufen und greift Kiesel um sich herum.
- **Förderband** für 20 Cent pro Meter: bringt den Kies der Maschinen zum Silo.
- Ohne Band holt ein Lkw den Kies ab, dann gibt es nur die Hälfte des Preises.
- Mit Band zum Silo gibt es den vollen Preis inklusive aller Anlagen.

### 4. Ausbau des Werks
- **Kieselmagnet** (ab 500): zieht Kiesel um dich herum von selbst in den Behälter.
- **Bagger** (ab 1.000): gräbt in 4 m Umkreis.
- **Werksgelände:** Besserer Händler, Sieb (×2), Sortieranlage, Silo-Ausbau, Rüttelanlage,
  Presse, Lkw-Abholung, Bandmotoren. Jede Stufe macht jeden Kiesel etwas wertvoller.
- **Neue Gruben:** Nordgrube (100.000 Kiesel, 50 €), Ostgrube (1,4 Mio., 2.500 €),
  Großtagebau (13,5 Mio., 60.000 €).

### 5. Großindustrie
- **Großbagger** (ab 100.000) und **Schaufelradbagger** (ab 2 Mio.).
- **Technik-Stufen:** Jede Maschinenart lässt sich endlos verbessern. Jede Stufe macht alle
  Maschinen dieser Art 20 % schneller und lässt sie 50 % mehr greifen.
- Maschinen arbeiten auch, während das Spiel geschlossen ist (bis zu 4 Stunden).
  Beim Zurückkommen zeigt das Spiel, was sie verdient haben.

### 6. Endziel
- Alle 15 Millionen Kiesel aus dem Werk schaffen.
- Den einen Diamanten finden (50.000 € Finderlohn).
- Alle 74 seltenen Funde einsammeln (Goldnugget, Ammonit, Bergkristall, Römermünze, Meteorit und mehr).

## Nebensysteme

- **Kram sortieren:** Beim Graben landen Schrott, Glas, Muscheln und selten Fossilsplitter im Behälter.
  Sie nehmen Platz weg. Am Sortiertisch trennst du sie und verkaufst sie extra.
  Die Sortieranlage übernimmt das später automatisch.
- **Metalldetektor:** piept schneller, je näher ein versteckter Fund ist.
- **Funkgerät:** verkauft den Behälter von überall (Taste Q).
- **Maschinen umsetzen:** Neben einer Maschine E drücken, dann kostenlos woanders aufstellen.
  Ein rotes Schild zeigt, wenn eine Maschine nichts mehr in Reichweite hat.

## Wirtschaft

| Größe | Wert |
|---|---|
| Grundpreis pro Kiesel | 2 Cent |
| Händler | +25 % pro Stufe |
| Sieb | ×2 |
| Rüttelanlage | +50 % pro Stufe |
| Presse | +30 % pro Stufe |
| Silo-Ausbau | +10 % pro Stufe |
| Lkw-Abholung (ohne Band) | 50 % vom Grundpreis, mit Upgrades bis 90 % |
| Kram | Schrott 15 ct, Glas 5 ct, Muschel 10 ct, Fossilsplitter 1 € |

Upgrade-Preise steigen mit jeder Stufe um das 1,7- bis 3-fache, so dass es immer ein
nächstes Ziel gibt.

## Steuerung

| Taste | Aktion |
|---|---|
| W A S D | laufen, Shift rennen |
| Maus | umsehen |
| Linksklick | graben (gedrückt halten) |
| E | Silo, Baucontainer, Sortiertisch, Maschine umsetzen |
| B | Förderband-Modus (Klick baut, Rechtsklick entfernt) |
| Q | Funkverkauf |
| Leertaste | springen |

## Technik

- Eine einzige HTML-Datei (`index.html`) mit three.js r128, ohne Build-Schritt.
- Gelände als Höhenfeld (161 × 161 Felder), die Kieselzahl pro Feld bestimmt die Höhe.
- Spielstand im localStorage des Browsers, Schlüssel `kieselwerk-inc`.
