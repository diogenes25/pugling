---
tags: [typ/protokoll, bereich/prozess]
---

# PM-Sitzung 2026-11-29: Merge der Nachtläufe a–d und B-1158

Die Orchestrierungs-Sitzung startete vier parallele Nachtläufe in eigenen Worktrees von `main` (`d7568d4e`). Sie hat die Läufe
geprüft, zusammen mit `b-1158-wissensgrad` in `merge-1129` gemergt, reviewt und die Funde behoben. Gepusht wurde nichts.

## Branches

| Spur | Branch | Letzter Commit | Ergebnis | Migration |
| --- | --- | --- | --- | --- |
| a Lehrplan/Pflicht | `claude/2026-11-29-a-d027e9` | `7178ac1e` | B-737 abgenommen; B-738 geteilt in B-1203–B-1206; B-1203 gebaut, `in-arbeit`; Halt nach Freigabe 3 (Zähler 7) | `TagesaufgabeGestrichen` |
| b Hausaufgaben | `claude/2026-11-29-b-bbd63f` | `8b7583bd` | B-654 und B-655 abgenommen; B-761–B-763 warten auf die Foto-Entscheidung | `SchulZugang` |
| c Vokabelinhalt | `claude/2026-11-29-c-f0c4db` | `0d061e93` | B-647 und B-648 (Code-Teil) gebaut, nicht abgenommen; Halt am Fund-Zähler (6) | keine |
| d Klassenarbeit/KI | `claude/2026-11-29-d-c64e5f` | `46439cbe` | nichts gebaut: B-745 wartet auf drei Vater-Entscheidungen, B-656 auf B-654 | keine |
| B-1158 | `b-1158-wissensgrad` | `81d4457e` | abgenommen (eigene Sitzung) | keine |

Die Sitzungslogs der Läufe: `docs/pm-sitzung-2026-11-29-{a,b,c,d}.md`.

**Lehre für die Orchestrierung** (aus der Retro von Spur d): Vor dem Verteilen der Stories die Spalte `wartet_auf` im Index
lesen. Spur d bekam zwei Stories, die beide nicht baubar waren, und lief leer. B-1101 und B-1153 standen auf `idee`, nicht auf
`geschaetzt`, und waren nach der Freigabe nicht zugelassen. Spur a hat sie liegen lassen.

## Merge

Gemergt im Worktree `.claude/worktrees/merge-1129`, nacheinander mit `--no-ff`: a `3f10e6f0`, b `651febef`, c `d092bf6d`,
d `af853a5e`, B-1158 `1a02ce64`. Vor jedem Commit lief `git diff --cached --check` (der erste Merge lief ohne Konflikt durch
und wurde danach mit `git diff --check HEAD^1 HEAD` geprüft). Doppelte Story-Ids: keine.

Konflikte und ihre Lösung:

- `frontend/src/lib/api.ts`: In der Importliste wurden die Typen von a (`PlannerCutoff`) und b (`SchoolAccount`,
  `SetSchoolAccountDto`, `SchoolHomework`) vereinigt.
- `docs/api-examples/index.md`: Die Datei ist erzeugt, der Testlauf hat sie neu geschrieben.
- `docs/backlog/INDEX.md`: Nach jedem Merge mit `backlog-index.sh` neu erzeugt.
- **Migrationskette:** `SchulZugang` (`20261129190952`) liegt vor `TagesaufgabeGestrichen`. Die Migration von a wurde auf
  `SchulZugang` neu erzeugt und heißt jetzt `20261129214700_TagesaufgabeGestrichen`. Up/Down und der Modell-Snapshot sind
  inhaltsgleich zum Textmerge. Die Kette bleibt linear, nichts wurde neu gefaltet.
- **Nacharbeit** `40e69544`: `EndpointCoverageGuard.FullRunTouchedActions` stand nach dem Merge auf dem Wert von b (339).
  Der Merge berührt jetzt 341 Actions, das Tor war beim Assembly-Cleanup rot (Exit 1 trotz „Passed!“).

## Migrationsprobe

`kopie-server.sh` lief auf Port 5205 gegen eine Kopie der echten DB, mit vorher schreibgeschützt gezogenem Stand.

- Eingespielt: `SchulZugang` und `TagesaufgabeGestrichen`.
- Vorher 18.912 Zeilen, nachher 18.914. Die zwei neuen Zeilen sind die Einträge in `__EFMigrationsHistory`, die neue Tabelle
  `SchoolAccounts` ist leer. Keine andere Tabelle hat sich verändert.
- `PRAGMA foreign_key_check`: 0 Verletzungen.

Beim nächsten Heimnetz-Start spielen beide in dieser Reihenfolge ein.

## Review und Funde

`pugling-reviewer` und `frontend-reviewer` liefen parallel über `main..merge-1129`. An den Merge-Stellen fanden sie keinen
Fehler: DI, `ApiErrors`, Verträge, Client und Migrationskette sind in Ordnung, und Stichtag, Wissensgrad, Streichen und
Schulzugang greifen widerspruchsfrei ineinander. Danach lief ein Reviewer-Durchgang über die Fix-Commits.

