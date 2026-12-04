---
tags: [typ/protokoll, bereich/pm, bereich/katalog, bereich/test]
---

# PM-Sitzung: Nachtlauf l – Aufbau-Weg im Wettlauf und E2E im Lerntag

**Datum:** 2026-12-03 (Lauf „2026-12-04-l“, gestartet ~20:50 UTC)  ·  **Moderation:** PM
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Die zwei Defekte B-860 (Aufbau-Weg unter gleichzeitigen Bearbeitungen) und B-1470 (E2E zählen den Tag in UTC)
am Code nachstellen und mit roter Probe beheben; danach, falls als `Aufräumen` einzuordnen, B-1454.

Auftrag: Spur l der vier parallelen Nachtläufe (i, j, k, l) in eigenem Worktree, Branch
`claude/nachtlauf-2026-12-04-l-013201`. Freigaben 1–11 aus [nachtlauf.md](nachtlauf.md) gelten. Kein Push, kein Merge
nach `main`. Neue Ids nur B-1530 bis B-1539. Nicht berührt: WebUntis (i), Formeln/KaTeX (j), Hinweise/Üben (k),
Stundenplan, Turmspiel und die übrigen ausgeschlossenen Stories.

## Runde 1 — Prüfung am Code (Refinement)

| Story | Art | Befund am Code | Ausgang |
| --- | --- | --- | --- |
| B-860 | Defekt | Nachgestellt mit `AufbauStufeWettlaufTests` (zwei PUTs per `Task.WhenAll`, 20 Runden): Kette **20/20**, Kreis **40** Zweistufen-Verweise, erwartet je 0. Prüfung `ExerciseControllerBase.cs:296-315` vor dem Speichern, kein DB-Schutz. | `geschaetzt` (S) |
| B-1470 | Defekt | Fünf Specs rechnen in UTC (`iso(n)` in vier Klassenarbeits-Specs, `getUTCDay` in `erfolge-woche-frist`); `auswertung-verlauf` rechnet schon richtig. | `geschaetzt` (S) |
| B-1454 | Wunsch | Behauptungen stimmen (Schalter in `PlanPositionsController`, Fixtures schalten ab); `art: Wunsch` ohne Freigabe-Zeile | **angehalten** |

Die beiden Defekte gehören zu verschiedenen Themengebieten (Katalog-Backend, E2E-Testgerüst) – nach Freigabe 3 ist ein
Sprint ein Themengebiet. Darum zwei Sprints mit je eigenem Rollengang und eigener Retro.

**B-1454 (Wunsch) – angehalten, Frage an den Vater:** Der Sache nach `Aufräumen` (das Produkt behält die Untergrenze, nur
Fixtures und der Schalter `Exercises:MinWordsOnAssignEnabled` ändern sich), aber die Story trägt `art: Wunsch` und keine
Freigabe-Zeile des Nutzers. Die Art selbst umzuschreiben wäre eine Selbstfreigabe (wie B-1153 im Nachtlauf g). Gebrauchte
Entscheidungen: (1) Darf B-1454 als `Aufräumen` laufen? (2) Schalter ganz entfernen oder auf einen Options-Typ umstellen?

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Creator kann in zwei Tabs gleichzeitig am Aufbau-Weg derselben Unit arbeiten, und gespeichert ist
danach nie eine Kette oder ein Kreis – der zweite Tab bekommt dieselbe Meldung wie nacheinander.

**Umfang:** B-860.

**Entwickler-Brief:**

- **Ziel:** Prüfung der Ein-Ebenen-Regel und Speichern in eine `BEGIN IMMEDIATE`-Transaktion (EF `BeginTransactionAsync`
  auf SQLite), nur für Schreiben mit Ziel.
