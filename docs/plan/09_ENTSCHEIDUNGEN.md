# Entscheidungen

Kieselwerk wird **so entwickelt, als würde es veröffentlicht**: gleiche Qualität, gleicher
Ablauf, Store-Seite, Trailer, Erfolge, Cloud-Speicher, Steam Deck. Nur ohne Geld auszugeben.
Die folgenden Entscheidungen gehen den älteren Plänen vor, wenn sie sich widersprechen.

| Thema | Entscheidung | Grund |
|---|---|---|
| Zweck | Vollständig veröffentlichungsreif, ohne Kosten | So gewünscht |
| Budget | **0 €** | Alles mit kostenlosen Werkzeugen, freien Assets und eigener Arbeit |
| Steam | **Komplett eingebaut und vorbereitet** (Steamworks.NET, Erfolge, Cloud, Rich Presence), getestet mit der kostenlosen Test-App-ID 480 | Steamworks.NET und das SDK kosten nichts; nur das Hochladen in den Steam-Store kostet 100 $ |
| Veröffentlichung | **Kostenlos auf itch.io** (keine Gebühr). Steam nur, wenn du später die 100 $ zahlen willst; die kommen nach 1.000 $ Umsatz zurück | Einziger Weg ohne jede Ausgabe |
| Plattform | Windows; Steam-Deck-tauglich (1280×800, Gamepad, Deck-Grafikstufe), getestet ohne eigenes Gerät über Auflösung, Leistungsgrenze und Linux/Proton | Kein Testgerät kaufen |
| Engine | Unity 6 LTS mit URP, Lizenz Personal (kostenlos) | Wie geplant |
| Qualität | **Unverändert wie in [07_QUALITAET.md](07_QUALITAET.md):** stilisiert, gemütlich, hochwertig, gleiche Leistungsziele | So gewünscht; statt Geld wird mehr Zeit eingesetzt |
| Audio | **FMOD wie geplant** (kostenlos für Hobby- und Kleinst-Projekte) | Bessere, dynamische Geräusche und Musik ohne Kosten |
| Grafik | Stilisiert und gemütlich wie geplant, mit **kostenlosen CC0-Assets** (z. B. Kenney, Poly Haven, Quaternius) und eigenen Blender-Modellen | 0 € Budget |
| Musik und Geräusche | Kostenlose Bibliotheken (z. B. Sonniss-GDC-Pakete, freesound.org mit CC0) und eigene Aufnahmen | 0 € Budget |
| Speichern | Lokale Datei **und** Steam Cloud (wenn über Steam gestartet) | Wie bei einer echten Veröffentlichung |
| Erfolge | Eigene Erfolge im Spiel, gleichzeitig an Steam gemeldet | Wie bei einer echten Veröffentlichung |
| Sprachen | Deutsch und Englisch | Kaum Aufwand, falls du es später doch teilst |
| Tempo | Etappen wie in der Roadmap, jede endet mit einem spielbaren Build; ohne festes Datum | Hobby-Zeit, aber Release-Ablauf |
| Browser-Prototyp | Bleibt spielbar und wird weiter verbessert | Sofort spielbar, ohne Unity |

## Was das für den Plan heißt

- **Alle Meilensteine M0–M9 bleiben**, auch Steam-Integration (M7) und Release (M9).
- Was sonst eingekauft würde, entsteht selbst oder aus kostenlosen Quellen (siehe unten).
- Release-Ziel: Early Access auf **itch.io** mit Store-Seite, Trailer, Presse-Kit und Demo.
  Der Steam-Build ist fertig vorbereitet und kann jederzeit nachgereicht werden.

## Veröffentlichung ohne Kosten

| Posten | Sonst | Jetzt kostenlos |
|---|---|---|
| Store-Seite | Steam (100 $) | itch.io-Seite (0 €), Texte und Bilder für eine spätere Steam-Seite liegen fertig bereit |
| Store-Grafiken, Logo | Grafiker | Selbst aus Spiel-Screenshots, Krita/Inkscape, Größen nach Steam-Vorgaben |
| Trailer | Videoproduktion | Unity Recorder + Cinemachine-Kamerafahrten, Schnitt in DaVinci Resolve (kostenlos) |
| Presse-Kit | – | Selbst erstellt (Texte, Bilder, GIF, Fakten) auf itch.io oder GitHub Pages |
| Website | Hosting | GitHub Pages (0 €) |
| Werbung | Anzeigen | Reddit (r/incremental_games, r/IndieDev), YouTube-Devlogs, TikTok/Shorts, Discord, itch.io-Devlog |
| Playtests | Steam Playtest | itch.io-Seite mit Passwort oder Zugangsschlüsseln, Freunde, Discord |
| Demo | Steam Next Fest | Kostenlose Demo auf itch.io, Teilnahme an kostenlosen itch.io-Game-Jams und Festivals |
| Übersetzung | Übersetzungsbüro | Deutsch und Englisch selbst, Englisch mit kostenlosen Prüfwerkzeugen (z. B. LanguageTool) |
| Build-Server | – | GitHub Actions + GameCI (für öffentliche Repos kostenlos; bei privatem Repo im Freikontingent) |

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

## Falls du später auf Steam verkaufen willst

Für den Steam-Store fallen einmalig 100 $ an (nach 1.000 $ Umsatz zurück). Für einen Verkauf
mit Einnahmen braucht es außerdem eine Gewerbeanmeldung. Alles Weitere steht in
[03_STEAM.md](03_STEAM.md) und [08_BUDGET.md](08_BUDGET.md).
