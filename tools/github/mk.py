import json
I=[]
def add(m,t,labels,ziel,umfang,abnahme,dep=None,ref=None):
    b="## Ziel\n"+ziel+"\n\n## Umfang\n"+"\n".join("- "+u for u in umfang)+"\n\n## Abnahme\n"+"\n".join("- [ ] "+a for a in abnahme)
    if dep: b+="\n\n## Hängt ab von\n"+dep
    if ref: b+="\n\n## Referenz im Prototyp\n"+ref
    I.append({'m':m,'t':t,'l':labels,'b':b})
T=['typ: aufgabe'];F=['typ: feature'];Rr=['typ: recherche']
# ---------------- M0
add('M0','Unity-6-LTS-Projekt mit URP anlegen',['bereich: technik','prio: hoch']+T,
 'Leeres Unity-Projekt, in dem alle weiteren Arbeiten landen.',
 ['Aktuellste Unity 6 LTS, Universal Render Pipeline','Ordnerstruktur wie in docs/plan/01_ARCHITEKTUR.md','Assembly Definitions je Bereich (Core, World, Player, Machines, Logistics, Economy, Meta, UI, Audio)','Packages: Input System, Burst, Collections, Mathematics, Localization, UI Toolkit'],
 ['Projekt öffnet ohne Fehler','Leere Testszene läuft mit 60 FPS','Struktur und Packages im README des Unity-Projekts beschrieben'])
add('M0','Git LFS, .gitignore und Branch-Regeln einrichten',['bereich: technik','prio: hoch']+T,
 'Saubere Versionsverwaltung für ein Unity-Projekt mit großen Dateien.',
 ['Unity-.gitignore','Git LFS für Texturen, Audio, Modelle (*.png, *.wav, *.fbx, *.psd …)','Smart Merge (UnityYAMLMerge) konfigurieren','Unity-Projekt im Unterordner `unity/`, Browser-Prototyp bleibt im Hauptordner'],
 ['LFS-Dateien landen nicht im normalen Git-Verlauf','Merge von Szenen funktioniert mit UnityYAMLMerge'])
add('M0','CI-Build mit GitHub Actions und GameCI',['bereich: technik','prio: mittel']+T,
 'Jeder Push auf main erzeugt automatisch einen Windows-Build und führt Tests aus.',
 ['GameCI-Workflow (unity-builder, unity-test-runner)','Unity-Lizenz als Secret hinterlegen (durch den Besitzer)','Build als Artefakt hochladen','Edit-Mode-Tests laufen mit'],
 ['Grüner Workflow auf main','Build-Artefakt lässt sich herunterladen und starten'],'Unity-Projekt angelegt')
add('M0','Datenmodell als ScriptableObjects',['bereich: technik','bereich: wirtschaft','prio: hoch']+F,
 'Alle Spielwerte an einer Stelle, editierbar im Inspector.',
 ['MachineDef (Name, Takt, Menge, Reichweite, Preis, Preiswachstum, Farbe, Prefab)','ShovelDef, ContainerDef, SkillDef (Zweig, Voraussetzung, Stufen, Kostenformel, Wirkung)','FindDef, JunkDef, AchievementDef, QuestDef','Werte aus SPIELBESCHREIBUNG.md und tools/balance-params.js übernehmen'],
 ['Alle 10 Maschinen, 8 Schaufeln, 12 Behälter, 46 Fähigkeiten angelegt','Werte stimmen mit dem Prototyp überein'],None,'`MT`, `SHOV`, `BIN`, `TREE` in index.html')
add('M0','JSON-Export der Spielwerte für die Balance-Simulation',['bereich: technik','bereich: wirtschaft','prio: mittel']+F,
 'Die Simulation (`tools/balance-sim.js`) liest dieselben Zahlen wie das Spiel.',
 ['Editor-Menüpunkt „Kieselwerk/Werte exportieren“','JSON-Format, das balance-sim.js direkt einliest','Optional: CI-Schritt, der die Simulation ausführt und Tempo-Kennzahlen ausgibt'],
 ['Export und Simulation laufen durch','Abweichung zu den bisherigen Simulationswerten erklärt'],'Datenmodell als ScriptableObjects')
