---
tags: [typ/protokoll, bereich/pm]
aliases: [Merge Nachtläufe 2026-12-10]
---

# Merge der Nachtläufe a–d vom 2026-12-10

Vier parallele Nachtläufe ab `main` `dea48efb`, gemergt im Worktree `pugling-merge-1210` (Branch `merge-1210`),
danach Review über den Gesamt-Diff und Fixes. Gepusht ist nichts.

## Branches

| Spur | Branch | letzter Commit | Abgenommen | Offen |
| --- | --- | --- | --- | --- |
| a Klassenarbeits-Vorbereitung | `claude/nachtlauf-2026-12-10-a-38271f` | `195a8c08` | B-1571–B-1576, B-1581 | B-1610 gemessen, Empfehlung verwerfen (Vater); neu B-1650, B-1651 |
| b Robustheit Lernen/Plan | `claude/nachtlauf-2026-12-10-b-734aa1` | `1bee9a9b` | B-1601, B-1602, B-1591, B-1494 | B-1639 wartet auf Vater; neu B-1660 |
| c Frontend-Feinschliff | `claude/nachtlauf-2026-12-10-c-b247fe` | `0fa2bf8a` | B-1670, B-1603, B-1480, B-1611, B-1600, B-1570 (2+3), B-1420 (1–4) | neu B-1671–B-1673; Retro (c-1)–(c-4) |
| d Wächter | `claude/nachtlauf-2026-12-10-d-8fd317` | `5cca6249` | B-1416, B-1441 (zwei neue Vitest-Tore) | Halt nach neuen Toren; B-1312, B-649 nicht begonnen |

Keine Migration in allen vier Spuren. Vertrag: `PATCH creator/cloze-texts` weist Fehleingaben jetzt mit `400` ab (Spur c).

## Merge

- Reihenfolge a → b → c → d, je `--no-ff`. Einziger Konflikt: `docs/backlog/INDEX.md` (a ∩ d), per
  `.claude/scripts/backlog-index.sh` neu erzeugt.
- Gemeinsam berührt, ohne Konflikt: `ExerciseControllerBase.cs` (b: Schreibsperre im Delete vorgezogen; c:
  `VocabularyIdsProblemAsync` nach `VocabularyIdCheck` ausgelagert). Beide Absichten sind erhalten (Review geprüft).
- Keine doppelten Story-Ids; keine Migrationsnaht.

## Review und Fixes

`pugling-reviewer` und `frontend-reviewer` parallel über `dea48efb..merge-1210`; keine 🔴.

| Fund | Stufe | Entscheidung |
| --- | --- | --- |
| `abmelden()` (E2E) löschte nur `pugling.token`; `pugling.session` stellt ihn wieder her, JSDoc von `sohnLogin` verrutscht | 🟡 | behoben (`28233f5a`) |
| Jahreszahl-Wächter: eine feste Uhr nimmt die ganze Datei aus | 🟡 | als bekannte Grenze im Wächter benannt (`28233f5a`) |
| Feldhilfe nennt „meist 7 Tage“ fest | 🟢 | behoben (`28233f5a`) |
| Antwort verliert das Einfügen zweimal: Ursache geht verloren | 🟡 | behoben, `InnerException` (`0930fa58`) |
| Doppeltes DELETE derselben Übung → 500 | 🟢 (Bestand) | behoben mit Test; rote Probe **erwartet 204+404, gemessen 204+500** (`0930fa58`) |
| Lernkarten-Wettlauf prüft die Zahlung nicht | 🟢 | Zusicherung „höchstens einmal gezahlt“ ergänzt (`0930fa58`) |
| Wettlauf-Tests sind nur wahrscheinlich rot | 🟢 | Grenze in beiden Klassenkommentaren (`0930fa58`) |
| Laufzeit-Warnung in `ClassTestPrepService` englisch | 🟢 | deutsch (`0930fa58`) |
| B-1573 fängt nur `JsonException` | 🟢 | Rest im Verlauf von B-1573 notiert |
| Bündel/KeyResult-Anlage ohne die Löschsperre | 🟢 | neue Story [B-1690](backlog/B-1690-buendel-und-keyresult-gegen-uebung-loeschen.md) |
| Abschlusstest: doppelte erste Antwort → 500 | 🟢 | neue Story [B-1691](backlog/B-1691-test-antwort-auf-frischer-karte-doppelt.md) |
| Fokus-Wächter sieht nur `:focus-visible`; Link-Wächter nimmt `aria-label=""` | 🟢 | offen gelassen, gehört zur Entscheidung über die neuen Tore |
| „Verlauf: Übung #id“ doppelt bei zwei Richtungen | 🟢 | offen gelassen |

## Tests

- Nach dem Merge (vor den Fixes): `dotnet test Pugling.sln -c Release` **3503/3503**, `dotnet format --verify-no-changes` 0,
  `tsc -b` 0, Vitest erster Lauf 2007/2010 (unter Parallellast, während Dateien geändert wurden), Wiederholung **2010/2010**.
- Nach den Fixes (`0930fa58`): `dotnet test` **3504/3504** (ein Test mehr: doppeltes Löschen), `format` 0, `tsc -b` 0,
  Vitest **2010/2010**.

## Offene Fragen an den Vater

1. B-1610 verwerfen (Spur a: gemessen, kein Gewinn)?
2. B-1650: Position nach Fachwechsel der Arbeit weiter oben im Tag?
3. B-1639: Trägt ein Planertag, dessen einzige Aufgabe eine schon erledigte Nacharbeit ist, die Serie?
4. B-1660: Soll eine zweite Antwort auf eine schon beantwortete Karte den Cursor stehen lassen?
5. Die zwei neuen Arcade-Tore (B-1416, B-1441) so behalten? Sprint 2 der Spur d (B-1312, B-649) im nächsten Lauf?
6. Retro-Vorschläge: (b1) Verlierer-Zähler in Wettlauf-Tests, (c-1)–(c-4), (DE) aus Spur d.
