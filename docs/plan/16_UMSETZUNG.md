# Umsetzungsplan „Der Weg des Steins“ (Stand 2026-11-30, Planung abgeschlossen)

Das ist der Fahrplan für die Bau-Sitzungen. Die Planung vom 30.11. ist fertig. Was gebaut wird, steht hier in der
richtigen Reihenfolge; das **Warum** steht in den Konzepten:

| Dokument | Rolle |
|---|---|
| [13_GESAMTKONZEPT.md](13_GESAMTKONZEPT.md) | roter Faden, Spielbogen, Phasen, Risiken, Entscheidungen |
| [15_IDEEN_NETZ.md](15_IDEEN_NETZ.md) | alle Ideen mit Urteil (gilt vor 14) |
| [12_STEINBERG_UND_BAENDER.md](12_STEINBERG_UND_BAENDER.md) | Detail-Spec Teile A–H |
| [14_UPGRADES_UND_FEATURES.md](14_UPGRADES_UND_FEATURES.md) | ursprünglicher Katalog (nur noch Nachschlagen) |
| `docs/WORKLOG.md` | abhakbare Liste (Blöcke A–L) |

## Getroffene Entscheidungen (30.11.)
- Stein gut 20 cm, **jeder Stein gleich viel Platz**, 5 Mio. bleiben; Abwechslung über **Sorten**.
- **Bänder transportieren und verarbeiten nur**; **Silo verkauft sofort**, sobald ein Stein hineinfällt.
- Bänder bauen wie in Moon Sweepers; **Band-Stufen I–IV** (schneller, mehr Spuren).
- Skilltree als **Bauplan** (Blaupause). Stil **„liebevoll realistisch“**. Budget **0 €** (freie Assets).
- Arbeitsweise: Planung in Cloud-Sitzungen ohne Code; **Bauen mit Unity am PC** (Remote Control).
- Noch offen: Sorten-Mischung (90/8/1,8/0,2 %) und Geologie je Werk – Startwerte, im Bot prüfen.

## Regeln für jede Bau-Sitzung
1. Erst den Schritt hier lesen, dann bauen. Pro Schritt ein Commit (oder wenige).
2. Kern-Logik in `KW.Core` (ohne Unity) + dotnet-Tests; Darstellung in `KW.Presentation`.
3. Tests nie abschalten; PlayMode-/Agent-Tests mit umbauen.
4. Am Ende jedes Schritts: Abnahme-Satz prüfen, Beleg-Screenshot, WORKLOG abhaken.
5. Neue Upgrades nur nach der Regel „Verb, Entscheidung oder Bild – keine reinen Prozent“.
6. **Koop-fähig bauen (18_MEHRSPIELER.md):** jede Zustandsänderung als Befehl durch `GameSession`, jede Änderung als Ereignis – auch wenn Koop erst in Phase 7 kommt.

---

## Phase 0 – Prototypen (Risiken zuerst, WORKLOG Block J) · braucht Unity

| Schritt | Was | Fertig, wenn |
|---|---|---|
| 0.1 | Treppen-Prototyp: Säulen-Stapel vs. Steine auf geglätteter Oberfläche vs. 0,5-m-Raster (Testszene, ein Hang) | Bildvergleich entschieden, Variante notiert |
| 0.2 | Springen-Prototyp: Stein aus Säulenmitte nehmen, Nachrücken animiert | kein sichtbarer Sprung |
| 0.3 | Leistungs-Prototyp: 70k Steine + 3.000 Bandsteine + 50 Maschinen im Windows-Build | FPS je Grafikstufe notiert; Entscheidung CPU-Listen vs. RenderMeshIndirect |
| 0.4 | Buchführung entwerfen: Orte Berg/Hand/Physik/Band/Mulde/Station/„unterwegs“ | Kern-Klasse skizziert, Test „Summe konstant“ formuliert |
| 0.5 | Tastenbelegung Bau-Modus + Gamepad | Tabelle in 12 Teil C |

Wenn 0.1 oder 0.3 scheitert: Teil D wird kleiner (echte Stapel nur im Nahbereich).