# ---------------- M1
add('M1','Ego-Controller mit gutem Bewegungsgefühl',['bereich: spieler','prio: hoch']+F,
 'Laufen, Rennen, Springen und Umsehen fühlen sich weich und wertig an.',
 ['Character Controller mit Beschleunigung und Abbremsen','Kopfwippen im Schritt-Rhythmus, Landen-Federung, FOV beim Sprinten','Schrittgeräusche je Untergrund','Mausempfindlichkeit, Y-Umkehr, Gamepad'],
 ['Steile Kieshänge (bis 36°) sind begehbar','Kein Ruckeln bei 60/144 Hz'],None,'Bewegung in `update()`')
add('M1','Hof mit Silo, Baucontainer und Sortiertisch (Platzhalter)',['bereich: welt','bereich: grafik','prio: hoch']+F,
 'Die Startumgebung steht, Interaktionen sind auffindbar.',
 ['Silo mit Abladering, Baucontainer, Sortiertisch, Flutlichtmasten','Kollisionen','Interaktions-Hinweise (E / Gamepad X)'],
 ['Alle drei Stationen erreichbar und benutzbar'])
add('M1','Kleines Höhenfeld mit Kieshaufen zum Testen',['bereich: welt','prio: hoch']+F,
 'Vorstufe des Kiesbergs: ein Höhenfeld, an dem Graben und Verkaufen funktionieren.',
 ['Kieselzahl pro Zelle, 600 Kiesel = 1 m','Mesh-Update nur für geänderte Zellen','Einzelkiesel als Instancing, wo wenige liegen'],
 ['Graben verändert das Gelände sichtbar ohne Ruckler'],None,'`gen()`, `paint()`, `applyTerrain()`')
add('M1','Graben per Hand und mit Schaufeln',['bereich: spieler','prio: hoch']+F,
 'Der Kern des Spiels: Kiesel aufnehmen.',
 ['Raycast aufs Höhenfeld, Entnahme im Radius','Schaufel-Animation mit Ausholen und Zustechen','Effekte: fliegende Steine, Staub, Knirschen, leichtes Wackeln','Fadenkreuz zeigt grabbaren Kies'],
 ['1 Kiesel pro Klick mit Händen, Werte der Schaufeln aus den Daten','Effekte skalieren mit der Schaufelgröße'],None,'`action()`, `dig()`')
add('M1','Behälter und Verkauf am Silo mit Effekten',['bereich: wirtschaft','bereich: grafik','prio: hoch']+F,
 'Verkaufen ist der Höhepunkt jeder Runde und muss sich großartig anfühlen.',
 ['Behälter mit Kapazität, voll-Anzeige','Steine fliegen in Bögen ins Silo, Silo wippt','Münzfontäne, Akkord, große Einblendung, hochzählende Kasse'],
 ['Verkauf ist für Testspieler „befriedigend“ (Playtest-Frage)'],None,'`sell()`, `coinBurst()`')
add('M1','Grund-HUD: Kasse, Behälter, Werkzeug',['bereich: ui','prio: hoch']+F,
 'Die wichtigsten Infos immer im Blick.',
 ['Kasse mit Einnahmen pro Sekunde','Behälter-Füllstand, Werkzeug','Tastenhinweise'],
 ['Lesbar bei 1080p und auf dem Steam Deck'],None,'HUD v2 (Version 1.2)')
add('M1','Speichern und Laden mit Versionsnummer',['bereich: technik','prio: hoch']+F,
 'Fortschritt geht nie verloren.',
 ['Automatisch alle 30 s und beim Beenden','Höhenfeld komprimiert speichern','Versionsfeld und Migrationsschritte'],
 ['Absturz während des Speicherns zerstört den Spielstand nicht (Schreiben in Temp-Datei, dann umbenennen)'])
