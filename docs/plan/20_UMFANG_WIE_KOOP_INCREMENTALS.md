# Umfang wie die aktuellen Koop-Incrementals (Abgleich 2026-12-02)

Nutzer: „Sollte so umfangreich sein wie die neuesten Incremental-Games (Mond säubern, Pyramide bauen, Asteroid
zerstören) – die neuesten Trymacs-Incremental-Games.“

Vergleichsspiele (Steam-Seiten und Guides, Stand 02.12.2026; ob genau diese drei gemeint sind, ist nicht belegt):
- **Moon Sweepers** (DragDrop Games, 23.10.2026): bis 16 Spieler, Mondstaub sammeln und verkaufen, Werkzeug-Kette,
  Fahrzeuge aus der Garage mit eigenen Upgrades, feste Stationen + tragbare Abgabestelle, Förderbänder, Presse,
  Kapseln mit Fängern, ein Automatisierungs-Roboter räumt ganze Sektoren, Teleport zwischen Stationen, Anzug-Upgrades.
  Kritik der Spieler: das Endspiel flacht ab, Bänder/Pressen zu langsam.
- **How They Built the Pyramids** (Pattez Games, 13.11.2026): 1–8 Spieler, Ziegel herstellen, eine riesige Pyramide
  bauen, aus einer kleinen Werkstatt wird eine automatisierte Produktionslinie, angeheuerte Helfer arbeiten mit.
- **No Asteroids** (Unruled Games, 24.11.2026): 1–8 Spieler, einen Asteroiden von 5 Mio. m³ in Ego-Sicht abtragen,
  Schiff und Ausrüstung verbessern, Drohnen (Graben, Erkunden, Sprengen), Raketen-Schwarm mit Tunnel-Modus,
  Sprengladungen, 5 Spielstände, Schwer-Modus.

**Regel:** nur Genre-Mechaniken übernehmen und eigen umsetzen (Kies, Werk, Baggersee) – keine Namen, Figuren, Optik
oder Abläufe einzelner Spiele.

---

## 1. Wo Kieselwerk schon mithält

| Bereich | Kieselwerk heute |
|---|---|
| Ein großes, endliches Ziel | Berg mit 5 Mio. echten Steinen, Felder, Meilensteine, Diamant |
| Werkzeug-Kette Hand → Maschine | 8 Schaufeln, Behälter, 36 Fähigkeiten im Skilltree, 8 Maschinentypen mit Stufen I–III |
| Förderbänder + Verarbeitung | Bänder bauen (Stufen I–IV), Trichter, Brecher/Wäsche/Politur/Sieb, Silo mit Anzeigetafel, Stau |
| Selbst fahren | Radlader |
| Finden und Sammeln | Funde, Kram, seltene Sorten sichtbar im Berg, Wünschelrute, Fund-Drohne |
| Belohnungsgefühl | Thock-Kette, Kasse, Konfetti, Squash & Stretch, Spielautomat |
| Nebenbei | Aufträge mit Kunden, Erfolge, Werk verkaufen (Prestige), Offline-Ertrag |

## 2. Was fehlt (nach Wirkung sortiert)

