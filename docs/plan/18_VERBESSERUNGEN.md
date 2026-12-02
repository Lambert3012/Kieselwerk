# Verbesserungen, Neues und Wichtiges (Ideen-Runde 2026-12-02)

Stand vorher: Block F läuft, die Kern-Tests sind grün (dotnet 119/119). Diese Liste ergänzt
[15_IDEEN_NETZ.md](15_IDEEN_NETZ.md) und [16_UMSETZUNG.md](16_UMSETZUNG.md). Sie wiederholt nichts, was dort schon
geplant ist. Wo eine Idee an etwas Bestehendes anschließt, steht ein ⇄ mit der Nummer im Ideen-Netz.

**Gestrichen (Nutzer, 02.12.):** Der **Greifarm sortiert nicht** am Band, weder Funde noch Sorten. Die Sortier-Leiter
hat damit nur noch zwei Stufen: Leseband (Hand) → Sortieranlage (Düsen + Weiche). Der Greifarm bekommt eine andere
Rolle (siehe N1).

Markierung: **☁** geht in einer Cloud-Sitzung (Kern, dotnet, Bot, Doku) · **🖥** braucht den PC (Unity/Blender/Figma).
Aufwand: S = unter einem Abend, M = ein bis zwei Sitzungen, L = mehr.

---

## A. Wichtig: fehlt noch für ein veröffentlichbares Spiel

| # | Was | Warum | |
|---|---|---|---|
| A1 | **Automatische Tests bei jedem Push** (GitHub Actions: `dotnet test` + Bot-Kurzlauf) | Bis jetzt laufen die Tests nur, wenn jemand daran denkt. Jede Balance-Änderung kann still etwas kaputt machen. | ☁ S |
| A2 | **Balance-Wächter:** Bot-Kennzahlen (erster Bandkauf, längste Pause, Maschinen-Anteil, Berg %) als Test mit Toleranz | Die Werte stehen heute nur in Berichten unter `docs/balance/`. Ein Test schlägt Alarm, wenn sie kippen. | ☁ S |
| A3 | **„Was als Nächstes?“-Hinweis** aus der Bot-Logik: Der Bot weiß schon, was sich gerade am meisten lohnt. Er schlägt es im HUD dezent vor (abschaltbar). | Neue Spieler hängen im Mittelspiel. Die Logik dafür gibt es schon. | ☁+🖥 M |
| A4 | **Kaufvorschau „+X €/min“** an jedem Ausbau (Band-Stufe, Maschinen-Stufe, Skill), vom Kern berechnet | Kernfrage in jedem Incremental-Spiel: „Lohnt sich das?“. Heute zeigt das Spiel nur den Preis. | ☁+🖥 M |
| A5 | **Steam-Demo zuschneiden:** endet z. B. nach der ersten Maschinen-Stufe II mit Rückblick; der Spielstand lässt sich ins volle Spiel übernehmen | Next Fest und Wunschlisten laufen über die Demo. | ☁+🖥 M |
| A6 | **Fremde spielen lassen (erste 15 min):** 3–5 Leute, Bildschirm aufnehmen, Stellen notieren, an denen sie hängen | Wir kennen das Spiel zu gut. Bot-Läufe ersetzen keine Menschen. | Nutzer |
| A7 | **Barrierefreiheit:** Farbenblind-Modus (Band-Stufen schwarz/orange/blau/rot und Sorten-Farben zusätzlich mit Form oder Muster), Untertitel für Funksprüche, Graben umschalten statt gedrückt halten, UI-Größe | Steam-Seite und Steam Deck, außerdem gute Presse. Rot/Orange ist heute schwer unterscheidbar. | 🖥 M |
| A8 | **Tastenbelegung frei wählbar** + Gamepad-Belegung in den Einstellungen anzeigen | E/B/G/R/U/Q/T/M sind schon sehr viele Tasten (Risiko 8 in 13). | 🖥 M |
| A9 | **Englisch vollständig prüfen:** Alle Texte in `Texts.cs` mit EN; LED-Tafel und Bild-Beschriftungen sind noch deutsch | Englisch ist Pflicht für Steam, der Schalter `english` existiert schon. | ☁ S + 🖥 S |
| A10 | **„Fehler melden“-Knopf** im Pause-Menü: packt `Player.log`, Einstellungen und Spielstand in eine Zip-Datei im Spielstand-Ordner | Ohne Logs sind Fehlerberichte von Testern wertlos. | 🖥 S |
| A11 | **Mehrere Spielstände + Steam Cloud** (heute ein Stand + `.bak`) | Prestige und neue Werke brauchen ohnehin Slots. | ☁+🖥 M |
| A12 | **`GameRoot.cs` aufteilen** (2.365 Zeilen): Bau-Modus, Speichern, Eingabe, Tür und Trichter-Umsetzen in eigene Klassen | Jede neue Funktion landet heute dort, Fehler werden teurer. | 🖥 M |

