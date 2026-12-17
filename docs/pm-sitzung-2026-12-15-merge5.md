# Merge Nachtläufe f/g/h (2026-12-15, Runde 5)

Worktree `merge-1215b`, Reihenfolge g, f, h; alle ohne Konflikt. Keine Migration.

- Abgenommen: B-4000, B-684, B-590 (Lehrwerk-Bezug), B-4502; B-4701 nur Server. B-4501 verworfen. Spur h baute nichts.
- Prüfung: Build 0 Fehler; `dotnet test` 3901/3901 grün; `has-pending-model-changes` sauber; Frontend `tsc -b` sauber, `vitest` 2283/2283.
  Der Lauf meldete einmal „Test Assembly Cleanup Failure" (ohne Einfluss auf das Ergebnis). Keine E2E-Auswahl gefahren.
- Review (Backend): kein 🔴. 🟡 Turm-Overview N+1 und Turmspiel-Münzen auf Auftragspositionen → B-5209. B-5208 bleibt vor B-5201 zu beheben.
- Regenerierte Doku (`docs/api-examples`, openapi-examples) mitcommittet.

## Offen

B-5208, B-5201/B-5202 (Godot-Anzeige), B-5203..B-5207, B-600/B-641/B-642 (gegrillt), Handy-/Echtdatenstories.

## Retro (nur Vorschlag)

Flacker-Stories erst mit Rot-Meldung im Wortlaut ausformulieren (Spur h fand keinen Rotlauf).
