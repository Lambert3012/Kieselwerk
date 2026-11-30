# Kieselwerk – Projektplan (Unity / Steam)

Dieses Verzeichnis plant den Umstieg vom Browser-Prototyp (`index.html`) auf ein
**hochwertiges Indie-Spiel** in Unity für Steam, stilisiert und entspannt (siehe [07_QUALITAET.md](07_QUALITAET.md)). Der Prototyp bleibt die spielbare Referenz für
Mechanik und Balance, bis die Unity-Fassung ihn eingeholt hat.

| Dokument | Inhalt |
|---|---|
| [00_UEBERSICHT.md](00_UEBERSICHT.md) | Vision, Ziele, Rahmen, Prinzipien |
| [01_ARCHITEKTUR.md](01_ARCHITEKTUR.md) | Technik in Unity: Systeme, Datenfluss, Leistung |
| [02_ROADMAP.md](02_ROADMAP.md) | Meilensteine M0–M9 mit Zielen, Ergebnissen, Abnahme, Aufwand |
| [03_STEAM.md](03_STEAM.md) | Steam: Steamworks, Store-Seite, Release-Ablauf, Checkliste |
| [04_RISIKEN.md](04_RISIKEN.md) | Risiken und Gegenmaßnahmen |
| [05_PORTIERUNG.md](05_PORTIERUNG.md) | Was aus dem Prototyp übernommen wird und wie |
| [07_QUALITAET.md](07_QUALITAET.md) | Art Direction, Qualitätsmaßstab, Technik, Team und Budget |
| [08_BUDGET.md](08_BUDGET.md) | Kosten im Detail, Budget-Stufen, Förderung, Einnahmen-Rechnung |
| [09_ENTSCHEIDUNGEN.md](09_ENTSCHEIDUNGEN.md) | Getroffene Entscheidungen: 0 €, gleiche Qualität, Release auf itch.io, Steam vorbereitet |
| [10_VORBILDER.md](10_VORBILDER.md) | Vergleichsspiele, messbare Qualitätsziele, neue Spielideen |
| [06_AUFGABEN.md](06_AUFGABEN.md) | Alle Issues mit Links, nach Meilenstein |
| [12_STEINBERG_UND_BAENDER.md](12_STEINBERG_UND_BAENDER.md) | Gestapelter Berg, Bänder, Silo-Verkauf, Größen, Maschinen, Look, UI (Teile A–H) |
| [13_GESAMTKONZEPT.md](13_GESAMTKONZEPT.md) | „Der Weg des Steins“: roter Faden, Spielbogen, Phasen, offene Entscheidungen |
| [14_UPGRADES_UND_FEATURES.md](14_UPGRADES_UND_FEATURES.md) | Ideen-Katalog: neue Upgrades, Möglichkeiten, Features mit Priorität |
| [15_IDEEN_NETZ.md](15_IDEEN_NETZ.md) | Ideen-Netz als Mindmap: alle Ideen verzweigt, verknüpft und auf Sinn geprüft |
| [17_BAUWERKZEUG.md](17_BAUWERKZEUG.md) | Bauplan Bauwerkzeug (Phase 2.1–2.3) mit Code-Stellen |
| [18_LORE_UND_PAUSENRAUM.md](18_LORE_UND_PAUSENRAUM.md) | Kleine Geschichte (Chef-Anrufe, Lagebericht) + Pausenraum (Automat, Blackjack mit Spielgeld) |
| [19_MEHRSPIELER.md](19_MEHRSPIELER.md) | Koop 2–4 Spieler: gemeinsames Werk, Koop-Momente, Technik ohne Kosten |
| [16_UMSETZUNG.md](16_UMSETZUNG.md) | **Fahrplan zum Bauen:** Phasen 0–6 mit Schritten, Code-Stellen und Abnahme |