## B. Verbessern: was es schon gibt, besser machen

| # | Was | Warum | |
|---|---|---|---|
| B1 | **Sammelbefehle im Fuhrpark:** „alle stillen Maschinen an diesen Trichter“, „alle Greifarme auf Stufe II“, Kaufen ×1/×10/max | Im WORKLOG schon als Engpass genannt: Umsetzen ist Einzelarbeit, der Maschinen-Anteil bleibt deshalb bei ~80 %. | ☁+🖥 M |
| B2 | **Karte als Leitstand:** Maschinen als Symbole mit Zustand (gräbt / wartet / Mulde voll), Bänder nach Auslastung eingefärbt, Engpass rot; Klick zeigt die Info | Der Überblick fehlt, sobald 30+ Maschinen laufen. ⇄ 5.2.2 Arbeitsbereich zeichnen (gleiche Karte) | 🖥 M |
| B3 | **Meldungs-Protokoll** im Büro (letzte 50 Meldungen) und Meldungen stapeln statt überschreiben | Hinweise wie „STAU“ oder „Mulde voll“ verschwinden, bevor man sie liest. | 🖥 S |
| B4 | **Verlauf €/min** als kleine Kurve im HUD oder auf der Silo-Tafel (letzte 10 min) | Wachstum sichtbar machen ist im Incremental-Spiel der halbe Spaß. ⇄ 6.1.3 | 🖥 S |
| B5 | **Rückkehr-Bericht nach Offline-Zeit** wie ein Lieferschein: Steine, Euro, Engpass („Band 3 war 4 h voll“) | Die Nachtschicht rechnet schon. Nur sehen sollte man sie. ⇄ Lagebericht in PR „Lore und Pausenraum“ | ☁+🖥 S |
| B6 | **Bau-Modus: Rückgängig (Strg+Z)** und Bandpreis je Meter (WORKLOG Punkt 5) gemeinsam bauen | Beides fasst dieselbe Stelle an (`BeltNetwork`, Preis). | ☁+🖥 M |
| B7 | **Späte Hand-Arbeit sinnvoll machen statt nur flacher:** Hand = Leseband, Funde, Kernfels, Druse; Massenware macht die Maschine | Löst das 90-%-Ziel über Rollen statt über Zahlen. ⇄ WORKLOG Punkt 3 | ☁ M |
| B8 | **Maschinen- und Kran-Geräusche** (Hydraulik, Diesel, Warnhupe) – steht seit Längerem offen | Ohne Ton wirken die Maschinen wie Spielzeug. | 🖥 M |

## N. Neu: Ideen, die noch nirgends stehen

