---
tags: [typ/story, status/idee, bereich/turmspiel]
aliases: [Turm-App offline, Offline-Pakete]
status: idee
prio: P2
art: Wunsch
groesse: ""
wo: "beides"
migration: ""
vertragsbruch: ""
quelle: "Sitzung 2026-12-16 (Aufwandsanalyse Turm-App offline, Vater)"
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-5210 · Turm-App offline-fähig: Pakete laden, immer aus dem Paket spielen, später synchronisieren

Das Godot-Spiel „Vokabel-Türme" (`game/`) braucht für jede Bewertung den Server (`game/autoload/tower_server.gd`,
Umsetzung `api.gd`). Der Server läuft auf dem Rechner des Vaters und im Heimnetz: ist der Rechner aus oder das Kind
unterwegs, ist das Spiel unbenutzbar. Gewünscht: das Spiel lädt sich Levels samt Wörtern vorab als **Paket**, spielt
**immer aus dem Paket** (auch bei erreichbarem Server) und meldet die Ergebnisse später an den Server.

## Vorentscheidungen des Vaters (2026-12-16)

Vor dem Grillen gesetzt, in der Grill-Runde nur noch auf Kosten zu prüfen:

1. **Immer aus dem Paket spielen**, auch online. Der Server entscheidet nicht mehr live, sondern beim Sync.
   Das ersetzt die Frage „Ausfall mitten im Level": es gibt keinen Server-Run, der mitten im Level wegbricht.
2. **Offline wird trotzdem gebaut**, auch wenn ein dauerhaft laufender Mini-PC/Pi als Server die Ausfälle verringern würde.

## Ergebnis der Aufwandsanalyse (noch nicht am Code verifiziert)

- Der Kampf läuft schon lokal; der Server bewertet Zuordnung und Schreib-Antworten (`TowerGameService.cs`,
  `TowerGameService.Upgrade.cs`), bucht den Lernstand, zählt Spielzeit und zahlt Münzen/Trophäen/Gems.
- Neue Server-Teile: Pack-Endpunkt (Wörter, versiegelte IDs, akzeptierte Antworten, Gültigkeit, Signatur) und idempotenter
  Sync-Endpunkt, der mit dem echten Grader nachrechnet. Teuerster Posten: Zeit-Refactor, weil der Service überall
  „jetzt"/„heute" direkt abfragt.
- Neue Spiel-Teile: `LocalServer` als dritte Umsetzung von `TowerServer`, Pack-Cache und Ausgangskorb in `user://`,
  Erreichbarkeits-Check statt WLAN-Prüfung, automatische Paket-Aktualisierung bei erreichbarem Server, Sync-Anzeige.
- **Anti-Cheat-Folge:** Lösungen liegen auf dem Gerät (Ausnahme im Tor `Actions_Mit_Loesungsfeld_Sind_Vor_Dem_Studenten_Gegated`
  nötig); weil auch online aus dem Paket gespielt wird, gilt das im Normalbetrieb, nicht nur offline. Schadensbegrenzung
  im Sync: keine/gedeckelte Münzen, Plausibilitätsprüfung, begrenzter Box-Anstieg.
- Grobe Schätzung: 7–10 Arbeitstage ohne Schreib-Upgrades offline, 14–20 mit; die Pflicht „Türme wachsen nur durch Schreiben"
  (B-1159) spricht für die volle Variante.

## Offene Punkte (für `ausformuliert`/`gegrillt`)

- Münzen: ganz weglassen oder gedeckelt? Empfehlung: im Paket-Spiel keine Münzen, nur Lernstand und Trophäen.
- Paket-Gültigkeit (24/72 h) und Umfang (welche Positionen, wie viele Levels)?
- Schreib-Upgrades von Anfang an im Paket? Empfehlung: ja.
- Token-Ablauf offline; Verhalten bei Server-Neustart und neuem Signaturschlüssel.
- Tageslimit der Spielzeit: Kontingent im Paket, wie wird es auf zwei Geräten desselben Kindes abgeglichen?
- Ob `home()`, Skin-Kauf und Truhen weiter live bleiben (Empfehlung: ja, offline ausgegraut).