## Phase 1 – Weg bis ins Silo (Blöcke A, B) · Kern ohne Unity möglich

| Schritt | Was | Code heute | Fertig, wenn |
|---|---|---|---|
| 1.1 | `BeltNetwork` im Kern: Abschnitte, Bandsteine (Position, Wert, Aussehen, Sorte), Tick, „im Silo angekommen“ | neu in `Core/Economy`; ersetzt Verkauf in `GameSession.SellBagInto`, `Machines.SellOverBelt` | dotnet-Test: Geld erst bei Ankunft |
| 1.2 | Stau: aufrücken, rückwärts stauen, Station-Bunker voll | `Stations.cs` (heute „Rest läuft durch“) | Test: Stau ohne Verlust |
| 1.3 | Buchführung über alle Orte (aus 0.4) | `PebbleField` + neu | Test: Summe = 5 Mio. |
| 1.4 | Spielstand v4 (Bandinhalte; alte Trichter → Linie) | `Core/Save/SaveSystem.cs` | Test mit altem v3-Stand |
| 1.5 | Offline: min(Zufluss, Bandkapazität, Station) | `GameSession.RunOffline` | Test |
| 1.6 | Bandsteine zeigen, Werfen aufs Band, Eimer/Schubkarre kippen, Stein vom Band nehmen, Mitfahren | `BeltView.cs`, `LooseStones.cs`, `FirstPersonController.cs` | einen Stein werfen und ihm bis ins Silo folgen |
| 1.7 | Silo-Einlauf: Steine fallen sichtbar, Münzen fliegen, Anzeigetafel | `SiloRing.cs`, `Hud.cs` | Geld-Moment am Silo |
| 1.8 | Bot: Geld verzögert, Stau | `Tests/EditMode/BalanceSim.cs` | erste Bandkauf < 15 min, Pause ≤ 300 s |

Kunst-Spur parallel: UI-Tokens + Schriften (`KWTheme.tss`), Referenz-Boards in Figma, **Radlader nach Detail-Checkliste**.

Geschichte (17): erstes Telefonat als Einstieg, Wandtelefon im Container.

## Phase 2 – Weg bauen (Block C + Band-Stufen)

| Schritt | Was | Fertig, wenn |
|---|---|---|
| 2.1 | Bauwerkzeug: Klick–ziehen–Klick, Einrasten, ≤ 30 m, Höhe, Ecken, Stützen | Band Abbaukante → Silodach in < 1 min, ohne Anleitung |
| 2.2 | Geist grün/rot, Preis/Länge, Richtungspfeile; Rückgängig, Abbau, F drehen | jede Fehlplatzierung erklärt sich selbst |
| 2.3 | Teleskop-Ende jeder Linie | Linie folgt der Kante mit einem Handgriff |
| 2.4 | Band-Stufen I–IV, sichtbar/hörbar, langsamstes Stück bremst | Display nennt den Engpass |
| 2.5 | Bandwaage-Display | Steine/min + €/min ablesbar |
| 2.6 | Bot mit Bandpreis je Meter und Stufen | Ziele aus 13 Abschnitt 3 |

Kunst-Spur: Förderband + Stationen nach Checkliste, Stations-Displays, Silo-Tafel.

## Phase 3 – Sorten und Maschinenrollen (Blöcke E, F, Teile von L)

| Schritt | Was | Fertig, wenn |
|---|---|---|
| 3.1 | Sorten im Kern (Massenware) + Wert; Sammelstücke aus den Bergfunden getrennt | Bot hält den Wirtschafts-Schnitt |
| 3.2 | Sorten sichtbar/hörbar im Berg, Popup | vier Sorten auf einen Blick unterscheidbar |
| 3.3 | Sortier-Leiter Stufe 1: Leseband | seltene Sorte von Hand herauspicken macht Spaß |
| 3.4 | Maschinen: größere Mulde, endlos mit Band, Wartegrund + Funkspruch | keine Maschine steht > 30 s ohne Grund |
| 3.5 | Arbeitsbereich auf der Karte zeichnen, Maschine fährt nach | Maschinen ohne Babysitten |
| 3.6 | Rollen je Maschine, Stufen I–III, Hand-Kurve spät flacher | Bot: Maschinen 50/75/90 % |

