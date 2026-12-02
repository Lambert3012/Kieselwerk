# Was das Spiel geiler macht (Ideen-Runde 2026-12-02, zweite Fassung)

Die erste Fassung (Tests, Barrierefreiheit, Steam-Pflichten) hat dem Nutzer nicht gefallen. Hier geht es nur um eine
Frage: **Was macht mehr Spaß, fühlt sich besser an, bleibt hängen?** Pflichtarbeit kommt später.

**Gestrichen (Nutzer, 02.12.):** Der Greifarm sortiert nicht. Die Sortier-Leiter ist Leseband → Sortieranlage.

**Umgesetzt am 02.12.** (in Unity noch ungetestet, Prüfliste im WORKLOG, Punkte 9–14):
- Lose Einzelsteine (`StoneSlots` + loses Steinbett): genau der gegriffene Stein verschwindet, darunter liegt die nächste Lage.
- 10 neue Kiesel mit eigenen Texturen (`docs/art/kiesel/`), im losen Bett als normaler Kies (7 Sorten gemischt) und als seltene Sorten.
- Seltene Sorten liegen sichtbar im Berg (Quarz, Achat, Ammonit), Fadenkreuz zeigt Name und Wert.
- Spielautomat „Steinreich“ um echtes Spielgeld, mit Walzen-Animationen, Spannungsmoment, Münzfontäne, Bannern und Klängen.
- Belohnungs-Klänge im ganzen Spiel (Tastatur-„Thock“, **Pick-Rhythmus/Kette** aus Punkt 1 ist damit erledigt), Kasse, Pop.
- Animationen: Squash & Stretch bei eigenen Handlungen, Konfetti bei großen Momenten, Ketten-Anzeige.

---

## 1. Graben fühlt sich an wie Schatzsuche

| Idee | Warum es geil ist |
|---|---|
| **Jede Sorte klingt anders** | Granit klackt hell, Basalt dumpf, Schiefer klirrt wie Porzellan, Feuerstein knackt glasig. Man hört blind, was man gerade gegriffen hat. Passt genau zu den 10 neuen Kieseln. |
| **Pick-Rhythmus (Kette)** | Wer schnell hintereinander Steine greift, baut eine Kette auf. Jeder Stein spielt einen Ton höher auf einer Tonleiter, bei 25 glänzt der Eimer golden und gibt einen kleinen Bonus. Aus „klick klick klick“ wird ein Groove. |
| **Stein in der Hand ansehen** | F halten: Der Stein kommt nah an die Kamera, man dreht ihn mit der Maus. Name, Sorte und Wert stehen auf einem kleinen Etikett. Bei Achat und Ammonit ein Moment zum Staunen. |
| **Steine aufschlagen** | Mit dem Hammer auf einen Kiesel: Er bricht in zwei Hälften auf. Meist ist er innen grau, manchmal steckt eine Kristall-Druse, eine Goldader oder ein Fossil darin. Ein Überraschungsei ohne Echtgeld. |
| **Kieselbuch (Sammelalbum)** | Jede Sorte hat eine Seite mit Render, Fundtiefe und Datum. Seltene Varianten haben eigene Seiten: Achat mit Druse, gebänderter Jaspis, versteinerter Seeigel. Vollständige Seiten schalten etwas frei. Sammeltrieb pur. |
| **UV-Lampe bei Nacht** | Manche Steine leuchten unter UV grün, orange oder blau (Calcit, Fluorit, Willemit, so ist es auch in echt). Nachts mit der Lampe über den Berg zu gehen, wird zum Leuchtpunkte-Suchen. |

## 2. Große Momente

| Idee | Warum es geil ist |
|---|---|
| **Kontrollierter Steinrutsch** | Eine Wand untergraben, bis ein Überhang knackt und rieselt. Ein Schlag mit dem Hammer, dann rollen hunderte einzelne Steine den Hang hinunter und klackern. Unten liegen sie lose und warten aufs Aufheben. Das passt genau zu den losen Steinen. |
| **Sprengung** | Bohrloch setzen, Absperrband, dreimal Hupe, Countdown im Funkgerät, RUMMS: ein Steinregen, Staubwolke, Kamera wackelt. Höhepunkt für Kernfels und Werks-Ende, höchstens ein paar Mal pro Werk. |
| **Steinwasserfall ins Silo** | Im späten Spiel stürzt am Bandkopf ein dichter Strom echter Steine ins Silo. Klappe auf, und man steht darunter. Die Zahlen werden sichtbar groß. |
| **Rekordtag** | Neuer Tagesrekord: Silo-Hupe, Konfetti aus Kies, die LED-Tafel blinkt, die Fahrer jubeln im Funk. |

