# Änderungen

## 1.5 – der Riesenberg
- Der Kiesberg ist jetzt ein Massiv aus Hauptgipfel und zwei Schultern: über 50 m hoch,
  gut 200 m breit, weiterhin genau 25 Millionen Kiesel. Vom Hof aus füllt er den Horizont
- Die Karte ist dafür größer (320 × 320 m), die Sichtweite reicht weiter, ferne Hügel stehen
  weiter weg und sind flacher, damit der Berg sie überragt
- Am Fuß des Bergs liegen halb verschüttete Fahrzeuge, ein Bürocontainer und umgedrückte
  Warnschilder. Sie sinken mit, wenn Kies nachrutscht
- Die Anzeige „Kies im Berg“ zeigt zusätzlich, wie viel Prozent schon abgetragen sind
- Alte Spielstände werden übernommen: Geld, Fähigkeiten und Fortschritt bleiben, Maschinen
  werden erstattet, der Berg startet neu

## 1.4 – Leistung
- Gelände: Beim Graben und Rutschen werden nur die geänderten Felder und ihre Nachbarn neu
  berechnet und nur dieser Bereich an die Grafikkarte geschickt. Gemessen: 0,04 ms statt
  8,2 ms pro Änderung
- Schatten werden nicht mehr jedes Bild neu gezeichnet, sondern nur, wenn sich etwas bewegt,
  das Gelände geändert hat oder du ein paar Meter weitergelaufen bist (sonst ca. einmal pro Sekunde)
- Maschinen weiter als 45 m entfernt arbeiten in größeren Schritten (seltener, dafür mehr
  pro Schritt, gleiches Ergebnis). Ab 90 m werden sie nicht mehr animiert
- „Kies im Berg“ wird mitgezählt statt 4-mal pro Sekunde 40.000 Felder zu addieren
- Staubwolken kommen aus einem festen Vorrat statt jedes Mal neu angelegt zu werden

## 1.3 – der Kiesberg
- Statt der Grube steht ein Kiesberg aus 25 Millionen Kieseln im Werk: rund 80 m breit,
  27 m hoch, an den Flanken knapp unter dem natürlichen Schüttwinkel
- Hang-Physik: Wird eine Stelle steiler als etwa 36°, rutscht Kies nach unten nach.
  Gräbst du unten, sackt der Berg darüber nach
- Rechenleistung gespart: Das Innere des Berges ist feste Masse. Physik bekommen nur die
  Steine, die beim Abtragen oder Rutschen gerade frei werden. Sie rollen und prallen den
  Hang hinunter und werden wieder Teil des Berges, sobald sie liegen bleiben
- Höchstzahl gleichzeitig rollender Steine je nach Grafikstufe: 250 / 550 / 900
- Rieseln und Grollen bei Hangrutschen, bei großen Lawinen wackelt die Kamera
- Alte Spielstände werden übernommen: Kasse, Skilltree, Erfolge und Aktien bleiben,
  Maschinen und Bänder werden abgebaut und erstattet
- Fehler behoben: Der Füllbalken des Behälters war immer gelb gefüllt

## 1.2 – neue Oberfläche
- Kasse groß oben links mit Einnahmen pro Sekunde, darunter Hinweise (kaufbare Fähigkeiten,
  Regen, Kiesrausch, Werks-Aktien) als kleine Plaketten
- Kompassleiste oben mit Himmelsrichtungen und Markierungen für Silo, Baucontainer,
  Sortiertisch, Glitzerkiesel und (mit Wünschelrute) den Diamanten
- Auftrag und Uhr oben rechts
- Behälter unten links mit großem Füllbalken (rot, wenn voll), Werkzeug und Tastenhinweisen
- Fortschritt unten rechts: Kies in der Grube, verkauft, Diamant, Funde
- Fadenkreuz wird gelb über grabbarem Kies und rot über gesperrtem Gelände
- Baucontainer mit Maschinen-Karten: Kürzel-Symbol, Anzahl, Kiesel/s, Reichweite,
  Technik-Stufe, Einnahme mit Band und Preis
- Angepasst für kleine Bildschirme und Touch

## 1.1
- Tag-und-Nacht-Wechsel (12 Minuten pro Tag): Sonnenauf- und -untergang, Sternenhimmel,
  Flutlicht im Hof, Stirnlampe in der Nacht, Uhr und Tageszähler im HUD
- Wetter: Regenschauer alle paar Minuten mit Tropfen, Regengeräusch und dunklerem Himmel;
  während des Regens ist jeder Kiesel 20 % mehr wert
- Gamepad-Steuerung (Sticks, RT graben, A springen, X benutzen, Y Skilltree, LB Förderband,
  RB Funk, B abbrechen, Start Pause)
- Startbonus nach dem Prestige: Startgeld 25 € × Aktien², ab 5 Aktien Sandschaufel und
  größerer Behälter, ab 10 Spaten und Schubkarre, ab 15 drei Greifarme, ab 25 das Sieb
- Einstellungen: Tag-und-Nacht und Wetter einzeln abschaltbar

## 1.0
- Musik: ruhige, sich langsam ändernde Akkordflächen, eigener Regler in den Einstellungen
- Spielstand exportieren und importieren (Einstellungen → Spielstand sichern)
- Hinweis im HUD, wie viele Skilltree-Fähigkeiten gerade kaufbar sind
- Shift-Klick im Skilltree kauft so viele Stufen, wie das Geld reicht
- Maschinen-Infos beim Hinschauen: Technik-Stufe, Kiesel pro Sekunde, Band oder Lkw
- Tipps im Pausenmenü, Seite „Was ist neu“, Versionsnummer
- Radlader blockiert nicht mehr unsichtbar seinen Startpunkt
- Zinsen erscheinen als kleine Einblendung statt als große Meldung

## 0.9
- 10 Maschinen (neu: Minibagger, Seilbagger, Sprengstelle)
- 46 Fähigkeiten, Technik für jede Maschinenart
- Preise mit einer Simulation abgestimmt (`tools/balance-sim.js`)

## 0.8
- Hauptmenü, Pause, Einstellungen, Statistik
- 29 Erfolge, 19 Aufträge, Glitzerkiesel, Prestige (Werks-Aktien)
- Neue Maschinen: Saugrohr, Radlader, Abbau-Laser

## 0.7
- Skilltree mit 7 Zweigen
- Eine Riesengrube mit 25 Millionen Kieseln, alles sofort kaufbar, 5 Cent pro Kiesel

## 0.6 und früher
- Incremental-Umbau, Greifarm, Förderbänder, Sortieren, der Diamant, 3D-Ego-Sicht, 2D-Prototyp
