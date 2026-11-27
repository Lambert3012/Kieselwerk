# Kieselwerk – Spielbeschreibung

## Kurz gesagt

Kieselwerk ist ein Incremental-Spiel in Ego-Sicht. Du stehst im Hof eines Kieswerks.
Rund um den Hof liegt eine riesige Grube mit 25 Millionen Kieseln. Jeder Kiesel bringt am
Silo 5 Cent. Am Anfang hebst du jeden Kiesel einzeln mit der Hand auf. Mit dem verdienten Geld
kaufst du bessere Werkzeuge, Upgrades für dich selbst und für das Werksgelände und Maschinen:
Greifarme, Bagger und Förderbänder, die den Kies von allein abbauen und zum Silo bringen.
Jede Maschine lässt sich immer weiter verbessern, bis das ganze Werk ohne dich läuft.

Irgendwo im Kies liegt genau ein Diamant. Kein Detektor findet ihn. Man stößt nur darauf,
wenn man die richtige Stelle leer gräbt.

## Grundidee: alles ist freigeschaltet

Es gibt keine Sperren und keine Freischaltungen. Im Baucontainer und im Skilltree ist von der
ersten Minute an alles zu haben, auch der Schaufelradbagger. Im Skilltree baut nur eine
Fähigkeit auf der anderen auf, gesperrt ist kein Zweig. Die einzige Hürde ist der Preis:
Die guten Sachen sind teuer, und jede weitere Stufe kostet mehr als die letzte.
Du entscheidest selbst, worauf du sparst, ob zuerst auf eine bessere Schaufel, auf einen
Greifarm oder lange auf einen Bagger.

## Genre und Stil

- **Ego-Perspektive** wie in typischen Bau- und Simulationsspielen: Du läufst selbst über
  das Gelände, gräbst mit der Schaufel in der Hand und stellst Maschinen von Hand auf.
- **Incremental-Spiel:** kleine Zahlen am Anfang, ständige kleine Verbesserungen, der
  Fortschritt beschleunigt sich, später arbeiten Maschinen auch, während du nicht spielst.
- **Look:** einfache, klare 3D-Formen in Baustellenfarben (Sicherheitsgelb, Sand, Kiesgrau),
  Schatten, Staub, fliegende Steine und ein Münzregen beim Verkaufen.

## Das Gelände

- **Hof** in der Mitte: Silo, Baucontainer (Shop), Sortiertisch, Flutlichtmasten und ein paar
  kleine Haufen mit zusammen 5.000 Kieseln zum Einstieg.
- **Der Kiesberg** gleich daneben: ein Massiv mit drei Gipfeln, gut 200 m breit und über 50 m hoch, zusammen 25 Millionen
  Kiesel. Er ist von Anfang an offen.

### Wie der Berg sich verhält

- Jedes Feld (1 × 1 m) speichert, wie viele Kiesel darin liegen. 600 Kiesel sind 1 m Höhe.
- **Schüttwinkel:** Ist ein Feld mehr als 0,72 m höher als sein Nachbar (etwa 36°), rutscht
  der Überschuss nach unten. So sackt der Berg nach, wenn man unten gräbt, und kleine
  Lawinen gehen ab.
- **Physik nur für lose Steine:** Das Innere ist feste Masse ohne Rechenaufwand. Nur die Steine,
  die gerade frei werden oder abrutschen, bekommen Physik: Sie fallen, prallen ab und rollen
  den Hang hinunter. Bleiben sie liegen, werden sie wieder Teil der Masse. Die Kieselzahl
  bleibt dabei immer exakt.
- Gleichzeitig rollen höchstens 250 (Grafik Niedrig), 550 (Mittel) oder 900 (Hoch) Steine.
- Rieseln und Grollen begleiten jeden Hangrutsch, bei großen Lawinen wackelt die Kamera.
- Funde und der Diamant stecken im Berg und kommen zum Vorschein, wenn ihr Feld leer wird,
  egal ob durch Graben oder Abrutschen.

