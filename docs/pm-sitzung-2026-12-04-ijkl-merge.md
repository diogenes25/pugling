---
tags: [typ/protokoll, bereich/pm]
---

# Orchestrierung der Nachtläufe i–l (2026-12-03/04): Merge, Review, Fixes

Vier parallele Nachtläufe in eigenen Worktrees ab `main` f3c4c208, danach Merge in `merge-1204`, Review und Fixes.
Auftrag des Nutzers: „Ich starte wieder 4 Nachtläufe, so wie die Nacht zuvor“, nach den Läufen „Ja, wie zuvor“ (offene
Fragen stellvertretend beantworten, mergen, reviewen, Funde beheben). Gepusht wurde nichts.

## Spuren und Ergebnis

| Spur | Branch | Abgenommen | Sonst |
|---|---|---|---|
| i | `claude/nachtlauf-2026-12-04-i-74c2c8` (4f190173) | B-1320 | B-1444 gebaut, wartet auf den Datenschritt in der echten DB |
| j | `claude/nachtlauf-2026-12-04-j-53d633` (892145d9) | B-1461, B-1495, B-1496 | B-1510 neu (Defekt); CI auf Node 22 |
| k | `claude/nachtlauf-2026-12-04-k-180e61` (755fa5ab) | B-223 (Stufe 1) | Migration `TippAbruf`; B-1520 neu (Frage) |
| l | `claude/nachtlauf-2026-12-04-l-013201` (7644f74a) | B-860, B-1470 | B-1454 angehalten (Art), B-1530 neu (Defekt) |

Der Backlog gab nur drei baubare `geschaetzt`-Stories her (B-1444, B-1461, B-223); Spur l fuhr dazu zwei Defekte.

## Stellvertretende Antworten und eingetragene Entscheidungen

Beschriftet als „stellvertretend auf Anweisung des Nutzers (Orchestrierung, 2026-12-04)“ – bitte gegenlesen:

- **B-1444**, Fragen 2 und 3 aus Spur i: beides bleibt wie gebaut (Anzeige nach Entscheidung 6; ohne Fach nur, wenn
  Langnamen zwei verschiedene Fächer treffen). Frage 1 (Datenschritt Mathe → Mathematik in der echten DB, dann Import)
  bleibt beim Vater.
- **B-1454**: `art: Aufräumen`, Schalter `Exercises:MinWordsOnAssignEnabled` ganz entfernen. Der Auftrag an Spur l, sie
  als Sprint 3 zu fahren, wurde von der Berechtigungsprüfung der Sitzung abgelehnt; **B-1454 ist nicht gebaut.**

Eingetragen aus dem Chat vom 2026-12-03 (Commit b00efb72): B-580, B-618, B-619, B-621, B-622 und B-1210 verworfen;
Entscheidungen zu B-1205 (Bonusaufgabe), B-1448 (Check beim Öffnen am Vortag, vorhandene Übung der Unit) und B-586 Z3
(nur der Vater antwortet). Rest bei B-618/B-619: eine Gewichtung von Hand und die Anzeige der Fächer-Verteilung für den
Sohn deckt der Planer (B-680) nicht ab; nach dem Leitbild Privatlehrer bewusst nicht neu angelegt.

## Merge

Reihenfolge i → j → l → k in `merge-1204`, je `--no-ff`, vor jedem Commit `git diff --cached --check`.

- `docs/backlog/INDEX.md` (j, k): per `backlog-index.sh` neu erzeugt. Keine doppelten Story-Ids.
- `EndpointCoverageGuard.FullRunTouchedActions` (i/l 360 gegen k 361): 361 übernommen – k fügt genau die Action `Hint`
  hinzu; der Volllauf bestätigt den Wert.
- Zwei Leerzeilen mit Leerzeichen im Protokoll von k bereinigt; `docs/api-examples/study-plans.md:454` trägt ein vom
  Generator erzeugtes Leerzeichen (byte-stabil, belassen).
- `frontend/node_modules` im Merge-Worktree per `npm ci` (eigene Kopie, enthält `katex`).

## Review und Fixes

`pugling-reviewer` und `frontend-reviewer` parallel über `main..merge-1204`, danach ein Re-Review über die Fix-Commits.

