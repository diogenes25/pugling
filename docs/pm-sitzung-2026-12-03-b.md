# PM-Sitzung: Nachtlauf Spur b – Learning Queue auf der Sohn-Startseite

**Datum:** 2026-12-03 (Spur b, paralleler Nachtlauf)  ·  **Moderation:** PM
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Der Sohn sieht auf der Startseite, was heute, diese Woche und schon überfällig ist und was Nichtstun kostet.

Auftrag: Nachtlauf nach `pm-loop` und `docs/nachtlauf.md`, Freigaben 1–12 vom Nutzer erteilt. Spur b in eigenem
Worktree (`claude/nachtlauf-2026-12-03-b-56b00d`), parallel zu den Spuren a (B-745), c (B-650 + Birkenbihl) und
d (B-739). Kein Push, kein Merge nach `main`. Neue Story-Ids nur aus B-1410…B-1419.

## Runde 1 — Vorstellung & Feedback

Die Spur ist vom Auftrag gesetzt (B-220); eine eigene Feedback-Runde am Kopie-Server entfällt. Die Rollen sprechen
hier nur über die Story: der Sohn sieht heute je Fach einen Pfad, aber keine Sicht nach Fälligkeit; der Vater
verlangt nichts Neues (die Queue ändert keine Malus-Regel); der Creator ist nicht berührt.

## PM-Synthese & Priorisierung (→ Entwickler)

| Prio | Story | Größe | wo |
| --- | --- | --- | --- |
| P2 | B-220 Learning Queue in der Sohn-Arcade | L | beides |

**Roter Faden:** Fälligkeit und Preis des Nichtstuns sichtbar machen, ohne eine zweite Pflicht-Regel neben `today`.

**Teilen?** Nachgemessen, ob B-220 faktisch XL ist: alle vier Quellen haben schon einen fertigen Lesedienst
(`ComputeChildDayAsync` für Pflichten und Karten, `GamificationService.MissionStatusesAsync` mit `DaysLeft`,
`ObjectiveEvaluationService.EvaluateAllAsync` mit `GoalStatus.Overdue`). Neu sind nur ein Perioden-Helfer, eine
Karten-Abfrage „überfällig“, ein Dienst, eine Route und ein Block. Bleibt **L**, wird nicht geteilt.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Sohn öffnet die Startseite und liest im Block „Was steht an?“ je Gruppe (heute, diese Woche,
überfällig), was zu tun ist und welche Pflicht wie viele Münzen kostet – und keine erfüllte oder schon gebuchte
Pflicht steht darin.
**Umfang:** B-220.

**Entwickler-Brief:**

- **Quelle der Wahrheit:** `PositionProgressService.ComputeChildDayAsync` (dieselbe wie `today`, AK 8). Pflicht heißt
  `PositionStatus.Cadence != None` (gerechnet von `CadenceOn` → `HasDutyOn`/Tagesplaner); keine zweite Pflicht-Regel.
  Der Preis ist `PenaltyCoins`, gezeigt nur bei `OwesDuty` (dieselbe Regel wie die Frist am Knoten, B-1022).
- **Neu:** öffentlicher Helfer `PositionProgressService.PeriodEnd(cadence, day)` (Woche → Sonntag, `UntilDone` →
  `null`); Abfrage `PositionPlayService.OverdueItemCountAsync` (`DueOn < heute`, nie gelernte Karten ausgenommen);
  `ChildQueueService` + `ChildQueueController` (`GET student/children/{childId}/queue`, `[Authorize]` +
  `ChildOwnershipFilter`, ruft wie `today` zuerst den Tagesplaner); Vertrag `QueueResponse`/`QueueEntry` in
  `Pugling.Contracts/Student`; eine Zeile in `Pugling.Client`.
- **Tag:** `LearningDay.Today` (deutsche Zeit, B-730) – die Annahme „UTC“ in Entscheidung 2 ist seit B-730 überholt;
  die Queue übernimmt den Tag von `today`, nicht eine eigene Uhr.
- **Frontend:** Block `Warteschlange` in `sohn/SohnHome.tsx` unter dem Pflicht-Kopf, eigene Logik in
  `sohn/tagessicht.ts` (unbekanntes `kind` still überspringen); eigener `useAsync`-Abruf, dessen Fehler die
  Tagessicht nicht aushängt.
- **Guards/Ratschen (Freigabe 12, Vorhersage):** `EndpointCoverageGuard.FullRunTouchedActions` +1 (eine neue Action);
  `ConventionGuardTests` (Lösungsfeld-Regel: kein `Answer`/`Solution` im Vertrag), `ContractDocumentTests`/OpenAPI-Dokument
  `docs/openapi/v1.json` wird neu geschrieben; i18n-Parität `de.ts`/`en.ts`.
- **Migration:** keine (nur Lesen).
- **Testweg:** `KindQueueTests` (eigene Klasse, Uhr fest auf Mittwoch 2026-11-18 12:00 UTC) für AK 1–9;
  `sohn/Warteschlange.test.tsx` + Startseiten-Test für AK 10; Rollengang am Kopie-Server (`:5212`).