- **Senke:** die Spalte `Exercises.BuildTargetExerciseId`. **Schreiber** (`grep`): nur `Create` (`ExerciseControllerBase.cs:488`)
  und `Update` (`:585`); kein Seed, kein Agent, kein anderer Controller. **Regel am selben Ausgang, die etwas zurückhält:**
  `Delete` sperrt ein Ziel mit Vorstufen (`:625-629`) – sein Wettlauf mit einem `POST X {T}` endet am Fremdschlüssel
  (`NoAction`), nicht in einer Kette; außerhalb dieser Story, als Fund notiert. **Lazy aufgebaute Vorbedingung:** keine.
- **Wächter-Checkliste:** kein neuer Fehlercode (`validation_error` besteht), keine neue Route (Ratsche unverändert), kein
  neuer Routenparameter-Typ, kein Datum in einer Meldung, keine neue Beziehung, **keine Migration**.
- **Vorhergesagte Bestandstests:** keiner fällt (`AufbauStufeKatalogTests` schickt nacheinander).
- **Testweg:** `AufbauStufeWettlaufTests` (drei Fälle: Kette per PUT/PUT, Kreis, Kette per POST/PUT), volle Suite in
  `Release`, Mutanten in `Debug`.

## Sprint 1 — Iteration

1. **Rote Probe zuerst:** `AufbauStufeWettlaufTests` (neu), 20 Runden je Fall, erwartet 0 Zweistufen-Verweise. Gemessen vor
   dem Fix: Kette PUT/PUT **20**, Kreis **40**, Kette POST/PUT **18**.
2. **Fix:** `BuildPathLockAsync` (`ExerciseControllerBase.cs:297-298`) öffnet eine EF-Transaktion (SQLite `BEGIN IMMEDIATE`)
   vor `BuildPathProblemAsync`, nur wenn das Schreiben ein Ziel setzt; Commit direkt nach dem Speichern in `Create` und
   `Update`. Danach `AufbauStufe*` 72/72 grün.
3. **Mutantenprobe** (Debug, fünf Mutanten): M1–M4 rot, **M5 (Update ohne Commit) grün** – kein Test las einen PUT mit Ziel
   zurück. Eigener Fund, behoben mit `Bearbeitung_Mit_Ziel_Bleibt_Gespeichert`; M5 danach rot. **Zähler Sprint 1: 1.**
4. **`pugling-reviewer`:** keine 🔴/🟡, vier 🟢 ohne Zählung. Behoben: Kommentar-Wortlaut, `Assert.Single` je Runde.
   Bewusst nicht: Sperre enger fassen (ordnete die Prüfreihenfolge um), „immer sperren“ ist nicht beobachtbar.
5. **Volle Suite** (Release): erster Lauf 3329/3329 „Passed!“, aber `exit=1` – `EndpointCoverageGuard` meldete 360 statt der
   gepinnten 357 Actions. Mein Diff fügt keine Route hinzu (`git diff HEAD -- backend | grep -c "[Http"` = 0); der Stand von
   HEAD (B-1497/Hausaufgaben-Übersicht) hatte die Ratsche nicht nachgezogen. Eigener Commit `c162cb96`, außerhalb des
   Sprint-Diffs, **ohne Zählung** (Freigabe 3: „außerhalb des Diffs“). Danach 3329/3329, `exit=0`.
6. Nebenbei: Vitest im Worktree war in 39 Dateien rot, weil das per Junction geteilte `node_modules` des Haupt-Checkouts kein
   `katex` hat (bekannt aus dem Merge vom 2026-12-03). Junction gelöst, eigenes `npm ci` im Worktree; danach 1806/1806.
   Das `node_modules` des Haupt-Checkouts ist unverändert.

## Sprint 1 — Rollengang / Abnahme

- **Creator – abgenommen.** An der Kopie der echten DB (`kopie-server.sh`, Port 5204, Release-Build dieses Worktrees, keine
  ausstehende Migration) als Papa: zwei Bearbeitungen je Runde gleichzeitig aus zwei Threads. Kette 10 Runden: je ein `200`
  und ein `400` mit der Meldung der Ein-Ebenen-Regel, gespeichert 0/10; Kreis 10 Runden: gespeichert 0/10. In seinen Worten:
  „Zwei Tabs offen, einer gewinnt, der andere sagt mir, warum – und im Buch steht kein Kreis.“
