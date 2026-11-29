# Verarbeitungskette mit Förderbändern (Spec, 2026-11-29)

Nutzer: „Maschinen mit Förderbändern verbinden, damit Steine weiterverarbeitet werden und mehr wert sind“ und
„mehr mit Förderbändern“. Vorbild Find The Needle (Sammler → Band → Verarbeitungsstufen, 5 Stufen, „Faster Belts“
billig und wirkt auf alle Bänder; Tipp der Spieler: nicht das Band beschleunigen, wenn eine Maschine bremst).

## Spielidee
- Bisher: Trichter + festes Band zum Silo = voller Preis statt Lkw-Anteil.
- Neu: **Verarbeitungsstationen** stehen im Hof. Jede Quelle (Trichter, Station) hat **genau einen Ausgang**
  (ein Band) zu einer Station oder zum Silo. So entstehen Ketten:
  `Maschinen → Trichter → Brecher → Waschanlage → Silo`.
- Jede Station macht die Steine, die sie verarbeitet, wertvoller (Faktor). Der Faktor einer Kette ist das Produkt.
- **Engpass**: Jede Station schafft nur N Steine/s. Was darüber hinaus ankommt, läuft unverarbeitet durch
  (kein Stau, keine Sackgasse) – sichtbar als „Engpass“ an der Station. Ausbaustufen erhöhen den Durchsatz.
- Kauf einer Station: sie wird platziert und bekommt automatisch ein Band zum Silo. Am Trichter/an einer Station
  wählt man mit **E „Band umlenken“** das Ziel (nächstes Ziel in Reichweite, Kreise werden verhindert).

## Stationen (Startwerte, Balance-Bot prüft)
| Station | Faktor | Durchsatz L1 | Preis | frei ab |
|---|---|---|---|---|
| Backenbrecher (Splitt) | ×1,5 | 6 Steine/s | 120 € | erstes Band |
| Waschanlage | ×1,4 | 10 Steine/s | 900 € | Brecher steht |
| Polieranlage (Zierkies) | ×1,8 | 8 Steine/s | 6.000 € | Waschanlage steht |
Ausbau je Station: +60 % Durchsatz, Kosten Preis × 0,6 × 2,2^Stufe (max. 8).

## Kern (KW.Core)
- `StationRecord { type, x, z, yaw, level, target }`, `HopperRecord.target` (0 = Silo, k+1 = Station k).
- `Stations`: Kauf, Freischaltung, `ChainFactor`, `Throughput`, `Deliver(target, n)` → Stein-Äquivalente; `CanLink` verhindert Kreise.
- Verkauf über Trichter (Hand oder Maschine) läuft durch `Stations.Deliver` (`GameSession.SellBagInto`, `Machines.SellOverBelt`).
- Spielstand: Felder neu, alte Stände lesen target 0 = Silo (wie bisher).

## Darstellung
- Blender: 3 Stationen (Brecher mit Schwungrädern + Trichter, Waschtrommel mit Wasser-Sprühbalken, Sortieranlage
  mit Rüttelsieben) mit Ein-/Auslass-Empties `In`/`Out`.
- `BeltView`: Bänder zwischen beliebigen Punkten (Auslass → Einlass), Steine sichtbar unterwegs, verarbeitete
  Steine sehen anders aus (Splitt kantiger/heller, gewaschen nass-glänzend).
- Effekte/Ton: Brecher stampft + Staub, Waschanlage plätschert + Sprühnebel, Sortierer rüttelt.
- HUD-Prompt an Trichter/Station: „E Band umlenken → Brecher“, Info „Engpass 14/6 Steine/s“.

## Reihenfolge
1. Kern + Tests (dotnet) · 2. Bot kennt Stationen, Balance · 3. Blender-Modelle · 4. Platzieren + Bänder zeichnen ·
5. Umlenken + Prompts · 6. Effekte/Ton · 7. Belege, Tests, WORKLOG.
