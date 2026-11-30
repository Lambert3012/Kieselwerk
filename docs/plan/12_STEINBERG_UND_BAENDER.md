# Gestapelter Steinberg + Bänder wie in Moon Sweepers (Spec, 2026-11-30)

Nutzer (30.11.):
- „Wie beim Kartoffelberg: jede einzelne Kartoffel übereinander gestapelt, rollen nur bisschen runter. Bei mir sind
  die oberen Steine einzeln, darunter eine große Masse.“
- „Förderbänder überarbeiten, so wie in Moon Sweepers.“
- „Förderbänder nur transportieren und verarbeiten, nicht verkaufen. Ich schmeiße Sachen aufs Band, erst wenn sie
  oben ins Silo fallen, wird verkauft.“
- Entscheidungen (Empfehlung angenommen): Stein bleibt gut 20 cm groß (64 Steine je m³, Berg bleibt 5 Mio.);
  spät steht ein sichtbarer Bandstein für mehrere, dazu Bandstufen.

Quellen: Steam „1,000,000 Potatoes“ (eine Kartoffel nach der anderen vom Haufen, der Haufen schrumpft sichtbar);
Moon-Sweepers-Guides (gamerblurb, powerupgaming, xboxplay, wikily): Bauwerkzeug, 0,50 €/m, Abschnitte bis 30 m,
Start rastet am Maschinen-Ausgang ein, Ende muss am Einlass einrasten, Pfeile zeigen die Richtung, Strg+Mausrad =
Höhe, Weiche/Zusammenführung je 5 €, F dreht die Richtung, einzelne Kapseln mit 1,1 m/s und 0,75 m Abstand (nur Wiki).
Wie die Spiele das technisch lösen, steht nirgends – Umsetzung unten ist eigener Entwurf.

---

## Teil A – Verkauf nur im Silo (Kern, zuerst)

- Trichter und Bänder **verkaufen nichts mehr**. Geld gibt es genau dann, wenn ein Stein in den Silo-Einlass fällt.
- Jeder Bandstein trägt seinen Wert mit: Grundpreis × Faktor aller Stationen, die er durchlaufen hat.
- Maschinen liefern nicht mehr „über das Band zum vollen Preis“, sondern legen Steine aufs Band, wenn ein Band an
  ihrem Ausgang (Schurre) eingerastet ist. Sonst: Mulde voll → von Hand leeren (wie bisher).
