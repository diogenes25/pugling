# PM-Sitzung 2026-12-10: Turmspiel – Zielen, Lagern, Tragen (Sprint 203)

## Anlass

Der Vater hat am 2026-12-10 im Chat fünf Wünsche zum Turmspiel genannt: Ritter steigt durch Abschüsse auf und trägt
mehrere Wörter, Türme steigen nach 3/4/5 … Wörtern auf, der Zielstick nimmt den Daumen manchmal nicht an, abgelegte
Wörter sollen kürzer liegen, und in der Mitte soll ein Lagerhaus stehen, in dem Wörter nie verschwinden. Daraus
entstanden B-1620 bis B-1624; seine Antworten und die übernommenen Vorschläge stehen als Entscheidungen in den Stories.

## Refinement (nicht Teil der Sprintgröße)

| Story | Stufe | Größe | Wo | Migration |
|---|---|---|---|---|
| [B-1620](backlog/B-1620-turmspiel-zielstick-nimmt-daumen-nicht-an.md) Zielstick nimmt Daumen nicht an | `geschaetzt` | S | Spiel | nein |
| [B-1621](backlog/B-1621-turmspiel-lagerhaus-in-der-mitte.md) Lagerhaus in der Mitte, Lebensdauer | `geschaetzt` | M | Spiel | nein |
| [B-1622](backlog/B-1622-turmspiel-turm-aufstieg-3-4-5-woerter.md) Turm-Aufstieg 3/4/5 | `geschaetzt` | S | beides | nein |
| [B-1623](backlog/B-1623-turmspiel-ritter-stufe-traegt-mehrere-woerter.md) Ritter-Stufe, mehrere Wörter | `geschaetzt` | L | Spiel | nein |
| [B-1624](backlog/B-1624-turmspiel-lagerhaus-ausbauen.md) Lagerhaus ausbauen | `idee` | – | – | offen |

B-1624 bleibt draußen: der Auslöser des Ausbaus ist nicht entschieden (`wartet_auf`: Vater).

## Sprint 203 — Ziel & Umfang

**Sprint-Ziel:** Der Sohn zielt am Handy jedes Mal von dort, wo sein Daumen landet, lagert bis zu vier Wörter
dauerhaft in der Kartenmitte, bringt den ersten Turm schon mit drei Wörtern hoch und trägt ab der zweiten Ritter-Stufe
zwei Wörter, die er am Turm auswählt.

**Umfang:** B-1620, B-1622, B-1621, B-1623 (in dieser Reihenfolge).

**Entwickler-Brief:**

- **Ziel:** siehe Sprint-Ziel; widerlegbar in einer Handy- oder Emulator-Runde.
- **Quelle der Wahrheit:** Der Server entscheidet nur über Wörter und Turm-Aufstiege (B-1622: `wordsNeeded` = Stufe + 2
  in `TowerGameService.Upgrade.cs`). Lebensdauer, Lager, Zielstick und Ritter-Tragkraft sind reine Spielregeln in
  `game/` (`Balance`, reine Klassen in `core/`), der Server kennt sie nicht.
- **Reihenfolge:** B-1620 zuerst (P1, klein, berührt die Knopf-Zonen, die B-1623 mit der Auswahl erneut berührt).
  B-1622 als einziges Backend-Stück früh, damit Suite und Reviewer parallel zum Spielbau laufen. B-1621 vor B-1623,
  weil das Ablegen/Einlagern mit mehreren Wörtern auf dem neuen Lager aufsetzt.
- **Guards:** Godot-Regeltests nur gegen reine Klassen (keine Level-Szenen laden), GDScript-Warnungen sind Fehler,
  rote Probe muss kompilieren. Server: `ConventionGuardTests`, `ProblemTextGuardTests`, `DocsCaptureTests` (Capture-Diff
  ansehen).
- **Migration:** keine in diesem Sprint.
- **Testweg:** je Story im Abschnitt „Schätzung“; vor jeder Handy-Runde `game/tests/smoke_export.sh`.
- **Rollengang:** Handy-Runde mit dem Vater oder Emulator `pl-test` gegen eine Wegwerf-API. Ohne Rollengang bleibt
  eine Story `in-arbeit` mit `wartet_auf: Handy-Runde`.

## Iteration 203 — umgesetzt

Branch `sprint/203-turmspiel` (Worktree `sprint-203`), ungepusht, nicht gemergt. Keine Migration, kein Vertrag.