# ---------------- M2
add('M2','Prototyp: GPU-Steinphysik messen (Spike)',['bereich: physik','prio: hoch']+Rr,
 'Früh klären, wie viele lose Steine auf Zielhardware möglich sind.',
 ['Compute-Shader mit Kugeln, Schwerkraft, Höhenfeld-Kollision','Stein-zu-Stein-Kollision per räumlichem Hash-Gitter','Darstellung mit RenderMeshIndirect','Messung auf GTX 1060 / Steam Deck bei 10k, 30k, 80k Steinen'],
 ['Messbericht mit FPS und GPU-Zeit je Anzahl','Entscheidung: Budgets pro Grafikstufe'])
add('M2','Höhenfeld in Chunks mit LOD',['bereich: welt','prio: hoch']+F,
 'Der 256×256-m-Berg wird effizient gezeichnet und aktualisiert.',
 ['Chunks 32×32 Zellen, nur geänderte neu bauen','LOD für ferne Chunks, Nähte ohne Lücken','Frustum-Culling je Chunk'],
 ['Gelände-Budget unter 3 ms auf Zielhardware'],None,'Version 1.4: Teil-Updates')
add('M2','Gelände-Shader für Kies',['bereich: grafik','prio: mittel']+F,
 'Der Berg sieht nach echtem Kies aus.',
 ['Kiesel-Textur mit Triplanar an Steilhängen','Detail-Normalmap, Farbvariation','Feuchtigkeit bei Regen'],
 ['Nahe und ferne Ansicht wirken stimmig'])
add('M2','Kiesberg mit 25 Mio. Kieseln erzeugen',['bereich: welt','prio: hoch']+F,
 'Der Berg als Hauptfigur des Spiels.',
 ['Kegelform mit Rauschen, exakt 25.000.000 Kiesel','Einmalige Stabilisierung beim Start (Ladebildschirm)','Hof-Haufen für den Einstieg'],
 ['Kein Hang steiler als der Schüttwinkel nach dem Start'],None,'`gen()`, `settleAll()`')
add('M2','Rutsch-Simulation (Schüttwinkel) als Burst-Job',['bereich: welt','bereich: physik','prio: hoch']+F,
 'Der Berg sackt nach, wenn unten gegraben wird.',
 ['Zellulärer Automat auf aktiver Liste','Budget pro Frame, über Frames verteilt','Ereignisse für lose Steine und Audio'],
 ['Rutsch-Budget unter 1 ms','Kieselzahl bleibt exakt'],None,'`slideStep()`')
add('M2','Lose Steine: Erzeugen, Einschlafen, Rückführung',['bereich: physik','prio: hoch']+F,
 'Nur die äußeren, gerade gelösten Steine haben Physik; liegen sie, werden sie wieder feste Masse.',
 ['Erzeugung aus Rutsch- und Grab-Ereignissen','Einschlafen auf der GPU, asynchrones Rücklesen','Gutschrift ins Höhenfeld, exakte Zählung','Brocken-Bündelung, wenn das Budget voll ist'],
 ['Lawine mit 30.000 Steinen bei 60 FPS auf Zielhardware','Kieselzahl nach Lawine exakt'],'Prototyp: GPU-Steinphysik messen','`rollStones()`, `updateFX()`')
add('M2','Funde und Diamant im Berg',['bereich: welt','bereich: meta','prio: mittel']+F,
 '74 Funde und ein Diamant, die beim Leergraben erscheinen.',
 ['Platzierung gewichtet nach Kieselmenge','Erscheinen bei leerer Zelle (Graben oder Rutschen)','Lichtstrahl für den Diamanten'],
 ['Funde verschwinden nie unbemerkt'],None,'`take()`, `spawnFind()`, `spawnDiamond()`')
add('M2','Lawinen-Audio und Kamerawackeln',['bereich: audio','prio: mittel']+F,
 'Hangrutsche hört und spürt man.',
 ['Rieseln, Grollen je nach Menge und Abstand','Kamerawackeln bei großen Lawinen (abschaltbar)'],
 ['Keine Lautstärke-Spitzen bei vielen gleichzeitigen Rutschen'])
# ---------------- M3
add('M3','Platzierungssystem für Maschinen',['bereich: maschinen','prio: hoch']+F,
 'Maschinen aufstellen, drehen und umsetzen.',
 ['Vorschau-Modell, gelber Pfeil für die Ablage, grün bei Band','Kostenloses Umsetzen','Kollision mit Gebäuden und Spieler'],
 ['Mit Maus und Gamepad bedienbar'],None,'`startPlace()`, `doPlace()`, `pickUp()`')