## 3. Spielzeug im Hof

| Idee | Warum es geil ist |
|---|---|
| **Steine werfen** (endlich bauen, steht seit 30.11. im Plan) | Rechtsklick wirft den gegriffenen Stein im Bogen. Treffer in Trichter, Band oder Silo-Klappe zählen als „Korbwurf“ mit Klang und Combo. Daneben rollt der Stein zurück, nichts geht verloren. |
| **Krähe klaut Glänzendes** | Eine Krähe landet auf dem Band und schnappt sich einen Achat. Man verscheucht sie mit einem Wurf. Trifft man sie (sanft), lässt sie den Stein fallen. Bringt Leben und ein Ziel zum Werfen. |
| **Werkshund apportiert** | Wirf einen Stein, der Hund bringt ihn zurück, manchmal mit einem Fund statt des Steins. Man kann ihn streicheln. |
| **Radlader mit losen Steinen** | Die Schaufel ist mit echten Steinen gefüllt. In scharfen Kurven oder über Bodenwellen fallen welche heraus. Fahren wird damit eine Fertigkeit, und es sieht großartig aus. |
| **Steinmännchen bauen** | Steine aufeinanderstapeln (Physik). Hohe Türme bleiben stehen und zählen als Erfolg. Fürs Werk nutzlos, aber jeder probiert es. |
| **Kieselflitschen am Baggersee** | Nach dem Finale: flache Steine (Schiefer!) übers Wasser springen lassen, Rekord zählen. |

## 4. Das Werk wächst sichtbar mit

| Idee | Warum es geil ist |
|---|---|
| **Hof-Stufen** | Am Anfang gibt es Bauzaun, Schubkarre und Matsch. Später kommen Schotterwege, dann Asphalt, Hallen, Fahnenmasten und Lichterketten im Winter. Man sieht dem Hof an, wie weit man ist. |
| **Lkw-Schlange am Silo** | Je mehr Umsatz, desto mehr Kunden-Lkw stehen an, hupen und fahren beladen weg. Fortschritt ohne Zahl. |
| **Funkverkehr wird voller** | Früh ist es still, später reden Fahrer miteinander, machen Witze und melden Funde. Das Werk klingt lebendig. |
| **Musik zieht an** | Die Musik wird dichter, je mehr gleichzeitig läuft (Bänder, Maschinen, Kette). Bei der Sprengung kommt der volle Einsatz. |

## 5. Stimmung

| Idee | Warum es geil ist |
|---|---|
| **Nasse Steine nach Regen** | Echte Kiesel sehen nass viel farbiger aus. Regen lässt alles satt glänzen, Achate leuchten. Seltene Steine fallen dann leichter auf (keine Gratis-Wäsche). |
| **Goldene Stunde** | Abends tief stehende Sonne, lange Schatten über dem Kiesberg, Staub glitzert im Gegenlicht. Gut für Fotomodus und Trailer. |
| **Fotomodus** | Freie Kamera, Zeit anhalten. Spieler teilen ihre Werke. |

---

## Meine Top 5 (größter Spaßgewinn für den Aufwand)

1. **Steine werfen**: das fehlende Kern-Verb. Krähe, Hund und Korbwurf hängen daran.
2. **Kontrollierter Steinrutsch**: der beste Moment für lose Steine, und Physik-Steine gibt es schon.
3. **Jede Sorte klingt anders** (Pick-Rhythmus ist erledigt): macht die Grundschleife (Steine aufheben) besser, und die ist 80 % der Spielzeit.
4. **Kieselbuch + Steine aufschlagen**: Sammeln und Überraschung, mit den 10 neuen Kieseln als Startinhalt.
5. **Radlader mit losen Steinen**: Fahren wird eine Fertigkeit statt nur Transport.