| Story | Stufe | Letzter Commit | Belege | Rollengang |
|---|---|---|---|---|
| B-1620 Zielstick | `abgenommen` | `4d460be3` | 7 Regeltests + 7 rote Proben | ja (Emulator; Zwei-Finger-Übernahme nur Regeltest) |
| B-1622 Turm 3/4/5 | `in-arbeit`, wartet auf Handy-Runde | siehe unten | 2 Integrationstests + 2 Regeltests, 6 rote Proben | Server ja (HTTP), Spiel teilweise (Emulator) |
| B-1621 Lagerhaus | `abgenommen` | `8e1bb81f` | 9 Regeltests + 10 rote Proben, Smoke-Proben | ja (Lichtung, Flussfurt) |
| B-1623 Tragkraft | `abgenommen` | `4d460be3` | 4 Regeltests + 4 rote Proben, 3 Smoke-Proben | ja (Lichtung, Flussfurt) |

Commits: `88280147` B-1620 · `df8df8c7` B-1621 · `a8511d02` B-1623 · `4d460be3` Review-Fixes zu allen dreien ·
`b39481da` Smoke-Laufprobe (B-1621) · `ff642c19` Retro-Tor · `8e1bb81f` B-1621 AK 5 (Schild über dem Zelt).

**Verifikation** auf `8e1bb81f`: Regeltests **148 / 0 failed** (Start des Sprints: 132), `smoke_level` 0 Abweichungen
und 0 Engine-Fehler, `smoke_screens` 0, `smoke_writing` 0, `tests/smoke_export.sh` exit 0 für alle drei. Kein
Backend-Code: keine Suite, kein `pugling-reviewer`, kein Format-Lauf nötig. Review je Story durch einen **frischen
Review-Agenten über den Diff** (reine Spieländerungen); Funde behoben in `4d460be3`, der Rest als Stories.

**B-1622 angehalten:** Mit „Stufe + 2“ braucht Stufe 1 drei Wörter, eine Runde gilt aber erst ab 20 Punkten
(`TowerGameService.Upgrade.cs:17`), drei Wörter bringen höchstens 15. **Frage an den Vater:** Wächst die
Punkte-Schwelle mit (z. B. 5 × Wörter), bleibt sie bei 20 oder anders? Steht als `wartet_auf: Vater` in der Story.

**Messbefund ohne Wertänderung:** Die Tragkraft-Schwellen 50/200/500 kippen das Spiel nicht – Stufe 2 kam in beiden
Emulator-Läufen in Welle 2 (`tragkraft 2 bei 50 Punkten`); 200/500 wurden nicht erreicht, also ungemessen.

**APK:** `game/build/pugling-tower.apk` (Preset Android, Debug, 35 MB, Stand `8e1bb81f`) gebaut, **nicht
installiert** – das macht der Vater mit dem Handy.

## Runde 203 — Abnahme

- **Sohn (Student), Rollengang im Emulator `pl-test`** gegen eine Wegwerf-API (:5281, Kopie von
  `pugling.db.bak-auto-20261210-121849`, Testjunge Child 4); Heimnetz (:5200) und echte DB unberührt.
  Zielen: Ring unter dem Finger knapp rechts der Mitte, oben rechts, in der Ecke. Lagern: auf Lichtung und Flussfurt
  erreicht, eingelagert, herausgeholt, „Lager n/4“ über dem Zelt. Tragen: Tragkraft 2 nach 50 Punkten, mit zwei
  Wörtern die Auswahl am Turm, genau das gewählte Wort ging an den Turm. **Abgenommen** für B-1620, B-1621, B-1623;
  das Gefühl am echten Handy (Daumen, Lesbarkeit, ob die Auswahl im Kampf schnell genug geht) prüft der Vater in der
  nächsten Handy-Runde, ebenso die Zwei-Finger-Übernahme (B-1620 AK 3).
- **Vater (Supervisor):** Zeugen-Rolle; kein Pfad im Diff. Offen für ihn: Frage zu B-1622, Fragen B-1625 und B-1628.
- **Creator:** Zeugen-Rolle; kein Pfad im Diff.
- **Sprint-Ziel** erreicht bis auf „bringt den ersten Turm schon mit drei Wörtern hoch“ (B-1622 angehalten).

