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

## Sprint 2 — Ziel & Umfang

**Anlass:** Die Orchestrierung hat die drei offenen Fragen stellvertretend auf Anweisung des Nutzers beantwortet
(2026-12-02; eingetragen im Verlauf von B-220 und B-1414) und einen zweiten Sprint beauftragt. Der Fünfer-Zähler beginnt
neu.

**Sprint-Ziel:** Der Sohn liest im Block „Was steht an?“ je Position genau eine Zeile – mit Preis, fälligen Karten und
ggf. „Karten überfällig“ –, kann jede Zeile per Tastatur und Vorleser bedienen, und ein gescheiterter Abruf bleibt mit
seinem Wiederholen-Knopf stehen.
**Umfang:** B-1414, B-1410, B-1411, B-1412, B-1413; B-1415, wenn billig. Danach Mutantenprobe, E2E und Rollengang für B-220.

**Entwickler-Brief:**

- **Quelle der Wahrheit:** weiter `ChildQueueService` über `ComputeChildDayAsync`; die Zusammenführung (B-1414) geschieht
  dort, der Client rechnet nichts. Neues Vertragsfeld `QueueEntry.CardsOverdue` (additiv, Vorgabewert `false`).
- **Frontend:** Fehlerkasten über `useGemerkterFehler` wie `NeuLadenFehler` (B-1410), `:focus-visible`-Rahmen wie
  `.pfad-knoten` (B-1411), `aria-label` wie `Knoten` (B-1412), Tests nach B-1413.
- **Guards/Ratschen (Vorhersage):** keine neue Action → `FullRunTouchedActions` bleibt 348; OpenAPI-Dokument ändert sich
  um ein Feld; i18n-Parität (zwei neue Schlüssel).
- **Migration:** keine. **Ids:** B-1416–B-1419 (B-1416 vergeben: Idee A11y-Wächter, Retro-Vorschlag 3).
- **Testweg:** `KindQueueTests` (AK 1–4 von B-1414, bestehende Fälle angepasst), `Warteschlange.test.tsx`,
  `tagessichtWeg.test.tsx`; danach Mutanten (Backend Debug, Frontend Vitest), volle Suite mit `exit=0`, E2E-Spec und
  Rollengang am Kopie-Server `:5212`.

## Iteration 2 — umgesetzt

**Backend:** B-1414 – `ChildQueueService` legt je Position höchstens eine Zeile an: eine offene Pflicht trägt `Count` (die
fälligen Karten) und `CardsOverdue` (neues Vertragsfeld, additiv), eine `cards`-Zeile gibt es nur ohne offene Pflicht.
Re-Review-Fix: eine Nacharbeit zeigt keine Leitner-Kartenzahl (ihre Runde spielt offene Aufgaben).

**Frontend:** B-1410 (`NeuLadenFehler` mit `text`-Prop, der Kasten überlebt das Wiederholen – auch ohne Plan), B-1411
(`:focus-visible`-Rahmen), B-1412 (`aria-label` mit „, “), B-1413 (Tests, die tragen), B-1414 („+ n Karten fällig“, „davon welche
schon überfällig“, „freiwillig“ an jeder Kartenzeile), B-1415 Punkt 1 (Warteschlange ohne Plan, wenn sie etwas trägt).
Neue E2E-Spec `e2e/warteschlange.spec.ts`.

**Verifikation (echte Zahlen):**

- `KindQueueTests`: 20/20. Vitest voll: **1616 bestanden, 143 Dateien**; `tsc -b` sauber; `dotnet format --verify-no-changes`: 0 Funde.
- Suite: erster voller Lauf 2988/2989, Exit 1 – `OpenApiExampleTests` brach nach 3 min 55 s mit „The client aborted the
  request“ ab (Last; allein 2/2 in 48 s). Zweiter voller Lauf: **2989/2989, exit=0** (16 min 51 s), Abdeckung 348/348.
- Mutantenprobe: Backend 25 von 26 rot am gemeinten Test (AK 6 „danach weg“ abweichend, begründet im Verlauf von B-220),
  Frontend 13 von 13 rot; Grundlinie vor und nach jeder Probe grün, Originalzeilen per `grep` geprüft.
- E2E: voll: 214/214 bestanden (exit=0, 15,4 min; erster voller Lauf 211/214 – zwei Specs wegen des doppelten Titels angepasst, `full-flow` war Last und allein grün), darunter `e2e/warteschlange.spec.ts`.

