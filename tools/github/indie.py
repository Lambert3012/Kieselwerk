import json,subprocess,urllib.parse
R='repos/Lambert3012/Kieselwerk'
def api(path,method='GET',data=None):
    cmd=['gh','api',path,'-X',method]
    if data is not None: cmd+=['--input','-']
    p=subprocess.run(cmd,input=json.dumps(data) if data is not None else None,capture_output=True,text=True)
    if p.returncode!=0: print('ERR',path,p.stdout[:200]);return None
    return json.loads(p.stdout) if p.stdout.strip() else {}
api(R+'/labels/'+urllib.parse.quote('qualität: aaa'),'PATCH',{'new_name':'qualität: premium','description':'Teil des Qualitätsmaßstabs (hochwertiges Indie-Spiel)'})
ms={m['title']:m['number'] for m in api(R+'/milestones?state=all&per_page=100')}
api(R+'/milestones/%d'%ms['M1 Vertical Slice (AAA-Qualität)'],'PATCH',{'title':'M1 Vertical Slice','description':'Die ersten 10 Minuten in finaler Qualität: Hof, Graben, Verkaufen – Look, Ton und Gefühl auf Release-Niveau.'})
api(R+'/milestones/%d'%ms['M0 Projektgrundlage'],'PATCH',{'description':'Vorproduktion: Projekt mit URP und FMOD, Art Direction (stilisiert, entspannt), Technik-Prototypen, Pipeline, Team- und Budgetentscheidung. Siehe docs/plan/07_QUALITAET.md'})
TITLES={
 'Unity-6-LTS-Projekt mit HDRP und FMOD anlegen':'Unity-6-LTS-Projekt mit URP und FMOD anlegen',
 'Technik-Prototyp: HDRP-Gelände mit Displacement und Kiesel-Detailschicht':'Technik-Prototyp: Stil-Shader und Gelände mit Kiesel-Detailschicht',
 'Kiesel-Scan-Bibliothek (40–80 Formen)':'Kiesel-Formen-Bibliothek (30–50 handmodellierte Formen)',
 'Physikalischer Himmel und volumetrische Wolken':'Stilisierter Himmel, Wolken und Wolkenschatten',
 'Maschinenmodelle (Outsourcing) mit Verschleiß-Materialien':'Maschinenmodelle im Stil-Guide (teils extern)',
 'Volumetrischer Staub bei Lawinen und Graben':'Weiche Staubwolken bei Lawinen und Graben',
 'Musik von einem Komponisten':'Musik (Komponist oder Lizenz)',
 'Art Direction und Target Renders':'Art Direction „gemütliche Baustelle“ und Zielbilder'}
