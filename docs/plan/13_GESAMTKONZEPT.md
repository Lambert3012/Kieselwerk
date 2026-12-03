# Gesamtkonzept „Der Weg des Steins“ (2026-11-30)

Fasst alle Wünsche vom 30.11. zusammen (gestapelter Berg, Bänder wie Moon Sweepers, Verkauf erst im Silo,
Steinsorten (jeder Stein gleich viel Platz), nützlichere Maschinen, handgemachter Look, hochwertige UI) und macht daraus **ein** Konzept,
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
| Steinsorten (E) | Jeder Stein braucht gleich viel Platz; seine Sorte entscheidet über Wert und Ziel (welches Silo) |
| Verkauf erst im Silo (A) | Der Weg hat ein Ziel; Bänder werden Teil des Spiels statt Abkürzung |
| Bänder wie Moon Sweepers (B, C) | Der Spieler baut den Weg selbst |
| Maschinen nützlicher (F) | Maschinen übernehmen Abschnitte des Wegs, jede mit eigener Rolle |
| Handgemachter Look (G) | Jede Station des Wegs sieht benutzt und glaubwürdig aus |
| Hochwertige UI (H) | Die Welt zeigt den Weg selbst (Displays, Klemmbrett, Silo-Tafel), das HUD bleibt klein |

## 2. Neue Ideen, die erst durch das Zusammenspiel entstehen

1. **Geologie in Schichten.** Weil jeder Stein eine Lage hat (D), kann die Tiefe etwas bedeuten: oben heller
   Flusskies, in der Mitte mehr Quarz, unten Achat-Adern, im Kern harter Kernfels mit Fossilien und Funden. Tiefer
   graben = andere Sorten, andere Werkzeuge, mehr Wert. Der Berg erzählt beim Abtragen.
2. **Jedes Werk eine andere Geologie (Prestige).** Werk 1 Flusskies (rund, bunt), Werk 2 Kalkstein (hell, kantig),
   Werk 3 Granit (gesprenkelt, viel Kernfels), Werk 4 Marmor (Politur lohnt sich besonders). Prestige
   bringt dann nicht nur Zahlen, sondern neue Optik, neue Mischung und neue Kettenideen – gegen das Kritikmuster
   „nach 3–11 h ist Schluss“ (10_VORBILDER.md).
