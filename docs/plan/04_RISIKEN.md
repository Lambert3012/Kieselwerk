# Risiken

| Risiko | Wahrscheinlichkeit | Folge | Gegenmaßnahme |
|---|---|---|---|
| GPU-Steinphysik erreicht die Ziel-Anzahl nicht | mittel | Lawinen wirken schwach | Früh in M2 als Prototyp messen; Fallback Brocken-Bündelung und kleinere Budgets |
| Rutsch-Simulation zu langsam bei großen Lawinen | mittel | Ruckler | Burst-Job, Budget pro Frame, über mehrere Frames verteilen |
| Balance kippt (zu schnell/zu langsam) | hoch | Spieler springen ab | Eine Datenquelle, Simulation in CI, Playtests ab M4 |
| Speicherstände werden groß | mittel | lange Ladezeiten, Cloud-Limit | Höhenfeld komprimieren, nur Änderungen speichern |
| Umfang wächst (Feature Creep) | hoch | Release verschiebt sich | Säulen prüfen, Ideen in „Später“-Meilenstein |
| Assets kosten zu viel Zeit | mittel | Optik bleibt Platzhalter | Stil mit einfachen Formen + gute Beleuchtung; Asset-Store gezielt |
| Steam-Deck-Leistung | mittel | schlechte Einstufung | Eigene Grafikstufe „Deck“, früh testen |
| Zu wenige Wunschlisten | mittel | schwacher Launch | Store-Seite früh, GIFs von Lawinen auf Social Media, Next Fest |
| Budget reicht nicht für alle Assets | mittel | Optik fällt ab | Stil so wählen, dass er selbst baubar ist; Vertical Slice für Förderung (z. B. Games-Förderung des Bundes) nutzen |
| Stil wirkt zu einfach oder uneinheitlich | mittel | „billig“-Eindruck | Art Direction mit klaren Do/Don'ts, Target Renders, Referenz-Asset zuerst |
| Umfang zu groß für ein kleines Team | hoch | nichts wird richtig fertig | Bewusst begrenzter Umfang: ein Werk, ein Berg, 10 Maschinen – lieber weniger, dafür gut |
| Outsourcing-Qualität schwankt | mittel | uneinheitlicher Look | Style Guide, Asset-Prüfung per Skript, Referenzmodell zuerst |
| Treppen-Look beim gestapelten Berg (Säulen auf 0,72-m-Stufen) | hoch | Berg wirkt künstlich | Prototyp 0.1 vergleicht drei Varianten vor dem Umbau |
| Springende Steine beim Nachrücken | mittel | Greifen fühlt sich billig an | Prototyp 0.2: Nachrücken weich animieren |
| Buchführung über viele Orte (Berg, Hand, Mulde, Band, Station, unterwegs) | mittel | Steine verschwinden/entstehen, Ränge/Erfolge falsch | `StoneLedger` + Test „Summe konstant“ (0.4, umgesetzt 30.11.), später Laufzeit-Prüfung im Dev-Build |
| Leistung: 70k Bergsteine + 3.000 Bandsteine + 50 Maschinen | mittel | unter 60 FPS auf „mittel“ | Prototyp 0.3 im Windows-Build; Fallback RenderMeshIndirect, Stapel nur im Nahbereich |
| Spielstand v4 bricht alte Stände | mittel | Spieler verlieren Fortschritt | Umwandlung beschrieben (12 Teil A), Test mit echtem v3-Stand |
| Umfang des Gesamtkonzepts (Phasen 0–6) | hoch | nichts wird fertig | je Phase spielbarer Stand, Abnahme-Satz, Kunst-Spur nur parallel |