- **Vater, Sohn – Regressionszeugen:** kein Pfad ihrer Ebene im Diff; volle Suite 3329/3329 und E2E (Sprint 2) grün.
- **B-860 `abgenommen`**, Commit `161a3304`.

## Sprint 1 — Retrospektive

**Nachschau:** Ein Vorsprint dieses Laufs existiert nicht; die letzte Abnahme auf HEAD (B-1497) trägt `nachgeschaut:
2026-12-03`. Geprüft wurde darum die Story, deren Code dieser Sprint anfasst: **B-700** – Prüfpunkte: Schreiber von
`BuildTargetExerciseId` per `grep` (nur `Create`/`Update`, `WeakWordReviewService` ohne Aufbau-Weg), Löschsperre gegen
gleichzeitiges Anlegen gelesen → neuer Fund **B-1530** (ungeprüft, `idee`). Dabei: B-700 trug seine Nachschau vom 2026-11-23
nur im Verlauf, das Feld fehlte – nachgetragen mit deren Datum. Index vorher: Nachgeschaut 629 von 720.

- **Was die eigenen Tore durchgelassen haben:** Die Mutantenprobe fand einen Fehler in der **eigenen** Testabdeckung (M5),
  nicht im Code: Eine Transaktion ohne Commit antwortet `200` und verwirft still. Die Reihe der Wettlauf-Tests prüfte nur
  „keine Kette“, und „nichts gespeichert“ ist auch keine Kette.
- **Was von außen kam:** Die Ratsche auf HEAD war rot, bevor dieser Lauf begann – der Merge `f3c4c208` hat die volle Suite
  offenbar nicht mit `exit=0` gesehen.
- **Vorgeschlagener Mechanismus (nur Vorschlag, Freigabe 3):** (L1) Eine Regel für pm-loop Step 5: *Wer eine Transaktion
  einführt, braucht je Schreibpfad einen Rücklesetest in frischem Scope* – Zusicherungen der Form „X kommt nicht vor“ sind
  bei einem Rollback trivial wahr. Als Tor denkbar: ein Reflexionstest, der jedes `BeginTransactionAsync` in Controllern
  einem Test mit Rücklesen zuordnet – erst messen, wie viele es gibt (15 Aufrufstellen laut Review). (L2) Der Merge-Schritt
  der Orchestrierung liest die volle Suite an `exit=`, nicht an „Passed!“ (Lehre steht im Memory, aber nicht im Verfahren).
- **Bewusst ungedeckt:** B-1530 (Löschen gegen Anlegen) – nur gelesen, nicht nachgestellt.

## Sprint 2 — Ziel & Umfang

**Sprint-Ziel:** Ein voller E2E-Lauf, der nach deutscher Mitternacht startet, ist so grün wie einer am Nachmittag – keine
Spec zählt „heute“ anders als der Server.

**Umfang:** B-1470.

**Entwickler-Brief:**

- **Ziel:** `lerntagIn(tage)` und `wochentagImLerntag()` in `frontend/src/lib/datum.ts` (neben `heuteImLerntag`), die fünf
  Specs mit UTC-Rechnung importieren sie; `auswertung-verlauf` (schon richtig) wird auf dieselbe Funktion gezogen, damit der
  `grep` aus AK 3 leer bleibt.
- **Senke:** die Erwartung einer Spec („Frühestens am …“, „noch N Tage“). **Weitere Schreiber derselben Rechnung:** nur die
  sechs gegrepten Specs; die App selbst rechnet schon über `heuteImLerntag` (B-730). **Regel, die am selben Ausgang etwas
  zurückhält:** `klassenarbeit-countdown` toleriert „in 4 oder 5 Tagen“ genau wegen des Versatzes – mit der Lerntag-Rechnung
  ist es genau „in 5 Tagen“; die Toleranz fällt, damit der Test wieder etwas trägt.