add('M3','10 Maschinen mit Modellen und Animationen',['bereich: maschinen','bereich: grafik','prio: hoch']+F,
 'Greifarm, Saugrohr, Minibagger, Bagger, Radlader, Großbagger, Seilbagger, Schaufelradbagger, Sprengstelle, Abbau-Laser.',
 ['Low-Poly-Modelle im einheitlichen Stil','Arbeitsanimationen, Radlader fährt, Laserstrahl, Sprengung','Arbeitslichter bei Nacht'],
 ['Alle 10 Maschinen sind auf einen Blick unterscheidbar'],None,'`makeMach()`, `animMach()`, `boom()`')
add('M3','Maschinen-Simulation getrennt von der Darstellung',['bereich: maschinen','bereich: technik','prio: hoch']+F,
 '200+ Maschinen ohne Leistungseinbruch.',
 ['Fester Takt (10 Hz) als Burst-Job','Ferne Maschinen gebündelt, keine Animation außer Sichtweite','Leer-Erkennung mit Schild'],
 ['200 Maschinen unter 1,5 ms Simulationszeit'],None,'Maschinenschleife in `update()`, Version 1.4')
add('M3','Förderbänder: Bauen, Kurven, Ladungen',['bereich: logistik','prio: hoch']+F,
 'Bänder bringen den Kies der Maschinen zum Silo.',
 ['Bau-Modus mit Ziehen, automatische Kurven','Ladungen als Datenstrom, Darstellung per Instancing','Abriss mit Erstattung'],
 ['2.000 m Band bei 60 FPS'],None,'`placeBelt()`, `updateLoads()`')
add('M3','Silo-Ring, Lkw-Abholung und Preisregeln',['bereich: logistik','bereich: wirtschaft','prio: mittel']+F,
 'Klare Regel: Band zum Silo = voller Preis, sonst Lkw.',
 ['Ablagering am Silo','Lkw-Abholung mit 50–90 %','Optional: sichtbarer Lkw, der vorfährt'],
 ['Spieler verstehen den Unterschied ohne Erklärung (Playtest)'])
add('M3','Offline-Fortschritt',['bereich: maschinen','bereich: wirtschaft','prio: mittel']+F,
 'Maschinen arbeiten weiter, während das Spiel zu ist.',
 ['Zeit seit dem Speichern × Leistung, Obergrenze nach Nachtschicht','Rutschen nach dem Laden abarbeiten','„Willkommen zurück“-Fenster'],
 ['Ergebnis weicht höchstens 5 % von einer gleich langen Online-Sitzung ab'],None,'Offline-Block in `start()`')
# ---------------- M4
add('M4','Skilltree-Ansicht mit Zoom und Verschieben',['bereich: ui','bereich: wirtschaft','prio: hoch']+F,
 'Der Skilltree als zentrales Fortschrittsmenü.',
 ['7 Zweige, Verbindungslinien, Zustände (kaufbar, gesperrt, fertig)','Shift-/Halten-Mehrfachkauf','Gamepad-Navigation'],
 ['Alle 46+ Fähigkeiten erreichbar, flüssig bei 144 Hz'],None,'`renderTree()`, `buyNode()`')
add('M4','Wirkungen aller Fähigkeiten umsetzen',['bereich: wirtschaft','prio: hoch']+F,
 'Jede Fähigkeit wirkt wie in der Spielbeschreibung.',
 ['Werkzeug, Körper, Automatik, Betrieb, Veredelung, Handel, Entdecker','Unit-Tests für Preis- und Leistungsformeln'],
 ['Tests decken jede Formel ab'],None,'SPIELBESCHREIBUNG.md, Abschnitt Skilltree')
add('M4','Veredelungs-Gebäude sichtbar im Hof',['bereich: wirtschaft','bereich: grafik','prio: niedrig']+F,
 'Sieb, Rüttelanlage, Kieswäsche, Presse erscheinen als Gebäude.',
 ['Modelle und Animationen','Erscheinen beim Kauf mit Effekt'],
 ['Hof wirkt mit allen Anlagen nicht überladen'])