## Iteration 1 — umgesetzt

**Backend (API-First):** `GET student/children/{childId}/queue` (`ChildQueueController`), `ChildQueueService`
(drei Gruppen, Ordnung Preis ↓, dann Fach, ohne Preis zuletzt), `PositionProgressService.PeriodEnd` und
`.OverdueCardsAsync` (eine Vorab-Abfrage auf späte Karten, dann nur deren Positionen gegen die Runde des Tages),
Vertrag `QueueResponse`/`QueueEntry`, `StudentApi.GetQueueAsync`. Kein Schema, keine Migration.

**Frontend:** Block „Was steht an?“ (`sohn/Warteschlange.tsx`) unter der Tagespflicht, eigener `useAsync`-Abruf; Regeln
(bekannte Arten, Frist je Eintrag) in `sohn/tagessicht.ts` statt in einer neuen `warteschlange.ts` – unter Windows hätten
`Warteschlange.tsx` und `warteschlange.ts` denselben Importpfad. i18n `queue.*` de/en, CSS `.queue-*`.

**Ratsche (Vorhersage aus dem Brief, gemessen):** `EndpointCoverageGuard.FullRunTouchedActions` 341 → **348**
(`TestResults/endpoint-coverage.txt`: „348/348 Actions erfolgreich aufgerufen“). Die Vorhersage „+1“ stimmt für diesen
Sprint; die Basis des Branches lag rechnerisch (348 minus die eine neue Action, nicht gemessen) mit 347 schon über der Konstante (vgl. Nachtlauf 2026-12-01 Abend: „Ratsche 341→349“ auf
main). Der Wächter prüft im Cleanup der Assembly-Fixture: die Konsole meldet „Passed!“ und nur
`TestPipelineException`, der Exit-Code ist 1.

**Verifikation (echte Zahlen):**

- `dotnet test Pugling.sln -c Release` vor den Review-Fixes: 2980 bestanden, 0 fehlgeschlagen, **aber Exit 1** (17 min 42 s
  – vier Läufe teilen sich die Maschine). Zuerst als „grün“ gelesen; erst der zweite Lauf mit `exit=1` hat das aufgedeckt:
  `Test Assembly Cleanup Failure`, die Ratsche oben.
- Nach den Review-Fixes: 2984 bestanden, 0 fehlgeschlagen, Exit 1 (24 min 4 s) – dieselbe Ratsche.
- Endstand mit Ratsche 348: **2984 bestanden, 0 fehlgeschlagen, exit=0** (21 min 2 s), Abdeckung 348/348.
- `KindQueueTests` (Debug): **15/15** grün.
- Vitest voll: **1609 bestanden in 143 Dateien**; `tsc -b` ohne Fehler. Vorher gemessen: der Wächter `datum.test.ts` (B-447)
  fiel mit 2 Funden (`kurzDatum` roh in `date:`, `new Date(` in `tagessicht.ts`) – behoben.
- Die ~20 `ECONNREFUSED :3000`-Zeilen in `fachStufe.test.tsx`/`tagessichtWeg.test.tsx` stehen auch auf dem Ausgangsstand
  (gemessen per Stash nur der drei Dateien: 20 Zeilen ohne meine Änderung) – kein Fund dieses Sprints.
- **E2E: nicht gelaufen** (Halt vor dem Rollengang). **Mutantenprobe: nicht gelaufen** – geplante Tabelle im `## Verlauf`
  von B-220, ausdrücklich `ungemessen`.

## Runde 2 — Re-Review / Abnahme

**Review-Zähler Sprint 1 (Freigaben 3, 10, 11):**

| # | Quelle | Fund | Stufe | Behebung | zählt |
| --- | --- | --- | --- | --- | --- |
| 1 | `pugling-reviewer` | Nacharbeit-Karten fälschlich „überfällig“ | 🟡 | Code + Test | ja |
| 2 | `pugling-reviewer` | Startseite zahlt Karten-Rechnung doppelt, Ziel-Auswertung immer | 🟡 | Code | ja |
| 3 | `pugling-reviewer` | keine rote Probe fürs `OwesDuty`-Preistor | 🟡 | Test | ja |
| 4 | eigener Fund (Wächter B-447) | Datum in der Arcade selbst formatiert | 🟡 (Freigabe 11) | Code + Test | ja |
| 5–8 | `frontend-reviewer` | Fehlerkasten (B-1410), Fokusrahmen (B-1411), Vorlesename (B-1412), Tests (B-1413) | 🟡 | würde Code/Tests ändern | ja |
| – | `frontend-reviewer` | Pflicht und Karten als zwei Zeilen (Risiko 1) | 🟡 | Entscheidung → B-1414 (`Frage`) | nein |
| – | beide | 🟢-Hinweise | 🟢 | teils behoben, Rest B-1415 | nein |

**Zähler 8 > 5 → der Lauf endet hier (Freigabe 3).** Die vier Frontend-Funde sind als `Defekt` angelegt und nicht
behoben; ein Re-Review über die Backend-Fixes lief nicht mehr.

**Abnahme je Rolle:**