Neue Stories aus Verifikation und Review, bewusst nicht im Sprint:
[B-1625](backlog/B-1625-turmspiel-knoepfe-ragen-in-die-linke-haelfte.md) Knöpfe ragen in die linke Hälfte (Frage) ·
[B-1626](backlog/B-1626-turmspiel-lagerschild-auf-tragkraft-leiste.md) Wortschild auf der Tragkraft-Leiste ·
[B-1627](backlog/B-1627-turmspiel-bild-smoke-zaehlt-engine-fehler-nicht.md) Bild-Smoke ohne Fehlerzähler ·
[B-1628](backlog/B-1628-turmspiel-lager-flussfurt-dicht-am-turm.md) Flussfurt: Lager am Turm (Frage).
Hinweise für den Ausbau (wachsender Ring, `grow()`) stehen in B-1624.

## Retrospektive

**Nachschau:** `backlog-index.sh` meldet „Nachgeschaut: 642 von 743 abgenommenen“. Offen sind vor allem die 13 am
2026-12-10 gemergten Stories der Nachtläufe vom 2026-12-09 (B-761, B-586, B-1568, B-1567, B-1563, B-1562, B-1543,
B-1542, B-1541, B-1530, B-1510, B-1323, B-1321). **Nicht nachgeschaut** in dieser Sitzung: fremder Bereich, der
Sprint-Auftrag galt dem Turmspiel; kein `nachgeschaut` gesetzt. Gehört an den Anfang der nächsten PM-Sitzung.

**Was die eigenen Tore durchgelassen haben:**

1. `smoke_level` zählte Engine-Fehler nicht. Eine rote Probe mit Parsefehler in `level.gd` lief mit
   „0 Abweichungen“ durch; `smoke_writing` und `run_tests` hatten den Zähler längst, `smoke_export.sh` greppt nur
   `SCRIPT ERROR`.
2. Meine eigene Smoke-Anpassung (Laufprobe neben dem neuen Zelt) war je nach Last rot – 2 von 4 Läufen. Zuerst sah
   es nach Wackeln unter Emulator-Last aus; die Ursache war die Geometrie (`b39481da`). Daneben wackeln unter
   Emulator-Last tatsächlich Zeit-Checks (Steinturm-Bogen, Nachladezeit) – einzeln grün; das steht schon in `pm-loop`.
3. B-1621 AK 5 („Anzeige am Lagerhaus“) fiel erst beim Schreiben des Verlaufs auf: gebaut war nur die HUD-Zeile.
   Gedeckt hat es die Regel „je AK eine Verlaufszeile“, kein Tor.
4. Von außen kam nichts; die Review-Agenten fanden die Knopfzone links, das 180°-Zelt und den abgebrochenen Finger.

**Der eine Mechanismus (`ff642c19`):** `smoke_level` zählt Engine-Fehler über einen `Logger` und meldet sie als
Abweichung, im vollen Lauf und mit `--only`. Vorher gemessen: voller Lauf 0 Engine-Meldungen. Rote Probe:
`push_error` in `_lay_down` → rot (2), Parsefehler in `level.gd` → rot (2). **Das ist ein neues Tor – der Lauf hält
hier**, damit der Nutzer es zuerst sieht.

**Bewusst ungedeckt:** `smoke_screens` (bestehende Meldung `Parameter "material" is null` – erst beheben, dann
zählen: B-1627); Zeichnen selbst (der Smoke prüft, wo das Lagerschild steht, nicht dass es gemalt wird – gesehen im
Emulator); Zwei-Finger-Gesten am Gerät.

## Nachtrag 2026-12-10 — B-1622 nach der Entscheidung des Vaters

Der Vater entschied „Punkte-Schwelle = 5 × Wörter“ (15/20/25 …). Gebaut auf demselben Branch: Server-Regel
`level + 2` Wörter und `5 × Wörter` Punkte, eine Runde nach ihrer Startstufe bewertet; Spiel-Attrappe gleich. Volle
Suite 3475/0, Solution-Build grün, Regeltests 150/0, alle drei Smokes 0, `pugling-reviewer` ohne Blocker (Swagger-Text
nachgezogen). Rollengang: Kind über HTTP gegen die Wegwerf-API (2 Wörter abgelehnt „2 of 3“, 3 bereit, 15/15 bestanden,
danach 4 nötig); im Emulator ein Wort an einen Turm, Server zählt 1/3 – der Aufstieg im Spiel blieb ungegangen,
darum `in-arbeit` mit `wartet_auf: Handy-Runde`. Befund: die Wort-Schwellen der Turm-Ränge binden mit der neuen Regel
nicht mehr (Rang folgt allein der Stufe).
