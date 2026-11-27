import json,subprocess
R='repos/Lambert3012/Kieselwerk'
def api(path,method='GET',data=None):
    cmd=['gh','api',path,'-X',method]
    if data is not None: cmd+=['--input','-']
    p=subprocess.run(cmd,input=json.dumps(data) if data is not None else None,capture_output=True,text=True)
    if p.returncode!=0: print('ERR',path,p.stdout[:200]);return None
    return json.loads(p.stdout) if p.stdout.strip() else {}
ms={m['title']:m['number'] for m in api(R+'/milestones?state=all&per_page=100')}
# rename M1 and M9, update descriptions
api(R+'/milestones/%d'%ms['M1 Spielbarer Kern'],'PATCH',{'title':'M1 Vertical Slice (AAA-Qualität)','description':'Die ersten 10 Minuten in finaler AAA-Qualität: Hof, Graben, Verkaufen – Bild, Ton und Gefühl auf Release-Niveau.'})
api(R+'/milestones/%d'%ms['M0 Projektgrundlage'],'PATCH',{'description':'Vorproduktion: Projekt mit HDRP und FMOD, Art Direction, Technik-Prototypen, Asset-Pipeline, Team- und Budgetentscheidung. Siehe docs/plan/07_AAA_QUALITAET.md'})
api(R+'/milestones/%d'%ms['M9 Early-Access-Release'],'PATCH',{'title':'M9 Release'})
ms={m['title']:m['number'] for m in api(R+'/milestones?state=all&per_page=100')}
api(R+'/labels','POST',{'name':'qualität: aaa','color':'d4af37','description':'Teil des AAA-Qualitätsmaßstabs'})
# issue #1 -> HDRP
api(R+'/issues/1','PATCH',{'title':'Unity-6-LTS-Projekt mit HDRP und FMOD anlegen','body':"## Ziel\nProjekt-Grundlage für ein Spiel in AAA-Qualität.\n\n## Umfang\n- Aktuellste Unity 6 LTS, High Definition Render Pipeline (HDRP), DirectX 12\n- FMOD for Unity einbinden\n- Ordnerstruktur wie in docs/plan/01_ARCHITEKTUR.md, Assembly Definitions je Bereich\n- Packages: Input System, Burst, Collections, Mathematics, Entities Graphics (falls genutzt), Localization, UI Toolkit, Animation Rigging, VFX Graph\n- HDRP-Qualitätsstufen Niedrig/Mittel/Hoch/Ultra anlegen\n\n## Abnahme\n- [ ] Projekt öffnet ohne Fehler\n- [ ] Testszene mit physikalischem Himmel läuft mit 60 FPS auf RTX 3060\n- [ ] Struktur und Packages im README des Unity-Projekts beschrieben\n\n---\n*Teil des Projektplans, siehe `docs/plan/`.*",'labels':['bereich: technik','prio: hoch','typ: aufgabe','qualität: aaa']})
I=[]
def add(m,t,labels,ziel,umfang,abnahme):
    b="## Ziel\n"+ziel+"\n\n## Umfang\n"+"\n".join("- "+u for u in umfang)+"\n\n## Abnahme\n"+"\n".join("- [ ] "+a for a in abnahme)+"\n\n---\n*Teil des Projektplans, siehe `docs/plan/07_AAA_QUALITAET.md`.*"
    I.append((m,t,labels+['qualität: aaa'],b))
