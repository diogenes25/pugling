---
tags: [typ/protokoll, bereich/pm]
aliases: [Merge Nachtläufe 2026-12-11]
---

# Merge der Nachtläufe a–d vom 2026-12-11

Vier parallele Nachtläufe ab `main` `1c6f01fe`, gemergt im Worktree `pugling-merge-1211` (Branch `merge-1211`), danach
Review über den Gesamt-Diff und Fixes. Gepusht ist nichts.

## Branches

| Spur | Branch | letzter Commit | Abgenommen | Offen |
| --- | --- | --- | --- | --- |
| a Klassenarbeit/Planer | `claude/nachtlauf-2026-12-11-a-cf5c4f` | `ff93ceff` | B-1650, B-1651 | B-1671 gemessen, Empfehlung verwerfen (Vater); B-1153 angehalten; neu B-1700 |
| b Wettläufe Löschen/Test | `claude/nachtlauf-2026-12-11-b-aa4e3e` | `9ca20b85` | B-1690, B-1691, B-1710, B-1711 | neu B-1712, B-1713; B-1660 bleibt Frage |
| c Anzeige Vater/Sohn | `claude/nachtlauf-2026-12-11-c-640c2f` | `093905d4` | B-1693, B-1673, B-1672 | neu B-1720, B-1721; Retro (c-5), (c-6) |
| d Inhalte aufräumen | `claude/nachtlauf-2026-12-11-d-d2331b` | `369c5817` | – | B-649, B-1312 gebaut, warten auf Freigabe Datenlauf |

Keine Migration in allen vier Spuren. Vertrag: neues Pflichtfeld `ownGoalOpen` am Bonus-Pool-Eintrag (Spur c).

## Merge

- Reihenfolge a → b → c → d, je `--no-ff`. Einziger Konflikt: `docs/backlog/INDEX.md` (b ∩ c, c ∩ d), per
  `.claude/scripts/backlog-index.sh` neu erzeugt.
- Keine Datei von zwei Spuren berührt; keine doppelten Story-Ids (Bereiche B-1700/1710/1720/1730); keine Migrationsnaht.
- `npm run gen:contract` ohne Änderung (Spur c hatte den Vertrag schon nachgezogen).

## Review und Fixes

`pugling-reviewer` und `frontend-reviewer` parallel über `1c6f01fe..merge-1211`; keine 🔴.

| Fund | Stufe | Entscheidung |
| --- | --- | --- |
| B-1691: der Verlierer der ersten Testantwort wird nach dem Gewinner noch einmal gewertet – gegen die **nächste** Frage, die das Kind nie gesehen hat | 🟡 | behoben: der Wiederholungsversuch wertet nur, wenn der Cursor noch auf der Frage steht, für die die Antwort geschickt wurde. Neuer deterministischer Test (Interceptor spielt den Gewinner); rote Probe **erwartet Cursor 1, gemessen 2** |
| B-649-Skript: die Löschprüfung sah nur globale Tags; Kind-Tags, Bildverknüpfung und Bildwahl gingen per Cascade mit | 🟡 | behoben: vor dem Löschen zählt das Skript nur lesend jede Zeile mit `VocabularyId` (Tabellen aus dem Schema) und lässt solche Einträge stehen; neuer Parameter `-DbPath` für Kopien. Probe an einer Kopie der echten DB: 3 Kandidaten **0 Treffer**, nach einem eingefügten Kind-Tag an #150 **1 Treffer** (`VocabularyTags: 1`) |
| Unit, Reihe, Fach doppelt löschen → 500 | 🟢 (Bestand) | behoben: unter der Sperre erneut nachsehen, sonst 404 (wie `ExerciseControllerBase.Delete`). Drei Tests; rote Probe je **erwartet 204+404, gemessen 204+500** |
| Stundenplan-Eintrag neben Fach-Löschen meldet `409 timetable_slot_taken` | 🟢 | behoben: Prüfung und Speichern unter der Schreibsperre, `catch` nur noch auf UNIQUE (2067); Kommentar in `SubjectsController` stimmt jetzt. Test; rote Probe 3/3 **erwartet 400 invalid_reference, gemessen 409 timetable_slot_taken** |
| B-1650: Plan und Arbeit beide ohne Fach gelten als „gleiches Fach“ | 🟢 | behoben (`SubjectId != null`), Test; rote Probe **erwartet [35, 36], gemessen [36, 35]** |
| Formel-Rückfall zeigt `$…$`, solange KaTeX lädt | 🟢 | offen gelassen – Verhalten von `MathText`, beim Kind gleich |
| B-1672 ohne UI-E2E; Doppel-Cast in `VaterDashboard.test.tsx` | 🟢 | offen gelassen (Vitest deckt die Regel) |
| Abdeckungs-Ratsche erwartete 362, gemessen 364/364 | – | auf 364 gesetzt (stand schon auf der Basis falsch, Spuren b/c) |

## Tests

- Nach dem Merge (vor den Fixes): `dotnet test Pugling.sln -c Release` **3529/3529**, rot nur die Ratsche (364 statt 362);
  `tsc -b` 0, Vitest **2018/2018**.
- Nach den Fixes: `dotnet test Pugling.sln -c Release` **3535/3535**, exit 0 (sechs neue Tests), Ratsche 364/364; `dotnet format --verify-no-changes` 0.

## Nach dem FF in den Haupt-Checkout

- `npm run gen:contract` (oder `npm install`): `frontend/src/lib/contract.ts` ist gitignored und kennt `ownGoalOpen` sonst
  nicht – ein nacktes `tsc -b`/`vitest` fällt dann.
- B-649: erst Heimnetz-Neustart mit diesem Stand, dann `scripts/uebersetzungssaetze-aus-dem-speicher-2026-12-11.ps1`
  (nur nach Freigabe des Vaters). B-1312 (`scripts/landeskunde-vokabeln-2026-12-11.ps1`) läuft auch mit dem alten Server.

## Offene Fragen an den Vater

1. ~~B-1671 verwerfen?~~ Am 2026-12-12 vom Nutzer entschieden: verworfen.
2. B-1700: Soll der Tagesplaner das Fach der Arbeit prüfen?
3. Freigabe der Datenläufe B-649 (113 deutsche Sätze) und B-1312 (sechs Landeskunde-Zuordnungen)?
4. Retro-Vorschläge: a (Folgerung je Leser eines Felds im Brief), (b2)/(b3), (c-5)/(c-6), (D-1)/(D-2).
