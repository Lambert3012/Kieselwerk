# Ideen-Netz „Der Weg des Steins“ (2026-11-30)

Nutzer: „Überarbeite nochmal alle Ideen, prüfe auf Sinnhaftigkeit und klügel weiter aus. Die Ideen können sich wie
eine Mindmap immer wieder teilen und weitere Punkte öffnen, die sich wieder teilen – ein Netzwerk aus Ideen.“

Dieses Dokument ersetzt die Bewertung in [14_UPGRADES_UND_FEATURES.md](14_UPGRADES_UND_FEATURES.md) und verknüpft
12 (Teile A–H), 13 (Gesamtkonzept) und 14 (Katalog). Nur Planung, kein Code.

**Lesart**
- Jede Idee hat eine Nummer (z. B. `3.2.1`). Unterpunkte teilen eine Idee weiter auf.
- `⇄ 4.1` = Querverbindung: die Ideen stützen sich gegenseitig.
- Urteil: ✅ behalten · 🔀 zusammengelegt · ✏️ geändert (Sinn-Prüfung) · ⏸ später · ❌ gestrichen.
- Phase = Phase aus 13_GESAMTKONZEPT.md Abschnitt 5.

---

## Übersicht (Mindmap, rendert auf GitHub)

```mermaid
mindmap
  root((Der Weg des Steins))
    1 Berg
      1.1 Jeder Stein echt
      1.2 Geologie in Schichten
      1.3 Sorten
      1.4 Funde und Sammelstücke
      1.5 Bewegung im Berg
    2 Spieler
      2.1 Greifen
      2.2 Werfen
      2.3 Tragen
      2.4 Ausrüstung
    3 Transport
      3.1 Bänder bauen
      3.2 Band-Stufen
      3.3 Logistik-Teile
      3.4 Fahrzeuge
    4 Verarbeitung
      4.1 Sortieren
      4.2 Zerkleinern
      4.3 Veredeln
      4.4 Stau als Rätsel
    5 Maschinen
      5.1 Rollen
      5.2 Selbstständig
      5.3 Ausbau
    6 Verkauf und Kunden
      6.1 Silo
      6.2 Aufträge
      6.3 Sammler
    7 Werk und Welt
      7.1 Look
      7.2 Leben
      7.3 Zeit
    10 Koop
      10.1 Gemeinsames Werk
      10.2 Koop-Momente
      10.3 Technik
    9 Geschichte
      9.1 Chef-Anrufe
      9.2 Lagebericht
      9.3 Bogen je Werk
    8 Fortschritt
      8.1 Bauplan-Skilltree
      8.2 Sammlung
      8.3 Werks-Ende
      8.4 Neues Werk
```

## Wichtigste Querverbindungen

```mermaid
graph LR
  B13[1.3 Sorten] --> S41[4.1 Sortieren]
  S41 --> V62[6.2 Aufträge je Sorte]
  S41 --> F82[8.2 Sammlung]
  B12[1.2 Schichten] --> B13
  B12 --> M51[5.1 Maschinenrollen]
  B12 --> F84[8.4 Geologie je Werk]
  P22[2.2 Werfen] --> T31[3.1 Bänder]
  T31 --> T32[3.2 Band-Stufen]
  T32 --> R44[4.4 Stau-Rätsel]
  R44 --> V61[6.1 Silo-Tafel]
  M52[5.2 Arbeitsbereich] --> T31
  F83[8.3 Baggersee] --> F84
  W71[7.1 Look] --> F81[8.1 Bauplan]
```

---

## 1 Berg

