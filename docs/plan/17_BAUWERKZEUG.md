# Bauplan Bauwerkzeug für Bänder (Plan 16, Schritte 2.1–2.3) – Stand 2026-12-01

Ziel (Spec 12 Teil C): Bänder baut der Spieler selbst wie in Moon Sweepers – Klick setzt den Start, ziehen, Klick setzt
den nächsten Eckpunkt, bis das Ende an einem Einlass einrastet. Heute ist jedes Band eine **gerade Linie** vom Trichter
zum Ziel (`BeltView.Build`: `Tail → Head`, ein `F/R/N`-Rahmen, `Len`). Der Umbau macht daraus einen **Linienzug**.

## Was es schon gibt (darauf aufbauen)
- Kern: `BeltNetwork` rechnet nur mit `BeltLine.Length` (Position 0…Length). Ein Linienzug ändert dort **nichts**, außer
  dass `LengthOf` die Summe der Abschnitte liefert. Band-Stufen, Bündel, Stau, Spielstand v4 bleiben unverändert.
- Darstellung: `BeltView.Line` (Tail, Head, F, R, N, Len), `BuildBelt`, `Colliders`, `PointOn`, `NearBelt`, `ClosestOnBelt`,
  `DrawInstanced` (Mitnehmer, Steine), `SyncFromNetwork` (Netz-Position × `Len/Length`).
- Platzierung: `GameRoot.UpdateHopperPlacement` (Geist, gültig/ungültig, Preis, LMB/RMB), `PlaceHopper`, `BeginHopperMove`.
- Tasten (12 Teil C): LMB/RT Punkt, RMB/B zurück/abbrechen, Leertaste/A abschließen, Strg+Rad/LB-RB Höhe, F/Y umdrehen.

## Schritte (je ein Commit, je ein Test/Beleg)
1. **Datenmodell** `HopperRecord.path` / `StationRecord.path`: `float[]` mit Zwischenpunkten (x, y, z …) zwischen Start und
   Ziel; leer = heutige gerade Linie (alte Spielstände bleiben gültig). Kern-Test: Länge = Summe der Abschnitte.
2. **Linienzug in `BeltView.Line`**: Liste von Abschnitten `(Tail, Head, F, R, N, Len, S0)` (S0 = Lauflänge bis zum
   Abschnittsanfang). `PointOn(s)`, `FrameAt(s)` suchen den Abschnitt per S0. `BuildBelt` je Abschnitt, Ecke = kurzes
   Übergabestück (Kopftrommel + Schurre), Stützen alle ≤ 6 m aus dem Gelände, Laufsteg je Abschnitt.
   `DrawInstanced`/`SyncFromNetwork`/`NearBelt` auf `FrameAt` umstellen. Beleg: Band mit einer Ecke.
3. **Bauwerkzeug-Modus** (neuer `_placeType = "belt-tool"`): Start rastet am Trichter/Station-Auslass ein (oder frei),
   Geist-Abschnitt folgt dem Blick, Länge + Preis (0,50 €/m) am Cursor, rot bei > 30 m, Steigung > 20°, Kollision mit
   Silo/Container; LMB setzt Eckpunkt, RMB nimmt den letzten zurück, Ende rastet an Silo-Einlass/Stations-Einlass ein.
   Höhe Strg+Rad in 0,5-m-Schritten. Kauf erst beim Abschließen (Summe aller Abschnitte).
4. **Bearbeiten**: E halten am Band = abbauen (voller Preis zurück, Bandsteine fallen als Steine in den Eimer bzw. bleiben
   als Haufen), R = Ende neu ziehen (startet das Werkzeug ab dem vorletzten Punkt), F = Richtung umdrehen (nur wenn beide
   Enden passen).
5. **Teleskop-Ende (2.3)**: der Trichter umsetzen (gibt es seit 30.11.) nimmt künftig den ersten Abschnitt mit; Ende
   „R“ verlängert die Linie zur wandernden Abbaukante.
6. **Bot**: Bandkosten je Meter statt je Band; Ziele aus 13 Abschnitt 3 (erster Bandkauf < 15 min, Pause ≤ 300 s).

## Risiken
- `NearBelt`/`PointOn` werden heute pro Frame für alle Linien gerechnet → bei vielen Abschnitten Abschnitts-Bounding-Box
  zuerst prüfen.
- Stützen auf steilem Gelände: Höhe aus `Field.SampleHeight`, Mindestlänge 0,3 m, sonst keine Stütze.
- Spielstand: `path` als flaches `float[]` hält JsonUtility einfach; Version bleibt 4 (leeres Feld = alte Linie).