## Runde 3 — Re-Review / Abnahme

**Review-Zähler Sprint 2 (neu ab 0, Auftrag der Orchestrierung):**

| # | Quelle | Fund | Stufe | Behebung | zählt |
| --- | --- | --- | --- | --- | --- |
| 1 | `pugling-reviewer` (Re-Review) | Nacharbeit zeigt Leitner-Kartenzahl ihrer Runde | 🟡 | Code + 2 Tests | ja |
| 2 | roter Bestandstest | `e2e/pfad.spec.ts`: „keine Mission auf der Startseite“ (B-525) gegen Entscheidung 3 (B-220, jünger) | 🟡 (Freigabe 11) | Test | ja |
| 3 | roter Bestandstest | `e2e/schwache-woerter-zuweisen.spec.ts`: Titel zweimal (Pfad + Warteschlange) | 🟡 (Freigabe 11) | Test | ja |
| 4 | roter Bestandstest | `e2e/vater-von-null.spec.ts`: dito | 🟡 (Freigabe 11) | Test | ja |
| – | `pugling-reviewer` | Vertragsdoku `ThisWeek`/`Overdue`, Fall Wochenpflicht mit späten Karten | 🟢 | Doku + Test | nein |
| – | `frontend-reviewer` (Re-Review) | kein Fund ab 🟡; drei 🟢 (Leerfall-Test, Fehlerkasten ohne Plan, Wortlaut) | 🟢 | behoben | nein |
| – | Rollengang | Block auf echten Daten 2128 px hoch | Frage | B-1418 | nein |
| – | E2E voll | `full-flow.spec.ts` 58,5 s am 60-s-Limit, allein grün | Last | keine | nein |

**Zähler: 4 ≤ 5.**

**Abnahme je Rolle:**

- **Sohn – abgenommen** (AK 1–10 von B-220, AK 1–4 von B-1414, B-1410–B-1413, B-1415 Punkt 1). Rollengang an der Kopie der echten DB
  als Theodor: Gruppen, Preise, „+ 16 Karten fällig · davon welche schon überfällig“, Tipp in die Position, Tab-Fokus mit Rahmen,
  kein horizontales Scrollen. Offen und bewusst nicht entschieden: Platz und Länge des Blocks (B-1418, `Frage`).
- **Vater – Regressionszeuge:** Suite grün, volle E2E-Suite (Vater-Wege eingeschlossen) siehe oben; keine Supervisor-Route im Diff.
- **Creator – Regressionszeuge:** Suite grün, kein Creator-Pfad im Diff.

## Retrospektive (Sprint 2)

**Nachschau:** Sprint 1 hat nichts abgenommen. Der zuletzt abgenommene Stand auf diesem Branch ist B-1245 (Turm-Sitzung,
GDScript) – nicht nachgeschaut: eine flüchtige Nachschau fremden Codes wäre schlimmer als keine (`docs/nachtlauf.md`), sie gehört
der Turm-Spur. Index: Nachgeschaut 608 von 662 (Stand Sprint 1, nicht neu gezählt).

**Was die eigenen Tore durchgelassen haben:**

1. Die Komponententests und die eigene E2E-Spec liefen mit Testkindern von ein, zwei Positionen. Dass der Block auf echten Daten
   drei Bildschirme lang ist, zeigte erst der Rollengang an der Kopie.
2. Drei Bestands-Specs fielen erst im **vollen** E2E-Lauf – die Auswahl „Specs der Startseite“ (8 Dateien) fand nur einen. Ein
   neuer Block, der Titel wiederholt, trifft jede Spec, die auf der Startseite per Text sucht.

**Vorschlag (nur vorgeschlagen, Freigabe 3):** Für eine Story, die der Startseite einen Block hinzufügt, gehört in den
Entwickler-Brief ein Pflicht-Prüfpunkt „volle E2E-Suite vor dem Review“ statt einer Auswahl, und eine Messung am Kopie-Server
(Höhe des Blocks, Lage des ersten Pfad-Knotens). Als Tor denkbar: eine E2E-Spec, die als Theodor-ähnliches Kind (viele
Positionen, Missionen) die Lage des ersten Pfad-Knotens misst – erst messen, ob sie stabil genug ist.

**Bewusst ungedeckt:** AK 6 „danach weg“ trägt keine eigene rote Probe (dreifach abgesichert durch bestehende Regeln).