## Der Skilltree

Alle Upgrades liegen im Skilltree (Taste T oder im Baucontainer): 7 Zweige, 46 Fähigkeiten.
Jeder Zweig ist von Anfang an offen. Eine Fähigkeit wird kaufbar, sobald die darüber
mindestens Stufe 1 hat. „Faktor“ heißt: jede weitere Stufe kostet so viel mal mehr.

### Werkzeug – schneller und mehr graben
| Fähigkeit | Braucht | Stufen | Wirkung pro Stufe | Stufe 1 | Faktor |
|---|---|---|---|---|---|
| Schaufel | – | 7 | Sandschaufel 3, Spaten 6, Schaufel 12, Großschaufel 25, Baggerschaufel 50, Motorschaufel 100, Goldschaufel 200 Kiesel pro Stich | 2,50 € | 15 € / 90 € / 700 € / 6.000 € / 50.000 € / 500.000 € |
| Armkraft | Schaufel | 10 | Graben ca. 18 % schneller | 8 € | ×2,8 |
| Handarbeit | Schaufel | 5 | Selbst gegrabener Kies +20 % wert | 150 € | ×5 |
| Lange Arme | Armkraft | 5 | +1 m Reichweite | 15 € | ×3 |
| Breite Schaufel | Armkraft | 5 | Schaufel +15 % breiter | 200 € | ×4 |
| Glücksgriff | Breite Schaufel | 5 | +5 % Chance auf doppelte Ladung | 1.000 € | ×4,5 |

### Körper – laufen, tragen, sammeln
| Fähigkeit | Braucht | Stufen | Wirkung pro Stufe | Stufe 1 | Faktor |
|---|---|---|---|---|---|
| Behälter | – | 11 | Eimer → Goldbunker, Fassung ×1,9 | 75 ct | ×2,6 |
| Sicherheitsstiefel | – | 6 | Laufen +15 % | 6 € | ×3,2 |
| Kieselmagnet | Behälter | 8 | Zieht Kiesel um dich herum in den Behälter | 300 € | ×4,5 |
| Sprungfedern | Stiefel | 5 | Springen +15 % | 10 € | ×3 |
| Kramtasche | Kieselmagnet | 1 | Kram braucht keinen Platz im Behälter | 150 € | – |
| Ausdauer | Sprungfedern | 5 | Rennen +10 % | 40 € | ×3 |
| Funkgerät | Kramtasche | 1 | Taste Q verkauft von überall | 2.000 € | – |

### Automatik – Technik für jede Maschine
Jede Maschinenart hat eine eigene Technik mit 15 Stufen: +15 % Leistung pro Stufe für alle
Maschinen dieser Art. Stufe 1 kostet das 6-fache des Maschinenpreises, jede weitere ×4,5.

| Technik | Braucht | Stufe 1 |
|---|---|---|
| Greifarm-Technik | – | 24 € |
| Minibagger-Technik | Greifarm-Technik | 1.320 € |
| Saugrohr-Technik | Greifarm-Technik | 180 € |
| Radlader-Technik | Minibagger-Technik | 72.000 € |
| Bagger-Technik | Saugrohr-Technik | 9.600 € |
| Seilbagger-Technik | Radlader-Technik | 4,2 Mio. € |
| Großbagger-Technik | Bagger-Technik | 540.000 € |
| Sprengstellen-Technik | Seilbagger-Technik | 252 Mio. € |
| Schaufelradbagger-Technik | Großbagger-Technik | 33 Mio. € |
| Abbau-Laser-Technik | Schaufelradbagger-Technik | 1,9 Mrd. € |

