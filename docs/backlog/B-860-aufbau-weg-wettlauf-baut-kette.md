---
tags: [typ/story, status/abgenommen, bereich/katalog, rolle/creator]
aliases: [Aufbau-Weg Wettlauf]
status: abgenommen
nachgeschaut: "2026-12-03"
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: "Nachschau von B-700 im Nachtlauf 2026-11-23-c (docs/pm-sitzung-2026-11-23-c.md, pugling-reviewer 🟢)"
grund: ""
ersetzt_durch: []
entgangen_bei: [B-700]
wartet_auf: ""
---

# B-860 · Zwei gleichzeitige Bearbeitungen bauen am Aufbau-Weg eine Kette oder einen Kreis

## User Story

Als **Creator** möchte ich, dass der Aufbau-Weg einer Übung auch dann genau eine Ebene tief bleibt, wenn zwei
Bearbeitungen gleichzeitig ankommen (zweiter Tab, Vater und Mutter am selben Buch), damit die Position, die den Weg
spielt, nie auf eine Kette oder einen Kreis trifft.

## Ist-Stand am Code

- Die Ein-Ebenen-Regel prüft `BuildPathProblemAsync` (`backend/Pugling.Api/Controllers/Creator/ExerciseControllerBase.cs:296-315`)
  **vor** dem Schreiben, mit zwei Lesezugriffen: Hat das Ziel selbst ein Ziel (`:310`)? Zeigt schon jemand auf mich (`:312`)?
- Geschrieben wird erst viel später: `Create` setzt `BuildTargetExerciseId` in `:488` und speichert in `:496`, `Update` in
  `:585`/`:589`. Dazwischen liegen mehrere `await`s (Config-Prüfung, Größe, Konflikt, `NormalizeConfigAsync`).
- Die Datenbank hält die Regel nicht: der Fremdschlüssel (`Data/PuglingDbContext.cs:599-603`, `NoAction`) sichert nur,
  dass das Ziel existiert. Es gibt keinen weiteren Schreiber von `BuildTargetExerciseId` (`grep` über `backend/Pugling.Api`).
- **Nachgestellt (2026-12-03, Nachtlauf l):** `AufbauStufeWettlaufTests` schickt je Runde zwei PUTs per `Task.WhenAll`.
  Kette `X→T` + `T→Y`: in **20 von 20** Runden landen beide (`TwoLevelLinks` = 20, erwartet 0). Kreis `A→B` + `B→A`:
  **40** Zweistufen-Verweise in 20 Runden (beide Seiten jeder Runde). Kein 500 – beide Antworten `200`.

## Die echte Lücke

Prüfen und Schreiben sind nicht atomar. Jede der beiden Bearbeitungen ist für sich gültig, nur ihre Summe nicht, und
keine sieht die andere, weil beide vor dem Speichern prüfen.

## Offene Punkte

- ~~Wo wird die Regel atomar gemacht – in der Datenbank (Trigger) oder im Schreibpfad?~~ → Entscheidung 1.
- ~~Was bekommt der Verlierer zu hören?~~ → Entscheidung 2.
- ~~Welche Schreiber brauchen den Schutz?~~ → Entscheidung 3.

## Entscheidungen

1. **Prüfen und Schreiben in einer `BEGIN IMMEDIATE`-Transaktion**, nicht als SQLite-Trigger. EF öffnet auf SQLite mit
   `BeginTransactionAsync` eine sofortige Transaktion: sie nimmt die Schreibsperre schon beim Beginn, die zweite
   Bearbeitung wartet am Beginn und prüft danach gegen den gespeicherten Stand der ersten. Begründung: Ein Trigger wäre
   der erste im Repo, bräuchte eine Migration an der echten DB und eine Übersetzung einer `SqliteException` in einen
   Code; der Schreibpfad ist der einzige Schreiber (Ist-Stand). **Kosten:** Ein künftiger zweiter Schreiber muss die
   Sperre selbst nehmen – die DB hält die Regel weiterhin nicht. Während der Sperre wartet jeder andere Schreiber der
   DB (Millisekunden; nur Bearbeitungen mit Ziel nehmen sie, siehe 3).
