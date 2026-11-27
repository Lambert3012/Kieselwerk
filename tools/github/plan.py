import json,subprocess,sys
R='repos/Lambert3012/Kieselwerk'
def api(path,method='GET',data=None):
    cmd=['gh','api',path,'-X',method]
    if data is not None: cmd+=['--input','-']
    p=subprocess.run(cmd,input=json.dumps(data) if data is not None else None,capture_output=True,text=True)
    if p.returncode!=0: print('ERR',path,p.stdout[:200],p.stderr[:200]);return None
    return json.loads(p.stdout) if p.stdout.strip() else {}
LABELS=[('bereich: technik','5319e7','Projekt, Build, CI, Daten'),('bereich: welt','8a7420','Höhenfeld, Berg, Rutschen'),('bereich: physik','b60205','Lose Steine, GPU-Physik'),
 ('bereich: spieler','0e8a16','Ego-Controller, Werkzeuge'),('bereich: maschinen','fbca04','Maschinen, Platzierung'),('bereich: logistik','c2e0c6','Förderbänder, Silo, Lkw'),
 ('bereich: wirtschaft','1d76db','Preise, Skilltree, Prestige'),('bereich: meta','5319e7','Erfolge, Statistik, Aufträge'),('bereich: ui','d4c5f9','HUD, Menüs'),
 ('bereich: audio','bfdadc','Sound, Musik'),('bereich: grafik','f9d0c4','Shader, Licht, Effekte, Modelle'),('bereich: steam','171515','Steamworks, Store'),('bereich: qa','e99695','Tests, Leistung, Playtests'),
 ('typ: feature','a2eeef','Neue Funktion'),('typ: aufgabe','cfd3d7','Technische Aufgabe'),('typ: recherche','fef2c0','Prototyp oder Untersuchung'),
 ('prio: hoch','b60205',''),('prio: mittel','fbca04',''),('prio: niedrig','0e8a16','')]
MS=[('M0 Projektgrundlage','Unity-Projekt, Struktur, CI, Daten-Pipeline. Siehe docs/plan/02_ROADMAP.md'),
 ('M1 Spielbarer Kern','Graben, Eimer, Silo, Verkaufen, HUD, Speichern – die ersten 10 Minuten fühlen sich fertig an.'),
 ('M2 Der Kiesberg','Höhenfeld-Chunks, Rutsch-Simulation, GPU-Steinphysik, Funde und Diamant.'),
 ('M3 Maschinen und Logistik','10 Maschinen, Platzierung, Förderbänder, Lkw, Offline-Fortschritt.'),
 ('M4 Wirtschaft und Fortschritt','Skilltree, Veredelung, Aufträge, Glitzerkiesel, Prestige, Erfolge, Balance.'),
 ('M5 Atmosphäre','Tag/Nacht, Wetter, Audio, Musik, Effekte.'),
 ('M6 UI/UX und Optionen','HUD, Menüs, Einstellungen, Gamepad, Lokalisierung DE/EN, Tutorial.'),
 ('M7 Steam-Integration','Steamworks, Erfolge, Cloud, Rich Presence, Build-Pipeline.'),
 ('M8 Feinschliff und QA','Balance, Leistung, Playtests, Fehlerbehebung.'),
 ('M9 Early-Access-Release','Store-Seite, Trailer, Demo, Launch.')]
I=json.load(open('issues.json'))
if '--dry' in sys.argv:
    print(len(I),'issues');sys.exit()
have={l['name'] for l in api(R+'/labels?per_page=100')}
for n,c,d in LABELS:
    if n not in have: api(R+'/labels','POST',{'name':n,'color':c,'description':d})
ms={m['title']:m['number'] for m in api(R+'/milestones?state=all&per_page=100')}
for t,d in MS:
    if t not in ms: ms[t]=api(R+'/milestones','POST',{'title':t,'description':d})['number']
existing={i['title'] for i in api(R+'/issues?state=all&per_page=100')}
made=0
for it in I:
    if it['t'] in existing: continue
    m=[k for k in ms if k.startswith(it['m']+' ')][0]
    body=it['b']+"\n\n---\n*Teil des Projektplans, siehe `docs/plan/`.*"
    r=api(R+'/issues','POST',{'title':it['t'],'body':body,'milestone':ms[m],'labels':it['l']})
    if r: made+=1
print('angelegt',made)
