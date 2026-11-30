# Gesamtkonzept „Der Weg des Steins“ (2026-11-30)

Fasst alle Wünsche vom 30.11. zusammen (gestapelter Berg, Bänder wie Moon Sweepers, Verkauf erst im Silo,
Steingrößen, nützlichere Maschinen, handgemachter Look, hochwertige UI) und macht daraus **ein** Konzept,
das das ganze Spiel trägt. Einzelheiten je Teil: [12_STEINBERG_UND_BAENDER.md](12_STEINBERG_UND_BAENDER.md),
abhakbare Liste: `docs/WORKLOG.md` (Blöcke A–H). Nur Planung, kein Code.

---

## 1. Der rote Faden

> **Jeder Stein, den du siehst, ist ein Stein, den du zählst – und du siehst seinen ganzen Weg.**

Berg → Hand oder Maschine → Band → Stationen → Silo → Kunde. Jede Station dieses Wegs ist sichtbar, anfassbar und
hörbar. Geld entsteht erst am Ende (Silo). Daraus folgt fast alles andere:

| Wunsch | Was er zum roten Faden beiträgt |
|---|---|
| Gestapelter Berg (D) | Der Weg beginnt mit einem echten Stein an einem festen Platz, nicht mit einer Oberfläche |
| Steingrößen (E) | Der Stein hat eine Eigenschaft, die über den Weg entscheidet (wer ihn tragen kann, wohin er muss) |
| Verkauf erst im Silo (A) | Der Weg hat ein Ziel; Bänder werden Teil des Spiels statt Abkürzung |
| Bänder wie Moon Sweepers (B, C) | Der Spieler baut den Weg selbst |
| Maschinen nützlicher (F) | Maschinen übernehmen Abschnitte des Wegs, jede mit eigener Rolle |
| Handgemachter Look (G) | Jede Station des Wegs sieht benutzt und glaubwürdig aus |
| Hochwertige UI (H) | Die Welt zeigt den Weg selbst (Displays, Klemmbrett, Silo-Tafel), das HUD bleibt klein |

## 2. Neue Ideen, die erst durch das Zusammenspiel entstehen

1. **Geologie in Schichten.** Weil jeder Stein eine Lage hat (D), kann die Tiefe etwas bedeuten: oben Sand und
   Kiesel, in der Mitte Steine, unten Brocken, im Kern Findlinge und Funde. Tiefer graben = andere Steine, andere
   Werkzeuge, mehr Wert. Der Berg erzählt beim Abtragen.
2. **Jedes Werk eine andere Geologie (Prestige).** Werk 1 Flusskies (rund, bunt), Werk 2 Kalkstein (hell, kantig),
   Werk 3 Granit (gesprenkelt, schwer, viele Findlinge), Werk 4 Marmor (Politur lohnt sich besonders). Prestige
   bringt dann nicht nur Zahlen, sondern neue Optik, neue Mischung und neue Kettenideen – gegen das Kritikmuster
   „nach 3–11 h ist Schluss“ (10_VORBILDER.md).