### 1.1 Jeder Stein ist echt ✅ (Phase 4, Spec 12 D)
- 1.1.1 Stein k der Säule liegt fest, Lage/Form/Farbe aus Hash – nichts extra gespeichert ✅
- 1.1.2 Nur Sichtbares zeichnen (oberste Lagen + Seitenwände) ✅
- 1.1.3 **Treppen-Problem** (Risiko #1) ✏️ → Steine liegen auf der geglätteten Oberfläche, Säule bestimmt nur Reihenfolge; vorher Prototyp
  - 1.1.3.1 Plan B: 0,5-m-Raster (4× Zellen, Rutschen teurer) ⏸
- 1.1.4 Greifen nur freiliegender Steine; Nachrücken gleitet weich (Risiko #2) ✅
- 1.1.5 Eine Buchführung für alle Orte (Berg, Hand, Physik, Band, Mulde, Station) ✅ ⇄ 3.1, 4.4
  - 1.1.5.1 Test: Summe = Startmenge zu jeder Zeit ✅

### 1.2 Geologie in Schichten ✅ (Phase 4)
- 1.2.1 Oben Sand/Kiesel-Optik, Mitte Steine, unten dunkler, Kern = Kernfels ✅
- 1.2.2 Tiefe = Wert: seltene Sorten häufiger nach unten ✅ ⇄ 1.3
- 1.2.3 Kernfels nur mit Hammer/Sprengen/Laser ✅ ⇄ 2.4.2, 5.1
- 1.2.4 ~~Kristallhöhle~~ ✏️ → **Sinn-Prüfung:** das Säulen-Modell kennt keine Hohlräume (kein Überhang). Ersatz: **Druse** = ein besonderer Stein im Kern, den man aufschlägt (Hammer) oder aufsägt (4.3.2) → Kristalle glitzern, Vitrinenstück ⇄ 8.2
- 1.2.5 Schichtgrenzen sichtbar an Lochwänden (Farbbänder) – erzählt die Tiefe ohne Text ✅ ⇄ 7.1

### 1.3 Sorten (jeder Stein gleich viel Platz) ✅ (Phase 3, Spec 12 E)
- 1.3.1 Gewöhnlich / Quarz / Achat / Fossil + Kernfels ✅
- 1.3.2 **Sinn-Prüfung Mengen** ✏️: 1,8 % Achat bei 5 Mio. = 90.000 Achate, 0,2 % Fossil = 10.000 – das ist nicht selten. Deshalb trennen:
  - 1.3.2.1 **Sorten = Massenware mit Aufpreis** (Quarz/Achat/Fossilstein) – laufen über Bänder, Sieb, eigene Silos ✅
  - 1.3.2.2 **Sammelstücke = wirklich selten** (wenige Dutzend je Werk, z. B. „Ammonit 14 cm“, „Druse“) – kommen aus den bestehenden 68 Bergfunden, gehen in die Vitrine ⇄ 8.2
- 1.3.3 Erkennbar an Glanz, Farbe, Klang beim Greifen ✅ ⇄ 2.4.3
- 1.3.4 Mischung je Werk verschieden ⇄ 8.4 ✅

### 1.4 Funde und Sammelstücke ✅
- 1.4.1 Fund steckt in einem bestimmten Stein, wandert beim Rutschen mit (Risiko #12) ✅
- 1.4.2 Diamant = die eine Nadel, Suchgebiet schrumpft (gibt es) ✅
- 1.4.3 Funde fliegen nicht mehr sofort ins Geld, sondern in die Kramtasche → Vitrine oder Verkauf (Entscheidung!) ✏️ ⇄ 6.3, 8.2

### 1.5 Bewegung im Berg ✅
- 1.5.1 Oberster Stein kippt 0,3–1 m, rastet ein ✅
- 1.5.2 Mini-Lawine beim Unterhöhlen: Steine rollen zum Fuß – gut, wenn dort ein Band/Trichter steht ⇄ 3.1.4 ✅ (Phase 4)
- 1.5.3 Bagger löst gezielt Hänge (Rolle) ⇄ 5.1.3 ✅

---

## 2 Spieler

### 2.1 Greifen ✅
- 2.1.1 Hand: 1 Stein, Fadenkreuz-Stein leuchtet (gibt es) ✅
- 2.1.2 Handschuhe: 2 nebeneinander ⏸ (wenig Wirkung, später als Zwischenknoten)
- 2.1.3 Greifzange: Steine vom Band nehmen ⇄ 4.1.1 ✅

### 2.2 Werfen ✅ (Phase 1–2) – **neues Kern-Verb**
- 2.2.1 Stein/Eimer aufs Band werfen, Bogen-Vorschau ✅ ⇄ 3.1
- 2.2.2 Wurfarm-Upgrade: weiter, genauer, mehrere auf einmal ✅
- 2.2.3 Treffer-Feedback: Klack + kleiner Staub + Band nimmt Stein mit ✅
- 2.2.4 Daneben = Stein rollt in den Berg zurück (kein Verlust, Buchführung) ✅ ⇄ 1.1.5

### 2.3 Tragen ✅
- 2.3.1 Taschen → Eimer → Schubkarre (gibt es) ✅
- 2.3.2 Schubkarre an Band/Trichter kippen → Steine rieseln einzeln ✅
- 2.3.3 ~~Kiepe~~ ❌ (gleiche Rolle wie Eimer, kein neues Verb)
- 2.3.4 ~~Dumper~~ 🔀 in 3.4 (Radlader deckt das ab)

### 2.4 Ausrüstung ✏️ (als ein System statt Einzelteile)
- 2.4.1 **Werkzeuggürtel**: Schaufel · Hammer · Greifzange · Lupe – Mausrad wechselt ✅
- 2.4.2 Hammer: Kernfels von Hand, sehr langsam (Vorgeschmack auf Sprengen) ⇄ 1.2.3 ✅
- 2.4.3 Lupe: Sorten/Sammelstücke im Berg erkennen, Name beim Anschauen ✅ ⇄ 1.3.3
- 2.4.4 Stirnlampe ⏸ (nur wenn 7.3 Tag/Nacht kommt)

---

## 3 Transport

### 3.1 Bänder bauen ✅ (Phase 2, Spec 12 C)
- 3.1.1 Klick–ziehen–Klick, Einrasten, ≤ 30 m, Strg+Mausrad Höhe ✅
  - 3.1.1.1 **Sinn-Prüfung Steuerung** ✏️: Mausrad wechselt bei 2.4.1 Werkzeuge → im Bau-Modus gehört das Mausrad dem Bau (eigene Belegung, Risiko #8)
- 3.1.2 Preis je Meter, Rückgängig, Abbau mit Erstattung ✅
- 3.1.3 Kreise erlaubt ✅
- 3.1.4 **Teleskop-Ende** ✏️ (statt eigenem Teleskopband): das erste Stück jeder Linie lässt sich ausfahren/verkürzen – die Linie folgt der Abbaukante ✅ ⇄ 5.2.2
- 3.1.5 Linie als Vorlage kopieren ⏸

### 3.2 Band-Stufen I–IV ✅ (entschieden)
- 3.2.1 Tempo + Spuren, sichtbar/hörbar ✅
- 3.2.2 Gemischte Stufen → langsamstes Stück bremst ⇄ 4.4 ✅
- 3.2.3 Freischaltung im Bauplan-Skilltree ⇄ 8.1 ✅
- 3.2.4 Erst wenn IV nicht reicht: 1 Bandstein = k Steine ✅

### 3.3 Logistik-Teile ✅
- 3.3.1 Weiche (abwechselnd / nach Sorte) ✅ ⇄ 4.1.3
- 3.3.2 Zusammenführung ✅
- 3.3.3 Bandwaage = Display (Steine/min, €/min) ✅ ⇄ 4.4, 7.1
- 3.3.4 Puffer-Bunker ⏸ (erst wenn Stau-Rätsel zu hart ist)
- 3.3.5 Magnetabscheider 🔀 in 4.1 (nur Kram aus dem Strom)
- 3.3.6 ~~Steilband~~ ⏸ · ~~Abdeckhaube~~ ❌ (nur mit Wetter sinnvoll) · ~~Lorenbahn~~ ❌ (zweites Transportsystem ohne neue Entscheidung)

### 3.4 Fahrzeuge ✅
- 3.4.1 Radlader fahrbar (gibt es): Schaufel 20–60 echte Steine statt 1.200 ✏️
- 3.4.2 Radlader kippt an Trichter/Band ✅ ⇄ 3.1
- 3.4.3 Upgrades sichtbar am Modell ⇄ 7.1 ✅

---

## 4 Verarbeitung

### 4.1 Sortieren ✏️ (vier Ideen zu **einer Stufenleiter** zusammengelegt)
- 4.1.1 Stufe 1 **Leseband**: Spieler pickt seltene Sorten von Hand (kleines Geschick-Spiel) ✅
- 4.1.2 ~~Stufe 2 Sortier-Greifarm am Band~~ ❌ gestrichen (Nutzer, 02.12.) – Leiter: Leseband → Sortieranlage
- 4.1.3 Stufe 3 **Sortieranlage** (optisch, Druckluft-Düsen) + Weiche nach Sorte → eigene Silos ✅ ⇄ 3.3.1, 6.1.2
- 4.1.4 Magnetabscheider: Kram/Funde aus dem Strom in eine Kiste ✅ ⇄ 1.4.3
- 4.1.5 Ersetzt die alten Körnungen (Sand/Feinkies/Grobkies/Zierkiesel) ✅

### 4.2 Zerkleinern ✏️ (Kernfels-Leiter)
- 4.2.1 Hand-Hammer ⇄ 2.4.2 → Bagger-Hammer (Anbaugerät 5.3.2) → Sprengstelle → Laser ✅
- 4.2.2 Backenbrecher: 1 Stein → 1 Splitt-Stein (mehr wert) ✅
- 4.2.3 ~~Hydraulikhammer-Station~~ 🔀 in 4.2.1 (doppelt zum Anbaugerät)

### 4.3 Veredeln ✅
- 4.3.1 Waschen, Polieren (gibt es) ✅
- 4.3.2 Steinsäge: Achat-Massenware → Scheiben (Aufpreis); Druse/Sammelstück → Vitrinenstück ✅ (Phase 5) ⇄ 1.2.4, 8.2
- 4.3.3 Stations-Ausbau ändert das Modell ✅ ⇄ 7.1
- 4.3.4 ~~Absacken/Big Bags~~ ⏸ (nur wenn Aufträge mehr Tiefe brauchen)

### 4.4 Stau als Rätsel ✅ (Phase 1)
- 4.4.1 Rückstau sichtbar, rotes Licht am Stauende ✅
- 4.4.2 Display an Station/Bandwaage nennt den Engpass ✅ ⇄ 3.3.3
- 4.4.3 Lösungen: Ausbau Station · Band-Stufe · zweite Linie · Weiche ✅ ⇄ 3.2, 3.3

---

## 5 Maschinen

### 5.1 Rollen (jede kann etwas, das die Hand nicht kann) ✅ (Phase 3)
- 5.1.1 Greifarm: ~~sortiert am Band~~ ❌ (02.12.) → **Aufräumer**: sammelt lose Steine im Umkreis zurück aufs Band
- 5.1.2 Saugrohr: schnell auf flachen Stellen (Spill am Bergfuß)
- 5.1.3 Bagger: löst Hänge → Steine rollen zum Fuß ⇄ 1.5.3
- 5.1.4 Radlader: Mengen zum Trichter ⇄ 3.4
- 5.1.5 Seilbagger: weit entfernte Felder
- 5.1.6 Sprengstelle/Laser: Kernfels ⇄ 4.2.1

### 5.2 Selbstständig ✅
- 5.2.1 Größere Mulde, mit Band am Ausgang endlos ✅
- 5.2.2 **Arbeitsbereich auf der Karte zeichnen** → Maschine arbeitet ab, fährt nach ✅ ⇄ 3.1.4
- 5.2.3 Wartegrund sichtbar + Funkspruch („Mulde voll, Chef!“) ✅ ⇄ 7.2.2
- 5.2.4 Ziel im Bot: Maschinenanteil 50/75/90 % ✅

### 5.3 Ausbau ✅
- 5.3.1 Stufen I–III je Maschine, sichtbar ✅
- 5.3.2 Anbaugeräte (Bagger: Sortiergreifer **oder** Hammer – echte Entscheidung) ✅ (Phase 5)
- 5.3.3 Selbst einsteigen ✏️: nur Radlader (gibt es) + Bagger; nicht jede Maschine (Aufwand je Steuerung)
- 5.3.4 ~~Fahrer einstellen (Personal-System)~~ ❌ → nur Kulisse: Figuren in Warnweste + Namen auf Typenschild ⇄ 7.2

---

## 6 Verkauf und Kunden

### 6.1 Silo ✅ (entschieden: verkauft sofort)
- 6.1.1 Steine fallen sichtbar ein, Münzen fliegen ins HUD ✅
- 6.1.2 Silo-Ring: je Sorte ein Silo mit eigenem Preis ✅ ⇄ 4.1.3
- 6.1.3 Anzeigetafel: heute verkauft, Rekord, Strom/min ✅ ⇄ 7.1 (diegetische UI)

### 6.2 Aufträge ✅
- 6.2.1 Klemmbrett/Whiteboard statt HUD-Kasten ✅ ⇄ 8.1-Stil
- 6.2.2 Mit Geschichte und Kunde, der vorfährt („Gartenbau Huber: 200 Quarz gewaschen bis Schichtende“) ✅
- 6.2.3 **Sinn-Prüfung** ✏️: Silo verkauft sofort – wie wird geliefert? → Auftrag zählt Lieferungen in das passende Silo während der Laufzeit; der Kunden-Lkw holt sichtbar am Silo ab (Kulisse)
- 6.2.4 Serien-Bonus (3 Aufträge in Folge) ⏸

### 6.3 Sammler ✅ (Phase 5)
- 6.3.1 Besucht das Werk, will ein bestimmtes Sammelstück ⇄ 8.2
- 6.3.2 Entscheidung: verkaufen (Geld) oder behalten (Set/Ruf) ✅

---

## 7 Werk und Welt

### 7.1 Look (Spec 12 G/H) ✅ (Kunst-Spur, alle Phasen)
- 7.1.1 Referenz → Detail-Checkliste → Fasen/Abnutzung → Beleg neben Foto ✅
- 7.1.2 Formensprache „Werk“ für UI, diegetische Displays ✅ ⇄ 3.3.3, 6.1.3
- 7.1.3 Nur freie Assets (0 €) ✅
- 7.1.4 Stil „liebevoll realistisch“ ✅ (entschieden 30.11.)

### 7.2 Leben ✅
- 7.2.1 Requisiten mit Geschichte (Kaffeebecher, Warnweste, Radio …) ✅
- 7.2.2 Funksprüche der Maschinen ⇄ 5.2.3 ✅
- 7.2.3 Krähen, Windsack, Reifenspuren ✅
- 7.2.4 Werkstatt ✏️: **nicht** als zweiter Laden – sondern Ort, an dem gekaufte Upgrades sichtbar eingebaut werden (Kran hebt Teil auf die Maschine). Kaufen bleibt im Fuhrpark/Skilltree

### 7.3 Zeit ⏸ (Phase 6)
- 7.3.1 Tag/Nacht + Flutlicht (#36) ⏸ ⇄ 2.4.4
- 7.3.2 Wetter ✏️: nur Stimmung (Regen, nasse Steine glänzen), **keine** Gratis-Wäsche (würde Station 4.3.1 entwerten) ⏸
- 7.3.3 Zeitraffer-Kamera am Mast → Rückblick ⇄ 8.3.2 ✅

---

## 8 Fortschritt

### 8.1 Bauplan-Skilltree ✅ (entschieden)
- 8.1.1 Blaupause, Strichzeichnungen, Stempel „FREIGEGEBEN“ ✅
- 8.1.2 Große Knoten = Verben/Entscheidungen, kleine = Prozent-Zwischenschritte ✅
- 8.1.3 Äste folgen dem Weg des Steins: Berg · Spieler · Transport · Verarbeitung · Maschinen · Verkauf ✏️ (heute: tool/body/ops/refine/trade/explore)

### 8.2 Sammlung/Vitrine ✅ (Phase 5)
- 8.2.1 Vitrine im Container, jedes Stück mit Etikett (Tiefe, Feld, Datum) ✅
- 8.2.2 Sets (z. B. „Ammoniten 4/4“) → Ruf/kleiner Dauer-Bonus ✅
- 8.2.3 Sammler-Angebote ⇄ 6.3 ✅

### 8.3 Werks-Ende ✅
- 8.3.1 **Renaturierung zum Baggersee**: Grube läuft voll, Ufer, Bäume, Badesteg – sichtbares Finale ✅ (Phase 6)
  - 8.3.1.1 Spieler pflanzt/setzt ein paar Dinge selbst (letzte Aufgabe, ruhiger Ausklang) ✅
  - 8.3.1.2 Bleibt als Bild im Büro des nächsten Werks hängen ⇄ 8.4 ✅
- 8.3.2 Werks-Rückblick: Zeitraffer + Zahlen + Sammelstücke ⇄ 7.3.3 ✅

### 8.4 Neues Werk (Prestige) ✅
- 8.4.1 Jedes Werk andere Geologie (Flusskies, Kalkstein, Granit, Marmor) ⇄ 1.2, 1.3.4
- 8.4.2 Ruf-Sterne kaufen Startvorteile im Bauplan ⇄ 8.1
- 8.4.3 Vitrine wandert mit ⇄ 8.2

---

## Ergebnis der Sinn-Prüfung (Kurzfassung)

| Änderung | Grund |
|---|---|
| Kristallhöhle → **Druse** im Kern | Säulen-Modell kennt keine Hohlräume |
| Sorten getrennt in **Massenware** und **Sammelstücke** | 1,8 % von 5 Mio. sind 90.000 – nicht selten |
| Leseband, Sortieranlage, Magnet → **eine Sortier-Leiter** (Greifarm-Stufe am 02.12. gestrichen) | vier Wege für dasselbe |
| Hammer-Station → **Kernfels-Leiter** (Hand-Hammer → Anbaugerät → Sprengen → Laser) | doppelt zum Anbaugerät |
| Teleskopband → **Teleskop-Ende** jeder Linie | eigenes Band wäre doppelt zum Bauwerkzeug |
| Werkstatt → Ort zum **Einbauen**, nicht zweiter Laden | drei Kaufstellen verwirren |
| Wetter ohne Gratis-Wäsche | würde die Waschanlage entwerten |
| Mausrad im Bau-Modus | Konflikt mit Werkzeuggürtel |
| Aufträge zählen Silo-Lieferungen | Silo verkauft sofort |
| Gestrichen: Kiepe, Lorenbahn, Abdeckhaube, Personal-System, Dumper (→ Radlader) | kein neues Verb / doppelt |

## Neue Ideen, die erst beim Verzweigen entstanden sind
- Schichtgrenzen als Farbbänder an Lochwänden (1.2.5)
- Funde erst in die Kramtasche → Vitrine oder Verkauf (1.4.3)
- Daneben-Würfe rollen zurück, kein Verlust (2.2.4)
- Druse aufschlagen/aufsägen (1.2.4 ⇄ 4.3.2)
- Bagger-Anbaugerät als echte Entscheidung Sortieren vs. Hammer (5.3.2)
- Renaturierungs-Bild hängt im nächsten Werk (8.3.1.2)
- Skilltree-Äste nach dem Weg des Steins (8.1.3)

---

## 7.4 Pausenraum ✅ (Phase 5, Spec 18)
- 7.4.1 Spielautomat „Steinreich“ (Sorten als Symbole) ⇄ 1.3 ✅
- 7.4.2 Blackjack-Tisch ✅
- 7.4.3 **Mit Spielgeld** ✅ (Nutzer 30.11.: Risiko ist der Reiz; Chips-Idee verworfen) – kein Sackgassen-Zustand, sofort speichern, ehrliche Quoten, „Alles setzen“ ⇄ 9.1 (Herbert als Gewissen)
  - 7.4.3.1 Kosmetik-Quelle bleibt offen (Jackpot-Plaketten, Erfolge, Prestige) ⏸
  - 7.4.3.2 Koop: Host-Einstellung für die Werkskasse ⇄ 10.1 ✅
- 7.4.4 Ausschaltbar, Einsatzgrenze, kein Echtgeld ✅
- 7.4.5 Herbert ruft an, wenn man zu lange spielt ⇄ 9.1 ✅

## 9 Geschichte ✅ (Spec 18)
### 9.1 Chef-Anrufe
- 9.1.1 Erstes Telefonat = Einstieg (ersetzt Einstiegstext) ✅ (Phase 1)
- 9.1.2 Wandtelefon im Container → später Funkgerät ⇄ 7.2.2 ✅
- 9.1.3 Brabbel-Stimme + Untertitel (0 €) ✅
- 9.1.4 Anrufbeantworter, wenn man nicht rangeht ✅
### 9.2 Lagebericht
- 9.2.1 Antwort-Wahl ehrlich / angeben / Problem ✅ (Phase 3)
- 9.2.2 Ziel bis zum nächsten Anruf, keine Strafe ⇄ 6.2 ✅
- 9.2.3 „Problem melden“ ersetzt Tutorial-Texte ⇄ 4.4 ✅
- 9.2.4 Herbert reagiert auf echte Zahlen (Stau, Stillstand, Rekord, Vitrine) ⇄ 5.2.3, 8.2 ✅
### 9.3 Bogen je Werk
- 9.3.1 an die 8 Akte gekoppelt ⇄ 13 Abschnitt 3 ✅
- 9.3.2 Diamant = Stein aus dem Ring seiner Frau ⇄ 1.4.2 ✅ (entschieden 30.11.)
- 9.3.3 Finale: Herbert am Baggersee ⇄ 8.3.1 ✅
- 9.3.4 Geschichte in der Welt: Fotos, Zeitung, Radio ⇄ 7.2 ✅

## 10 Koop ✅ (Phase 7, Spec 19)
### 10.1 Gemeinsames Werk
- 10.1.1 Gemeinsam: Berg, Kasse, Skilltree, Fuhrpark, Chef ✅
- 10.1.2 Persönlich: Figur, Werkzeug, Behälter, Kosmetik ✅ · 2–4 Spieler (entschieden)
- 10.1.3 Rollen ergeben sich (graben, bauen, sortieren, fahren) ⇄ 2, 3, 4.1, 3.4 ✅
### 10.2 Koop-Momente
- 10.2.1 Steine zuwerfen ⇄ 2.2 ✅
- 10.2.2 Chef-Anruf über Lautsprecher, wer rangeht entscheidet ⇄ 9.2 ✅
- 10.2.3 Blackjack als Mehrspieler-Tisch ⇄ 7.4.2 ✅
- 10.2.4 Ping + Emotes ⇄ 4.4 ✅
- 10.2.5 Gemeinsame große Momente (Diamant, Baggersee) ⇄ 1.4.2, 8.3 ✅
### 10.3 Technik
- 10.3.1 Befehle durch `GameSession` ab Phase 1 ✏️ (Sinn-Prüfung: sonst später Umbau aller Systeme) ✅
- 10.3.2 Host-Autorität, Berg als Säulen-Anzahl ⇄ 1.1.1 ✅
- 10.3.3 Physik-Steine nur beim Host ⇄ 1.1.5 ✅
- 10.3.4 0 €: Netcode + EOS/Unity Relay, Einladungs-Code ✅
- 10.3.5 ~~Öffentliche Lobbys~~ ❌ (entschieden 30.11.: nur Freunde per Code)
