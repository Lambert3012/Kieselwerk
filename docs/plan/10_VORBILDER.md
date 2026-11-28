# Vorbilder und Qualitätsmaßstab

Kieselwerk soll sich so hochwertig anfühlen wie bekannte, erfolgreiche Spiele ähnlicher Art.
Von ihnen übernehmen wir **Qualitätsmaßstäbe und bewährte Spielgefühle**, aber keine Namen,
Figuren, Grafiken, Musik, Level oder Oberflächen. Kieselwerk bleibt eigenständig: Kieswerk,
Kiesberg, Maschinen, Kiesel-Wirtschaft.

## Vergleichsspiele

| Spiel | Was es besonders gut macht | Was Kieselwerk daraus lernt |
|---|---|---|
| **Moon Sweepers** (2026, Koop-Putzspiel: den ganzen Mond reinigen, Start mit der Zahnbürste) | Absurd großes Ziel, winziges Start-Werkzeug, sichtbarer Fortschritt, Koop | Der 25-Mio.-Kiesberg als absurd großes Ziel; Start mit bloßen Händen; ständig sichtbarer Fortschritt in Prozent; Koop als spätere Ausbaustufe |
| **PowerWash Simulator** | Extrem befriedigendes Feedback, Zonen-Fortschritt, Ruhe | Jeder Stich ins Kies sichtbar und hörbar; Abschnitte des Bergs mit eigenem Fortschritt und kleinem „Fertig“-Moment |
| **Needle in a Haystack**-artige Ego-Incrementals | Ego-Sicht, Haufen per Hand abtragen, Upgrades | Kern-Schleife: graben → verkaufen → verbessern |
| **Hydroneer** | Graben, Waschen, Verkaufen mit greifbaren Geräten | Maschinen stehen physisch in der Welt und sind anfassbar |
| **Satisfactory** | Fabrikaufbau in Ego-Sicht, Förderbänder | Bänder lesbar und schön; Fabrik wächst sichtbar |
| **Lawn Mowing Simulator / House Flipper** | Entspannte Arbeit mit klarem Ergebnis | Entspannter Ton, keine Hektik, kein Scheitern |
| **Cookie Clicker / Idle-Klassiker** | Zahlen-Rausch, Prestige, Offline-Fortschritt | Abgestimmte Wirtschaft, Werks-Aktien, Offline-Ertrag |

## Messbare Ziele für „gleiche Qualität“

| Bereich | Ziel |
|---|---|
| Spielgefühl | Jede Aktion (graben, werfen, verkaufen, kaufen) hat Bild-, Ton- und Zahlen-Feedback innerhalb von 100 ms |
| Fortschritt | Nie länger als 3–5 Minuten ohne neues kaufbares Ziel (Balance-Simulation prüft das) |
| Erste Minuten | Ein Testspieler versteht ohne Text in unter 60 Sekunden, was zu tun ist |
| Bild | Einheitlicher Stil laut [07_QUALITAET.md](07_QUALITAET.md); jede Szene besteht den Vergleich mit Screenshots der Vorbilder in Licht, Farbe und Detailtiefe |
| Leistung | 60 FPS auf GTX-1060-Klasse, 40 FPS im Steam-Deck-Profil, Ladezeit unter 10 s |
| Stabilität | Keine Abstürze in 10 Stunden Testspiel; Spielstände gehen nie verloren |
| Store-Auftritt | Kapselbild, Screenshots, Trailer auf Niveau der Vorbilder (vor der Veröffentlichung nebeneinanderlegen) |
| Bewertungen | Ziel: Testspieler bewerten Spaß und Optik mit mindestens 8 von 10 |

## Maßstab des Berges

Der Berg muss sofort zeigen, dass er aus 25 Millionen Kieseln besteht: riesig, bedrohlich,
fast unmöglich. Zielwerte (im Browser-Prototyp ab Version 1.5 umgesetzt):

| Wert | Ziel |
|---|---|
| Form | Massiv aus Hauptgipfel und zwei Schultern, keine glatte Kegelform |
| Höhe | 50–55 m (Hauptgipfel), etwa 18-mal so hoch wie der Spieler, 4-mal so hoch wie das Silo |
| Breite | gut 200 m, füllt vom Hof aus den ganzen Horizont |
| Abstand zum Hof | Fuß beginnt rund 20 m hinter dem Hof, der Berg „hängt“ über dem Werk |
| Kiesel | Oberfläche zeigt überall einzelne Steine, von nah bis fern (Detail-Schicht im Gelände-Shader) |

Mittel, die den Maßstab spürbar machen:
- **Vergleichsgrößen:** halb verschüttete Lkw, Bagger, Container und Warnschilder am Fuß;
  Hofgebäude wirken daneben winzig
- **Luftperspektive:** Der Gipfel wird mit der Entfernung leicht blasser und blauer (Nebel)
- **Schatten:** Der Berg wirft am Nachmittag seinen Schatten über das ganze Werk
- **Ton:** dauerndes leises Rieseln und gelegentliches Grollen vom Hang
- **Zahlen:** großer Zähler „25.000.000 Kiesel“ und Prozentanzeige, die anfangs kaum
  vorankommt (0,0 % nach der ersten Stunde ist gewollt)