| # | Was | Warum / Verb | |
|---|---|---|---|
| N1 | **Greifarm wird „Aufräumer“:** sammelt im Umkreis lose Steine ein – daneben geworfene, vom Band gefallene, beim Kippen verstreute – und legt sie zurück aufs Band oder in den Trichter | Ersetzt das Sortieren. Echte eigene Rolle (die Hand will das nicht machen), nutzt die Physik-Steine und hält den Hof sauber. | ☁+🖥 M |
| N2 | **Grundwasser:** Wer tief gräbt, stößt auf Wasser, das Loch läuft langsam voll. Eine Pumpe kaufen und mit Schlauch aufstellen. | Neues Hindernis mit Werkzeug, kündigt das Finale (Baggersee) früh an. ⇄ 8.3.1 | ☁+🖥 L |
| N3 | **Naturschutz-Sperrzone:** Ein Uhu brütet in der Bergwand. Der Bereich ist für X Spielminuten gesperrt (Absperrband). Danach fliegen die Jungen aus und es gibt einen kleinen Bonus. | Bringt Abwechslung beim Planen der Bänder, zeigt Haltung, ist ein schöner Moment. Echte Kiesgruben kennen das. | ☁+🖥 M |
| N4 | **Archäologischer Fund:** römische Münze oder Mammutzahn → Baustopp im Feld, die Archäologin kommt mit dem Auto, gräbt mit Pinsel, zahlt Finderlohn und der Fund landet in der Vitrine | Seltenes Ereignis mit Geschichte. ⇄ 1.4 Funde, 8.2 Vitrine | 🖥 M |
| N5 | **Werkshund** (z. B. „Schotter“): läuft mit, bellt an Stellen mit Fund in der Nähe, buddelt kurz; man kann ihn streicheln | Charme und Steam-Kapselbild. Kann die Fund-Drohne früh ersetzen oder ergänzen. | 🖥 M |
| N6 | **Kunden-Lkw-Schlange am Silo** wächst mit dem Umsatz: 1 Lkw bei 10 €/min, 6 Lkw mit Hupen bei 10.000 €/min | Fortschritt diegetisch zeigen, ohne Zahl. ⇄ 6.2.3 Kunden-Lkw als Kulisse | 🖥 S |
| N7 | **Leitstand-Container (spätes Spiel):** Werk von oben steuern (Monitore, Kamera am Mast), Maschinen zuweisen, Bänder ansehen. Wechsel Ego ↔ Leitstand. | Das Spiel wird im späten Verlauf zum Management-Spiel und belohnt das Wachstum. ⇄ B2 (gleiche Daten) | 🖥 L |
| N8 | **„Dein Stein“:** einen beliebigen Stein markieren (Farbtupfer) und ihm per Kamera folgen, bis er im Silo landet; gilt auch für den Diamanten | Erzählt den roten Faden „Der Weg des Steins“ wörtlich, gut für Trailer und Clips. | 🖥 M |
| N9 | **Fotomodus** (freie Kamera, Zeit anhalten, Filter, Logo aus) | Spieler teilen Bilder, Material für die Steam-Seite. | 🖥 S |
| N10 | **Werk gestalten:** Name am Torschild, Lackfarbe der Maschinen wählen (Stufe III bleibt rot als Zeichen), Aufkleber | Bindung ans eigene Werk, kostet keine Balance. | 🖥 M |
| N11 | **Auflagen beim neuen Werk (Prestige-Würze):** „Lärmschutz: keine Nachtschicht“, „Nur 3 Bänder“, „Hand zählt doppelt“ – freiwillig, gibt mehr Ruf-Sterne | Wiederspielwert ohne neue Inhalte. ⇄ 8.4 | ☁ M |
| N12 | **Rekord-Tafel im Büro:** schnellstes Werk, meiste €/min, längste Linie, Diamant gefunden nach X min | Ziele neben dem Geld, ergänzt die Werks-Statistik (14 §6). | ☁+🖥 S |
| N13 | **Ruhemodus nach dem Finale:** Baggersee bleibt begehbar (Angeln, Steine flitschen lassen = Werfen-Verb wiederverwendet) | Weicher Ausklang statt harter Schnitt. ⇄ 8.3.1.1 | 🖥 M |
| N14 | **Glücksstein-Tag (Ereignis):** Für 2 Minuten glitzert ein Feld, dort gibt es seltene Sorten ×5; das Funkgerät meldet es | Kurze Spitzen im Mittelspiel gegen Leerlauf. Nicht zu oft (höchstens alle 20 min). | ☁+🖥 S |
| N15 | **Steinschlag-Warnung ohne Gefahr:** Überhang beim Untergraben knackt und rieselt vorher, dann rutscht er (Mini-Lawine 4.3) | Hörbare Vorwarnung macht das Rutschen zu einem Moment statt einem Zufall. | 🖥 S |

## T. Technik und Werkzeuge

| # | Was | |
|---|---|---|
| T1 | Bot-Bericht als Diagramm (HTML/SVG) statt nur Text, z. B. €/min und Maschinen-Anteil über 2 h | ☁ S |
| T2 | Spielstand-Tests mit echten alten Ständen (v2/v3/v4) als Testdaten im Repo | ☁ S |
| T3 | Leistungs-Budget je System als Tabelle + `-kwbench` nach jeder Phase im Windows-Build (GPU-Puffer steht schon im WORKLOG) | 🖥 S |
| T4 | `.mat`-Änderungen aus dem Play-Modus automatisch verwerfen (Git-Hook oder Editor-Skript), statt sich vor jedem Commit daran zu erinnern | 🖥 S |

---

## Empfehlung: Reihenfolge

1. **A1 + A2** (Tests bei jedem Push, Balance-Wächter) – klein, in der Cloud machbar, schützt alles Folgende.
2. **N1 Greifarm als Aufräumer** + **B7 späte Hand-Arbeit** – löst Block F Punkt 2 und 3 ohne Sortieren.
3. **B1 Sammelbefehle** + **A4 Kaufvorschau** – größte Wirkung auf den Spielfluss.
4. **B6 Rückgängig + Bandpreis je Meter** (WORKLOG Punkt 5).
5. **A6 Fremde spielen lassen**, danach **A3 Hinweis-System** nach dem, was dabei auffällt.
6. Danach A5 (Demo), A7–A9 (Barrierefreiheit, Tasten, Englisch) vor dem Steam-Auftritt.
7. Aus „Neu“ zuerst die kleinen Charme-Stücke: **N6 Lkw-Schlange**, **N5 Werkshund**, **N9 Fotomodus**; die großen
   (N2 Grundwasser, N7 Leitstand) erst nach Phase 4.
