---
tags: [typ/story, status/abgenommen, bereich/turmspiel]
aliases: []
status: abgenommen
prio: P2
art: Wunsch
groesse: "M"
wo: "backend"
migration: "nein"
vertragsbruch: nein
quelle: "Teilung von B-5210 (Nachtlauf a, 2026-12-17)"
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-6101 · Offline-Paket: Server liefert Wörter, versiegelte IDs und Gültigkeit

Pack-Endpunkt `student/…/pack` für Turm (und später Tagespaket B-5213): Wörter je Position samt akzeptierter Antworten, signierte IDs und Gültigkeit 72 h. Braucht eine Ausnahme im Tor `Actions_Mit_Loesungsfeld_Sind_Vor_Dem_Studenten_Gegated` (Lösungen liegen auf dem Gerät) und eine Entscheidung zu Signaturschlüssel und Neustart (B-5210 Entscheidung 4). Server-first, ohne Gerät prüfbar.

Teil der Teilung von [B-5210](B-5210-turmspiel-offline-pakete-und-sync.md); Entscheidungen des Vaters dort (Münzen wie heute, Paket 72 h, volle Variante). Nicht geschätzt; die Reihenfolge ist B-6101 → B-6102 → B-6103.

## Entscheidungen (Agent in Vaterposition, 2026-12-18)

1. **Signatur über Data Protection**, kein eigener Schlüssel: Paket-Id und Wort-Referenzen sind versiegelt (Kind, Ausgabezeit, Nonce), der Schlüsselring liegt neben der DB und überlebt Neustarts. *Kosten:* geht der Ring verloren, sind alle ausgegebenen Pakete unlesbar (Sync → `409 offline_pack_unreadable`), die Antworten auf dem Gerät sind dann verloren.
2. **Nur das Kind selbst** bekommt das Paket (403 für Vater und für die Ansicht als Kind); Lösungsfeld-Tor mit begründeter Ausnahme `OfflinePackController.Pack`. *Kosten:* ein Kind kann sich alle Lösungen seiner Positionen holen (Anti-Cheat-Folge aus B-5210/1); gemildert nur durch das Nachrechnen im Sync.
3. **Umfang:** alle spielbaren Vokabel-Positionen mit ≥ 5 Wörtern (wie die Übersicht), je ≤ 150 Wörter; Gültigkeit 72 h. Das freie Spiel (-1) ist **nicht** im Paket → [B-7201](B-7201-freies-spiel-im-offline-paket.md). Keine Speicherung je Paket (zustandslos).

## Verlauf

- **2026-12-17** — angelegt durch Teilung von B-5210 (Nachtlauf a). Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten.
- **2026-12-18** (Nachtlauf Offline) — Freigabe des Nutzers (Autonomer Modus) 2026-12-18, Entscheidung nach Empfehlung des Agenten. Gebaut: `GET student/children/{id}/offline/pack`, `OfflinePackService`; Tests `OfflinePackTests` (3) + Lösungsfeld-Tor mit Ausnahme grün. Rote Probe: Paket-Nonce aus der Referenz-Prüfung entfernt → 1 von 7 Sync-Tests rot. Ersatzbeleg statt Rollengang (nur Server): Integrationstests. Reviewer: keine 🔴.