## Abschlussbericht (Sprint 2)

- **Abgenommen:** B-220, B-1414, B-1410, B-1411, B-1412, B-1413, B-1415.
- **Neu angelegt:** B-1416 (`idee`, A11y-Wächter, Retro-Vorschlag 3 aus Sprint 1), B-1417 (`idee`, Datum ohne Jahr),
  B-1418 (`Frage`, Platz und Länge der Warteschlange).
- **Branch:** `claude/nachtlauf-2026-12-03-b-56b00d`, Commits 6cd589c6 (Sprint 1) und der Commit, der dieses Protokoll trägt.
  Nicht gepusht, nicht gemergt.
- **Tests:** Suite 2989/2989 exit=0 (Abdeckung 348/348); Vitest 1616/1616; E2E voll: 214/214 bestanden (exit=0, 15,4 min; erster voller Lauf 211/214 – zwei Specs wegen des doppelten Titels angepasst, `full-flow` war Last und allein grün), darunter `e2e/warteschlange.spec.ts`.
- **Migration:** keine. **Vertrag:** additiv (`QueueEntry.CardsOverdue`).
- **Offene Fragen an den Vater:** B-1418 – wo steht die Warteschlange, und wie lang darf sie sein (Empfehlung: zugeklappt
  mit Gruppenzahlen unter der Tagespflicht)? B-1417 – Datum ohne Jahr in der Arcade?

## Sprint 3 — Ziel & Umfang

**Anlass:** Die Orchestrierung hat B-1418 und B-1417 stellvertretend auf Anweisung des Nutzers entschieden (2026-12-02;
eingetragen in beiden Stories) und einen dritten Sprint beauftragt. Der Fünfer-Zähler beginnt neu.

**Sprint-Ziel:** Theodor sieht auf der Startseite den ersten Pfad-Knoten wieder ohne drei Bildschirme Scrollen, Überfälliges
fällt trotzdem ins Auge, und Fristen in der Arcade stehen im laufenden Jahr ohne Jahreszahl.
**Umfang:** B-1418, B-1417.

**Entwickler-Brief:** reines Frontend (`sohn/Warteschlange.tsx`, `lib/datum.ts`), keine Migration, kein Vertrag. Messung
vorher/nachher am Kopie-Server :5212 auf demselben Datenstand. `arcadeDatum` trifft sieben Arcade-Stellen, darunter
`Lektion.tsx` (Revier Spur c) – die eine Testzeile dort erst nach Freigabe der Orchestrierung (erteilt). Ratschen: keine.

## Iteration 3 — umgesetzt

- **B-1418:** je Gruppe eine Kopfzeile mit Anzahl, zugeklappt ohne Liste; gemerkt nur, was das Kind umschaltet;
  „Überfällig“ offen, sobald es etwas gibt; Preis unter dem Titel. **Messung (Theodor, 375 px):** Block 2200 → 416 px,
  erste Fachkarte 2520 → 736 px, erster Pfad-Knoten 2758 → 974 px.
- **B-1417:** `arcadeDatum` ohne Jahr im laufenden Lernjahr (Lerntag, deutsche Zeit); Wächter B-447 um „genau zwei
  Argumente“ erweitert.
- **Verifikation:** Vitest **1629/1629** (143 Dateien), `tsc -b` sauber; E2E 8 Startseiten-Specs **8/8 ok**
  (`warteschlange`, `pfad`, `sprint-83-rollengang`, `startseite-plan-fach`, `truhe`, `schwache-woerter-zuweisen`,
  `vater-von-null`, `belohnung-ueber-faecher`). Backend unverändert seit dem Endstand von Sprint 2 (2989/2989, exit=0).
  **Nicht gelaufen:** Mutantenprobe, volle E2E-Suite.

## Runde 4 — Re-Review / Halt