- **Sohn – noch nicht.** Der Rollengang ist nicht gelaufen. Belegt sind Integrationstests (AK 1–9) und Komponententests
  (AK 10); was ein Mensch noch klicken muss: Startseite als Sohn öffnen, Block „Was steht an?“ lesen (Gruppen, Preis,
  „freiwillig“, Tipp führt in die Position), Tab-Fokus und Vorlesen (B-1411, B-1412).
- **Vater – Regressionszeuge:** volle Suite grün, keine Supervisor-Route im Diff; die Queue ändert keine Malus-Regel.
- **Creator – Regressionszeuge:** volle Suite grün, kein Creator-Pfad im Diff.

**B-220 bleibt `in-arbeit`** mit `wartet_auf`.

## Retrospektive

**Nachschau:** nicht gefahren – der Lauf endete am Fünfer-Zähler vor Step 8. Offener Kandidat auf diesem Branch:
B-1245 (`abgenommen`, `nachgeschaut` leer; Turm-Sitzung, nicht diese Spur). Index: **Nachgeschaut 608 von 662**
(`backlog-index.sh`; die erzeugte `INDEX.md` ist bewusst nicht committet, sie kollidiert sonst mit den Spuren a, c, d).

**Was die eigenen Tore durchgelassen haben:** Der Zähler lief nicht an der Größe der Story über, sondern am Frontend: vier
Funde in einer Review-Runde, davon zwei reine A11y-Handgriffe (Fokusrahmen, Vorlesename), die das Muster des Pfad-Knotens
schon vormacht, und eine Testlücke. Alle vier waren beim Bauen am Nachbarn (`Knoten`, `NeuLadenFehler`) ablesbar.

**Vorschlag (nur vorgeschlagen, Freigabe 3):** Vor dem ersten Frontend-Review eines neuen Arcade-Blocks eine kurze
Selbstprüfung gegen den nächsten Nachbarn derselben Seite – „hat mein Link ein `aria-label` wie `Knoten`, mein
Fehlerkasten `useGemerkterFehler` wie `NeuLadenFehler`, meine Zeile ein `:focus-visible`-Outline wie `.pfad-knoten`?“ –
als Checkliste im `frontend-reviewer`-Brief oder in `frontend/CLAUDE.md`. Besser noch ein Tor: ein Vitest-Wächter, der in
`src/sohn/**/*.tsx` jedes `<Link` ohne `aria-label` und jede CSS-Regel `a.*:focus-visible` ohne `outline` meldet. Erst
messen, wie viele Stellen das heute träfe.

**Bewusst ungedeckt:** der Zähler zählt Testlücken-Funde wie Defekte – eine Runde mit vier kleinen Funden beendet den Lauf
wie eine Endlosschleife (schon in `nachtlauf-werkzeug-lehren` notiert).

## Offene Roadmap (priorisiert)  ·  Konkreter Änderungsstand (für Review)

Roadmap: [docs/backlog/](backlog/README.md). Reihenfolge für B-220: erst die Entscheidung
[B-1414](backlog/B-1414-warteschlange-pflicht-und-karten-eine-zeile.md) (ändert, welche Zeilen es gibt), dann
[B-1410](backlog/B-1410-warteschlange-fehlerkasten-beim-wiederholen.md)–[B-1413](backlog/B-1413-warteschlange-tests-tragen-nicht.md),
dann Mutantenprobe und Rollengang, dann Abnahme. [B-1415](backlog/B-1415-warteschlange-kleinigkeiten.md) danach.
Später als weitere `kind`: die Mischwiederholung (B-764 gebaut, B-218 verworfen) und der Klassenarbeits-Countdown (B-248).

**Änderungsstand:** Branch `claude/nachtlauf-2026-12-03-b-56b00d`, ein Commit für B-220 (siehe Abschlussbericht).

## Abschlussbericht

- **B-220** – gebaut, **angehalten auf `in-arbeit`** (Zähler 8 > 5 im Frontend-Review; Rollengang und Mutantenprobe nicht
  gelaufen).
- **Neu angelegt:** B-1410, B-1411, B-1412, B-1413 (`Defekt`), B-1414 (`Frage`), B-1415 (`Aufräumen`).
- **Branch:** `claude/nachtlauf-2026-12-03-b-56b00d`, letzter Commit: der Commit, der dieses Protokoll trägt (Hash im Abschluss der Sitzung). Nicht gepusht, nicht gemergt.
- **Tests:** Suite 2984/2984, exit=0; Vitest 1609/1609 (143 Dateien); `tsc -b` sauber; E2E nicht gelaufen.
- **Migration:** keine.
- **Offene Fragen an den Vater:**
  1. B-1414: Pflicht und fällige Karten derselben Position – eine Zeile (Server führt zusammen) oder zwei?
  2. Eine einmalige Mission ohne Frist steht unter „heute“ mit „ohne Frist“ – so lassen, oder einmalige Missionen gar nicht
     zeigen?
  3. Retro-Vorschlag: Nachbar-Checkliste bzw. A11y-Wächter für Arcade-Links – landen oder verwerfen?