| # | Lücke | Was die anderen haben | Kieselwerk-Version | Aufwand |
|---|---|---|---|---|
| L1 | **Koop** | 8–16 Spieler | **1–6 Spieler** (Nutzer 02.12., statt 2–4 vom 30.11.); Plan 19 (PR #87): Host rechnet, Code-Einladung. Grundstein „alles als Befehl durch `GameSession`“ fehlt noch | sehr groß |
| L2 | **Fuhrpark zum Selbstfahren** | mehrere Fahrzeuge, Garage, Upgrades je Fahrzeug | Dumper, Mini-Bagger (fahrbar), Saugwagen; Garage am Hof; je Fahrzeug Motor / Mulde / Reichweite / Schnell-Entleeren | groß |
| L3 | **Sprengen + Spezialwerkzeug** | Sprengladungen, Tunnel-Modus | Sprengladung setzen (Countdown, Steinregen – Ideen-Liste 18 §2), Presslufthammer für Kernfels, Werfen | mittel |
| L4 | **Grab-Drohnen** | Graben, Erkunden, Sprengen | Drohnen-Schwarm aus dem Container: Sammel-Drohne (lose Steine), Späher (Funde), Spreng-Drohne; Stufen | mittel |
| L5 | **Groß-Automat fürs Endspiel** | Roboter räumt ganze Sektoren | „Abraum-Kolonne“: räumt ein Feld auf der Karte selbst ab und zieht weiter (Plan 15: Arbeitsbereich zeichnen) | mittel |
| L6 | **Sichtbares Bauprojekt** | Pyramide wächst aus eigenen Ziegeln | Ein Werk, das aus dem eigenen Kies wächst: Kies-Damm für den Baggersee / Gabionen-Mauer / Betonwerk-Turm; jede Lieferung setzt sichtbar Steine dazu | mittel |
| L7 | **Helfer** | angeheuerte Arbeiter | Hilfsarbeiter in Warnweste, die lose Steine einsammeln und zum Trichter tragen (Plan 15 hatte „Personal“ gestrichen – als *Helfer* statt Personalverwaltung neu prüfen) | mittel |
| L8 | **Fortbewegung im großen Werk** | Teleport zwischen Stationen | Werks-Fahrrad / Quad, später Seilbahn zwischen Silo, Container und Berg-Stationen | klein–mittel |
| L9 | **Ausrüstung am Körper** | Anzug, Nachtsicht | Stirnlampe (Nachtschicht), Sicherheitsstiefel (schneller auf Kies), Rucksack-Kiepe (Plan 14) | klein |
| L10 | **Modi + Spielstände** | 5 Spielstände, Schwer-Modus | 5 Spielstand-Plätze; Modi: Normal, Schwer (weniger Ertrag), **Vertrag** (Berg in N Tagen räumen, mit Wertung) | klein–mittel |
| L11 | **Endspiel ohne Plateau** | (Kritikpunkt bei Moon Sweepers) | Band-/Stations-Stufen über IV hinaus, Prestige mit neuer Geologie, Bauprojekt L6 als Senke, Ziel Baggersee | mittel |

## 3. Reihenfolge (Vorschlag)

1. **Grundstein Koop (Cloud geht):** Befehls-Schicht `GameSession.Do(Command)` für Graben, Kaufen, Bauen, Verkaufen,
   Automat – erst im Einzelspieler, mit Tests. Ohne sie wird Koop später ein Umbau des halben Spiels.
2. **L10 Spielstände + Modi** (Kern, Cloud geht) – schnell, sichtbar, Grundlage für „Vertrag“.
3. **L3 Sprengen + L4 Drohnen** – die größten Spaß-Momente, passen zu den losen Steinen.
4. **L2 Fuhrpark + Garage** – Fahren ist ein eigenes Verb, wie der Radlader schon zeigt.
5. **L6 Bauprojekt + L5 Abraum-Kolonne + L11** – Mittel- und Endspiel tragen.
6. **L1 Koop-Prototyp** (2 Spieler) → Ausbau auf 4 (oder mehr, siehe offene Frage).
7. L7 Helfer, L8 Fahrrad/Seilbahn, L9 Ausrüstung dazwischen, wo es passt.

Jeder Schritt mit Abnahme-Satz, Bot-Lauf (Balance) und Beleg im WORKLOG – wie bisher.

## 4. Offene Fragen an den Nutzer
- ~~Koop-Größe~~ → entschieden 02.12.: **1–6 Spieler**.
- Bauprojekt (L6): Damm für den Baggersee, Mauer oder etwas ganz anderes?
- Helfer (L7) wieder aufnehmen?