- **Wächter-Checkliste:** kein Backend, keine Route, kein Fehlercode, keine Migration.
- **Vorhergesagte Bestandstests:** keiner fällt außerhalb des Fensters; `klassenarbeit-countdown.spec.ts:49` wird gewollt
  von `/in [45] Tagen/` auf „in 5 Tagen“ verschärft.
- **Testweg:** Vitest `src/lib/datum.test.ts` (feste Uhr im Fenster, rote Probe gegen die UTC-Rechnung), die sechs Specs
  und die volle E2E-Suite auf eigenen Ports (`PUGLING_E2E_API_PORT=5274`, `PUGLING_E2E_WEB_PORT=5194`), gelesen an
  „N passed“.

## Sprint 2 — Iteration

1. **Rote Probe zuerst (Vitest, feste Uhr im Fenster):** zwei neue Fälle in `src/lib/datum.test.ts`; Mutanten N1 (alte
   UTC-Rechnung `Date.now() + n·24 h`) und N2 (`getUTCDay`) → rot.
2. **Fix:** `lerntagIn`/`wochentagImLerntag` in `src/lib/datum.ts:166-174`; sechs Specs importieren sie,
   `klassenarbeit-countdown.spec.ts` prüft wieder genau „in 5 Tagen“ (vorher `/in [45] Tagen/`, wie im Brief vorhergesagt).
   `grep -rn "toISOString().slice\|getUTCDay" frontend/e2e/` danach leer.
3. **`frontend-reviewer`:** keine 🔴/🟡, fünf 🟢 ohne Zählung. Behoben: beide Fälle in `inZone("America/New_York")`
   (vorher wäre eine Fassung über die lokale Uhr auf einem Rechner in deutscher Zeit grün geblieben – Mutante N3, jetzt
   rot), Sommerzeit- und Rückwärtsfall, ein veralteter Kommentar „Server rechnet in UTC“ in `GamificationPanels.test.tsx`.
   Bewusst nicht: zwei Specs mit eigener, aber richtiger Berlin-Rechnung (`klassenarbeit-abweichung`, `tagesplan-schatten`).
4. **Verifikation:** Vitest 1806/1806 nach dem Review-Fix (164 Dateien), `tsc -b` grün;
   E2E der sechs Specs **8 passed** (Ports 5274/5194, 23:03 deutscher Zeit); volle E2E-Suite **223 passed** (14,2 min),
   kein `failed`, kein `flaky`. Commit `be7b1764`. **Zähler Sprint 2: 0.**

## Sprint 2 — Rollengang / Abnahme

- **Entwickler (die Rolle dieser Story) – abgenommen, mit einer echten Probe im Fenster.** Start 23:02:20 UTC = 00:02 deutscher
  Zeit: ein Playwright-Lauf mit den alten Fassungen (`f3c4c208`, als `zz-alt-*`-Kopie) neben den neuen. Alt **3 failed**
  (`assistent-klassenarbeit:87`, `:140` – „Frühestens am 05.12.2026“ nicht sichtbar; `erfolge-woche-frist:33` – erwartet
  „noch 4 Tage“, gezeigt „noch 3 Tage“), alt `klassenarbeit-countdown` grün nur dank der alten Toleranz; neu alle vier
  **ok**. Damit ist die Lücke aus dem Brief geschlossen: die E2E belegen jetzt auch „grün im Fenster“, nicht nur die Vitest-Uhr.
- **Vater, Sohn, Creator – Regressionszeugen:** volle E2E-Suite 223 passed; kein Produktcode außer zwei Lib-Funktionen, die
  nur die Specs nutzen.
- **B-1470 `abgenommen`**, Commit `be7b1764`.

## Sprint 2 — Retrospektive

