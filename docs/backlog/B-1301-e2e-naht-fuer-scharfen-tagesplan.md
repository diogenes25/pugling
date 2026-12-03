---
tags: [typ/story, status/abgenommen, bereich/lehrplan, bereich/test]
aliases: [E2E-Naht scharfer Tagesplan]
status: abgenommen
prio: P2
art: Aufräumen
groesse: M
wo: beides
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-01-nachtlauf.md
nachgeschaut: 2026-12-03
grund: ""
ersetzt_durch: []
---

# B-1301 · Eine E2E-Spec kann keinen scharfen Tagesplan mit Aufgaben herstellen

Im Nachtlauf 2026-12-01 sollte `tagesplan-eingriff.spec.ts` den Rollengang von B-1203 (Vater streicht) und B-1206 (Sohn liest die
Begründung) wiederholbar machen. Das geht per API nicht: der Stichtag ist der einzige Weg in den scharfen Modus, und er legt den heutigen
Plan sofort aus null Positionen an (B-1039, `PlannerCutoffService` nach dem Commit). Dieser Plan bleibt für den Tag eingefroren, Aufgaben
gibt es frühestens am Folgetag. Kein Spec bereitet die E2E-DB direkt vor (`frontend/e2e/temp-paths.ts` kennt nur den Pfad). Darum laufen
alle Wege durch einen scharfen Plan nur als Integrationstest oder als Gang an einer DB-Kopie mit per SQL gesetztem Plan.

Offen: eine Test-Naht – etwa ein Seed-Schritt in `e2e/global-setup.ts`, der für ein E2E-Kind einen scharfen Plan schreibt, oder ein nur im
Development-Modus erreichbarer Endpunkt. Beides ist eine Abwägung (Testcode in der API gegen rohes SQL im Test), daher hier als Idee.

## User Story

Als Entwickler möchte ich, dass eine Playwright-Spec einen scharfen Tagesplan **mit Aufgaben** vorfindet, damit der Rollengang
„Vater streicht, Sohn sieht seinen Pfad danach“ wiederholbar im Browser läuft statt nur als Integrationstest oder an einer
per SQL präparierten DB-Kopie.

## Ist-Stand am Code

- Scharf wird ein Kind nur über den Stichtag: `PlannerCutoffService.cs:59-62` setzt `PlannerMode`/`PlannerSince`, `:65-75`
  löscht alle Lehrpläne des Kindes, `:85` legt danach den heutigen Plan an – aus null Positionen, also leer.
- Der Plan eines Tages ist eingefroren: `DailyPlanner.ComposeTodayAsync` gibt einen gespeicherten Plan zurück
  (`DailyPlanner.cs:55-56`). Nach dem Stichtag angelegte Positionen bekommen heute keine Aufgabe.
- `DailyPlanner.SwitchedToEnforcedAsync` (`DailyPlanner.cs:35-49`) baut den heutigen Plan **ohne** die 6-Uhr-Sperre
  (`ComposeTodayAsync(childId, false, …)`), prüft aber Leitplanken und `IsDutyDay`.
- Der Seed läuft beim Start, standardmäßig nur in Development (`Program.cs:760`); Heimnetz (`scripts/heimnetz.ps1:229,233`:
  Production, `Seed__Enabled=false`) und Kopie-Server (`.claude/scripts/kopie-server.sh:67`: `Seed__Enabled=false`) seeden nie.
  Die Playwright-Konfiguration startet das Backend in Development auf einer frischen Wegwerf-DB (`frontend/playwright.config.ts`).
- CI fährt Node 20 (`.github/workflows/e2e.yml:41`); `node:sqlite` gibt es erst ab Node 22.5. Im Frontend gibt es kein
  SQLite-Paket.
- Die Oberflächen des Gangs bestehen: Streichen in `frontend/src/vater/Tagesplaene.tsx:150-158`, Begründung auf dem Pfad in
  `frontend/src/sohn/SohnHome.tsx:404,428` (aus `PositionStatus.TaskReason`, gestrichene Aufgaben ausgenommen,
  `DailyPlanner.TaskReasonsAsync`).