add('M4','Kram und Sortiertisch',['bereich: wirtschaft','prio: mittel']+F,
 'Schrott, Glas, Muscheln, Fossilsplitter als Nebenverdienst.',
 ['Zufälliger Kram beim Graben','Sortiertisch, Sortieranlage, Kramtasche'],
 ['Kram fühlt sich als Bonus an, nicht als Störung'],None,'`sortJunk()`')
add('M4','Lieferaufträge von Kunden',['bereich: meta','bereich: wirtschaft','prio: mittel']+F,
 'Wiederkehrende Ziele mit Zeitlimit füllen Wartezeiten.',
 ['Drei Angebote im Baucontainer, z. B. „5.000 Kiesel in 10 Min.“','Menge und Belohnung skalieren mit der aktuellen Leistung','Anzeige im HUD, Erfolg und Misserfolg'],
 ['Simulation zeigt kürzere maximale Wartezeiten mit Aufträgen'])
add('M4','Glitzerkiesel und Kiesrausch',['bereich: meta','prio: niedrig']+F,
 'Zufällige Bonus-Ereignisse.',
 ['Erscheinen in der Nähe, 25 s sichtbar','Geldregen oder 30 s dreifacher Preis','Glitzerjäger-Fähigkeit'],
 ['Im Kompass markiert'],None,'`updateGlitter()`')
add('M4','Prestige: neues Werk mit Werks-Aktien',['bereich: wirtschaft','prio: hoch']+F,
 'Neustart mit dauerhaftem Bonus als Langzeit-Schleife.',
 ['Aktien = Wurzel(Verdienst/25.000), +10 % je Aktie','Startbonus nach Aktienzahl','Jedes Werk mit anderer Bergform und Farbe'],
 ['Zweiter Durchgang laut Simulation 30–50 % schneller'],None,'`doPrestige()`, `startBonus()`')
add('M4','Erfolge und Statistik',['bereich: meta','prio: mittel']+F,
 '29+ Erfolge, Statistik-Seite.',
 ['Erfolgs-Definitionen als Daten','Einblendung, Liste mit gesperrten Erfolgen','Statistik: Spielzeit, Kiesel per Hand/Maschine, Verdienst, Rekorde'],
 ['IDs identisch mit den Steam-Erfolgen (M7)'],None,'`ACH`, `renderStats()`')
add('M4','Balance gegen die Simulation prüfen',['bereich: wirtschaft','bereich: qa','prio: hoch']+T,
 'Tempo im echten Spiel entspricht der Planung.',
 ['Telemetrie im Testbuild: Zeitpunkt jedes Kaufs','Vergleich mit balance-sim.js','Anpassen der Daten, nicht des Codes'],
 ['Abweichung Spiel zu Simulation höchstens 20 % bei den Meilenstein-Zeiten'])
# ---------------- M5
add('M5','Tag-und-Nacht-Wechsel',['bereich: grafik','prio: mittel']+F,
 '12-Minuten-Tag mit Sonnenlauf, Dämmerung und Sternen.',
 ['Licht, Himmel, Nebel, Sterne','Flutlicht im Hof, Stirnlampe, Maschinenlichter','Abschaltbar'],
 ['Nachts weiter gut spielbar'],None,'`dayNight()`')
add('M5','Wetter: Regen mit Preisbonus',['bereich: grafik','bereich: wirtschaft','prio: niedrig']+F,
 'Regenschauer verändern Stimmung und Preis.',
 ['Regen-Partikel, nasser Kies im Shader, Pfützen','Regengeräusch','+20 % Preis während des Regens'],
 ['Kein Leistungseinbruch bei Regen'],None,'`weather()`')
add('M5','Sound-Design',['bereich: audio','prio: hoch']+F,
 'Jede Aktion hat einen passenden, befriedigenden Klang.',
 ['Graben je Schaufel, Schritte, Verkauf, Münzen, Maschinen, Bänder, Sprengung, Laser','Audio-Mixer mit Gruppen (Effekte, Maschinen, Umgebung, Musik)','Abstandsabhängig, Begrenzung gleichzeitiger Stimmen'],
 ['Kein Übersteuern bei 200 Maschinen'])