| Fund | Stufe | Behebung |
|---|---|---|
| Tipp über eine Runde von gestern stempelt gestern, heute zahlt voll | 🟡 | c0a78bf6: Kind nur auf Runden von heute (403); rote Probe 1/15 → 15/15 |
| Screenreader hört den bezahlten Tipp nicht (Fokus springt ins Feld) | 🟡 | bacc0bfe: sr-only-Region `tipp-ansage`, Formel als „Formel“; dazu Doppeltipp-Test; rote Probe 2/66 |
| E2E: `tipp-kostet.spec.ts` fand den Tipp-Text doppelt (sr-only-Region) | 🟡 eigener Fund | Spec auf sichtbare Zeile und Ansage-Region getrennt; rot im Volllauf, danach 1 passed |
| Re-Review: Test nagelt die Kind-Bedingung nicht fest | 🟡 | f5b48334: Vater liest alte Runde ohne Stempel; rote Probe 1/15; `403` in OpenAPI |
| Übersetzung auf „Übersetzung + …“-Stufen ist jetzt bezahlter Tipp | 🟡 Produktfrage | B-1540 (Frage, Empfehlung: als Material zeigen) |
| Mischrunde/Bonus geben den Tipp gratis | 🟢 | schon B-1520 |
| Fachzuordnung Hausaufgabe/Stundenplan in umgekehrter Reihenfolge | 🟢 | B-1541 |
| Doppelabruf auf frischer Karte (500), Karte zweimal in der Runde | 🟢 | B-1542 |
| Ziel löschen gegen Vorstufe anlegen | 🟢 | schon B-1530 |
| Tipp-Knopf/Formel-Vorschau: Kosten vorher, Fokus bei Fehler, `aria-describedby`, `{{1}}` roh, `engines` | 🟢 | B-1543 |
| Ownership-Test für `Hint` fehlt | 🟢 | kein Fix: `OwnershipMatrixTests` ruft jede Action unter `{planId}` mit fremder Anmeldung |
| Neue-Inhalt-Bonus wird mit dem Tipp halb verbraucht | 🟢 | zur Kenntnis an den Vater (deckt Entscheidung 3) |

## Testzahlen (gemessen, `merge-1204`)

- `dotnet test Pugling.sln -c Release`: 3359/3359 `exit=0` auf 7f9e13cf (Merge), 3360/3360 `exit=0` auf e08dd873 (nach
  den ersten beiden Fixes). Der Nachzügler f5b48334 ändert einen Test und ein Attribut: `TippKostetTests` 15/15,
  `ContractDocumentTests` 3/3, `dotnet format --verify-no-changes` 0.
- Nachzügler auf `main` (a1426c3b, „Tagesauswertung: Übungszeit zählt die eigenen Tests mit“, andere Sitzung) per
  Merge 2a696605 hereingeholt, ohne Konflikt; danach `dotnet test Pugling.sln -c Release` 3361/3361 `exit=0`.
- `dotnet format Pugling.sln --verify-no-changes`: 0.
- Frontend: `npm run build` 0, `tsc -b` 0, Vitest 1839/1839 (165 Dateien).
- Playwright voll (Ports 5245/5185) auf 427cb7b8: 224 passed, 1 failed – `tipp-kostet.spec.ts`, Strict-Mode-Verstoß:
  den Tipp-Text gab es durch die neue sr-only-Region zweimal (Folge von bacc0bfe). Die Spec prüft jetzt die sichtbare
  Zeile (`.sub`) und die Ansage-Region getrennt; Nachlauf der Spec: 1 passed.

## Migrationsprobe

Kopie der echten DB über `kopie-server.sh` (Port 5205). Die echte DB steht bei `AnsichtAlsKind` (51 Einträge in der
Historie); an der Kopie liefen neun Migrationen bis `20261203205843_TippAbruf` durch (60). Alle 91 Bestandstabellen mit
unveränderter Zeilenzahl (`PositionItemProgress` 823, keine mit `HintedOn`), neu und leer: `DailySummaries`,
`HomeworkPhotos`, `SchoolHomeworkChecks`. `/health` 200.

## Offen für den Vater

1. **B-1444**: Freigabe für den Datenschritt Mathe → Mathematik in der echten DB, dann Import je Kind prüfen.
2. **B-1454**: Soll ein Nachtlauf sie bauen? Der Fortsetzungsauftrag wurde abgelehnt, nicht entschieden.
3. **B-1520, B-1540**: Tipp in Mischrunde/Bonus und Übersetzung auf Lückentext-Stufen.
4. **Stellvertretende Antworten** in B-1444 und B-1454 gegenlesen.
5. **Retro-Vorschläge** i/j/k/l (nicht gelandet), u. a. k4 und l: Worktree-Läufe mit Frontend-Arbeit starten mit eigenem
   `npm ci`; L2: der Merge liest `exit=` statt „Passed!“.
6. **CI auf Node 22** (B-1496) zeigt sich erst beim Push; Haupt-Checkout braucht `npm install` in `frontend/` (`katex`).
7. **Heimnetz-Start** spielt neun Migrationen ein (Reihenfolge siehe Migrationsprobe).