## Die echte Lücke

Die Reihenfolge „Positionen existieren, **dann** wird das Kind scharf, **dann** entsteht der heutige Plan“ ist über die API
nicht herstellbar – der Stichtag löscht die Positionen, bevor er den Plan baut.

## Offene Punkte

1. ~~Wo sitzt die Naht: SQL im Test, Development-Endpunkt oder Seed?~~ → Entscheidung 1.
2. ~~Welche Familie?~~ → Entscheidung 2.
3. ~~Wer schreibt die Aufgaben?~~ → Entscheidung 3.
4. ~~Was, wenn ein Lauf über Mitternacht geht?~~ → Entscheidung 4.

## Entscheidungen

1. **Ein zuschaltbarer Seed-Schritt in der API (`Seed:PlannerChild`, Standard aus), gesetzt nur von
   `playwright.config.ts`.** Begründung: SQL im Test scheitert in CI an Node 20 ohne `node:sqlite`, ein natives SQLite-Paket
   kostet eine neue Abhängigkeit, und rohes SQL umgeht EF – genau davor warnt `docs/nachtlauf.md` (roh eingefügte Zeile mit
   falschem `ConcurrencyStamp`). Ein Development-Endpunkt wäre eine schreibende Fläche, die Auth-, Ownership- und
   Coverage-Wächter tragen müsste und die nie erreichbar sein darf. Ein Start-Schritt hat keine Route, läuft nur auf dem
   Seed-Pfad und schreibt typgeprüft über EF. Kosten: Testcode in der API (eine Klasse, totes Gewicht in Production), und
   der Schritt muss mit dem Schema mitwachsen – das hält der Compiler.