### Betrieb – Bänder, Abholung, Wartung
| Fähigkeit | Braucht | Stufen | Wirkung pro Stufe | Stufe 1 | Faktor |
|---|---|---|---|---|---|
| Bandmotoren | – | 10 | Bänder +30 % schneller | 12 € | ×2,4 |
| Lkw-Abholung | – | 4 | Maschinen ohne Band: 60 / 70 / 80 / 90 % statt 50 % | 200 € | ×3 |
| Bandsieb | Bandmotoren | 5 | Kies vom Band +10 % wert | 800 € | ×3,5 |
| Wartungstrupp | Lkw-Abholung | 10 | Alle Maschinen +10 % Leistung | 10.000 € | ×4 |
| Lange Ausleger | Wartungstrupp | 5 | Alle Maschinen +10 % Reichweite | 2.500 € | ×4 |
| Nachtschicht | Lange Ausleger | 5 | Offline-Arbeit +2 Std. (bis 14 Std.) | 5.000 € | ×4 |

### Veredelung – jeder Kiesel mehr wert
| Fähigkeit | Braucht | Stufen | Wirkung pro Stufe | Stufe 1 | Faktor |
|---|---|---|---|---|---|
| Sieb | – | 1 | Jeder Kiesel ×2 | 800 € | – |
| Silo-Ausbau | – | 10 | +10 % | 2.000 € | ×3,3 |
| Rüttelanlage | Sieb | 10 | +50 % | 15.000 € | ×3,6 |
| Sortieranlage | Sieb | 1 | Sortiert Kram automatisch | 600 € | – |
| Kieswäsche | Rüttelanlage | 10 | +25 % | 200.000 € | ×3,6 |
| Presse | Kieswäsche | 10 | Steinblöcke, +30 % | 3 Mio. € | ×3,8 |
| Polieren | Presse | 5 | Edelkies, +20 % | 100 Mio. € | ×4,5 |

### Handel – mehr aus jedem Verkauf
| Fähigkeit | Braucht | Stufen | Wirkung pro Stufe | Stufe 1 | Faktor |
|---|---|---|---|---|---|
| Besserer Händler | – | 10 | Grundpreis +25 % | 25 € | ×3,2 |
| Kram-Händler | Händler | 5 | Kram +50 % wert | 60 € | ×3,5 |
| Großkunden | Händler | 5 | Fast voller Behälter (ab 90 %): +5 % | 150 € | ×3,5 |
| Marketing | Kram-Händler | 10 | Alle Preise +10 % | 600.000 € | ×4,5 |
| Festgeld | Großkunden | 5 | 0,05 % Zinsen pro Minute auf die Kasse (max. 10.000 €/min) | 50.000 € | ×5 |

### Entdecker – Funde und der Diamant
| Fähigkeit | Braucht | Stufen | Wirkung | Stufe 1 | Faktor |
|---|---|---|---|---|---|
| Metalldetektor | – | 6 | Spürt Funde, +4 m Reichweite pro Stufe | 30 € | ×3 |
| Schatzsucher | Metalldetektor | 5 | Funde +50 % wert pro Stufe | 300 € | ×3,5 |
| Glitzerjäger | Metalldetektor | 5 | Glitzerkiesel 20 % öfter, Belohnung +25 % | 500 € | ×4 |
| Fund-Drohne | Glitzerjäger | 1 | Sammelt freigelegte Funde von selbst ein | 8.000 € | – |
| Wünschelrute | Schatzsucher | 3 | Richtung zum Diamanten, dann Entfernung auf 25 m, dann auf 5 m | 20.000 € | 200.000 € / 2 Mio. € |

## Typischer Spielverlauf und Tempo

Die Preise sind mit einer Simulation abgestimmt (`tools/balance-sim.js`). Sie spielt einen
Spieler nach, der immer das kauft, was sich am schnellsten lohnt, und misst die Wartezeiten.
Echte Spieler sind langsamer (Laufwege, Bänder bauen), die Zahlen sind also eine Untergrenze.

