# Mehrspieler / Koop (Spec, 2026-11-30)

Nutzer: „Und natürlich Mehrspieler, dann macht das Ganze viel mehr Spaß.“
Schon vorgemerkt in [10_VORBILDER.md](10_VORBILDER.md) („Koop später: 2–4 Spieler, geteilte Kasse“); Moon Sweepers wird
gerade für Koop gelobt. Nur Planung, kein Code.

---

## 1. Was für ein Mehrspieler?

**Koop für 2–4 Spieler in einem gemeinsamen Werk.** Kein Gegeneinander.
- **Gemeinsam:** ein Berg, eine Kasse, ein Bauplan-Skilltree, ein Fuhrpark, ein Chef.
- **Persönlich:** Spielfigur, Werkzeug in der Hand, Behälter-Inhalt, Kosmetik (Helm, Warnweste, Eimer-Skin).
- **Entschieden 30.11.: 2–4 Spieler.**
- Pausenraum mit gemeinsamer Werkskasse (Spielgeld, 18): Host-Einstellung „frei / nur Host / Limit pro Spieler“.
- **Rollen entstehen von selbst** (nicht festgelegt): einer gräbt und wirft aufs Band, einer baut Linien, einer steht
  am Leseband und sortiert, einer fährt Radlader.
- **Ohne Freunde voll spielbar**: Einzelspieler bleibt der Normalfall, Koop kommt dazu (Drop-in/Drop-out).

## 2. Was Koop zusätzlich bringt (Querverbindungen)

| Idee | Warum es mit mehreren mehr Spaß macht | ⇄ |
|---|---|---|
| **Steine zuwerfen** | Spieler wirft dem anderen Steine zu, der wirft aufs Band – Kette aus Menschen | 15: 2.2 Werfen |
| **Mitfahren auf dem Band** | gemeinsam aufs Silodach fahren, Unsinn machen | 12 B |
| **Linie gemeinsam bauen** | einer zieht das Band, der andere stellt Stationen | 12 C |
| **Leseband zu zweit** | einer sortiert, einer ruft „Achat!“ | 15: 4.1.1 |
| **Chef-Anruf über Lautsprecher** | wer rangeht, entscheidet die Antwort – die anderen hören mit (lustig bei „angeben“) | 18 Lagebericht |
| **Blackjack-Tisch** | wird ein echter Mehrspieler-Tisch (alle gegen den Geber), Automat bleibt allein | 18 Pausenraum |
| **Ping/Markierung** | auf Stein/Maschine/Stau zeigen: „Hier!“ | 12 B Stau |
| **Gemeinsame Momente** | Diamant-Fund, Feld geräumt, Baggersee-Finale – alle sehen es zugleich | 13 |
| **Emotes/Winken** | Daumen hoch, Schulterzucken, Werkzeug heben | – |

## 3. Technik (Sinn-Prüfung)

### Gute Ausgangslage
- Die Spiel-Logik liegt schon getrennt in `KW.Core` (`GameSession`, ohne Unity). Das passt zu einem **Host, der allein
  rechnet** (Host-Autorität): nur der Host führt `GameSession`; die anderen schicken **Befehle** und bekommen **Änderungen**.
- Der gestapelte Berg (Teil D) braucht im Netz **nur die Anzahl pro Säule** – Lage/Form jedes Steins wird auf jedem
  Rechner gleich aus dem Hash berechnet. Wenige Bytes pro Grab-Aktion.
- Bänder laufen auf allen Rechnern gleich (feste Geschwindigkeit); der Host schickt nur Ein-/Ausgänge und gelegentlich
  einen Abgleich.

### Was es schwer macht
| Problem | Gegenmittel |
|---|---|
| Lose Physik-Steine (geworfen, gerollt) laufen auf jedem Rechner anders | Physik-Steine rechnet nur der Host; andere sehen sie geglättet. Lokale Deko-Steine (Staub, kleine Kiesel) bleiben lokal |
| Viele Systeme greifen heute direkt in den Zustand (Kauf, Graben, Bauen) | **Ab Phase 1 alles als Befehl** (`Befehl: Graben(x,z)`, `Kaufen(id)`, `BandBauen(a,b)`) durch eine Stelle in `GameSession` – auch im Einzelspieler. Dann ist Netz später „nur“ Befehle verschicken |
| Spielstand gehört wem? | dem Host; Gäste behalten ihre Kosmetik lokal |
| Balance: 4 Spieler räumen den Berg schneller | Kosten und Ziele skalieren leicht mit Spielerzahl, oder Option „großer Berg“ für Koop |
| Testen braucht mehrere Spieler | Unity 6 „Multiplayer Play Mode“ (mehrere Instanzen im Editor) + Bot als Mitspieler |
| Leistung: zusätzliche Figuren, Werkzeuge, Netz-Updates | Budget in 13 Abschnitt 6 um Koop erweitern |

### Netzwerk ohne Kosten (Budget 0 €, Release auf itch.io)
- **Unity Netcode for GameObjects** (kostenlos) als Grundlage.
- Verbindung: **Epic Online Services** (kostenlos, Lobby + Relay, braucht kein Steam) **oder** Unity Relay/Lobby
  (kostenloses Kontingent – Grenzen prüfen). Später auf Steam: Steam-Lobbys/P2P (Steamworks.NET), Freunde einladen.
- Für den Anfang reicht **Einladungs-Code** (Host erstellt Raum, Freunde geben Code ein). Keine öffentlichen Server,
  kein Matchmaking mit Fremden.
- Sprachchat zunächst nicht (Discord); später ggf. über EOS/Steam.

## 4. Reihenfolge

1. **Jetzt schon (Phase 1):** Architektur-Regel „alles als Befehl durch `GameSession`“ + Ereignisse für jede Änderung.
   Kostet kaum etwas, spart später einen Umbau. (Steht in 16_UMSETZUNG.md.)
2. **Phase 7 Koop-Prototyp** (nach dem Kern-Spielablauf): 2 Spieler, gleicher Berg, Graben + Verkaufen + Band, Code-Einladung.
3. **Koop-Ausbau:** Kauf/Bau/Maschinen, Ping, Emotes, Chef über Lautsprecher, Blackjack-Tisch, Drop-in/out, 4 Spieler.
4. **Koop-Feinschliff:** Balance je Spielerzahl, Leistung, Verbindungsabbrüche, Steam-Variante.

## 5. Risiken
- **Größter Brocken des ganzen Plans.** Jedes System muss netzwerkfähig werden. Deshalb erst wenn der Einzelspieler
  steht – aber mit der Befehls-Regel von Anfang an.
- Verbindungsprobleme (NAT, Abbrüche) – Relay nutzen, Wiederverbinden einplanen.
- Gefühl: Grab-Rückmeldung muss beim Gast sofort wirken (lokal vorhersagen, Host bestätigt), sonst fühlt sich Graben
  zäh an.

## Offene Fragen an den Nutzer
- Kosten skalieren mit Spielerzahl, oder lieber „größerer Berg“ im Koop?
- ~~Lobbys~~ → entschieden 30.11.: **nur Freunde per Einladungs-Code**, keine öffentlichen Lobbys, kein Matchmaking.