3. **Körnung = echte Größe.** Sieb sortiert nach Steingröße (E) auf Weichen (C) in mehrere Silos (Silo-Ring #25).
   Aufträge auf dem Klemmbrett (H) wollen „40 Brocken gewaschen“ → der Spieler baut eine eigene Linie dafür.
4. **Stau ist ein Rätsel, kein Fehler.** Sichtbarer Rückstau (B) + Display an der Station (H) zeigt, wo die Linie
   bremst. Lösung: Ausbau der Station, zweite Linie, Weiche – das ist das Fabrikspiel, das Find The Needle lobt.
5. **Maschinen als Kollegen.** Jede Maschine hat eine Aufgabe auf dem Weg (F): Bagger löst Hänge, Radlader fährt
   Brocken zum Trichter, Greifarm sortiert Funde vom Band. Fahrer-Namen am Typenschild, Funkspruch bei Stillstand
   („Mulde voll, Chef!“) – Leben statt Statistik.
6. **Ton je Größe.** Kiesel klickern, Steine klacken, Brocken poltern, Findlinge dröhnen (dumpfer Schlag + Kamera-
   wackeln). Auf dem Band hört man, was gerade läuft.
7. **Silo als Bühne.** Anzeigetafel am Silo: „Heute verkauft“, Rekord, aktueller Strom/min. Münzen fliegen von dort
   ins HUD. Der Ort, an dem der Weg endet, fühlt sich wie ein Ziel an.
8. **Bildmomente für Trailer/Store.** Ein Stein rollt von der Abbruchkante; ein Findling fällt auf das Band; eine
   Linie mit Rückstau leuchtet rot; Abendlicht über dem halb abgetragenen Berg. Liste führen, Belege danach planen.

## 3. Bogen eines Werks (Spielablauf)

| Akt | Spieler tut | Neu dabei | Ziel-Zeit (Bot) |
|---|---|---|---|
| 1 Hand | einen Stein greifen, zum Silo tragen | Kiesel/Steine, Silo verkauft | erster Kauf < 30 s |
| 2 Behälter | Taschen → Eimer → Schubkarre | Brocken tragbar | Eimer < 3 min |
| 3 Erstes Band | Bauwerkzeug, Steine aufs Band werfen | Weg wird gebaut, Geld kommt verzögert | erstes Band < 15 min |
| 4 Maschinen | Greifarm, Minibagger mit Band-Ausgang | Maschinen > 50 % Einkommen | 30 min |
| 5 Verarbeitung | Brecher (Brocken → Splitt), Sieb, Wäsche | Stau, Ausbau, zweite Linie | 45–60 min |
| 6 Logistik | Weichen, Silos je Körnung, Aufträge | Klemmbrett-Aufträge mit Größe/Stufe | 1–2 h |
| 7 Großgerät | Findlinge, Sprengen, Kran, Kern des Bergs | Diamant-Suche im letzten Drittel | 2–3,5 h |
| 8 Werk verkaufen | Prestige → neue Geologie | andere Steine, Optik, Mischung | – |

Messgrößen bleiben die bekannten: längste Kaufpause in Stunde 1 ≤ 300 s, keine Pause > 3 min später,
Maschinenanteil 50/75/90 % nach 30 min/1 h/2 h.

## 4. Was jeder Teil am Ende können muss (Abnahme)

- **A Silo-Verkauf:** kein Geld ohne Ankunft im Silo; Bänder speichern ihren Inhalt; Offline-Ertrag stimmt.
- **B Bandsteine:** man kann einen einzelnen Stein aufs Band werfen und ihm bis ins Silo folgen; Stau sichtbar.
- **C Bauwerkzeug:** Band von der Abbaukante aufs Silodach in < 1 min gebaut, ohne Anleitung verständlich.
- **D Stapel-Berg:** nirgends sichtbare „Masse“ beim Graben; ein Stein rollt nur kurz; 60 FPS auf „mittel“.
- **E Größen:** vier Größen auf einen Blick unterscheidbar (Form, Ton, Wert-Popup).
- **F Maschinen:** keine Maschine steht länger als 30 s ohne angezeigten Grund.
- **G Look:** jedes Haupt-Asset besteht den Vergleich mit dem Referenzfoto (Detail-Checkliste abgehakt).
- **H UI:** jeder Bildschirm hat Vorher/Nachher-Beleg; nichts springt; lesbar auf 1280×800 (Steam Deck).

## 5. Reihenfolge in Phasen (jede endet spielbar)

Zwei Spuren laufen parallel: **Spiel-Spur** (Mechanik) und **Kunst-Spur** (Look/UI), damit Optik nicht bis zum
Schluss wartet.

| Phase | Spiel-Spur | Kunst-Spur |
|---|---|---|
| 1 | A Verkauf im Silo + B Bandsteine/Werfen/Stau (mit heutigen Bändern) | H Tokens + Schriften; G Referenz-Boards, Radlader nach Checkliste |
| 2 | C Bauwerkzeug | G Förderband + Stationen nach Checkliste; H Stations-Displays, Silo-Tafel |
| 3 | E Steingrößen + F Maschinenrollen (erst im Bot, dann im Spiel) | G Greifarm/Minibagger; H Shop mit 3D-Vorschau |
| 4 | D gestapelter Berg + Geologie-Schichten (eigener Zweig, Leistung zuerst) | G Silo/Container, lebendige Welt (Requisiten) |
| 5 | Logistik: Weichen, Silo je Körnung, Größen-Aufträge | H Klemmbrett/Funkgerät, Hauptmenü 3D |
| 6 | Prestige-Geologien (Werk 2–4) | G Material-/Farbsätze je Geologie; Trailer-Bildmomente |

Abhängigkeiten: A vor B (Wert pro Bandstein); B vor C (Bauwerkzeug braucht echte Bandsteine); E vor F (Rollen
hängen an Größen); D nach E (Stapel kennt Größen); Logistik nach C+E.

## 6. Querschnitt

- **Spielstand:** eine Umstellung auf v4 für alles (Bandinhalte, Bandnetz, Maschinenstufen, Werks-Geologie) statt
  mehrerer kleiner – Steine selbst brauchen keinen Speicher (aus Säule + Nummer berechnet).
- **Leistung (Budget):** Berg nah ~70k Instanzen, Bänder ≤ 3.000 Bandsteine sichtbar, 50 Maschinen; Grafikstufe
  „niedrig“ halbiert alles. Immer im Windows-Build messen.
- **Ton:** FMOD bleibt geplant (09_ENTSCHEIDUNGEN.md); Größen-Klänge, Band-Rollen, Silo-Einlauf als eigene Events.
- **Lernziele:** Einstieg erzählt den Weg („Bring einen Stein ins Silo“ → „Wirf ihn aufs Band“ → „Bau den Weg“).
- **Erfolge:** am Weg orientiert (erster Stein im Silo über ein Band, erster Stau gelöst, erster Findling verkauft,
  Linie mit allen Stationen) – eigene Namen, nicht von Vorbildern übernommen.

## 7. Widersprüche, die ich beim Durchdenken gefunden habe

1. **Budget 0 €** (09_ENTSCHEIDUNGEN.md) vs. Vorschlag „Modelle kaufen / 3D-Artist“ (Block G). → Korrektur: nur
   kostenlose Quellen (Poly Haven, Kenney, Quaternius CC0; Sketchfab nur CC0/CC-BY mit Namensnennung) + eigene
   Blender-Arbeit nach Detail-Checkliste. Mehr Zeit statt Geld.
2. **Stil „stilisiert, gemütlich“** (07_QUALITAET.md) vs. Wunsch „gut und realistisch“. → Vorschlag: glaubwürdige,
   realistische Details und Materialien, aber warme Farben und weiche Formen – „liebevoll realistisch“ statt
   Fotorealismus. Bitte bestätigen.
3. **11_VERARBEITUNG.md** sagt „Engpass → Rest läuft unverarbeitet durch, Kreise verboten“; neu: Stau + Kreise
   erlaubt. → 11 wird beim Umbau angepasst (steht in der To-do-Liste).
4. **Körnungen Sand/Feinkies/Grobkies/Zierkiesel** passen nicht zu 20-cm-Steinen. → durch Größen ersetzen; Sand
   entsteht neu im Brecher (Splitt + Sand als Nebenprodukt).
5. **Radlader-Schaufel mit 1.200 Steinen** (alter offener Punkt) passt nicht zu „jeder Stein echt“ und zum Band-
   Tempo. → Schaufel fasst je nach Größe 20–60 echte Steine; großer Strom über „1 Bandstein = k Steine“.

## 8. Entscheidungen, die noch bei dir liegen

- Silo verkauft sofort (Vorschlag) oder füllt sich und braucht einen Lkw?
- Skilltree: Sternennebel behalten oder Bauplan-/Blaupausen-Look?
- Stil: „liebevoll realistisch“ wie oben in Ordnung?
- Steingrößen-Mischung (55/30/12/3 %) und Geologie je Werk – passt die Richtung?