3. **Körnung = Sorte.** Sieb sortiert nach Sorte (E) auf Weichen (C) in mehrere Silos (Silo-Ring #25).
   Aufträge auf dem Klemmbrett (H) wollen „40 Quarz gewaschen“ → der Spieler baut eine eigene Linie dafür.
4. **Stau ist ein Rätsel, kein Fehler.** Sichtbarer Rückstau (B) + Display an der Station (H) zeigt, wo die Linie
   bremst. Lösung: Ausbau der Station, zweite Linie, Weiche – das ist das Fabrikspiel, das Find The Needle lobt.
5. **Maschinen als Kollegen.** Jede Maschine hat eine Aufgabe auf dem Weg (F): Bagger löst Hänge, Radlader fährt
   große Mengen zum Trichter, Greifarm räumt lose Steine zurück aufs Band (Sortieren gestrichen 02.12.). Fahrer-Namen am Typenschild, Funkspruch bei Stillstand
   („Mulde voll, Chef!“) – Leben statt Statistik.
6. **Ton je Sorte.** Gewöhnliche Steine klacken, Quarz klingt hell, Fossilien bekommen einen Fund-Klang, Kernfels
   bricht dumpf (Kamerawackeln). Auf dem Band hört man, was gerade läuft.
7. **Silo als Bühne.** Anzeigetafel am Silo: „Heute verkauft“, Rekord, aktueller Strom/min. Münzen fliegen von dort
   ins HUD. Der Ort, an dem der Weg endet, fühlt sich wie ein Ziel an.
8. **Bildmomente für Trailer/Store.** Ein Stein rollt von der Abbruchkante; ein glitzernder Quarz fährt auf dem Band vorbei; eine
   Linie mit Rückstau leuchtet rot; Abendlicht über dem halb abgetragenen Berg. Liste führen, Belege danach planen.

## 3. Bogen eines Werks (Spielablauf)

| Akt | Spieler tut | Neu dabei | Ziel-Zeit (Bot) |
|---|---|---|---|
| 1 Hand | einen Stein greifen, zum Silo tragen | Kiesel/Steine, Silo verkauft | erster Kauf < 30 s |
| 2 Behälter | Taschen → Eimer → Schubkarre | erste Quarze | Eimer < 3 min |
| 3 Erstes Band | Bauwerkzeug, Steine aufs Band werfen | Weg wird gebaut, Geld kommt verzögert | erstes Band < 15 min |
| 4 Maschinen | Greifarm, Minibagger mit Band-Ausgang | Maschinen > 50 % Einkommen | 30 min |
| 5 Verarbeitung | Brecher (Stein → Splitt), Sieb nach Sorte, Wäsche | Stau, Ausbau, zweite Linie | 45–60 min |
| 6 Logistik | Weichen, Silos je Sorte, Aufträge | Klemmbrett-Aufträge mit Sorte/Stufe | 1–2 h |
| 7 Großgerät | Kernfels sprengen, Laser, Kran, Kern des Bergs | Diamant-Suche im letzten Drittel | 2–3,5 h |
| 8 Werk verkaufen | Prestige → neue Geologie | andere Steine, Optik, Mischung | – |

Messgrößen bleiben die bekannten: längste Kaufpause in Stunde 1 ≤ 300 s, keine Pause > 3 min später,
Maschinenanteil 50/75/90 % nach 30 min/1 h/2 h.

## 4. Was jeder Teil am Ende können muss (Abnahme)

- **A Silo-Verkauf:** kein Geld ohne Ankunft im Silo; Bänder speichern ihren Inhalt; Offline-Ertrag stimmt.
- **B Bandsteine:** man kann einen einzelnen Stein aufs Band werfen und ihm bis ins Silo folgen; Stau sichtbar.
- **C Bauwerkzeug:** Band von der Abbaukante aufs Silodach in < 1 min gebaut, ohne Anleitung verständlich.
- **D Stapel-Berg:** nirgends sichtbare „Masse“ beim Graben; ein Stein rollt nur kurz; 60 FPS auf „mittel“.
- **E Sorten:** jeder Stein genau 1 Platz; vier Sorten auf einen Blick unterscheidbar (Glanz, Ton, Wert-Popup).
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
| 3 | E Steinsorten + F Maschinenrollen (erst im Bot, dann im Spiel) | G Greifarm/Minibagger; H Shop mit 3D-Vorschau |
| 4 | D gestapelter Berg + Geologie-Schichten (eigener Zweig, Leistung zuerst) | G Silo/Container, lebendige Welt (Requisiten) |
| 5 | Logistik: Weichen, Silo je Sorte, Sorten-Aufträge | H Klemmbrett/Funkgerät, Hauptmenü 3D |
| 6 | Prestige-Geologien (Werk 2–4) | G Material-/Farbsätze je Geologie; Trailer-Bildmomente |

Abhängigkeiten: A vor B (Wert pro Bandstein); B vor C (Bauwerkzeug braucht echte Bandsteine); E vor F (Rollen
hängen an Sorten); D nach E (Stapel kennt Sorten je Tiefe); Logistik nach C+E.

## 6. Querschnitt

- **Spielstand:** eine Umstellung auf v4 für alles (Bandinhalte, Bandnetz, Maschinenstufen, Werks-Geologie) statt
  mehrerer kleiner – Steine selbst brauchen keinen Speicher (aus Säule + Nummer berechnet).
- **Leistung (Budget):** Berg nah ~70k Instanzen, Bänder ≤ 3.000 Bandsteine sichtbar, 50 Maschinen; Grafikstufe
  „niedrig“ halbiert alles. Immer im Windows-Build messen.
- **Ton:** FMOD bleibt geplant (09_ENTSCHEIDUNGEN.md); Sorten-Klänge, Band-Rollen, Silo-Einlauf als eigene Events.
- **Lernziele:** Einstieg erzählt den Weg („Bring einen Stein ins Silo“ → „Wirf ihn aufs Band“ → „Bau den Weg“).
- **Erfolge:** am Weg orientiert (erster Stein im Silo über ein Band, erster Stau gelöst, erstes Fossil verkauft,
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
4. **Körnungen Sand/Feinkies/Grobkies/Zierkiesel** passen nicht zu 20-cm-Steinen. → durch Sorten ersetzen (jeder
   Stein gleich groß, Sieb trennt nach Sorte).
5. **Radlader-Schaufel mit 1.200 Steinen** (alter offener Punkt) passt nicht zu „jeder Stein echt“ und zum Band-
   Tempo. → Schaufel fasst ~40 echte Steine; großer Strom über „1 Bandstein = k Steine“.

## 8. Entscheidungen

Getroffen (30.11.):
- **Silo verkauft sofort** – kein Füllstand, kein Lkw-Zwang; der Lkw bleibt Kulisse für Aufträge.
- **Skilltree als Bauplan** – Blaupausen-Look passend zur Formensprache „Werk“ (Teil H).
- **Stil „liebevoll realistisch“** – glaubwürdige Details und Materialien, warme Farben, weiche Formen; kein Fotorealismus. Ersetzt in 07_QUALITAET.md „stilisiert“ als Richtung für Modelle/Materialien.
- **Bänder lassen sich upgraden** (mehr Spuren, schneller) – Stufen I–IV, siehe 12 Teil B.

Noch offen:
- Sorten-Mischung (90/8/1,8/0,2 %, Werte ×1/×3/×15/×100) und Geologie je Werk – passt die Richtung?
- ~~Steingrößen~~ entschieden: jeder Stein braucht gleich viel Platz (30.11.).

---

## 9. Was Probleme machen wird (Risiken, nach Schwere)

| # | Problem | Warum | Gegenmittel |
|---|---|---|---|
| 1 | **Treppen statt Hang** (D) | Säulen sind 1 × 1 m, Nachbarn dürfen bis 0,72 m (`reposeHeight`) höher sein → bei reinem Säulen-Stapeln sieht man 3–4 Lagen hohe Stufen | Steine nicht starr in der Säule, sondern auf die geglättete Oberfläche legen (bilinear, wie heute) und nur die Reihenfolge aus der Säule nehmen; oder Raster auf 0,5 m verfeinern. Vorher Prototyp |
| 2 | **Steine springen** (D) | Nimmt man einen Stein aus der Mitte der Säule, rücken alle darüber eine Nummer nach → neue Hash-Lage = sichtbarer Sprung | Nur freiliegende Steine greifbar; nachrückende Steine weich hinübergleiten lassen; Identität beim Nachrücken mitnehmen statt neu würfeln |
| 3 | **Steine doppelt oder verloren** (A, B) | Ein Stein ist mal im Berg, in der Hand, als Physik-Stein, auf dem Band, in der Mulde. Rollt er vom Band und wird neu gegriffen, kann er doppelt zählen | Eine Buchführung für alle Orte („unterwegs“-Konto im Kern), jeder Physik-Stein hat genau eine Buchung; Test: Summe aller Orte = 5 Mio. zu jeder Zeit |
| 4 | **Leistung zusammen** (D+B+G) | Je für sich ok, zusammen nicht geprüft: ~70k Bergsteine + Schatten, Bandsteine, 50 Maschinen, Volumetrie, mehr Details je Modell; Steam Deck als Ziel | Leistungsbudget je System, früh im Windows-Build messen; ggf. GPU-gesteuertes Zeichnen (RenderMeshIndirect + Compute-Culling) statt CPU-Listen |
| 5 | **Spätes Spiel vs. Einzelsteine** (B, E) | Maschinen schaffen hunderte Steine/s, ein Band ~4/s (Stufe IV ~36/s) | Band-Upgrades I–IV, mehrere Linien, erst danach „1 Bandstein = k Steine“ ehrlich anzeigen; Bot prüft, dass Bänder nie der einzige Engpass sind |
| 6 | **Umfang** | 9 Blöcke, ~90 Punkte, viel davon braucht Unity und eigenes Ansehen; Cloud-Sitzungen haben weder Unity noch die Bilder (Screenshots liegen dort nur als LFS-Platzhalter) | Phasen strikt einhalten, jede endet spielbar; Umbauten mit Unity nur in Sitzungen mit verbundenem PC |
| 7 | **Bauen im Gelände** (C) | Berg ändert sich ständig: Steine rollen aufs Band, Abbaukante wandert, Bänder schneiden ins Gelände | Steine auf dem Gurt = Bandsteine (gewollt); Stützen passen sich an; Band nicht durch Gelände bauen lassen; Umsetzen billig |
| 8 | **Steuerung überladen** | E, B, F, R, Q, M, Strg+Mausrad, Bauwerkzeug, Gamepad | Kontext-Prompts mit Tastenkappe, ein Bau-Modus mit eigener Belegung, Gamepad-Belegung vorab festlegen |
| 9 | **Balance kippt mehrfach** | Silo-Verzögerung, Sortenwerte, Maschinenrollen, Bandpreis je Meter ändern alles gleichzeitig | Je Phase Bot-Lauf; Bot lernt Bänder mit Laufzeit, Sorten und Stau |
| 10 | **Spielstand v4** | Alte Stände haben Trichter, Halden je Körnung, Radlader-Schaufel mit 1.200 | Umwandlung je Feld beschreiben + Test mit echten alten Ständen; zur Not alten Stand beiseitelegen (wie bei v2) |
| 11 | **Look aus freien Quellen** (G) | 0 €: Scans und eigene Modelle passen im Stil oft nicht zusammen; CC-BY braucht Namensnennung | Gemeinsame Material-/Farbregeln, alle Assets durch denselben Shader; Liste der Lizenzen (Credits-Seite) |
| 12 | **Funde wandern** (D) | Diamant steckt in einem Stein; Rutschen ändert Säule/Nummer | Fund an die Stein-Identität binden und beim Rutschen mitnehmen; Test |
| 14 | **Koop nachrüsten** (19) | Systeme ändern heute den Zustand direkt; Netz später = Umbau überall | Ab Phase 1 jede Änderung als Befehl durch `GameSession`; Koop erst nach dem Kern (Phase 7) |
| 13 | **Tests brechen** | PlayMode-/Agent-Tests (FeelTest, StationCheck …) bauen auf heutigen Bändern/Verkauf auf | Tests je Phase mit umbauen, nie abschalten |

**Zuerst klären (kleine Prototypen vor dem Umbau):** #1 Treppen, #2 Springen, #3 Buchführung, #4 Leistung.
Wenn #1 oder #4 scheitern, wird Teil D kleiner (z. B. echte Stapel nur im Nahbereich).
