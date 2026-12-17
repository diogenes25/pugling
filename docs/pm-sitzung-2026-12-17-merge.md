# Merge Nachtläufe a–f, 2026-12-17

Sechs parallele Spuren (Protokolle `pm-sitzung-2026-12-16b-a` … `-f`) in `merge-2026-12-17` zusammengeführt.

## Nähte

- Reihenfolge a, d, e, f, c, b; alle sechs Merges ohne Konflikt. Die Spuren berührten fast disjunkte Dateien
  (Backend: nur Testhilfen `DeleteInWriteWindow`, `SammelkartenTests`, `PushController`-Format).
- Keine Migration, keine neue Route: `has-pending-model-changes` meldet nichts, Migrationsprobe an einer DB-Kopie entfällt.

## Prüfung

- `dotnet build Pugling.sln -c Release`: 0 Fehler.
- Release-Suite am letzten Stand: 3942 von 3942 grün (17 min 9 s). Ein erster Lauf endete ohne Ergebnis mit Exit 4 und wurde wiederholt.
- `gen-contract`, `tsc -b`: sauber. `vitest run`: 2313 von 2313 grün (205 Dateien).
- `pugling-reviewer` und `frontend-reviewer`: keine 🔴/🟡 (ein 🟢: lange erste `<summary>`-Zeile in `SammelkartenTests`).
- E2E im Merge nicht erneut gefahren; die drei neuen Specs (`album`, `hilfe-leiter`, `b1800-…`) liefen in ihren Spuren grün bzw. `hilfe-leiter` ungelaufen (Spur e) – bei der nächsten E2E-Runde mitfahren.

## Offen

- Vater: B-1433 einrichten, B-1220 Grammatik-Spalten, B-1312 Datenlauf, B-1561 Arcade-Probe, B-1445 echter WebUntis.
- Migration `CollectedCards` (Spur a, Stufe a) wartet auf Heimnetz-Start und Kopie-Probe.
- Neue Ideen: B-3300, B-3500, B-3501, B-3700.
- Retro-Vorschlag: Vite-Start im E2E hat festes 60-s-Timeout (Spur a).
