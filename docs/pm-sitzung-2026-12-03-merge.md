---
tags: [typ/protokoll, bereich/prozess]
---

# PM-Sitzung 2026-12-03: Merge der Nachtläufe a–d

Die Orchestrierungs-Sitzung startete vier parallele Nachtläufe in eigenen Worktrees von `main` (`46ae88ad`). Die Spuren waren
nach Dateien getrennt, keine Story hing von einer anderen Spur ab. Die offenen Fragen der Läufe hat die Orchestrierung
stellvertretend beantwortet (Anweisung des Nutzers: „Beantworte die offenen Fragen der 4 Läufe nach deinen eigenen
Empfehlungen“). Danach hat sie die Läufe in `merge-1203` gemergt, reviewt und alle Funde behoben. Gepusht wurde nichts.

## Branches

| Spur | Branch | Letzter Commit | Ergebnis | Migration |
| --- | --- | --- | --- | --- |
| a Notenstufe | `claude/nachtlauf-2026-12-03-a-dc7180` | `33537b82` | B-745, B-1400, B-1401, B-1402 abgenommen | `Anker`, `NotenstufeNebenlaeufigkeit` |
| b Startseite | `claude/nachtlauf-2026-12-03-b-56b00d` | `e2d2663d` | B-220, B-1410–B-1415 abgenommen; B-1417/B-1418 gebaut, Halt am Fünfer-Zähler | keine |
| c Satzkarte | `claude/nachtlauf-2026-12-03-c-af11ce` | `af6497c5` | B-650, B-1221, B-1243, B-1222 abgenommen; B-631 verworfen; B-1421 abgeteilt | keine |
| d Nachtläufe KI | `claude/nachtlauf-2026-12-03-d-9eb320` | `aa830e97` | B-739, B-1430, B-1431, B-1432 abgenommen | `Tageszusammenfassung` |

Die Sitzungslogs der Läufe: `docs/pm-sitzung-2026-12-03-{a,b,c,d}.md`.

## Merge

Gemergt im Worktree `.claude/worktrees/merge-1203`, nacheinander mit `--no-ff`: a `9abb0945`, c `e1aadaa2`, d `768a75ab`,
b `d1dd8576`. Dazwischen hat die Orchestrierung B-1421 gebaut (`1c9324f1`), weil es Dateien von c und d braucht.

- **Migrationskette:** Die Migration von d lag zeitlich vor denen von a. Sie wurde hinter a neu erzeugt und heißt jetzt
  `20261202094305_Tageszusammenfassung` (`3dfb5f3c`). Die Kette bleibt linear.
- **Konflikte mit b:** `EndpointCoverageGuard` auf 351, `StudentApi` und `api.ts`/`types.ts` mit den Methoden und Typen beider
  Seiten, in `SohnHome.tsx` steht die Warteschlange vor der Hausaufgaben-Karte.
- `docs/backlog/INDEX.md` nach jedem Merge neu erzeugt, `docs/openapi/v1.json` neu erzeugt (`22a02ace`).
- Doppelte Story: B-1440 der Orchestrierung deckte sich mit B-1416 aus b und wurde gelöscht.
- **Retro-Vorschläge** gelandet (`09eaf46d`, `a5b07c35`): pm-loop Schritt 4/5, `mutant-probe.py`, Freigabe 13, Messpflicht
  für neue Startseiten-Blöcke. Der Jahreszahl-Wächter für Arcade-Tests ist als [B-1441](backlog/B-1441-waechter-jahreszahl-in-arcade-tests.md)
  zurückgestellt, bis die Zählung vorliegt.

## Review und Funde

`pugling-reviewer` und `frontend-reviewer` liefen über `main..merge-1203`. Behoben wurde in drei Fix-Branches, danach lief
ein Re-Review über die Fixes. Jeder Fix hat einen Test mit roter Probe.

| Fund | Commit |
| --- | --- |
| B-1421: Der Satzkarten-Schultest füllte auf `--count` auf und nahm Wörter mit Satzkarte zurück | `87564bf7` |
| B-739: Förderlauf mit `--schultest` nannte den falschen Grund für „nichts zu fördern“ | `88cbc6ac` |
| B-739: Nachtlauf fand veraltete Tage hinter der ersten Seite nicht (Server kappt bei 100) | `b5c79e18` |
| Notenstufe: Hub und Arcade versprachen „ab morgen“, obwohl der Anker die Hebung zurückhält (`riseCountsFrom`) | `49f84d58` |
| Notenstufe: Fachwechsel einer benoteten Arbeit ließ Anker und Wirkung am alten Fach stehen | `5d957738` |
| B-1419: zugeklapptes „Überfällig“ blieb zu, wenn dieselbe Position mehr Karten bekam | `a2bf0bad` |
| Lücken-Dekodierung: die gewählte Lernsprache sprang beim Neuaufbau still auf Englisch | `0cc1f009` |
| Grundform-Vorschlag-Test lief nicht unter StrictMode | `99c0ba7d` |
| B-1417/B-1418: Mutantenprobe nachgeholt, zwei hohle Tests repariert | `f5fd29aa` |
| Re-Review: `exam`/`plan` mit `--schultest --use-weak` (Exit 2), `--count` unter dem Minimum als Fehlbedienung, Anker-Freigabe ohne Anker schließt den Tag nicht, JSDoc einsprachig | `92eedda0` |

## Migrationsprobe

`kopie-server.sh` auf Port 5205 gegen eine Kopie der echten DB. Eingespielt: `Anker`, `NotenstufeNebenlaeufigkeit`,
`Tageszusammenfassung`. Vorher 19.955 Zeilen, nachher 19.958: die drei Einträge in `__EFMigrationsHistory`, die neue Tabelle
`DailySummaries` ist leer, keine andere Tabelle hat sich verändert. `PRAGMA foreign_key_check`: 0 Verletzungen. Beim nächsten
Heimnetz-Start spielen die drei in dieser Reihenfolge ein.

## Testzahlen

| Stand | .NET | Vitest | E2E | `format` |
| --- | --- | --- | --- | --- |
| `merge-1203` `92eedda0` | 3164/3164 (Release, Exit 0) | 1676/1676, `tsc -b` sauber | 10/10 (warteschlange, satzkarte-birkenbihl, auswertung-verlauf, notenstufe, birkenbihl-unvollstaendig, konto-waehrung-und-datum, tagesplan-schatten; Ports 5211/5181) | sauber |

Abgenommen durch die Orchestrierung: B-1417, B-1418, B-1419, B-1421.

## Offen für den Vater

- **Ollama-Modell:** `qwen2.5:14b-instruct` ist lokal nicht installiert. Der Förderlauf und die Satzkarten liefen darum nur
  gegen den Test-Chat, nicht gegen ein echtes Modell.
- **Fachwechsel nach dem Klausurtag:** Wird das Fach einer benoteten Arbeit geändert, fällt der Anker am alten Fach still.
  Ein Hinweis im Formular fehlt.
- **B-1433:** Die Uhrzeit des Nachtlaufs (Förderung und Zusammenfassung) ist noch nicht eingeplant.
- Die vier Lauf-Worktrees und die Fix-Worktrees stehen noch; aufgeräumt wird erst nach Bestätigung.
