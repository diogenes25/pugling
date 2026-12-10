---
tags: [typ/protokoll, bereich/pm]
---

# Merge der Nachtläufe a–d vom 2026-12-09

**Datum:** 2026-12-09/10 · **Orchestrierung:** Haupt-Checkout, Merge im Worktree `pugling-merge-1209` (Branch `merge-1209`)
**Basis:** `main` cefb46a4 · **Nichts gepusht.** `main` am 2026-12-10 per `--ff-only` auf `merge-1209` vorgezogen.

## Branches

| Spur | Branch | Letzter Commit | Abgenommen | Neu abgelegt |
| --- | --- | --- | --- | --- |
| a Friedrich-Sprint | `claude/nachtlauf-2026-12-09-a-a1db3e` | a5e9ddda | B-1568, B-1562, B-1567, B-1563 | B-1570; B-944 geteilt in B-1571–B-1577 |
| b Kind fragt den Betreuer | `claude/nachtlauf-2026-12-09-b-398da4` | f640fa01 | B-586 | B-1580 |
| c Hausaufgaben-Fotos | `claude/nachtlauf-2026-12-09-c-f079be` | 2552f086 | B-761, B-1321, B-1323 | B-1590, B-1591; B-763 gebaut, wartet auf Handy-Probe |
| d Tipp/Formel/Lückentext | `claude/nachtlauf-2026-12-09-d-b6f52a` | 06d53861 | B-1530, B-1542, B-1541, B-1510, B-1543 | B-1600–B-1602 |

Lauf b endete am Fünfer-Zähler der Review-Funde (6 > 5).

## Merge

Reihenfolge a → d → c → b, je `git merge --no-ff`. Konflikt nur in `docs/backlog/INDEX.md`, jedes Mal per
`backlog-index.sh` neu erzeugt. `PositionPlayService.cs` (a und d) und `i18n/de.ts`/`en.ts` (b und c) ohne Konflikt
zusammengeführt; das Review hat die Nähte geprüft. Keine doppelten Story-Ids. `docs/openapi/v1.json` gültig.

**Migration:** einzig `20261209233420_FeedbackReply` (Spur b), direkt hinter `20261203205843_TippAbruf` – Kette linear.
An einer Kopie der echten DB geprobt (Port 5205, 2026-12-10 11:31): 15 Meldungen vorher und nachher, keine bekam eine
Antwort, `pragma foreign_key_check` leer, Historie endet auf `FeedbackReply`. Die echte DB hält heute keine
Strafe mit `RefundedByFeedbackId`.

**Neue Verfahrensregel** (Spur c, vom Nutzer am 2026-12-10 bestätigt): `pm-loop` Rollengang – Zeilen, die ein Import
schreibt, einmal auf der DB-Kopie ansehen.

## Review und Funde

`pugling-reviewer` und `frontend-reviewer` über `main..merge-1209`: kein Blocker.

| Fund | Quelle | Entscheidung | Commit |
| --- | --- | --- | --- |
| „Wieder öffnen“ umgeht „die erste Antwort gilt für alle Betreuer“ (anderer Betreuer ersetzt eine gelesene Antwort) | beide, Spur b | sichtbares Verhalten → nicht geändert, in **B-1580** dokumentiert (P2, Frage an den Vater) | 09f08327 |
| Migrationstest prüft den Erstattungs-Link einer Strafe nicht | Backend, Spur b | Test ergänzt; Probe: Migration nullt den Link → rot an `FeedbackReplyMigrationTests.cs:101` | c02658cf |
| Tipp-Stempel wiederholt jeden Speicherfehler, nicht nur den Constraint-Wettlauf | Backend, Spur d | auf SQLite-Code 19 verengt; Probe: Code 20 → `TippAbrufWettlaufTests.cs:78` rot | df908901 |
| Parameter `targetId` von `BuildPathLockAsync` stimmt nicht mehr (auch Löschen) | Backend, Spur d | in `lockFor` umbenannt, Doku nachgezogen | df908901 |
| Lese-Zusicherung in `VaterRueckmeldungen.test.tsx:227` konnte nie fehlschlagen | Frontend, Spur b | Regex; Probe: Feld bleibt nach dem Lesen → rot an `:227` | 412ad20b |
| E2E `rueckmeldung.spec.ts` griff die erste offene Meldung per Index | Frontend, Spur b | nach eigener Übung suchen | 412ad20b |
| „gelöscht“ blieb nach dem Anlegen einer Hausaufgabe stehen | Frontend, Spur c | `onCreated` räumt auf, Test; Probe ohne Fix → rot | 412ad20b |
| Abfragen in `NewContentFirstAsync` | Backend, Spur a | Aufräumen → **B-1610** | 09f08327 |
| gleichnamige Knöpfe „Antwort senden“ | Frontend, Spur b | Aufräumen → **B-1611** | 09f08327 |
| geänderte Reihenfolge Kürzel/Langname der Fachzuordnung | Backend, Spur d | gewollt (B-1541), nur vermerkt | – |

## Testzahlen (merge-1209 bis 09f08327)

- **Suite** (`dotnet test Pugling.sln -c Release`, zweimal voll): 3474 Tests. Lauf 1: 3473 grün, rot
  `PositionPracticeFlowTests.ShowBoth_OhneLeitner…` (500), einzeln grün (20/20). Lauf 2 (34 min unter Last): 3472 grün,
  rot `ErrorCodeTests`/`OpenApiExampleTests` mit „client aborted“ nach 2–4 min, einzeln grün (13/13). Jeder Test war
  in mindestens einem vollen Lauf grün; gewertet als Last-Ausreißer, nicht als Defekt.
- `dotnet format Pugling.sln --verify-no-changes`: exit 0.
- **Vitest** 1914/1914 (167 Dateien), `tsc -b` exit 0. Ein erster Vitest-Lauf parallel zur Suite hatte drei
  Zeitüberschreitungen (`MathText`, `SohnTest`), einzeln grün.
- E2E im Merge nicht erneut gefahren; die Läufe haben ihre Specs je auf eigenen Ports gefahren.

## Offen

- **Lernzeit-Arbeit (B-1549) ausgelagert:** Sie lag uncommittet im Haupt-Checkout (Stand 2026-12-08) und berührte fünf
  Dateien des Merges. Auf Wunsch des Nutzers gesichert auf Branch `wip/b-1549-lernzeit` (c7f019d2, auf cefb46a4, 15
  Dateien) und als Patch, dann im Haupt-Checkout zurückgesetzt und `main` vorgezogen. Wer weiterbaut, rebased den Branch
  auf `main`; `i18n/de.ts`/`en.ts` sind dort als ganze Datei (Zeilenenden) umgeschrieben und brauchen einen Abgleich.
- Fragen an den Vater: B-1580 (Wiederöffnen), B-1590 („kein Malus (Pause)“), die vier Fragen aus Spur a
  (`pm-sitzung-2026-12-09-a.md`), B-763 Handy-Probe der Kamera.
- Worktrees der vier Läufe und `pugling-merge-1209` (mit `node_modules`-Junction) stehen noch; Aufräumen nach Bestätigung.