## Erweiterung: das Paket gilt für die ganze Pugling-App (Vater, 2026-12-16)

Der Vater will, dass die Kinder auch im Bus oder unterwegs üben können: bisher war „nicht zu Hause" die Ausrede, obwohl 3–4 Stunden
Handyzeit da waren. **Erst Pugling, dann Spiele.** Das Paket trägt darum nicht nur den Turm:

- **Tagespaket für heute und morgen** ([B-5213](B-5213-tagesplan-aus-hausaufgaben-und-stundenplan-zwei-tage.md)): Tagesaufgaben samt
  Stoff und Lösungen aller Fächer, damit das Kind ohne Netz die Pflicht und die Mindestlernzeit ([B-5212](B-5212-mindestlernzeit-als-pflicht.md))
  erfüllen kann.
- **Pugling-App selbst**: das Frontend hat heute nur einen Push-Service-Worker (`frontend/src/lib/push.ts`); es lädt seine Oberfläche
  und Daten vom Server. Nötig: Oberfläche für Offline-Betrieb ausliefern (App-Hülle B-5211 oder PWA-Cache), Antworten in einen
  Ausgangskorb schreiben, später idempotent synchronisieren.
- **Turm** wie oben, mit Wörtern aus dem Paket; Rückfall bei fehlender Position siehe [B-5216](B-5216-turmspiel-immer-spielbar.md).
- **Lernzeit offline** zählt nach dem Sync (Heartbeat-Protokoll im Ausgangskorb); Offline-Antworten werden wie online mit dem echten
  Grader nachgerechnet.

Neue offene Punkte: Paketumfang und -größe für zwei Tage über alle Fächer; Aktualisierung (nachts und beim Öffnen im WLAN); was
passiert, wenn das Handy länger als zwei Tage offline ist (Pflicht bleibt „aus dem letzten Paket", Malus erst nach Sync?).
Die Münzfrage und die Anti-Cheat-Ausnahme (Lösungen auf dem Gerät) betreffen damit **alle Fächer**, nicht nur den Turm.

## Entscheidungen (Vater, 2026-12-16, Antworten auf die offenen Punkte)

1. **Münzen wie heute.** Der Sync rechnet jede Antwort mit dem echten Grader nach und zahlt dann Münzen/Trophäen/Gems wie online.
   *Kosten:* Lösungen liegen auf dem Gerät (Ausnahme im Tor `Actions_Mit_Loesungsfeld_Sind_Vor_Dem_Studenten_Gegated`); die
   Schadensbegrenzung sitzt allein im Nachrechnen und in den bestehenden Tagesdeckeln. (Abweichung von der Empfehlung „keine Münzen“.)
2. **Paket gilt 72 h; die Pflicht bleibt „aus dem letzten Paket“.** Ist das Handy länger offline, wird nicht gemalust, bevor der erste
   Sync da ist (Malus erst nach dem Sync).
3. **Volle Variante:** Schreib-Upgrades von Anfang an im Paket. `home()`, Skin-Kauf und Truhen bleiben live und sind offline ausgegraut.
4. Noch offen (Bau-Entscheidung, kein Vater nötig): Token-Ablauf offline, neuer Signaturschlüssel, Kontingent der Spielzeit bei zwei Geräten.

## Verlauf

- **2026-12-16** — um den App-weiten Umfang erweitert (Handy-Test, Vater); siehe B-5212, B-5213, B-5215, B-5216.
- **2026-12-16** — angelegt (Quelle: Aufwandsanalyse in der Sitzung; Vater entschied: immer aus Paket spielen, Offline trotzdem bauen).
- **2026-12-17** (Nachtlauf a) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Faktisch XL (7–20 Arbeitstage, Server + Godot + Web, Lösungen auf dem Gerät): im Nachtlauf nicht gebaut, geteilt in [B-6101](B-6101-offline-paket-endpunkt.md) (Pack, Server), [B-6102](B-6102-offline-sync-endpunkt.md) (Sync, Server, Migration) und [B-6103](B-6103-offline-spiel-und-web-cache.md) (Spiel/Web, Gerät). Diese Story bleibt `idee` als Klammer.
