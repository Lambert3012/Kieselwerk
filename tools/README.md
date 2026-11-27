# Werkzeuge

| Pfad | Zweck | Aufruf |
|---|---|---|
| `balance-sim.js`, `balance-params.js` | Wirtschafts-Simulation (gieriger Käufer), prüft Tempo und Leerlauf | `node tools/balance-sim.js` |
| `test/berg-messen.js` | Misst Gipfelhöhe, Kiesel-Anzahl, Ausdehnung und Erzeugungszeit des Bergs | `node tools/test/berg-messen.js` |
| `test/screenshots.js` | Bilder aus festen Blickwinkeln nach `docs/screenshots/test-*.png` | `node tools/test/screenshots.js` |
| `github/` | Skripte, mit denen Meilensteine, Labels und Issues angelegt wurden (über `gh api`) | `python3 tools/github/plan.py` usw. |

Die Tests brauchen Node.js und Playwright mit Chromium (`npm i -D playwright && npx playwright install chromium`).

## github/

| Datei | Inhalt |
|---|---|
| `plan.py` | Gemeinsame Hilfsfunktionen für die GitHub-API |
| `mk.py` | Legt Meilensteine M0–M9, Labels und die Issues an |
| `issues.json` | Alle geplanten Issues als Daten |
| `aaa.py` | Damalige Überarbeitung auf Premium-Qualität (Stand „AAA“) |
| `indie.py` | Umstellung auf „hochwertiges Indie-Spiel“ (aktueller Stand) |

Achtung: Die Skripte legen Issues neu an. Nicht erneut ausführen, wenn sie schon existieren.
