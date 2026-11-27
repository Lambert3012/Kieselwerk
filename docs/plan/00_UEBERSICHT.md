# Kieselwerk – Projektplan (Unity / Steam)

Dieses Verzeichnis plant den Umstieg vom Browser-Prototyp (`index.html`) auf ein
vollständiges Unity-Spiel für Steam. Der Prototyp bleibt die spielbare Referenz für
Mechanik und Balance, bis die Unity-Fassung ihn eingeholt hat.

| Dokument | Inhalt |
|---|---|
| [00_UEBERSICHT.md](00_UEBERSICHT.md) | Vision, Ziele, Rahmen, Prinzipien |
| [01_ARCHITEKTUR.md](01_ARCHITEKTUR.md) | Technik in Unity: Systeme, Datenfluss, Leistung |
| [02_ROADMAP.md](02_ROADMAP.md) | Meilensteine M0–M9 mit Zielen, Ergebnissen, Abnahme, Aufwand |
| [03_STEAM.md](03_STEAM.md) | Steam: Steamworks, Store-Seite, Release-Ablauf, Checkliste |
| [04_RISIKEN.md](04_RISIKEN.md) | Risiken und Gegenmaßnahmen |
| [05_PORTIERUNG.md](05_PORTIERUNG.md) | Was aus dem Prototyp übernommen wird und wie |
| [06_AUFGABEN.md](06_AUFGABEN.md) | Alle 58 Issues mit Links, nach Meilenstein |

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
| Läuft auf Mittelklasse-PCs | 60 FPS bei 1080p auf GTX 1060 / RX 580, 16 GB RAM |
| Viele lose Steine gleichzeitig | 50.000+ (Hoch), 10.000+ (Niedrig) mit Steinen untereinander |
| Spielzeit erster Durchgang | 6–10 Std. bis Berg leer, Prestige ab ca. 1 Std. |
| Wartezeit bis zum nächsten Kauf | median unter 1 Min., max. 10 Min. (Simulation) |
| Steam-Deck-tauglich | „Spielbar“-Einstufung |

## Rahmen

- **Engine:** Unity 6 LTS (bei Projektstart die aktuellste LTS-Version nehmen), Universal
  Render Pipeline (URP).
- **Sprache:** C#; leistungskritische Teile mit Burst/Jobs und Compute-Shadern.
- **Plattform:** Windows zuerst, Steam Deck (Linux/Proton) prüfen, macOS optional später.
- **Sprachen im Spiel:** Deutsch und Englisch zum Start.
- **Team-Annahme:** 1 Entwickler, Teilzeit (~15 Std./Woche), Assets teils zugekauft.
- **Preis (Vorschlag):** 9,99–14,99 € in Early Access.

## Arbeitsprinzipien

- **Vertical Slice zuerst:** Erst ein kleiner, komplett fertiger Spielablauf (graben,
  verkaufen, erste Maschine), dann in die Breite.
- **Zahlen aus einer Quelle:** Alle Preise und Werte liegen in ScriptableObjects bzw. einer
  Tabelle, die auch die Balance-Simulation (`tools/balance-sim.js`) liest.
- **Messen statt raten:** Jeder Meilenstein hat ein Leistungsbudget, das im Profiler
  geprüft wird.
- **Prototyp vor Unity:** Neue Mechaniken werden zuerst im Browser-Prototyp ausprobiert,
  wenn das schneller geht.