| Zeit (Simulation) | Was passiert | Einnahmen |
|---|---|---|
| 0–5 Min. | Von Hand, Sandschaufel, Eimer, erster Greifarm | 0,05 → 0,3 €/s |
| ca. 15 Min. | Saugrohre, Händler, Sieb | ca. 1 €/s |
| ca. 30–40 Min. | Minibagger, Rüttelanlage | ca. 6 €/s |
| ca. 1 Std. | erster Bagger, 250.000 € verdient (Prestige möglich) | ca. 800 €/s |
| ca. 1 Std. 10 | Radlader | |
| ca. 1,5 Std. | Großbagger | |
| ca. 2 Std. | Seilbagger | ca. 11.000 €/s |
| ca. 3 Std. | Schaufelradbagger | |
| ca. 3,5 Std. | Grube leer (bei optimalem Spiel) | |
| Folgerunden | Sprengstelle und Abbau-Laser mit Werks-Aktien | |

**Wartezeit bis zum nächsten sinnvollen Kauf** (Simulation):

| Abschnitt | typisch | längste |
|---|---|---|
| erste 10 Min. | 45 s | 1,5 Min. |
| 10–60 Min. | 15 s | 4,5 Min. |
| 1–3 Std. | 10 s | 9 Min. |
| ab 3 Std. | 40 s | 11 Min. |

## Im Baucontainer: die Maschinen

Der Baucontainer verkauft Maschinen und Förderband, öffnet den Skilltree und bietet den
Neustart mit Werks-Aktien an. Jede weitere Maschine derselben Art kostet 25 % mehr.

| # | Maschine | Arbeitsweise | Kiesel/s* | Reichweite | Preis | Grundeinnahme* |
|---|---|---|---|---|---|---|
| 1 | Greifarm | greift einzelne Kiesel | 0,5 | 1,6 m | 4 € | 2,5 ct/s |
| 2 | Saugrohr | saugt laufend kleine Mengen | 1,2 | 2,2 m | 30 € | 6 ct/s |
| 3 | Minibagger | kleiner Bagger, flink | 3 | 3 m | 220 € | 15 ct/s |
| 4 | Bagger | schaufelt 9 Kiesel pro Hub | 6 | 4 m | 1.600 € | 30 ct/s |
| 5 | Radlader | fährt im Kreis und schaufelt | 12 | 9 m | 12.000 € | 60 ct/s |
| 6 | Großbagger | 30 Kiesel pro Hub | 24 | 6 m | 90.000 € | 1,20 €/s |
| 7 | Seilbagger | schwingt Eimer am Seil, großer Radius | 45 | 12 m | 700.000 € | 2,25 €/s |
| 8 | Schaufelradbagger | Dauerbetrieb mit Schaufelrad | 85 | 9 m | 5,5 Mio. € | 4,25 €/s |
| 9 | Sprengstelle | alle 10 s eine Sprengung, 1.600 Kiesel | 160 | 5 m | 42 Mio. € | 8 €/s |
| 10 | Abbau-Laser | schwenkender Laserstrahl | 300 | 14 m | 320 Mio. € | 15 €/s |

\* ohne Technik und ohne Preis-Upgrades, bei 5 ct pro Kiesel über Förderband. Ohne Band
holt ein Lkw den Kies ab, dann gibt es nur 50 % (mit Lkw-Abholung bis 90 %).

**Warum diese Preise:** Jede Stufe der Maschinenliste kostet etwa 7-mal so viel wie die
vorige und schafft etwa doppelt so viel. Neue Maschinen lohnen sich also nicht durch
Menge allein, sondern erst zusammen mit den Preis-Upgrades aus der Veredelung, die den Wert
jedes Kiesels von 5 ct auf mehrere Euro heben. So bleibt die Grube lange voll, und das Geld
wächst trotzdem stetig.

| Förderband | 20 ct pro Meter |
|---|---|

## Prestige: neues Werk gründen

Ab 250.000 € Verdienst im aktuellen Werk kannst du ein neues Werk gründen. Grube, Kasse,
Maschinen, Bänder und Skilltree fangen von vorn an. Dafür bekommst du Werks-Aktien:
Wurzel aus (Verdienst in diesem Werk / 25.000), also 3 Aktien bei 250.000 €, 6 bei 1 Mio. €,
20 bei 10 Mio. €. Jede Aktie gibt dauerhaft +10 % auf alle Preise. Erfolge, Statistik,
Aufträge und Aktien bleiben erhalten.