REPL=[('07_AAA_QUALITAET.md','07_QUALITAET.md'),('High Definition Render Pipeline (HDRP), DirectX 12','Universal Render Pipeline (URP) mit eigenem Stil-Shader'),
 ('HDRP-Qualitätsstufen Niedrig/Mittel/Hoch/Ultra anlegen','Qualitätsstufen Steam Deck/Niedrig/Mittel/Hoch anlegen'),('Testszene mit physikalischem Himmel läuft mit 60 FPS auf RTX 3060','Testszene mit Stil-Shader läuft mit 60 FPS auf GTX 1060'),
 ('Spiel in AAA-Qualität','hochwertiges Indie-Spiel'),('Höhenfeld-Chunk mit Tessellation/Displacement','Höhenfeld-Chunk mit Stil-Shader (weiche Verläufe, Rand-Licht)'),
 ('Nahaufnahme hält dem Vergleich mit Fotos stand','Nahaufnahme passt zu den Zielbildern der Art Direction'),('Megascans/Fab oder eigene Fotogrammetrie','Handmodelliert im Stil-Guide, leicht abgerundet, Farbe über Vertex-Farben'),
 ('Echte Steinformen für Gelände und lose Steine.','Stilisierte Kiesel-Formen für Gelände und lose Steine.'),('Bis zu 1.000.000 Steine auf Ultra','Bis zu 200.000 Steine auf der höchsten Stufe, 30.000 auf dem Steam Deck'),
 ('300.000 Steine bei 60 FPS auf RTX 3060','60.000 Steine bei 60 FPS auf GTX 1060'),('GPU-Steine sehen aus und verhalten sich wie echter Kies.','GPU-Steine verhalten sich wie echter Kies und passen zum Stil.'),
 ('Lokale volumetrische Nebel-Volumen','Weiche Partikelwolken, vom Licht eingefärbt'),('Staub reagiert auf Sonnenlicht und Wind','Staub wirkt weich und passt zum Stil'),
 ('HDRP Physically Based Sky, Volumetric Clouds','Stilisierter Himmel mit Farbverläufen je Tageszeit, Wolken und Wolkenschatten'),('Himmel und Licht auf AAA-Niveau.','Himmel und Licht, die die gemütliche Stimmung tragen.'),
 ('Sonnenauf- und -untergang auf Target-Render-Niveau','Sonnenauf- und -untergang auf dem Niveau der Zielbilder'),('60–150k Dreiecke, PBR mit Verschleiß, Lichter, Kabinen','Klare Silhouetten, 15–40k Dreiecke, gemalte Gebrauchsspuren, Lichter'),
 ('Ausschreibung, Auswahl der Künstler','Selbst bauen oder einzelne Modelle extern vergeben'),('Zehn detailgetreue Maschinen.','Zehn stilisierte Maschinen mit Charakter.'),
 ('Referenzfotos echter Baumaschinen, eigene Markenoptik (keine echten Marken)','Referenzen echter Baumaschinen, stilisiert, eigene Markenoptik (keine echten Marken)'),
 ('Benutzeroberfläche auf AAA-Niveau.','Benutzeroberfläche, die zum Stil passt und sich hochwertig anfühlt.'),
 ('Moodboard (Kieswerke, Baumaschinen, Licht zu Tageszeiten)','Moodboard: stilisierte Spiele mit gutem Licht (z. B. Tiny Glade, Astroneer, Satisfactory, Hydroneer), Kieswerke, Baumaschinen'),
 ('Style Guide: Materialien, Farben, Verschleiß, Maßstab','Style Guide: Formen (abgerundet), Farbpalette, Licht, Gebrauchsspuren, Maßstab, Do/Don\'t'),
 ('2–3 Target Renders (Standbilder in Zielqualität)','2–3 Zielbilder (Standbilder im fertigen Look)'),
 ('Varianten aus 07_QUALITAET.md bewerten','Varianten A–C aus 07_QUALITAET.md bewerten (Solo, Solo + Zukauf, Duo)'),
 ('Festlegen, mit welchem Team und Budget AAA-Qualität erreicht wird.','Festlegen, mit welchem Team und Budget das Spiel gebaut wird.'),
 ('Testrechner RTX 3060 und GTX 1070','Testgeräte GTX 1060, RTX 3060 und Steam Deck'),('Eigene, adaptive Musik.','Entspannte Musik, eigens komponiert oder lizenziert.'),
 ('Briefing, Auswahl, Vertrag','Komponist beauftragen oder passende Lizenzmusik auswählen'),('Mindestens 45 Minuten Musik','Mindestens 30 Minuten Musik'),
 ('Teil des AAA-Qualitätsmaßstabs','Teil des Qualitätsmaßstabs')]
n=0
for i in api(R+'/issues?state=open&per_page=100'):
    t=TITLES.get(i['title'],i['title']);b=i['body'] or ''
    for a,c in REPL:b=b.replace(a,c)
    if t!=i['title'] or b!=(i['body'] or ''):
        api(R+'/issues/%d'%i['number'],'PATCH',{'title':t,'body':b});n+=1
print('geändert',n)
mt=[k for k in ms if k.startswith('M8 ')][0]
api(R+'/issues','POST',{'title':'Steam-Deck-Grafikstufe und Verifizierung','milestone':ms[mt],'labels':['bereich: qa','bereich: grafik','prio: mittel','typ: aufgabe','qualität: premium'],
 'body':"## Ziel\nDas Spiel läuft auf dem Steam Deck gut und bekommt die Einstufung „Verifiziert“.\n\n## Umfang\n- Eigene Grafikstufe (Auflösung, Schatten, Steinbudget 30.000)\n- Textgrößen und Bedienung für 800p\n- Prüfung nach den Valve-Kriterien\n\n## Abnahme\n- [ ] 40 FPS bei typischer Spielsituation\n- [ ] Alle Texte lesbar, komplett mit Controller spielbar\n\n---\n*Teil des Projektplans, siehe `docs/plan/07_QUALITAET.md`.*"})
