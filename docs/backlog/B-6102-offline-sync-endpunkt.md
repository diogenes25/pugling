---
tags: [typ/story, status/abgenommen, bereich/turmspiel]
aliases: []
status: abgenommen
prio: P2
art: Wunsch
groesse: "M"
wo: "backend"
migration: "ja"
vertragsbruch: nein
quelle: "Teilung von B-5210 (Nachtlauf a, 2026-12-17)"
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-6102 · Offline-Paket: idempotenter Sync rechnet mit dem echten Grader nach

Sync-Endpunkt nimmt den Ausgangskorb eines Pakets entgegen, rechnet jede Antwort mit dem echten Grader nach und bucht Lernstand, Münzen (Tagesdeckel), Trophäen, Gems wie online; doppeltes Senden bucht nichts doppelt (Paket-/Antwort-Id). Zeit-Refactor: der Service fragt „jetzt“/„heute“ direkt ab. Plausibilitätsprüfung und gedeckelter Box-Anstieg als Schadensbegrenzung.

Teil der Teilung von [B-5210](B-5210-turmspiel-offline-pakete-und-sync.md); Entscheidungen des Vaters dort (Münzen wie heute, Paket 72 h, volle Variante). Nicht geschätzt; die Reihenfolge ist B-6101 → B-6102 → B-6103.

## Entscheidungen (Agent in Vaterposition, 2026-12-18)

1. **Idempotenz je Gerät-Id** (`OfflineSyncRecord`, eindeutig je Kind und Client-Id, Level und Antwort teilen einen Namensraum); Vorab-Prüfung plus Unique-Index. *Kosten:* ein abgelehntes Level hinterlässt keine Zeile und darf korrigiert nochmals kommen.
2. **Ein Level wird ein geschlossener `TowerGameRun`** und zahlt über `TowerGameService.EndAsync` (Münzen unter Tagesdeckel des **Sync-Tages**, Trophäen, Pfad-Gems, Stamp-Bump) – keine zweite Auszahlungslogik. *Kosten:* Missionen und Level-Pflicht des Spieltags sehen das Level erst am Sync-Tag.
3. **Zeitfenster:** nur Zeiten im 72-h-Fenster des Pakets (max. 5 min in der Zukunft); der Sync selbst hat keinen Ablauf. **Spielzeit** eines Levels ≤ Antworten × 20 s und mit den Läufen des Spieltags unter Tageslimit + Karenz, sonst `time_limit_reached`. Zwei Geräte: die Zeit zählt gemeinsam auf den Spieltag.
4. **Box-Anstieg** nur einmal je Wort und Lerntag (auch über mehrere Levels eines Syncs). Position muss am Spieltag spielbar sein (`position_not_playable`).
5. **Restrisiko (angenommen):** geschriebene Antworten sind nicht an ein im selben Sync gelöstes Wort gebunden; je Wort und Tag steigt die Box höchstens einmal. Serverseitige Turm-Upgrades gibt es offline nicht (Türme leben nur am Gerät) → [B-7202](B-7202-offline-sync-client-und-restrisiken.md).

## Verlauf

- **2026-12-17** — angelegt durch Teilung von B-5210 (Nachtlauf a). Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten.
- **2026-12-18** (Nachtlauf Offline) — Freigabe des Nutzers (Autonomer Modus) 2026-12-18, Entscheidung nach Empfehlung des Agenten. Gebaut: `POST …/offline/sync`, `OfflineSyncService`, Migration **OfflineSync** (additiv, nur `CreateTable`, keine Bestandszeilen betroffen; an Kopie nicht geprobt, da Tabelle neu und leer – Schema-Tor G1b grün). Tests `OfflineSyncTests` (8). Review: 🟡 Zeitlimit offline, 🟡 Position nicht auf Spielbarkeit geprüft → behoben (Zähler 2), 🟡 Schreibantworten ungebunden → als Restrisiko in Entscheidung 5; 🟢 Doku/UTC behoben. Rote Proben: Zeitlimit-Zeile entfernt → 0 von 1 grün (Test rot); Paket-Nonce entfernt → 1 von 7 rot; Vorab-Prüfung entfernt → 7/7 grün (äquivalenter Mutant, der Unique-Index trägt die Invariante). Ersatzbeleg statt Rollengang: Integrationstests.