| # | Quelle | Fund | Stufe | Behebung | zählt |
| --- | --- | --- | --- | --- | --- |
| 1 | `frontend-reviewer` (B-1418) | einmal zugeklapptes „Überfällig“ bleibt für immer zu | 🟡 | Code + Test | ja |
| 2 | roter Bestandstest | `KlassenarbeitKarte.test.tsx` erwartet „28.11.2026“ | 🟡 (Freigabe 11) | Test | ja |
| 3 | roter Bestandstest | `MyObjectives.test.tsx` erwartet „20.11.2026“ | 🟡 (Freigabe 11) | Test | ja |
| 4 | roter Bestandstest | `Lektion.test.tsx` erwartet „16.11.2026“ | 🟡 (Freigabe 11) | Test | ja |
| 5 | roter Bestandstest | `HistoryTab.test.tsx` erwartet „1.8.2026“ / „8/1/2026“ | 🟡 (Freigabe 11) | Test | ja |
| 6 | `frontend-reviewer` (Re-Review) | Fingerabdruck übersieht mehr Karten derselben Position und einen neuen Tag | 🟡 | – | **6 > 5** |
| – | beide | 🟢 (Speicher-Typen, Testkommentar, vorgelesene Anzahl behoben; Wächter-Parser, Stand-schrumpft-Kommentar zurückgestellt) | 🟢 | teils | nein |

Die Zeilen 2–4 hatte ich vor dem Lauf in der Frage an die Orchestrierung vorhergesagt, aber nicht im Brief, und es sind
Komponententests, keine Tore – Freigabe 12 nimmt sie darum nicht aus. **Zähler 6 > 5: der Lauf endet hier (Freigabe 3).**
Fund 6 ist [B-1419](backlog/B-1419-warteschlange-ueberfaellig-fingerabdruck.md) (`Defekt`), nicht behoben.

**Abnahme je Rolle:** Sohn – **noch nicht** für B-1417 und B-1418 (Mutantenprobe fehlt; B-1419 offen). Die Messung am
Kopie-Server ist gelaufen und trägt das Sprint-Ziel; ein Rollengang mit Abnahme folgt nach B-1419. Vater und Creator:
Regressionszeugen (Vitest grün, keine Route ihrer Ebene im Diff, Backend unverändert).

## Retrospektive (Sprint 3)

**Nachschau:** Sprint 2 hat B-220, B-1414, B-1410–B-1413 und B-1415 abgenommen; nachgeschaut im selben Sinn wie die
Re-Reviews dieses Sprints, die über `Warteschlange.tsx` liefen: kein Entgleiten an den abgenommenen Stellen gefunden
(Prüfpunkte: Vorlesename mit Trennern, Fehlerkasten, Fokusrahmen, eine Zeile je Position – je vom Re-Review gelesen). Kein
`nachgeschaut` gesetzt: eine Nachschau durch den Reviewer des Folgesprints ist kein eigener Prüfgang.

**Was die eigenen Tore durchgelassen haben:** Der Zähler lief an **vorhersagbaren** Testanpassungen über – vier Komponententests,
die ein Jahr als Literal prüften, fielen durch eine gewollte Formatänderung. Sie zeigen keinen Fehler der Arbeit, sondern
Tests, die an der Uhr hingen (sie wären am 1.1.2027 ohnehin gekippt).

**Vorschlag (nur vorgeschlagen, Freigabe 3):** Freigabe 12 auf „vom Brief vorhergesagte Anpassungen von Bestandstests durch
eine gewollte Verhaltensänderung“ ausdehnen – mit derselben Bedingung (im Brief vor dem Bau genannt, Datei und Zeile). Und ein
Wächter gegen Jahreszahlen als Literal in Arcade-Komponententests (`src/sohn/*.test.tsx`), weil solche Tests am Jahreswechsel
kippen – erst messen.

## Abschlussbericht (Sprint 3)

- **Angehalten auf `in-arbeit`:** B-1418 (gebaut, gemessen: Block 2200 → 416 px, Pfad-Knoten 2758 → 974 px), B-1417 (gebaut,
  Review ohne 🟡). Beide warten auf Mutantenprobe und Abnahme, B-1418 zusätzlich auf B-1419.
- **Neu angelegt:** B-1419 (`Defekt`, Fingerabdruck von „Überfällig“).
- **Branch:** `claude/nachtlauf-2026-12-03-b-56b00d`, Commits 6cd589c6, f0202743 und der Commit, der dieses Protokoll trägt.
  Nicht gepusht, nicht gemergt.
- **Tests:** Vitest 1629/1629; E2E 8/8 (Startseiten-Specs); Backend unverändert (2989/2989, exit=0 aus Sprint 2).
- **Migration:** keine.
- **Offene Fragen an den Vater:** keine neue Produktfrage. Zu entscheiden ist nur der Retro-Vorschlag (Freigabe 12 auf
  vorhergesagte Testanpassungen ausdehnen).
