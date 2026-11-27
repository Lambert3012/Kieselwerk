# Entscheidungen

Kieselwerk ist ein **privates Hobby-Projekt**. Es wird nicht verkauft. Die folgenden
Entscheidungen gelten ab jetzt und gehen den älteren Plänen vor, wenn sie sich widersprechen.

| Thema | Entscheidung | Grund |
|---|---|---|
| Zweck | Spiel für dich selbst, kein Verkauf | So gewünscht |
| Budget | **0 €**, höchstens kleine freiwillige Käufe | Ohne Verkauf gibt es keine Einnahmen, die Kosten decken müssten |
| Steam | **Erst einmal nicht.** Keine Steam-Gebühr, keine Store-Seite, kein Trailer | Nur nötig für eine Veröffentlichung |
| Gewerbe, Steuern | Entfallen | Nur beim Verkauf nötig |
| Plattform | Windows-PC (eigener Rechner); Steam Deck nur, falls schon vorhanden | Kein Testgerät kaufen |
| Engine | Unity 6 LTS mit URP, Lizenz Personal (kostenlos) | Wie geplant |
| Qualität | **Unverändert wie in [07_QUALITAET.md](07_QUALITAET.md):** stilisiert, gemütlich, hochwertig, gleiche Leistungsziele | So gewünscht; statt Geld wird mehr Zeit eingesetzt |
| Audio | **FMOD wie geplant** (kostenlos für Hobby- und Kleinst-Projekte) | Bessere, dynamische Geräusche und Musik ohne Kosten |
| Grafik | Stilisiert und gemütlich wie geplant, mit **kostenlosen CC0-Assets** (z. B. Kenney, Poly Haven, Quaternius) und eigenen Blender-Modellen | 0 € Budget |
| Musik und Geräusche | Kostenlose Bibliotheken (z. B. Sonniss-GDC-Pakete, freesound.org mit CC0) und eigene Aufnahmen | 0 € Budget |
| Speichern | Lokale Datei statt Steam Cloud | Kein Steam |
| Erfolge | Eigene Erfolge im Spiel (wie im Prototyp) statt Steam-Erfolge | Kein Steam |
| Sprachen | Deutsch und Englisch | Kaum Aufwand, falls du es später doch teilst |
| Tempo | Ohne Termindruck, in Etappen; jede Etappe endet mit etwas Spielbarem | Hobby, kein Release-Datum |
| Browser-Prototyp | Bleibt spielbar und wird weiter verbessert | Sofort spielbar, ohne Unity |

## Was das für den Plan heißt

- **M0 bis M6 und M8** bleiben. Sie machen das Spiel selbst.
- **M7 Steam-Integration** und **M9 Release** sind jetzt **optional**. Die Issues dazu tragen das Label
  `optional: veröffentlichung` und bleiben liegen, bis du dich doch für eine Veröffentlichung entscheidest.
- Die Qualität bleibt gleich. Was sonst eingekauft würde, entsteht selbst oder aus kostenlosen Quellen, siehe unten.
- Statt Steam-Builds gibt es am Ende jeder Etappe einen **Windows-Build**, den du direkt startest.

## Gleiche Qualität ohne Kosten

Geld wird durch Zeit, kostenlose Werkzeuge und freie Assets ersetzt. Jedes Asset muss den
Stil-Regeln aus [07_QUALITAET.md](07_QUALITAET.md) folgen (Farbpalette, Formen, Kantenstil),
egal woher es kommt. Fremde Assets werden dafür nachbearbeitet (Farben, Materialien).

| Bereich | Sonst gekauft | Jetzt kostenlos |
|---|---|---|
| Maschinenmodelle | Externe 3D-Künstler (8.000–25.000 €) | Eigene Modelle in Blender, Grundformen aus Kenney/Quaternius (CC0) als Start, gemeinsamer Stil-Shader macht alles einheitlich |
| Gelände, Kiesel | Material-Pakete | Poly Haven (CC0), Unity Shader Graph, eigene Kiesel-Formen in Blender |
| Umgebung | Asset-Store-Pakete | Kenney, Quaternius, Poly Haven (alle CC0), Unity-URP-Beispielprojekte |
| Effekte | Effekt-Pakete | Unity VFX Graph und Partikelsystem, eigene Shader |
| Licht, Nachbearbeitung | – | URP-Bordmittel (Bloom, Farbkorrektur, Umgebungsverdeckung, Nebel) |
| Musik | Eigene Kompositionen (2.000–8.000 €) | Lizenzfreie CC0- und CC-BY-Musik (z. B. freemusicarchive.org, Kevin MacLeod mit Namensnennung) oder eigene Stücke in LMMS |
| Geräusche | Bibliotheken | Sonniss-GDC-Pakete, freesound.org (CC0), eigene Handy-Aufnahmen von echtem Kies |
| Bearbeitung | – | Blender, Krita, GIMP, Audacity, Inkscape, LMMS, Visual Studio Community |
| Testen | Steam Deck, Test-PC | Eigener PC; Unity-Profiler und eine niedrige Grafikstufe als Ersatz für schwache Hardware |

**Preis dafür:** mehr Arbeitszeit. Statt etwa 21 Monaten (mit eingekauften Modellen, Musik und
Trailer) eher **24–28 Monate Vollzeit**, nebenbei entsprechend länger. Dafür ist keine Frist zu
halten: Jede Etappe endet mit einem spielbaren Stand.

**Lizenzen:** Bei CC-BY-Assets die Urheber in einer `CREDITS.md` und im Abspann nennen. CC0
braucht keine Nennung, wird aber trotzdem aufgeführt.

## Falls du es doch veröffentlichen willst

Alles steht noch in [03_STEAM.md](03_STEAM.md) und [08_BUDGET.md](08_BUDGET.md). Kostenlos teilen
ginge auch über itch.io (ohne Gebühr).