- **Lawinen:** Gräbt man unten, rutschen sichtbar große Massen nach

## Neue Spielideen aus den Vorbildern (eigenständig umgesetzt)

1. **Berg-Fortschritt in Prozent:** Großer, immer sichtbarer Zähler „Berg abgetragen: 12,4 %“,
   mit Meilenstein-Belohnungen bei 1, 5, 10, 25, 50, 75, 100 %.
2. **Berg-Abschnitte:** Der Berg ist in benannte Abschnitte geteilt (z. B. „Westhang“, „Gipfel“,
   „Kernzone“). Jeder hat einen eigenen Fortschrittsbalken; ist er fertig, gibt es einen kurzen,
   befriedigenden Abschluss-Moment (Ton, Konfetti aus Kies, Belohnung).
3. **Lächerlich kleines Startwerkzeug:** Ganz am Anfang nur ein Teelöffel, dann Hände, Kelle,
   Schaufel … bis zum Abbau-Laser. Der Kontrast zum riesigen Berg ist Teil des Humors.
4. **Koop (später):** 2–4 Spieler tragen gemeinsam einen Berg ab, geteilte Kasse.
   Erst nach dem Release der Einzelspieler-Fassung, als eigener Meilenstein. Kostenlos über
   Steam-Netzwerk bzw. Unity Netcode for GameObjects mit Direktverbindung.
5. **Foto-Modus:** Freie Kamera, um den Berg und die Fabrik zu zeigen (gut für Store-Bilder
   und Teilen in sozialen Netzwerken).

## Lehren aus Spielerkritiken (Stand 2026-11-28)

Ausgewertet: Reviews zu Moon Sweepers (77 % positiv, Spitze 63.000 Spieler gleichzeitig),
Potato Please (Ego-Incremental: Kartoffeln von Hand schälen bis voll automatisch) und
Find The Needle (Heuhaufen mit 6 Mio. Halmen abtragen, dann Fabrik mit Bändern).

| Was Spieler loben | Was Spieler kritisieren | Konsequenz für Kieselwerk |
|---|---|---|
| Zusehen, wie eine Fläche sichtbar „fertig“ wird | Gesamtprozent bewegt sich trotz großer Mühe kaum | **Berg-Abschnitte** (Idee 2) vorziehen: viele kleine, benannte Felder mit eigenem Balken und Abschluss-Moment; Prozentanzeige bleibt, ist aber nicht das einzige Ziel |
| Werkzeugleiter vom lächerlich Kleinen (Zahnbürste, Messer, Hand) zur Maschine | Upgrades werden überholt, bevor man sie kauft | Jede Werkzeugstufe muss sich mindestens 3–5 Minuten lohnen (Balance-Sim prüft das) |
| Automation, die man einfach gern anschaut | Automation zu flach: wenige Maschinen, nicht ausbaubar | **Verarbeitungskette**: Sieb-Anlage trennt Kies in Körnungen (Sand, Feinkies, Grobkies, Zierkiesel) mit eigenem Preis; Bänder, Silo-Ring (#24/#25) |
| Platzieren mit Einrasten, gute Kurzbefehle | Gebautes lässt sich nicht versetzen | Umsetzen (E) gibt es schon – beibehalten und auf Bänder ausweiten |
| Physik: Dinge kullern und springen | Wenig Endspiel, nach 3–11 h ist Schluss | Prestige (Ruf-Sterne) + Erfolge sind da; danach Abschnitte, Körnungen, Koop |
| Der eine seltene Fund (Nadel) als Gesprächsstoff | Launch-Balance zu hart | Der Diamant als „Nadel“ stärker inszenieren (Detektor-Hinweis, Fund-Moment); Balance früh weich |
| Ruhiger Ton, gute Musik | Abstürze, Ruckeln bei viel Automation | Leistungsbudget je Maschine messen, 60 FPS auch mit 50 Maschinen |

**Look:** Alle drei setzen auf klare, freundliche Stilisierung mit realistischen Oberflächen,
großen lesbaren Formen und sofort erkennbarem Fortschritt (sauber vs. schmutzig, geschält vs.
ungeschält). Für Kieselwerk heißt das: Kies muss **aus der Nähe** wie einzelne Steine aussehen
(nicht wie vergrößerte Flecken), gegrabene Stellen müssen weich und natürlich auslaufen statt
eckig, und Hof-Modelle brauchen echte Materialien (Metall, Lack, Holz, Gummi) statt Einheitsfarben.

**Reihenfolge (2026-11-28):** 1. Nahsicht Kies + eckige Grabflecken · 2. Berg-Abschnitte ·
3. Hof-Materialien (Poly-Haven-PBR über Blender) · 4. Sieb-Anlage/Körnungen · 5. Diamant-Inszenierung.