add('M5','Musik',['bereich: audio','prio: mittel']+F,
 'Ruhige, wechselnde Hintergrundmusik.',
 ['3–5 Stücke oder adaptive Schichten nach Tageszeit','Eigener Lautstärkeregler'],
 ['Musik nervt auch nach 2 Std. nicht (Playtest)'])
add('M5','Partikel und Effekte',['bereich: grafik','prio: mittel']+F,
 'Staub, Funken, Sprengungen, Laser, Münzen.',
 ['VFX Graph oder Partikelsystem mit Pools','Qualitätsstufen'],
 ['Effekt-Budget eingehalten'])
# ---------------- M6
add('M6','HUD final mit Kompass und Hinweisen',['bereich: ui','prio: hoch']+F,
 'Klare, schöne Spieloberfläche.',
 ['Kasse, Behälter, Kompass mit Markierungen, Auftrag, Uhr, Fortschritt','Plaketten für Ereignisse','Skalierung für Steam Deck'],
 ['Ein Testspieler findet jede Info in unter 3 Sekunden'],None,'HUD v2 (Version 1.2)')
add('M6','Baucontainer-Menü mit Maschinen-Karten',['bereich: ui','prio: mittel']+F,
 'Übersichtlicher Kauf von Maschinen und Ausbau.',
 ['Karten mit Kennzahlen','Vergleich: Einnahme pro Euro'],
 ['Mit Gamepad bedienbar'],None,'`renderShop()`')
add('M6','Hauptmenü, Pause und Einstellungen',['bereich: ui','prio: hoch']+F,
 'Alles, was ein Steam-Spiel braucht.',
 ['Hauptmenü, Pause, Spielstände','Grafik (Auflösung, Fenstermodus, Qualitätsstufen, FPS-Limit, V-Sync)','Ton (Gesamt, Effekte, Musik), Steuerung (Belegung ändern), Sichtfeld','Barrierefreiheit: Kamerawackeln aus, Textgröße, Farbsehschwäche'],
 ['Alle Einstellungen werden gespeichert und sofort angewendet'])
add('M6','Gamepad und Steam Deck überall',['bereich: ui','bereich: spieler','prio: hoch']+F,
 'Komplett ohne Maus spielbar.',
 ['Navigation in allen Menüs','Bau- und Platzierungsmodus mit Gamepad','Steam-Deck-Layout (Textgrößen, Bildschirmtastatur)'],
 ['Durchspiel der ersten Stunde nur mit Gamepad'])
add('M6','Lokalisierung Deutsch und Englisch',['bereich: ui','prio: mittel']+F,
 'Alle Texte in beiden Sprachen.',
 ['Unity Localization Package','Zahlenformate je Sprache (1.000,50 € / €1,000.50)'],
 ['Keine fest eingebauten Texte im Code'])
add('M6','Geführter Einstieg über Aufträge',['bereich: ui','bereich: meta','prio: mittel']+F,
 'Neue Spieler lernen das Spiel ohne Textwand.',
 ['Auftragskette wie im Prototyp (19 Aufträge)','Hervorhebungen im HUD und in der Welt'],
 ['5 von 5 Testspielern bauen in den ersten 15 Min. ein Förderband'],None,'`QUESTS`')
# ---------------- M7
add('M7','Steamworks-Konto, App-ID und Steamworks.NET',['bereich: steam','prio: hoch']+T,
 'Grundlage für alles mit Steam.',
 ['Partnerkonto und App-ID (durch den Besitzer)','Steamworks.NET einbinden, Initialisierung, Fehlerfall ohne Steam'],
 ['Spiel startet mit und ohne laufendes Steam'])
add('M7','Steam-Erfolge und Statistiken',['bereich: steam','bereich: meta','prio: hoch']+F,
 'Erfolge erscheinen in Steam.',
 ['29+ Erfolge mit Symbolen in Steamworks anlegen','Statistiken: Kiesel, Geld, Spielzeit, Prestige'],
 ['Alle Erfolge in einem Testbuild ausgelöst'],'Erfolge und Statistik (M4)')
