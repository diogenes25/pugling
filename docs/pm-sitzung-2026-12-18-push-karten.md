---
tags: [typ/protokoll, bereich/pm]
---

# Nachtlauf 2026-12-18 – Spur Web-Push + Sammelkarten

Freigabe des Nutzers (Autonomer Modus) 2026-12-18, Entscheidung nach Empfehlung des Agenten. Branch `claude/nachtlauf-2026-12-18-push-karten-34d30c`.

## Ergebnis

| Story | Stand |
|---|---|
| B-1841 / B-3204 / B-3205 Web-Push | am Code nachgeprüft, nichts zu bauen; 42 gezielte Tests grün; `wartet_auf` Handy-Probe (HTTPS, `Reminders:Subject`) |
| B-1157 Stufe c Server | gebaut, Migration `CardSetBonusAndShiny` an Wegwerf-DB geprobt, abgenommen |
| B-1157 Stufe c Oberfläche | gebaut, Vitest voll 2329/2329, abgenommen (ohne E2E-Klick) |

Entscheidungen 7–10 stehen in [B-1157](backlog/B-1157-sammelkarten-aus-gemeisterten-vokabeln.md). Zähler: Server-Sprint 1, Oberfläche 4 (je ≤ 5).

## Vorhersagen für den Merge

- `EndpointCoverageGuard.FullRunTouchedActions`: +1 Aktion (`ClaimSetBonus`); mit den anderen Spuren die Summe neu bilden.
- `SchemaGuardTests`: +2 FK-Zeilen (bereits eingetragen).
- Migrationskette: `CardSetBonusAndShiny` (20261218123246) hängt hinter `AnsichtBonusLaeufe`; bei zwei Spuren mit Migration Snapshot neu bilden.
- Neue 409-Codes `card_set_incomplete`, `card_set_claimed` (deutsche Texte vorhanden).

## Retro (nur Vorschlag)

- Neue `PointKind`-Werte: Berührungspunkte (Währungskarte, `labels.ts`, de/en) in eine Checkliste im Backend-CLAUDE.
- Ansicht-als-Kind-Sperre für jeden Münzen buchenden Knopf per Wächtertest erzwingen.

## Offen

- Handy-Probe Web-Push; Messung am Kind, ob das Album zieht (Betrag 25, Glanz 1:10 anpassen).