> **Stand:** Kieselwerk wird wie für eine Veröffentlichung entwickelt, nur ohne Kosten (0 €): gleiche Qualität,
> Release kostenlos auf itch.io, Steam fertig vorbereitet.
> Alle Entscheidungen: [09_ENTSCHEIDUNGEN.md](09_ENTSCHEIDUNGEN.md).

Die Aufgaben selbst stehen als **GitHub-Issues**, sortiert nach **Meilensteinen** und
**Labels** (`bereich:*`, `typ:*`, `prio:*`).

## Vision

Ein gemütlich-süchtiges Incremental-Spiel in Ego-Sicht: Du stehst vor einem Berg aus
25 Millionen Kieseln und trägst ihn ab, erst Kiesel für Kiesel mit der Hand, am Ende mit
einem Maschinenpark aus Baggern, Förderbändern, Sprengstellen und Lasern. Der Berg verhält
sich wie echtes Schüttgut: Er rutscht nach, Lawinen gehen ab, lose Steine rollen und
prallen. Irgendwo darin steckt ein einziger Diamant.

## Säulen (alles muss mindestens eine davon stärken)

1. **Befriedigendes Abtragen:** Jeder Stich, jeder Verkauf und jede Lawine fühlt sich gut an
   (Physik, Ton, Effekte, Zahlen).
2. **Stetiger Fortschritt:** Immer ein nächstes Ziel in Reichweite, nie lange Leerlauf,
   nie zu schnell (Wirtschaft per Simulation abgestimmt).
3. **Vom Handwerk zur Fabrik:** Die eigene Arbeit wird Schritt für Schritt durch selbst
   gebaute Automatik ersetzt.
4. **Der Berg als Hauptfigur:** Glaubwürdiges Schüttgut, das man sichtbar verändert.

## Ziele

| Ziel | Messgröße |
|---|---|
| Steam-Veröffentlichung als Early Access | Store-Seite live, Build freigegeben |
| Hochwertige Indie-Qualität | Qualitätsmaßstab und Art Direction aus 07_QUALITAET.md erfüllt |
| Leistung | 60 FPS bei 1080p auf GTX 1060, 1440p/60 auf RTX 3060 |
| Viele lose Steine gleichzeitig | 30.000 (Steam Deck) bis 200.000 GPU-Steine mit Stein-zu-Stein-Kollision |
| Spielzeit erster Durchgang | 6–10 Std. bis Berg leer, Prestige ab ca. 1 Std. |
| Wartezeit bis zum nächsten Kauf | median unter 1 Min., max. 10 Min. (Simulation) |
| Steam Deck | „Verifiziert“, 40 FPS mit eigener Grafikstufe |

## Rahmen

- **Engine:** Unity 6 LTS (bei Projektstart die aktuellste LTS-Version nehmen), **Universal Render
  Pipeline (URP)** mit eigenem Stil-Shader, FMOD für Audio.
- **Sprache:** C#; leistungskritische Teile mit Burst/Jobs und Compute-Shadern.
- **Plattform:** Windows und Steam Deck zum Start, Konsolen später prüfen.
- **Sprachen im Spiel:** Deutsch und Englisch zum Start.
- **Team und Budget:** siehe Varianten A–C in 07_QUALITAET.md. Die Roadmap rechnet mit
  Variante B (1 Entwickler Vollzeit, einzelne Assets, Musik und Trailer extern).
- **Preis (Vorschlag):** 14,99–19,99 €.

## Arbeitsprinzipien

- **Vertical Slice zuerst:** Erst ein kleiner, komplett fertiger Spielablauf (graben,
  verkaufen, erste Maschine), dann in die Breite.
- **Zahlen aus einer Quelle:** Alle Preise und Werte liegen in ScriptableObjects bzw. einer
  Tabelle, die auch die Balance-Simulation (`tools/balance-sim.js`) liest.
- **Messen statt raten:** Jeder Meilenstein hat ein Leistungsbudget, das im Profiler
  geprüft wird.
- **Prototyp vor Unity:** Neue Mechaniken werden zuerst im Browser-Prototyp ausprobiert,
  wenn das schneller geht.
