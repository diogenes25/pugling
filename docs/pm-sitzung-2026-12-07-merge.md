---
tags: [typ/protokoll, bereich/pm]
---

# Merge der Nachtläufe a–c vom 2026-12-06

**Basis:** `main` 5928de71 · **Merge-Worktree:** `pugling-merge-1206`, Branch `merge-1206` · nichts gepusht.

## Läufe

| Spur | Branch | Letzter Commit | Ergebnis |
|---|---|---|---|
| a | `claude/nachtlauf-2026-12-06-a-e8322d` | ff0ed7e4 | B-1551 abgenommen (Rechenweg für `Arithmetic`), neu B-1560 (Frage) |
| b | `claude/nachtlauf-2026-12-06-b-7b25e4` | feaa1609 | B-703 angehalten, wartet auf den Vater (zwei Produktfragen) |
| c | `claude/nachtlauf-2026-12-06-c-a86fd1` | 621095e2 | B-1205 angehalten: Entscheidung 1 widerspricht Entscheidung 4; Fragen 4–6 an den Vater |

Spur b zweigte von `d1a29a15` ab statt von 5928de71; ihr Commit ändert nur Markdown, der Merge lief sauber.

## Merge

Drei `--no-ff`-Merges ohne Konflikt; `docs/backlog/INDEX.md` danach per `backlog-index.sh` neu erzeugt (3c21a8be).
Keine doppelten Story-Ids. Keine Migration.

## Review und Funde

`pugling-reviewer` und `frontend-reviewer` über `5928de71..merge-1206`: kein Fund 🔴/🟡 im Backend.

- 🟢 Doku von `ReviewOutcome.Steps` nannte den Info-Modus als Ausgabeweg, dort liefert die Bewertung 204. Behoben (e8d4c32f).
- Frontend: das Editorfeld „Rechenweg“ war ungetestet (AK 2). Neuer Vitest-Fall, rote Probe ohne `mehrzeilig` fällt (e8d4c32f).
- Datenrisiko Anzeigestufe 1: in der echten `pugling.db` hat keine Rechen-Position/-Übung Stufe 1 oder einen Stufenplan
  mit 1 (Positionen 13, 210–213 alle NULL, lesend geprüft). Kein Handlungsbedarf.
- Ohne Änderung: Vorschau nur bei `$…$` (wie B-1461), Screenreader-Ansage ohne Rechenweg, keine Einführung in der
  Creator-Vorschau – je ein Nice-to-have, keine Story.

## Zahlen (merge-1206 nach den Fixes)

- `dotnet test Pugling.sln -c Release`: 3384/3384, exit 0 (vor und nach den Fixes)
- `dotnet format Pugling.sln --verify-no-changes`: 0
- Vitest 1860/1860, `tsc -b` 0 Fehler
- E2E im Merge nicht erneut gefahren (Spur a: 225 grün, einziges Rot ein Last-Timeout, allein grün)

## Offen für den Vater

- B-1551: Datenlauf `scripts/rechenweg-kapitel3-2026-12-06.ps1` erst nach dem Heimnetz-Neustart (alte API lehnt `steps` ab).
- B-1560: Münzen am Einführungstag einer Rechenaufgabe?
- B-703: Typ-Rangfolge für `build --existing`; zweiter Lauf auf dieselbe Ziel-Übung abbrechen oder auffüllen?
- B-1205: Fragen 4–6 (Münzen der Bonusaufgabe, Maß für „schwächste“, Fachmenge).