2. **Der Verlierer bekommt dieselbe Antwort wie bei nacheinander geschickten Bearbeitungen:** `400 validation_error`
   mit dem Satz aus `BuildPathProblemAsync`. Kein neuer Code: aus Sicht des Creators ist es derselbe Fehler, nur später
   gesehen. **Kosten:** keine Unterscheidung „hätte eben noch gepasst“ – für eine Familie unnötig.
3. **Die Sperre nimmt nur ein Schreiben, das ein Ziel setzt** (`Create` und `Update` mit `buildTargetExerciseId`).
   Begründung: Eine Kette oder ein Kreis braucht zwei Verweise, also zwei setzende Schreiben; beide nehmen die Sperre.
   Ein PUT ohne Ziel kann die Regel nicht brechen. **Kosten:** eine Bedingung mehr im Code, die die Mutantenprobe
   eigens belegen muss.

## Akzeptanzkriterien

1. Zwei gleichzeitige `PUT X {T}` und `PUT T {Y}`: genau eine landet, die andere antwortet `400 validation_error`;
   gespeichert ist keine Kette (20 Runden).
2. Zwei gleichzeitige `PUT A {B}` und `PUT B {A}`: kein Kreis gespeichert, der Verlierer antwortet `400 validation_error`.
3. Ein gleichzeitiges `POST X {T}` und `PUT T {Y}`: ebenso keine Kette.
4. Bestehende Fälle von B-700 (`AufbauStufeKatalogTests`) bleiben grün.

## Schätzung

- **Größe S** (Anker B-01): ein Schreibpfad, zwei Stellen, ein Testfile. `migration: nein`, `vertragsbruch: nein`.
- **Risiken:** Sperr-Verklemmung in SQLite (rollback journal) – die sofortige Transaktion hält keinen SHARED-Lock
  wartend fest, darum keine. Frühe `return`s zwischen Prüfung und Speichern verwerfen die Transaktion (`await using`).
  `NormalizeConfigAsync` schreibt evtl. Store-Einträge in derselben Transaktion – sie landen mit dem Commit, wie bisher
  mit dem `SaveChanges`.
- **Angriffsplan:** roter Test (gemessen, s. o.) → Transaktion um Prüfung und Speichern in `Create` und `Update` → Test
  grün → Mutanten: Transaktion weg; Bedingung „nur mit Ziel“ verkehrt.
- **Testweg:** `AufbauStufeWettlaufTests` (Integration, echter SQLite-Pfad), dazu die volle Suite.

## Verlauf

- **2026-11-23** — angelegt aus der Nachschau von B-700 (Nachtlauf 2026-11-23-c).
- **2026-12-03** — Nachtlauf l ([Protokoll](../pm-sitzung-2026-12-04-l.md)): am Code nachgestellt, rote Probe
  `AufbauStufeWettlaufTests` erwartet 0 Zweistufen-Verweise, gemessen **20** (Kette) und **40** (Kreis). Ausformuliert,
  autonom gegrillt (Freigabe 1, `art: Defekt`), geschätzt.
- **2026-12-03** — `in-arbeit`, gebaut: `BuildPathLockAsync` (`ExerciseControllerBase.cs:297-298`) öffnet vor der Prüfung
  eine Transaktion, nur wenn das Schreiben ein Ziel setzt; Commit direkt nach dem Speichern in `Create` (`:517`) und
  `Update` (`:608`). Grün: `AufbauStufe*` 72/72 (Debug) vor dem Zusatztest.
  - AK 1, Kette PUT/PUT → `AufbauStufeWettlaufTests.cs:47`, Mutante M4 (Update ohne Sperre) → rot; M1 (Bedingung verkehrt) → rot.
  - AK 2, Kreis → `AufbauStufeWettlaufTests.cs:127`, M4 → rot, M1 → rot.
  - AK 3, Kette POST/PUT → `AufbauStufeWettlaufTests.cs:73`, M2 (Create ohne Sperre) → rot.
  - Entscheidung 1, Teil „Commit“: Create → M3 (ohne Commit) → rot (Bestandstests von B-700 lesen die Vorstufe zurück);
    Update → M5 (ohne Commit) war **grün** – kein Test las einen PUT mit Ziel zurück. Eigener Fund, behoben mit
    `AufbauStufeWettlaufTests.cs:99` `Bearbeitung_Mit_Ziel_Bleibt_Gespeichert`, danach M5 → rot (Zähler Sprint 1: 1).
  - Entscheidung 2 (Verlierer `400 validation_error`) → `AssertLosersAsync` in allen drei Wettlauf-Fällen.
  - Entscheidung 3 (Sperre nur mit Ziel): die Richtung „immer sperren“ ist nicht beobachtbar (nur langsamer) und darum
    ungemessen; die Gegenrichtung „mit Ziel nie sperren“ ist M1 → rot.
  - AK 4 → `AufbauStufe*`-Bestand grün in jeder Grundlinie der Probe.

  Mutantenprobe (`.claude/scripts/mutant-probe.py`, Debug, Filter `AufbauStufe`):

  | Mutante | Stelle | erwartet | gemessen |
  |---|---|---|---|
  | M1 Bedingung verkehrt | `ExerciseControllerBase.cs:298` | rot | rot |
  | M2 Create ohne Sperre | `ExerciseControllerBase.cs:476` | rot | rot |
  | M3 Create ohne Commit | `ExerciseControllerBase.cs:517` | rot | rot |
  | M4 Update ohne Sperre | `ExerciseControllerBase.cs:576` | rot | rot |
  | M5 Update ohne Commit | `ExerciseControllerBase.cs:608` | rot | grün → nach dem Zusatztest rot |