| Fund | Entscheidung | Commit |
| --- | --- | --- |
| B-1203: Liste nur nach Erfolg neu gelesen (nach 409 blieb der Knopf stehen) | behoben, Test + rote Probe | `7f45504c` |
| B-1203: Knopfname „Streichen“ gleich in jeder Zeile | behoben | `7f45504c` |
| B-1203: Test trennt Rang und Id nicht | behoben, rote Probe (Streichen über `order`) | `7f45504c` |
| B-1203: „von dir gestrichen“ falsch bei mehreren Betreuern | sichtbares Verhalten → Frage [B-1240](backlog/B-1240-gestrichen-von-dir-bei-mehreren-betreuern.md), Ist-Stand bleibt | – |
| B-648: „Übernehmen“ ohne Wort im Knopfnamen | behoben, Test + rote Probe | `dd89bda9` |
| B-647: Altbestand mit „die“ in `noun.article` lässt sich nicht mehr bearbeiten (400) | behoben: nur ein **neu** entstehender Widerspruch wird abgewiesen; die erste Fassung erreichte das Vater-Formular nicht (Nachschau-Review) | `c7383dee`, `b06d9f69` |
| Client-Methoden für den Schulzugang fehlen | Aufräumen → [B-1241](backlog/B-1241-client-methoden-schulzugang.md) | – |
| Nacktes `NotFound()` beim Streichen | Aufräumen → [B-1242](backlog/B-1242-tagesaufgabe-notfound-mit-code.md) | – |
| Birkenbihl-Editor: eigene Typen statt Vertrag, N `decode`-Anfragen | Aufräumen → [B-1243](backlog/B-1243-birkenbihl-editor-vertragstypen.md) | – |
| Sohn-Wortliste: „Lösung zeigen“ ohne Wort | Aufräumen → [B-1244](backlog/B-1244-wortliste-loesung-zeigen-knopfname.md) | – |

Den Hinweis zum Schlüsselbund hat der Reviewer nur notiert, er ist kein Fund. B-654 legt die Data-Protection-Schlüssel neben die
DB (`SetApplicationName("Pugling")`). Ein Turmlauf, der über den Neustart offen bleibt, lässt sich danach nicht mehr
entschlüsseln. `TowerGameService` fängt die `CryptographicException` ab, es entsteht also kein 500.

## Testzahlen

| Stand | .NET | Vitest | Build | `format` |
| --- | --- | --- | --- | --- |
| nach dem Merge (vor der Nacharbeit) | 2933/2933, aber Exit 1 (Abdeckungstor) | 1597/1597 | ok | sauber |
| nach den ersten Fixes | 2934/2934, Exit 0 | 1599/1599 | ok | – |
| Endstand | 2935/2935, Exit 0 | 1599/1599 | ok | sauber (`--verify-no-changes`) |

Markdown-Lint ist lokal nicht installiert und darum nicht gelaufen; er läuft in CI.

## Offene Fragen an den Vater

1. **B-745**
   - Wirkt eine Klausurnote dauerhaft auf die Stufe (Anker, Migration)?
   - Wird eine Kommanote abgerundet (4,5 → 4) oder kaufmännisch gerundet?
   - Bleibt die Stufe, wenn die Note gelöscht wird?
2. **B-1220:** Stichprobe und Freigabe für den Nachfüll-Lauf (Wortart und Formen von etwa 1.100 Wörtern) gegen die echte DB.
3. **Tipp:** Sieben Seed-Einträge zeigen nach dem Merge einen anderen Tipp, keiner davon steckt in einem aktiven Plan.
   Einverstanden?
4. **Englisches Nomen:** Gilt es mit Plural als vollständig?
5. **Fund-Zähler:** Zählen rote erste Läufe frisch geschriebener Tests auf den Fünfer-Zähler (Freigabe 11)?
6. **B-1202:** Nach dem Stichtag lässt sich der Planer nicht mehr aus „scharf“ holen. Das steht gegen B-1039, Entscheidung 2.
7. **B-1240:** Wie soll der Streich-Vermerk bei mehreren Betreuern lauten?
8. **B-761–B-763:** Wie werden die Fotos abgelegt?
9. **B-1204:** Die Vater-Frage zum Hinzufügen einer Tagesaufgabe ist offen.

## Was liegen blieb

- **B-1203, B-647, B-648** stehen auf `in-arbeit`: Mutanten-Probe und Rollengang fehlen. Für B-1203 ist die Migration jetzt
  geprobt.
- **B-656** ist baubar, sobald B-654 auf `main` liegt, und das ist mit diesem Merge der Fall.
- **Echte DB:** Bei keinem Kind läuft ein Planer. Der Stichtag (B-737) löscht die Klausurpläne bis zum 20.12. und ist darum
  bewusst nicht gesetzt.
- **Turmspiel:** `turmspiel-gdscript` trägt einen Commit (`3f40f729`), der nicht in `main` ist, und berührt dieselben
  Turm-Dateien wie B-1158.