add('M0','Team- und Budgetentscheidung (Variante A, B oder C)',['bereich: technik','prio: hoch','typ: recherche'],'Festlegen, mit welchem Team und Budget AAA-Qualität erreicht wird.',['Varianten aus 07_AAA_QUALITAET.md bewerten','Finanzierung: eigenes Budget, Förderung (z. B. Games-Förderung des Bundes, Länderförderungen), Publisher','Roadmap an die gewählte Variante anpassen'],['Entscheidung dokumentiert','Roadmap aktualisiert'])
add('M0','Art Direction und Target Renders',['bereich: grafik','prio: hoch','typ: feature'],'Festlegen, wie das fertige Spiel aussehen soll, bevor Assets entstehen.',['Moodboard (Kieswerke, Baumaschinen, Licht zu Tageszeiten)','Style Guide: Materialien, Farben, Verschleiß, Maßstab','2–3 Target Renders (Standbilder in Zielqualität)'],['Style Guide im Repo','Target Renders abgenommen'])
add('M0','Technik-Prototyp: HDRP-Gelände mit Displacement und Kiesel-Detailschicht',['bereich: grafik','bereich: welt','prio: hoch','typ: recherche'],'Klären, ob der Berg aus der Nähe wie echter Kies aussieht und dabei schnell genug ist.',['Höhenfeld-Chunk mit Tessellation/Displacement','Instanzierte Kiesel-Detailschicht im Nahbereich','Messung der GPU-Zeit'],['Nahaufnahme hält dem Vergleich mit Fotos stand','Gelände-Budget eingehalten'])
add('M0','Asset-Prüfung per Editor-Skript',['bereich: technik','bereich: grafik','prio: mittel','typ: aufgabe'],'Jedes Asset erfüllt die technischen Vorgaben, auch zugekaufte.',['Prüfung von Maßstab, Dreiecken, Texturgrößen, LODs, Kollidern, Material-Setup','Bericht beim Import'],['Fehlerhafte Testassets werden erkannt'])
add('M0','FMOD-Projekt aufsetzen',['bereich: audio','prio: mittel','typ: aufgabe'],'Audio-Grundlage für professionelles Sounddesign.',['FMOD-Studio-Projekt im Repo','Busse: Effekte, Maschinen, Umgebung, Musik, UI','Parameter für Drehzahl, Abstand, Lawinenstärke'],['Test-Ereignis spielt im Unity-Projekt'])
add('M1','Spieler-Arme und Hände mit Animationen',['bereich: spieler','bereich: grafik','prio: hoch','typ: feature'],'Der Spieler sieht seine Hände mit Arbeitshandschuhen und Werkzeug.',['Arm-Rig in Ego-Sicht','Animationen: Graben, Werfen, Tragen, Bedienen','Werkzeug-Modelle für alle 8 Schaufeln'],['Graben wirkt kraftvoll und gewichtig (Playtest)'])
add('M1','Foley-Aufnahmen: Kies schaufeln, schütten, rutschen',['bereich: audio','prio: hoch','typ: aufgabe'],'Echte Kies-Geräusche statt Synthese.',['Aufnahmen verschiedener Körnungen und Mengen','Schritte auf Kies, Sand, Beton','Schnitt, Varianten, Einbindung in FMOD'],['Mindestens 10 Varianten je Kernaktion'])
add('M2','Kiesel-Scan-Bibliothek (40–80 Formen)',['bereich: grafik','prio: hoch','typ: feature'],'Echte Steinformen für Gelände und lose Steine.',['Megascans/Fab oder eigene Fotogrammetrie','3 LODs je Form, Textur-Atlas','Kollisionsform als Kugel-Cluster'],['Formen bestehen die Asset-Prüfung'])
add('M2','Lose Steine mit echten Formen und Stapeln',['bereich: physik','prio: hoch','typ: feature'],'GPU-Steine sehen aus und verhalten sich wie echter Kies.',['Kugel-Cluster-Kollision je Form','Stapeln, Rollen, Rutschen, Einschlafen','Bis zu 1.000.000 Steine auf Ultra'],['300.000 Steine bei 60 FPS auf RTX 3060'])
add('M2','Volumetrischer Staub bei Lawinen und Graben',['bereich: grafik','prio: mittel','typ: feature'],'Staubwolken mit Licht und Schatten.',['Lokale volumetrische Nebel-Volumen','Kopplung an Lawinenstärke','VFX-Graph-Partikel für feinen Staub'],['Staub reagiert auf Sonnenlicht und Wind'])
add('M2','Große Brocken mit Fragmentierung',['bereich: physik','bereich: grafik','prio: niedrig','typ: feature'],'Gelegentliche Felsbrocken im Berg, die beim Aufprall zerbrechen.',['Vorzerlegte Brocken-Modelle','Zerbrechen bei Aufprall oder Sprengung'],['Brocken zerfallen in Kiesel, die gezählt werden'])
add('M3','Maschinen-Konzepte und Style Guide',['bereich: maschinen','bereich: grafik','prio: hoch','typ: feature'],'Grundlage für die Maschinenmodelle.',['Konzeptzeichnungen aller 10 Maschinen','Referenzfotos echter Baumaschinen, eigene Markenoptik (keine echten Marken)','Technische Vorgaben (Dreiecke, Rig-Punkte)'],['Konzepte abgenommen'])
add('M3','Maschinenmodelle (Outsourcing) mit Verschleiß-Materialien',['bereich: maschinen','bereich: grafik','prio: hoch','typ: aufgabe'],'Zehn detailgetreue Maschinen.',['Ausschreibung, Auswahl der Künstler','Referenzmodell zuerst (Bagger), dann die übrigen','60–150k Dreiecke, PBR mit Verschleiß, Lichter, Kabinen'],['Alle 10 Modelle bestehen die Asset-Prüfung'])
add('M3','Hydraulik-Rigs mit IK und Ketten-/Radphysik',['bereich: maschinen','prio: hoch','typ: feature'],'Maschinen bewegen sich glaubwürdig.',['Animation Rigging, Hydraulikzylinder folgen den Armen','Ketten und Räder passen sich dem Gelände an','Schaufel greift sichtbar in den Kies'],['Keine sichtbaren Durchdringungen beim Graben'])
add('M3','Maschinen-Motorsound nach Drehzahl',['bereich: audio','bereich: maschinen','prio: mittel','typ: feature'],'Jede Maschine klingt nach Arbeit.',['Samples nach Drehzahl-Bereichen in FMOD','Hydraulik-Zischen, Ketten, Schaufel-Aufprall'],['Bei 50 Maschinen klare Mischung ohne Brei'])
add('M5','Physikalischer Himmel und volumetrische Wolken',['bereich: grafik','prio: mittel','typ: feature'],'Himmel und Licht auf AAA-Niveau.',['HDRP Physically Based Sky, Volumetric Clouds','Tag-und-Nacht mit Sternen und Mond','Wetterzustände mit Wolkendecke'],['Sonnenauf- und -untergang auf Target-Render-Niveau'])
add('M5','Musik von einem Komponisten',['bereich: audio','prio: mittel','typ: aufgabe'],'Eigene, adaptive Musik.',['Briefing, Auswahl, Vertrag','Adaptive Schichten nach Tageszeit und Aktivität'],['Mindestens 45 Minuten Musik'])
add('M6','UI-Design und Bewegungsgrafik',['bereich: ui','prio: hoch','typ: feature'],'Benutzeroberfläche auf AAA-Niveau.',['Entwürfe in Figma, Style Guide für UI','Animationen und Übergänge, UI-Sounds','Umsetzung in UI Toolkit'],['Alle Bildschirme nach Entwurf umgesetzt'])
add('M6','Barrierefreiheit vollständig',['bereich: ui','prio: mittel','typ: feature'],'Das Spiel ist für möglichst viele spielbar.',['Freie Tastenbelegung, Haltefunktionen','Untertitel und visuelle Hinweise für wichtige Geräusche','Farbsehschwäche-Modi, Textgröße, Bewegungsunschärfe und Kamerawackeln abschaltbar'],['Prüfung nach Game Accessibility Guidelines (Basic + Intermediate)'])
add('M8','Leistungstests auf Ziel- und Mindesthardware',['bereich: qa','prio: hoch','typ: aufgabe'],'Leistungsziele belegen.',['Testrechner RTX 3060 und GTX 1070','Automatisierte Benchmark-Szene (Lawine, 200 Maschinen, Regen, Nacht)'],['Ergebnisse dokumentiert, Ziele erreicht'])
existing={i['title'] for i in api(R+'/issues?state=all&per_page=100')}
n=0
for m,t,l,b in I:
    if t in existing:continue
    mt=[k for k in ms if k.startswith(m+' ')][0]
    if api(R+'/issues','POST',{'title':t,'body':b,'milestone':ms[mt],'labels':l}):n+=1
print('neu',n)