- **2026-12-03** — `pugling-reviewer`: keine 🔴/🟡, vier 🟢 (ohne Zählung). Behoben: Kommentar „both wait for each other“
  → „the lock puts them one after the other“; je Runde `Assert.Single` statt `Assert.Contains` (AK 1 „genau eine“). Nicht
  behoben, bewusst: (1) die Sperre engen auf die Zeit nach Config-/Größen-/Konfliktprüfung – das ordnete die
  Prüfreihenfolge um und spart Millisekunden; (4) „immer sperren“ ist nicht beobachtbar (siehe Entscheidung 3).
  Nachbar-Wettlauf `DELETE` gegen `POST` als [B-1530](B-1530-ziel-loeschen-gegen-vorstufe-anlegen.md) abgelegt. Die
  Mutantenzeilen bleiben gültig: nach der Probe änderten sich nur ein Kommentar und verschärfte Zusicherungen.
- **2026-12-03** — Rollengang Creator an der Kopie der echten DB (`kopie-server.sh`, Port 5204, Release-Build dieses
  Worktrees, keine Migration ausstehend): als Papa (Adult 1) eigene Reihe „Rollengang B-860“, je Runde zwei Bearbeitungen
  gleichzeitig aus zwei Threads (zwei Tabs). 10 Runden Kette: je `200` + `400` mit „This exercise has prerequisites of its
  own …“ bzw. „The target exercise is itself a prerequisite …“, gespeichert **0/10** Ketten; 10 Runden Kreis: je ein
  `200` + ein `400`, gespeichert **0/10** Kreise. Skript im Lauf-Ordner (`rollengang860.py`). Vater und Sohn: kein Pfad
  ihrer Ebene im Diff; Zeugen sind die volle Suite und die E2E-Suite.
- **2026-12-03** — **abgenommen.** Volle Suite `dotnet test Pugling.sln -c Release`: 3329/3329, `exit=0` (vorher
  `exit=1` allein durch die Ratsche `EndpointCoverageGuard` 360 statt 357 – Stand von HEAD, eigener Commit `c162cb96`).
  `dotnet format --verify-no-changes` auf den drei Dateien sauber. Commit `161a3304`. Review und Rollengang siehe oben;
  Fund-Zähler Sprint 1: **1** (M5, fehlender Rücklesetest).
- **2026-12-03** — nachgeschaut (Retro Sprint 2, Nachtlauf l, Diff `161a3304` frisch gelesen). Prüfpunkte: Reihenfolge der
  Prüfungen vorher/nachher – der Diff fügt nur Zeilen ein, keine Prüfung wandert (`git show 161a3304`); die Sperre beginnt
  nach Interessen-/Grammatik-Prüfung und vor `BuildPathProblemAsync`, der Commit sitzt direkt nach dem Haupt-`SaveChanges`
  und vor Besitzer-Grant bzw. `AfterSaveAsync` (wie vorher je eigener Speichervorgang). Kein Befund.