## Tag und Nacht, Wetter

- **Tageszeit:** Ein Tag dauert 12 Minuten. Die Sonne wandert, abends färbt sich der Himmel
  orange, nachts gibt es Sterne. Vier Flutlichtmasten erhellen den Hof, dazu trägst du nachts
  eine Stirnlampe. Uhr und Tag stehen im HUD.
- **Regen:** Alle 4 bis 11 Minuten zieht ein Schauer von knapp 2 bis 3 Minuten durch. Der Himmel
  wird trüber, es tropft und rauscht. Regen wäscht den Kies: Solange es regnet, ist jeder
  Kiesel 20 % mehr wert.
- Beides lässt sich in den Einstellungen abschalten.

## Startbonus nach dem Prestige

| Werks-Aktien | Start in das neue Werk |
|---|---|
| jede | Startgeld 25 € × Aktien² (z. B. 10 Aktien: 2.500 €) |
| ab 5 | Sandschaufel und Großer Eimer |
| ab 10 | Spaten und Schubkarre |
| ab 15 | drei Greifarme stehen schon |
| ab 25 | das Sieb steht schon |

## Glitzerkiesel

Alle paar Minuten taucht in deiner Nähe ein funkelnder Glitzerkiesel auf und bleibt
25 Sekunden. Wer hinläuft oder ihn ausgräbt, bekommt zufällig:
- **Geldregen:** etwa 90 Sekunden Einkommen plus 2 % der Kasse auf einen Schlag, oder
- **Kiesrausch:** 30 Sekunden lang dreifacher Preis für jeden Kiesel.

Die Fähigkeit Glitzerjäger macht sie häufiger und wertvoller.

## Aufträge

Ein Auftragskasten oben rechts führt durch das Spiel, jeder Auftrag gibt eine Belohnung:
10 Kiesel aufheben, am Silo verkaufen, Sandschaufel, größerer Behälter, erster Greifarm,
erstes Förderband zum Silo, 50 € verdienen, Kram sortieren, Sieb, erster Bagger,
erster Minibagger, erster Bagger, erster Fund, 5 €/s, erster Radlader, 1 Mio. Kiesel,
erster Großbagger, erster Seilbagger, neues Werk, der Diamant (19 Aufträge).

## Erfolge

29 Erfolge mit Steam-artiger Einblendung, zum Beispiel: Der erste Kiesel, Kiesmillionär,
Grube leer, Kiesbaron (1 Mio. €), Kies-Imperium (1 Mrd. €), Goldschaufel, Maschinenpark
(10 Maschinen), Industriegebiet (50), Science-Fiction (Abbau-Laser), Fire in the Hole (Sprengstelle), Komplette Flotte (jede Maschinenart), Fließband (50 m),
Sammler (alle 74 Funde), Die Nadel im Kies (Diamant), Glückspilz (5 Glitzerkiesel),
Allrounder (jeder Skilltree-Zweig), Geldmaschine (100 €/s), Neuanfang (Prestige),
Feierabend? Nie! (1 Stunde gespielt).

## Menüs und Einstellungen

- **Hauptmenü:** Spielen/Weiterspielen, Einstellungen, Erfolge, Statistik, Steuerung, Neues Spiel.
- **Pause:** Esc öffnet das Menü, das Spiel hält an.
- **Einstellungen:** Lautstärke, Maus-Empfindlichkeit, Sichtfeld (60–100°), Grafik
  (Automatisch, Niedrig ohne Schatten, Mittel, Hoch), Maus Y umkehren, Kamerawackeln an/aus,
  Bilder pro Sekunde anzeigen. Wird im Browser gespeichert.