- Hand-Verkauf direkt am Silo bleibt (früher Spielabschnitt ohne Bänder ändert sich nicht).
- Kern: `BeltNetwork` (reines C#) mit Abschnitten, Stein-Warteschlangen (Position, Wert, Aussehen), Tick(dt),
  Ereignis `ArrivedAtSilo(wert, n)` → `Economy.Sell`. Offline/Nachtschicht: Durchsatz = min(Zufluss, Bandkapazität,
  Stationsdurchsatz), Verzögerung ignoriert.
- Spielstand v4: Bandinhalte werden gespeichert (pro Abschnitt: Anzahl + Wert-Summe + Aussehen), nichts geht verloren.
  Alte Stände: jeder Trichter wird zu Trichter + Abschnitt(e) zum alten Ziel.
- Tests: Stein läuft vom Trichter ins Silo → Geld erst bei Ankunft; Stau → kein Verlust; Kette Brecher → Silo
  multipliziert; Laden/Speichern mit vollen Bändern.

### Spielstand v3 → v4 (beschrieben 30.11., Block J)
| v3 | v4 | Regel |
|---|---|---|
| `hoppers[i]` (x, z, target, carried) | Trichter + Linie aus einem geraden Abschnitt zum alten Ziel (Silo oder Station) | Weg entlang der heutigen Band-Geometrie (`BeltView.Build`), Stützen neu; `carried` bleibt Statistik |
| Stationen (Stufe, Ziel, processed/passed) | unverändert + leerer Bunker | Bunker = 0 Steine |
| Maschinen-Mulden `stock` | unverändert | Maschine mit Band am Auslass legt ab dem ersten Tick aufs Band |
| Radlader-Schaufel `loaderLoad` | unverändert | Kippen nur noch ins Silo/auf ein Band |
| Halden `gradeStock` (Siebanlage) | unverändert | werden später zu Sorten-Silos (Phase 5) |
| – | `belts[]` mit Inhalt je Abschnitt (Anzahl, Wertsumme, Aussehen) | neu, leer |
Prüfung: `StoneLedger.Drift == 0` direkt nach dem Laden eines umgewandelten Stands (Test mit echter v3-Datei).

## Teil B – Einzelsteine auf dem Band, Werfen, Stau

- Bandsteine sind Einzelstücke mit festem Mindestabstand (Start 0,3 m, ein Stein ist ~20 cm) und Bandtempo
  (Start 1,1 m/s) → Kapazität ~3,7 Steine/s je Band Stufe 1.
- **Werfen aufs Band**: Ein loser Stein (`LooseStones`, geworfen, aus Taschen/Eimer gekippt), der auf der Bandfläche
  zur Ruhe kommt, wird zum Bandstein (Trigger auf der Gurtfläche). Eimer über dem Band kippen = Steine rieseln einzeln
  aufs Band.
- **Stau**: Ist das Ziel voll (Stationsbunker voll, Band blockiert), rücken die Steine bis auf Abstand auf und
  bleiben stehen; rückwärts staut es bis zum Trichter. Am Stauende rotes Licht + Hinweis „Stau: Waschanlage voll“.
  (Ersetzt „Engpass → Rest läuft unverarbeitet durch“ aus 11_VERARBEITUNG.md; der Bot muss das neu bewerten.)
- **Steine vom Band nehmen**: E am Band greift einen Stein herunter (Funde/Glitzerkiesel aussortieren).
- **Spieler auf dem Band** wird mitgetragen (Laufsteg daneben bleibt).
- **Spätes Spiel**: Ab Zufluss > Kapazität steht ein sichtbarer Stein für k Steine (k = 1, 2, 5, 10 …), Anzeige am
  Band „×10“ – erst wenn auch die höchste Bandstufe nicht reicht.
- **Bänder upgraden** (Nutzer 30.11.): jedes Band hat Ausbaustufen, die mehr fassen und schneller laufen:

  | Stufe | Tempo | Spuren | Abstand | Kapazität |
  |---|---|---|---|---|
  | I | 1,1 m/s | 1 | 0,30 m | ~3,7 Steine/s |
  | II | 1,6 m/s | 1 | 0,25 m | ~6,4 Steine/s |
  | III | 2,2 m/s | 2 | 0,25 m | ~17 Steine/s |
  | IV | 3,0 m/s | 3 | 0,25 m | ~36 Steine/s |

  Upgrade am Band (Blick + Taste, Vorschau mit neuem Tempo/Preis) oder für die ganze Linie. Preis je Meter × Stufe.
  Sichtbar und hörbar (breiterer Gurt, Seitenbleche, schnellere Rollen, kräftigerer Motor). Freischaltung im Skilltree.
  Gemischte Stufen: der langsamste Abschnitt bremst die Linie und wird am Display als Engpass gezeigt – ein weiteres
  kleines Rätsel („welches Stück zuerst ausbauen?“). Werte sind Startwerte für den Balance-Bot.
- Ankunft im Silo: Steine fallen sichtbar in den Einlass, Münzen fliegen vom Silo in den Geldzähler, Klang je Stein
  (bei Strom zusammengefasst wie die +N-Popups).

## Teil C – Bänder bauen (Bauwerkzeug)

- Bauwerkzeug im Fuhrpark (einmalig, frei ab erster Maschine). Bänder kosten **pro Meter** (Start 0,50 €/m, Balance).
- Ablauf: Klick = Start (rastet an Ausgang/Trichter/Bandende ein oder frei) → Maus ziehen → Klick = Ende
  (rastet an Einlass/Silo/Stations-Einlass ein oder frei, dann weiter bauen). Abschnitt ≤ 30 m.
  Ecken: neuer Abschnitt am Ende, Kurvenstück automatisch.
- Höhe: Strg+Mausrad in 0,5-m-Schritten (über andere Bänder hinweg, aufs Silodach). Steigung ≤ 20°, sonst rot.
- Geist-Vorschau: grün/rot, Länge + Preis am Cursor, laufende Richtungspfeile auf dem Gurt (auch im fertigen Band
  dezent sichtbar).
- Stützen automatisch (alle ≤ 6 m, Höhe aus dem Gelände), Laufsteg optional.
- Bearbeiten: E = abbauen (voller Preis zurück, Steine fallen herunter), F = Richtung umdrehen, R = Ende neu ziehen.
- Später: Weiche (abwechselnd / nach Sorte), Zusammenführung, je ~5 €.
- **Wichtig für den Berg**: Die Abbaukante wandert vom Hof weg. Bänder müssen sich leicht verlängern und umsetzen
  lassen (Trichter umsetzen nimmt das erste Teilstück mit), sonst wird das Band zur Last.
- Kreise erlaubt (laufen einfach weiter), kein Verbot mehr nötig.

### Tastenbelegung (Schritt 0.5, festgelegt 30.11.)
Grundsatz: dieselben Rollen wie beim Maschinen-Platzieren (RT/Linksklick setzt, B/Rechtsklick bricht ab), damit
nichts neu gelernt werden muss. Prompts zeigen die Taste des gerade benutzten Geräts (`InputGlyphs`, Symbole aus
dem Figma-Board „Eingabe-Symbole“).

| Aktion | Maus/Tastatur | Gamepad |
|---|---|---|
| Bauwerkzeug an/aus | Fuhrpark-Karte „Förderband“ oder **G** | Fuhrpark (Y) oder **Steuerkreuz →** |
| Startpunkt / nächsten Eckpunkt setzen | **Linksklick** | **RT** |
| Letzten Punkt zurücknehmen, ohne Punkt: abbrechen | **Rechtsklick** | **B** |
| Linie abschließen (frei enden) | **Leertaste** oder Doppelklick | **A** |
| Höhe ± 0,5 m | **Strg + Mausrad** | **LB / RB** |
| Richtung umdrehen | **F** | **Y** (nur im Bau-Modus) |
| Band abbauen (Blick aufs Band) | **E halten 0,6 s** | **X halten** |
| Ende neu ziehen | **R** | **Steuerkreuz ←** |
| Band ausbauen (Stufe) | **U** am Band | **Steuerkreuz ↑ halten** |
| Stein vom Band nehmen | **E** (kurz) | **X** (kurz) |

Spielweit festgelegt (umgesetzt 30.11.): Karte **M** / View-Taste · Funkverkauf **Q** / Steuerkreuz ↓ ·
Maschine umsetzen **R** / Steuerkreuz ← · Band umlenken **B** / Steuerkreuz ↑ · Radlader-Schaufel Rechts-/Linksklick / RB / LB.

## Teil D – Berg aus gestapelten Einzelsteinen

- **Entscheidung 0.1 (30.11.): Darstellung auf der geglätteten Fläche (Variante B), nicht als sichtbare Säulen** – Säule/Lage
  dient nur der Buchführung. Steine je Zelle nach Fläche, steile Wände dichter. Belege `docs/screenshots/unity-50…52`.
- Jeder gezählte Stein ist ein sichtbarer Stein mit festem Platz: Säule q (1 × 1 m), Stein k liegt in Lage k / 16
  (4 × 4 je Lage, je Lage versetzt), Lage, Drehung, Form, Farbe aus Hash(q, k). Nichts zusätzlich gespeichert.
- Gezeichnet werden nur sichtbare Steine: obersten 2 Lagen jeder Säule + Seitensteine, wo die Nachbarsäule tiefer
  ist (Lochwände, Kanten). Darunter liegt immer der nächste echte Stein, keine Masse. Gelände-Shader nur noch als
  dunkle Fugen.
- Greifen nimmt genau den Stein unter dem Fadenkreuz (nur freiliegende); die Steine darüber in derselben Säule
  rutschen eine Lage nach (kurze Animation).
- „Rollen nur ein bisschen“: Rutschen wird steinweise: ist eine Säule zu hoch über der Nachbarin, kippt ihr
  oberster Stein in die Nachbarsäule (0,3–1 m, kurz kullern mit Drehung, dann einrasten). Höchstens wenige Steine je
  Griff, Schüttwinkel ~40°. Echte Physik (`LooseStones`) nur für geworfene/angestoßene Steine.
- Funde und der Diamant sitzen in einem bestimmten Stein (q, k): sie werden sichtbar, sobald dieser Stein frei liegt
  (Glitzern) – die Nadel im Heuhaufen wird dadurch echt.
- Maschinen greifen ebenfalls echte freiliegende Steine (Greifarm-Kralle zielt auf einen Stein).
- Ferne (> ~30 m): vereinfachte Darstellung aus denselben Steinen (Impostor-Textur), Übergang weich.
- Leistung: Nahbereich ~70k Instanzen (heute ~47k). Ziel 60 FPS auf „mittel“; auf „niedrig“ nur oberste Lage.
  Messen im Windows-Build, nicht nur im Editor.

---

## Reihenfolge
1. Teil A (Kern + dotnet-Tests + Bot) – kann ohne Unity gebaut werden.
2. Teil B (Bandsteine, Werfen, Stau) – braucht Unity zum Ansehen.
3. Teil C (Bauwerkzeug).
4. Teil D (gestapelter Berg) – größter Umbau, eigener Zweig, Leistung zuerst messen.
5. Balance-Bot neu: Geld kommt verzögert, Stau statt Durchlauf, Bandkosten je Meter. Ziele: erster Bandkauf
   weiterhin < 15 min, längste Kaufpause in Stunde 1 ≤ 300 s.

## Offene Fragen
- ~~Silo-Kapazität~~ → entschieden 30.11.: Silo verkauft sofort; Lkw bleibt Kulisse für Aufträge.
- Mehrere Silos (Silo-Ring #25) je Sorte mit eigenem Preis – passt zur Weiche „nach Sorte“ (15_IDEEN_NETZ 4.1.3, 6.1.2).

---

## Teil E – Steinsorten statt Größen (Nutzer 30.11.)

Erster Entwurf (Kiesel ½, Brocken 2, Findling 8 Plätze) verworfen. Entscheidung des Nutzers: **jeder Stein braucht
gleich viel Platz.** Damit entfallen: Mehrfach-Plätze im Stapel, unterschiedliche Abstände auf dem Band, Umrechnung
„Platz-Einheiten“, Sonderregeln beim Greifen. Zählung bleibt 1:1.

Abwechslung kommt stattdessen über die **Sorte** (Größe/Form schwankt nur optisch innerhalb des Platzes):

| Sorte | Anteil (Vorschlag) | Wert | erkennbar an |
|---|---|---|---|
| gewöhnlich | ~90 % | ×1 | Farbe des Werks |
| Quarz | ~8 % | ×3 | glitzert, heller Klang |
| Achat | ~1,8 % | ×15 | Bänderung, leichter Glanz |
| Fossil | ~0,2 % | ×100 | Ammonit-Abdruck, eigener Fund-Klang |

- Sorten sitzen nach Tiefe (Geologie, 13_GESAMTKONZEPT.md): tiefer = seltener + wertvoller.
- **Kernfels** (unterste Lagen) ist erst nach Sprengen/Laser greifbar – Rolle für späte Maschinen ohne Größenregel.
- Brecher: 1 Stein → 1 Splitt-Stein (mehr wert). Sieb trennt nach Sorte → je Sorte ein Silo.

---

## Teil F – Maschinen nützlicher (Nutzer 30.11.)

Befund: Im Bot bringt die Hand nach 2 h mehr als alle Maschinen (1,25 Mio. vs. 0,78 Mio.). Maschinen graben ~40 s in
die eigene Mulde und stehen dann, Reichweite 1,6–4 m (früh) → sie brauchen Pflege und bleiben in ihrer Grube.

Lösung in drei Richtungen:
1. **Zahlen**: Maschinen-Anteil am Einkommen ≥ 50 % / 75 % / 90 % nach 30 min / 1 h / 2 h; Hand spät abflachen.
2. **Selbstständig**: größere Mulde, endlos mit Band am Ausgang, fahren der Abbaukante nach, klarer Wartegrund.
3. **Eigene Rolle**: jede Maschine kann etwas, das die Hand nicht kann (seltene Sorten aussortieren, Kernfels lösen,
   Hänge lösen, Transport, Reichweite) – passt zu den Steinsorten (Teil E). Dazu Ausbaustufen I–III je Maschine und Hilfe für den Spieler
   (füllt Eimer/Schubkarre). Kein Tanken/Reparieren.

---

## Teil G – Handgemachter Look (Nutzer 30.11.)

Befund: Viele Modelle entstehen per Blender-Skript aus Grundformen (Quader, Zylinder) mit harten Kanten und
einfarbigem Lack. Das wirkt „wie aus Paint“: keine Fasen, keine Kleinteile, keine Gebrauchsspuren, kein Grund, warum
etwas so aussieht. Gute Spiele erzählen mit Details, wie die Welt benutzt wird.

Regeln für jedes Asset:
1. **Referenz zuerst** (echte Fotos, Figma-Board), nicht aus dem Kopf modellieren.
2. **Detail-Checkliste** (siehe WORKLOG Block G) – ein Asset ist erst fertig, wenn sie abgehakt ist.
3. **Fasen + gebackene Karten** (Normal, AO, Krümmung) statt harter Kanten.
4. **Abnutzung mit Logik**: wo Räder Schlamm werfen, wo Hände greifen, wo Regen läuft.
5. **Bewegung**: jedes Kleinteil, das sich bewegen würde, bewegt sich (Rauch, Leuchten, Federung, Rollen).
6. **Beleg neben dem Referenzfoto** – Vergleich entscheidet, nicht das Gefühl.

Ehrliche Einschätzung: Reine Skript-Modelle aus Grundformen erreichen den Look kaum. Budget ist 0 € (09_ENTSCHEIDUNGEN.md): Haupt-Assets aus kostenlosen Vorlagen (CC0/CC-BY) oder sorgfältig von Hand in Blender nach Checkliste; Skripte bleiben
für Kleinteile, Varianten und Platzierung.

---

## Teil H – Hochwertige UI (Nutzer 30.11.)

Befund: Die UI (`UI/Hud.uss`) besteht aus gleichförmigen dunklen, stark abgerundeten Flächen mit Türkis/Gold – sauber,
aber austauschbar. Es fehlt eine Formensprache, die zum Kieswerk gehört.

Richtung „Werk“: Stahlblech, Nieten, Typenschilder, Warnband, Stempel, Papier/Klemmbrett. Teile der UI wandern in die
Welt (Klemmbrett, Funkgerät, Anzeigetafel am Silo, Displays an Stationen). Shop zeigt echte 3D-Vorschauen.
Einheitliche Tokens, Schriften mit fester Ziffernbreite, ruhige, einheitliche Animationen. Details: WORKLOG Block H.