**Nachschau:** B-860 (Sprint 1) – Diff `161a3304` frisch gelesen; Prüfpunkte: keine Prüfung wandert (der Diff fügt nur ein),
Sperre beginnt vor `BuildPathProblemAsync`, Commit direkt nach dem Haupt-`SaveChanges` und vor Grant bzw. `AfterSaveAsync`.
Kein Befund, `nachgeschaut: 2026-12-03` gesetzt.

- **Was die eigenen Tore durchgelassen hätten:** Die erste Vitest-Fassung prüfte in der Zone der Maschine. Eine Rechnung
  über die lokale Uhr wäre auf diesem Rechner grün geblieben, auf der Linux-CI in UTC rot – der `frontend-reviewer` fand es,
  N3 belegt es jetzt.
- **Was beinahe falsch ins Protokoll gegangen wäre:** Der erste E2E-Lauf zeigte im Server-Log „23:03“ – das ist Ortszeit, nicht
  UTC; ich hielt ihn kurz für einen Lauf im Fenster. Erst `date -u` im nächsten Schritt zeigte 22:04 UTC. Der echte Lauf im
  Fenster kam eine Stunde später.
- **Vorgeschlagener Mechanismus (nur Vorschlag):** (L3) Eine E2E-Konfiguration, die die Uhr des Backends verschieben kann
  (`TimeProvider` mit festem Versatz über eine Umgebungsvariable, nur in E2E), damit eine Spec das Fenster 0–1 Uhr
  herstellen kann, ohne auf Mitternacht zu warten. Vorher messen, welche Specs zeitabhängig sind; heute gab es diesen Weg
  nicht, darum die Wartezeit bis 23:02 UTC.
- **Bewusst ungedeckt:** Specs mit eigener, richtiger Berlin-Rechnung (`klassenarbeit-abweichung`, `tagesplan-schatten`);
  die Sekunden-Lücke um Mitternacht zwischen Anlegen und Prüfen trifft jede Datums-Spec.

## Abschlussbericht

- **Branch:** `claude/nachtlauf-2026-12-04-l-013201` (Worktree `nachtlauf-2026-12-04-l-013201`), ungepusht, nicht nach `main`
  gemergt. Commits: `c162cb96` (Ratsche 360), `161a3304` (B-860), `0878b05c` (Sprint 1 Protokoll), `be7b1764` (B-1470), dazu
  der Abschluss-Commit dieses Protokolls.
- **Abgenommen:** B-860 (Sprint 1), B-1470 (Sprint 2).
- **Angehalten:** B-1454 (`art: Wunsch` ohne Freigabe-Zeile). **Neu:** B-1530 (`idee`, Defekt, ungeprüft).
- **Testzahlen (gemessen):** `dotnet test Pugling.sln -c Release` 3329/3329, `exit=0`; Vitest 1806/1806 (164 Dateien);
  `tsc -b` grün; E2E voll 223 passed; Fenster-Probe alt 3 failed / neu 4 ok.
- **Fund-Zähler:** Sprint 1: 1 (M5), Sprint 2: 0. Ohne Zählung: neun 🟢 aus zwei Reviews, die Ratsche (außerhalb des Diffs).
- **Migrationen:** keine.
- **Für den Merge:** `EndpointCoverageGuard.FullRunTouchedActions` steht in diesem Branch auf 360 (Spur i hat sie bewusst
  nicht nachgezogen) – nach dem Merge aller Spuren einmal voll messen und auf den gemessenen Wert setzen. Der Worktree hat
  ein eigenes `frontend/node_modules` (`npm ci`) statt der Junction; der Haupt-Checkout braucht weiter `npm install` für
  `katex`.
- **Offene Fragen an den Vater:** (1) Darf B-1454 als `Aufräumen` laufen, und falls ja: Schalter entfernen oder Options-Typ?
  (2) Retro-Vorschläge L1 (Rücklesetest je Transaktion, evtl. als Tor), L2 (Merge liest `exit=` statt „Passed!“), L3
  (verschiebbare Backend-Uhr für E2E) – landen oder verwerfen.