Kunst-Spur: Greifarm/Minibagger nach Checkliste; Shop mit 3D-Vorschau.
Geschichte (17): Lageberichte mit Antwort-Wahl, Ziel bis zum nächsten Anruf, Anrufbeantworter.

## Phase 4 – Gestapelter Berg (Block D) · eigener Zweig

| Schritt | Was | Fertig, wenn |
|---|---|---|
| 4.1 | Variante aus 0.1 umsetzen, nur Sichtbares zeichnen | nirgends „Masse“ beim Graben |
| 4.2 | Greifen freiliegender Steine, weiches Nachrücken | kein Springen |
| 4.3 | Steinweises Rutschen 0,3–1 m, Mini-Lawine | Steine rollen nur kurz |
| 4.4 | Geologie-Schichten + Farbbänder an Lochwänden, Kernfels | Tiefe ist lesbar |
| 4.5 | Funde an Stein-Identität | Diamant wandert beim Rutschen mit |
| 4.6 | Ferne vereinfacht, Leistung messen | 60 FPS „mittel“ im Windows-Build |

Kunst-Spur: Silo/Container, lebendige Welt (Requisiten), Werkstatt als Einbau-Ort.

## Phase 5 – Logistik, Sammlung, Aufträge

Weichen + Zusammenführung, Silo je Sorte, Sortieranlage, Sorten-Aufträge mit Kunde, Vitrine + Sets, Sammler,
Werkzeuggürtel (Hammer/Lupe/Greifzange), Kernfels-Leiter, Steinsäge + Druse, Anbaugeräte.
Kunst-Spur: Klemmbrett/Funkgerät, Bauplan-Skilltree, Hauptmenü 3D.
Pausenraum (17): Spielautomat + Blackjack mit Spielgeld (sofort speichern, kein Sackgassen-Zustand); Fotos/Zeitung/Radio.

## Phase 6 – Werks-Ende und neue Werke

Renaturierung zum Baggersee, Werks-Rückblick mit Zeitraffer, Geologie je Werk (Flusskies, Kalkstein, Granit,
Marmor), Tag/Nacht. Geschichte (17): Herbert am Baggersee, Diamant-Geschichte, Anrufe in neuen Werken. Kunst-Spur: Material-/Farbsätze je Geologie, Trailer-Bildmomente.

---

## Phase 7 – Koop (18_MEHRSPIELER.md)

| Schritt | Was | Fertig, wenn |
|---|---|---|
| 7.1 | Netcode for GameObjects + EOS (oder Unity Relay), Einladungs-Code | zwei Rechner im selben Werk |
| 7.2 | Host führt `GameSession`, Gäste schicken Befehle; Berg als Säulen-Anzahl | Gast gräbt, beide sehen dasselbe |
| 7.3 | Bänder, Verkauf im Silo, Kauf, Bau, Maschinen im Netz | ganze Kette zu zweit spielbar |
| 7.4 | Ping, Emotes, Zuwerfen, Chef über Lautsprecher, Blackjack-Tisch | Koop-Momente funktionieren |
| 7.5 | Drop-in/out, Wiederverbinden, Balance je Spielerzahl, 4 Spieler | Abend zu viert ohne Abbruch |

---

## Start der nächsten Sitzung (zum Kopieren)

> Lies `docs/plan/16_UMSETZUNG.md` und `docs/WORKLOG.md` (oben). Wir bauen jetzt. Starte mit Phase 0
> (Prototypen 0.1–0.5) in Unity, danach Phase 1. Arbeite Schritt für Schritt, committe je Schritt, hake im
> WORKLOG ab.

Voraussetzung: Sitzung mit verbundenem PC (Unity-Editor, Blender, Figma). In einer reinen Cloud-Sitzung gehen nur
Kern-Schritte (1.1–1.5, 1.8) – dafür vorher `dotnet` in der Umgebung einrichten.