2. **Eine eigene Familie (Planer-Vater + Planer-Kind) mit eigener Reihe und zwei eigenen Vokabelübungen**, nicht Papa/Sohn
   und nicht der geseedete Katalog. Begründung: jede Spec startet auf derselben DB; ein zusätzliches Kind bei Papa änderte
   dessen Dashboard und Kinderlisten in allen Specs, und eine Spec, die geseedete Übungen bearbeitet, änderte die Aufgaben.
   Kosten: eine dritte Anmeldung in der Spec; die Id des Planer-Vaters ist Teil des Seed-Vertrags (wie Papa #1) und wird
   vom Integrationstest festgehalten.
3. **Den heutigen Plan baut der echte Planer** (`SwitchedToEnforcedAsync`, dieselbe Stelle wie nach dem Stichtag), nicht
   handgeschriebene Aufgaben. Begründung: die Spec soll Begründungen und Reihenfolge des Produkts sehen; und die 6-Uhr-Sperre
   fällt dabei aus demselben Grund weg wie beim Stichtag (B-1039), der Gang läuft also zu jeder Uhrzeit. Kosten: welche
   Aufgaben entstehen, hängt an den Planer-Regeln – der Integrationstest hält „mindestens zwei Aufgaben“ fest.
4. **Ein Lauf über Mitternacht ist nicht abgedeckt.** Der Plan entsteht beim Start für den Starttag; am Folgetag entsteht
   der nächste erst ab 6 Uhr. Die Spec sagt dann ausdrücklich, dass kein Plan für heute da ist (Fehlschlag mit Grund, kein
   stiller Skip). Kosten: ein seltener roter Lauf (Nacht-E2E startet 03:00 UTC und dauert Minuten).

## Akzeptanzkriterien

1. Mit `Seed:PlannerChild=true` hält eine frische DB nach dem Start einen Planer-Vater (Supervisor-Login) mit einem
   Planer-Kind, dessen Planer seit heute scharf ist, und einen heutigen **scharfen** Plan mit mindestens zwei Aufgaben mit
   Begründung – auch vor 6 Uhr.
2. Ohne den Schalter (Standard, auch in Development) entsteht nichts davon.
3. Ein zweiter Start auf derselben DB legt nichts doppelt an.
4. `frontend/e2e/tagesplan-eingriff.spec.ts`: der Sohn sieht auf seinem Pfad die Begründung beider Aufgaben; der Vater
   streicht eine im Kind-Hub („Lerntage“), die Zeile zeigt „von dir gestrichen“; der Pfad des Sohns trägt danach die
   Begründung nur noch für die andere Aufgabe.
5. Die volle E2E-Suite bleibt grün (die Naht ändert den Startzustand jeder Spec).

## Schätzung

- **Größe M**, `wo: beides` (Backend-Naht + Playwright-Konfiguration + Spec), keine Migration, kein Vertragsbruch.
- **Risiken:** (a) der Planer wählt weniger als zwei Aufgaben (Leitplanken/Wortbudget) – im Integrationstest sichtbar;
  (b) eine Spec liest globale Listen (Reihen, Übungen) und zählt – die volle Suite zeigt es; (c) Sonntag: E2E setzt
  `LearningDay__SundayFree=false`, also ist er ein Lerntag.
- **Angriffsplan:** Integrationstest mit eigener Factory (Schalter an, Uhr vor 6 Uhr) rot → Seed-Schritt
  (`Data/PlannerChildSeed.cs`) + Aufruf in `Program.cs` → Test grün → Fall „Schalter aus“ und „zweiter Start“ →
  `playwright.config.ts` → Spec → volle E2E-Suite.
- **Testweg:** Integrationstest `PlanerKindSeedTests`; E2E `tagesplan-eingriff.spec.ts` (ist der Rollengang); volle E2E-Suite.

## Verlauf

- **2026-12-02** — Nachtlauf g ([Protokoll](../pm-sitzung-2026-12-03-g.md)): am Code reproduziert (Stichtag löscht vor dem
  Planbau), ausformuliert, autonom gegrillt (`Aufräumen`, Freigabe 1; die Abwägung SQL/Endpunkt ist eine technische, keine
  Produktentscheidung – kein sichtbares Verhalten für Vater oder Sohn ändert sich) und geschätzt.
- **2026-12-03** — Nachtlauf g, Sprint 1: gebaut und **abgenommen**.
  - **AK 1:** `PlanerKindSeedTests.cs:45` (Uhr 04:00 UTC, also vor der 6-Uhr-Sperre). Rot bei Mutante M3
    (`EnsureTodayAsync` statt `SwitchedToEnforcedAsync`) und M4 (`Shadow`).
  - **AK 2:** `PlanerKindSeedTests.cs:107`. Rot bei M2 (Schalter-Vorgabe `true`).
  - **AK 3:** `PlanerKindSeedTests.cs:78`. Rot bei M5 (Anker verfälscht).
  - **AK 4:** `frontend/e2e/tagesplan-eingriff.spec.ts`. Rot bei E1 (Streich-Filter in `DailyPlanner.cs:98` entfernt) an
    `:87`, Expected 0, Received 1.
  - **AK 5:** volle E2E-Suite, Lauf 3: 214 grün, 1 übersprungen (`tagesplan-schatten`, vor 6 Uhr), 3 rot
    (`assistent-klassenarbeit` ×2, `erfolge-woche-frist`). Die drei rechnen den Tag in UTC und lagen im Fenster 0–1 Uhr
    deutscher Zeit (→ B-1470). Nach 1 Uhr derselbe Code: diese drei Specs plus `tagesplan-eingriff` 4/4 grün. Der einzige
    Ausfall durch die Naht selbst (Lauf 1: `reihe-anlegen-scheitert-fokus`, Namensstück „Probe“) ist behoben.
  - Backend-Suite 3168/3168, Vitest 1676/1676.
  - Review: `pugling-reviewer` und `frontend-reviewer`, Zähler 4 ≤ 5. Rollengang Vater/Sohn ist die Spec selbst.
  - Bekannter Preis (Entscheidung 4): Ein Lauf über deutsche Mitternacht lässt die Spec mit genanntem Grund scheitern.
- **2026-12-03** — Nachschau (Nachtlauf Stundenplan, Retrospektive): gegen den Code geprüft, sauber – `PlannerChildSeed` legt keine Klassenarbeiten an, der neue Bündel-Vorrang (B-1449) ändert den E2E-Startzustand nicht.