- **Spielstand sichern:** Export als Text und Import, zum Aufheben oder für ein anderes Gerät.
- **Musik:** ruhige Akkordflächen, eigener Lautstärkeregler.
- **Was ist neu:** Änderungsliste im Hauptmenü, Tipps im Pausenmenü.
- **Statistik:** Spielzeit, Kiesel per Hand und per Maschine, über Bänder, Verdienst gesamt
  und im aktuellen Werk, bestes Einkommen, Funde, Glitzerkiesel, Aktien und mehr.

## Oberfläche

| Bereich | Inhalt |
|---|---|
| oben links | Kasse, Einnahmen pro Sekunde, Hinweise (kaufbare Fähigkeiten, Regen, Kiesrausch, Aktien) |
| oben Mitte | Kompassleiste mit Silo, Shop, Sortiertisch, Glitzerkiesel, Diamant |
| oben rechts | aktueller Auftrag, Uhrzeit und Tag |
| unten links | Behälter-Füllstand, Werkzeug, Tastenhinweise |
| unten rechts | Kies in der Grube, verkauft, Diamant, Funde |
| Mitte | Fadenkreuz: gelb über grabbarem Kies, rot über gesperrtem Gelände |

## Komfort

- Oben im HUD steht, wie viele Skilltree-Fähigkeiten gerade kaufbar sind.
- Shift-Klick im Skilltree kauft so viele Stufen, wie das Geld reicht.
- Wer vor einer Maschine steht, sieht ihre Technik-Stufe, Kiesel pro Sekunde und ob sie
  aufs Band liefert oder der Lkw abholt.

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
| Grundpreis pro Kiesel | 5 Cent |
| Kieswäsche | +25 % pro Stufe |
| Marketing | +10 % pro Stufe |
| Handarbeit (nur selbst gegraben) | +20 % pro Stufe |
| Werks-Aktien | +10 % pro Aktie |
| Händler | +25 % pro Stufe |
| Sieb | ×2 |
| Rüttelanlage | +50 % pro Stufe |
| Presse | +30 % pro Stufe |
| Silo-Ausbau | +10 % pro Stufe |
| Lkw-Abholung (ohne Band) | 50 % vom Grundpreis, mit Upgrades bis 90 % |
| Kram | Schrott 15 ct, Glas 5 ct, Muschel 10 ct, Fossilsplitter 1 € |
| Funde | Hof 8 € Grundwert, Grube 2.500 € Grundwert, je nach Fund ×0,4 bis ×1,5 |

Upgrade-Preise steigen mit jeder Stufe um das 1,7- bis 3-fache, so dass es immer ein
nächstes Ziel gibt. Es gibt keine Freischaltungen, nur Preise.

## Steuerung

| Taste | Aktion |
|---|---|
| T | Skilltree |
| Esc | Pause-Menü |
| Gamepad | Sticks laufen und umsehen, RT graben, A springen, X benutzen, Y Skilltree, LB Förderband, RB Funk, B abbrechen, Start Pause |
| W A S D | laufen, Shift rennen |
| Maus | umsehen |
| Linksklick | graben (gedrückt halten) |
| E | Silo, Baucontainer, Sortiertisch, Maschine umsetzen |
| B | Förderband-Modus (Klick baut, Rechtsklick entfernt) |
| Q | Funkverkauf |
| Leertaste | springen |

## Technik

- Eine einzige HTML-Datei (`index.html`) mit three.js r128, ohne Build-Schritt.
- Leistung: Gelände-Teilaktualisierung mit eigenen Normalen, Schatten nur bei Bedarf,
  ferne Maschinen gebündelt, laufender Kieselzähler, Staubwolken-Vorrat.
- Balance-Simulation: `node tools/balance-sim.js` (mit `v` für jeden einzelnen Kauf).
- Gelände als Höhenfeld (201 × 201 Felder à 1 m), die Kieselzahl pro Feld bestimmt die Höhe.
- Spielstand im localStorage des Browsers, Schlüssel `kieselwerk-25m`.
