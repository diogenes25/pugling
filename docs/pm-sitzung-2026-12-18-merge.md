---
tags: [typ/protokoll, bereich/pm]
---

# Merge der Nachtläufe 2026-12-18 (Planer, Offline-Paket, Push + Karten)

Drei Spuren in `merge-1218` (von main f7a59746) vereinigt; Koordinator schrieb keinen Story-Code.

| Spur | Branch | Stories | Migration |
|---|---|---|---|
| Planer/Pflicht | `claude/nachtlauf-2026-12-18-planer-141c74` (067b0176) | B-6200, B-5213, B-5208, B-5206 abgenommen | keine |
| Offline-Paket | `claude/nachtlauf-2026-12-18-offline-f309ae` (6521a8d4) | B-6101, B-6102 (Backend) | `OfflineSync` |
| Push + Karten | `claude/nachtlauf-2026-12-18-push-karten-34d30c` (9d30362e) | B-1157 Stufe c abgenommen; Web-Push schon fertig, wartet auf Handy | `CardSetBonusAndShiny` |

## Nähte
- Einziger Konflikt: generierte `docs/api-examples/index.md` (Suite schreibt sie neu). Frontend-Nähte (`api.ts`, `types.ts`, `de.ts`, `SohnHome.tsx`, `liveRegions.test.ts`) ohne Konflikt und ohne Doppel/Verlust (Frontend-Review).
- Zwei Migrationen auf demselben Basis-Snapshot: der Snapshot ist nach dem Merge vollständig, `OfflineSync.Designer.cs` wurde ohne `CardSetBonus`/`IsShiny` erzeugt und aus dem gemergten Snapshot neu gebildet. `migrations remove` hilft hier nicht: es setzt den Snapshot auf den (fehlerhaften) Designer zurück und die Neuanlage würde die Spalten doppelt anlegen.

## Funde der Reviews
- 🟡 Offline-Sync: Trophäen/Gems nicht an Spielzeit gebunden, Run-Items unbegrenzt → Spur behob (Mindestzeit 3 s je Zuordnung, höchstens die 150 Paketwörter).
- 🟡 Designer-Datei (s. o.) → behoben.
- 🟡 `offline_pack_unreadable` nur in `GERMAN_PROBLEM_TEXT` → de/en `problem.*` ergänzt.
- 🟡 `TagesLob` in zwei Zweigen von `SohnHome` gemountet: Feier verschwindet beim Zweigwechsel (0↔>0 Aufgaben). Kosmetisch, **offen**.
- 🟡 Offene Kopie: `OfflineSyncService` dupliziert `TowerGameService.PlayableAsync` (Tag-Parameter nötig; dort liegt uncommittete Fremdarbeit). **Offen** (nach Turm-Merge).

## Nachweise am letzten Stand (c8630e9b)
- `dotnet test Pugling.sln -c Release`: 4019/4019 grün, 17 min, allein gefahren (ein früherer Lauf wurde bewusst gestoppt, weil Fixes folgten).
- `tsc -b` sauber, `vitest run` 2340/2340 (207 Dateien), `has-pending-model-changes`: keine.
- Migrationen an einer Kopie der echten `pugling.db` (Stand AnsichtBonusLaeufe): beide angewandt, `integrity_check` ok, `foreign_key_check` leer, 4 Kinder und 7 Karten erhalten, neue Tabellen leer.
- Nicht gefahren: Browser-E2E, Handy-Probe (Web-Push, Kamera), Godot.

## Offen
Handy-Probe Web-Push; Messung am Kind, ob das Album zieht; `day-praise` nur per Test belegt; B-6103 (Spiel/Web-Cache) und B-7100–B-7102, B-7201, B-7202 als `idee`.

## Retro-Vorschlag (nicht gelandet)
- Zwei parallele Migrationen: Designer der zweiten nach dem Merge aus dem Snapshot neu bilden (oder Spuren mit Migration nacheinander mergen und `migrations add` nach dem ersten Merge laufen lassen).
- Gestoppte `dotnet test`-Läufe lassen `testhost` zurück, der Dateien sperrt: erst Prozesse beenden, dann bauen.