add('M7','Steam Cloud und Rich Presence',['bereich: steam','prio: mittel']+F,
 'Spielstand auf allen Geräten, Status für Freunde.',
 ['Cloud für den Spielstand-Ordner','Rich Presence mit Fortschritt'],
 ['Spielstand wandert zwischen zwei PCs'])
add('M7','Build-Pipeline mit Depots und Beta-Zweigen',['bereich: steam','bereich: technik','prio: mittel']+T,
 'Neue Versionen mit einem Befehl hochladen.',
 ['SteamCMD-Upload aus CI','Depots Windows und Linux','Zweige: default, beta, playtest'],
 ['Upload aus CI in den beta-Zweig klappt'],'CI-Build mit GitHub Actions und GameCI')
# ---------------- M8
add('M8','Leistungsoptimierung auf Zielhardware',['bereich: qa','bereich: technik','prio: hoch']+T,
 'Zielwerte aus docs/plan/00_UEBERSICHT.md erreichen.',
 ['Profiler-Durchläufe mit 200 Maschinen und großen Lawinen','Grafikstufen abstimmen, Steam-Deck-Stufe'],
 ['60 FPS auf GTX 1060 bei 1080p, 30+ FPS auf Steam Deck'])
add('M8','Geschlossene Playtests und Feedback-Auswertung',['bereich: qa','prio: hoch']+T,
 'Echte Spieler testen Spielgefühl und Tempo.',
 ['10–20 Tester, Fragebogen','Telemetrie zu Kauf-Zeitpunkten (freiwillig)','Auswertung und Anpassungen'],
 ['Mindestens zwei Testrunden ausgewertet'])
add('M8','Absturzberichte und Fehlerbehebung',['bereich: qa','prio: hoch']+T,
 'Stabiler Release.',
 ['Unity Cloud Diagnostics oder Sentry','Fehler-Triage nach Schwere'],
 ['Keine bekannten Absturzfehler'])
add('M8','Steam Playtest (offen)',['bereich: steam','bereich: qa','prio: mittel']+T,
 'Breiterer Test vor dem Launch.',
 ['Playtest-App in Steamworks aktivieren','Feedback-Kanal (Discord oder Steam-Forum)'],
 ['Mindestens 100 Tester'])
# ---------------- M9
add('M9','Store-Seite: Texte, Bilder, Tags',['bereich: steam','prio: hoch']+F,
 'Store-Seite, die Wunschlisten sammelt (online nach M3).',
 ['Kapselbilder in allen Größen, Screenshots, GIFs von Lawinen','Texte DE/EN, Tags, Systemanforderungen','„Coming Soon“ mindestens 2 Wochen vor Release'],
 ['Seite freigegeben und live'],None,'docs/plan/03_STEAM.md')
add('M9','Trailer',['bereich: steam','bereich: grafik','prio: hoch']+F,
 '60–90 s, zeigt vom ersten Kiesel bis zur Lawine.',
 ['Storyboard, Aufnahmen mit Kamera-Werkzeug, Schnitt, Musik'],
 ['Trailer auf der Store-Seite'])
add('M9','Demo für das Steam Next Fest',['bereich: steam','prio: mittel']+F,
 'Erste Stunde als kostenlose Demo.',
 ['Eigene Demo-App, Spielstand übertragbar','Anmeldung zum nächsten Next Fest'],
 ['Demo live während des Festivals'])
add('M9','Early-Access-Launch und Patch-Plan',['bereich: steam','prio: hoch']+T,
 'Erfolgreicher Start und schnelle Reaktion.',
 ['Early-Access-Fragen beantworten (siehe 03_STEAM.md)','Launch-Rabatt, Ankündigung','Patch-Plan: Woche 1 Fehler, Woche 3 Balance, Monat 2 Inhalt'],
 ['Release freigegeben, erster Patch innerhalb einer Woche'])
json.dump(I,open('issues.json','w'),ensure_ascii=False,indent=1)
print(len(I))
