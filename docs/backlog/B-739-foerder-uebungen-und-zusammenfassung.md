---
tags: [typ/story, status/abgenommen, bereich/ki-agent, bereich/training, rolle/creator, rolle/supervisor]
aliases: [Förder-Übungen, KI-Creator nachts, Zusammenfassung der Tagesauswertung, Etappe E5]
status: abgenommen
prio: P2
art: Wunsch
groesse: M
wo: beides
migration: ja
vertragsbruch: nein
quelle: B-644
grund: ""
ersetzt_durch: []
---

# B-739 · Der KI-Creator baut nachts Förder-Übungen und schreibt eine kurze Zusammenfassung (B-644, Etappe E5)

Zehnte Teilstory aus der Teilung von [B-644](B-644-tagesplaner-statt-fester-lauf.md). Das Sprachmodell kommt nur **außerhalb** der Entscheidung
dazu: Der KI-Creator (Konsolen-Agent) baut zu den schwachen Wörtern eines Kindes Förder-Übungen und schreibt auf Wunsch eine kurze
Zusammenfassung der Tagesauswertung in Sätzen. Pflicht wird eine Förder-Übung erst, wenn ein Mensch sie in einen Plan übernimmt.

**Stand:** Eintrittsbedingung `gegrillt` aus B-644 geerbt. Entscheidung 10 stammt vom Vater, 21 und 25 sind stellvertretend und unbestätigt.

## User Story

Als *Vater* möchte ich, dass zu den Wörtern, an denen mein Kind hängt, nachts passende Übungen entstehen und die Tagesauswertung in zwei Sätzen
erzählt wird, damit ich nicht jede Übung selbst baue. Als *Vater* möchte ich dabei die Kontrolle behalten: Nichts, was ein Modell gebaut hat,
wird ohne mich Pflicht.

## Ist-Stand am Code

Gemessen am 2026-11-20 auf `main`. Pfade relativ zu `backend/`.

- **Der Agent kann Übungen aus schwachen Wörtern schon:** `--use-weak` (`Pugling.Agent.Creator/AgentCommands.cs:509`, `:575`;
  `GenerationRequest.cs:36`) nimmt die schwach beherrschten Wörter eines Kindes als Wortschatz (`--child` verpflichtend, Meldung `:511`);
  Hilfetext `:935`. Ein eigener Betriebsmodus „weakness" (`--mode weakness`) ist **nicht gefunden** (Suche nach `weakness` in
  `Pugling.Agent.Creator/*.cs` ohne Treffer).
- **Der Agent läuft außerhalb der API** als Konsolen-App mit dem Konto des Vaters (`AgentCommands.cs:268`) und legt Pläne **inaktiv** an
  (`PlanPlanner.cs:101`); die Freigabe liegt beim Vater (B-681 Entscheidungen 2 und 10).
- **Einen Zeitplan („nachts") gibt es nicht** im Repo: Der Agent wird von Hand gestartet; ein Scheduler im Backend existiert nicht (siehe
  [B-734](B-734-planer-kern-und-schattenmodus.md)), und der Agent ist bewusst kein Teil der API.
- **Eine Ablage für die Zusammenfassung gibt es nicht;** [B-733](B-733-tagesauswertung-und-leistungsprofil.md) legt `DailyEvaluation` an, ohne
  Textfeld.
- **Rückmeldungen im Creator:** B-630 (Rückmeldung zur Karte) und `ExerciseFeedback` existieren (`Models/FeedbackEntities.cs`); sie sind keine
  Eingabe dieses Agentenlaufs.
- **Kein Zugriff auf Plan-Steuerung:** Der Agent entscheidet keine Pflicht; nach Rahmen A bleibt er das Werkzeug für Inhalte
  (B-644 Entscheidung 21).

## Entscheidungen (geerbt)

1. **Ein Sprachmodell kommt nur außerhalb der Entscheidung dazu: Der KI-Creator baut nachts Förder-Übungen zu den schwachen Wörtern, und auf Wunsch
   entsteht eine kurze Zusammenfassung der Tagesauswertung in Sätzen** (B-644 Entscheidung 10, Vater).
2. **Modellerzeugter Inhalt wird erst durch einen Menschen Pflicht** (Entscheidung 25, Rahmen G, stellvertretend, unbestätigt): Förder-Übungen
   entstehen als Katalog-Übung ohne Planverweis; Pflicht werden sie erst, wenn ein Mensch sie in einen Plan übernimmt (`assign`, Positionsformular,
   Einschalten der Stufung). Der Planer wählt nur aus Positionen des aktiven Plans und legt aus Modellinhalt keine Position selbst an.
3. **Der Agent entscheidet keine Pflicht** (Entscheidung 21, Rahmen A); er bleibt ein Werkzeug außerhalb der API mit dem Konto des Vaters
   (B-681 Entscheidung 2).
4. **Fällt das Sprachmodell aus, entsteht der Tagesplan trotzdem** (B-644 Kriterium 14): Der Planer hat keine Abhängigkeit auf diesen Lauf.

### Schätz-Annahmen (stellvertretend, unbestätigt)

1. **„Nachts" heißt: der Betreiber startet den Agenten per Windows-Aufgabenplanung** (`--mode weakness` neu, je Kind); kein Scheduler im Backend,
   keine Abhängigkeit des Planers. Begründung: der Agent ist bewusst kein Teil der API. Verworfen: ein Hintergrunddienst im Backend, der das Modell
   ruft (verletzte Entscheidung 21).
2. **Die Zusammenfassung liegt als Textfeld an `DailyEvaluation`** (`Summary`, nullable) und wird über `PUT supervisor/children/{childId}/evaluations/{day}/summary`
   geschrieben (Supervisor-Claim, Eigentum). Begründung: Der Agent läuft mit dem Konto des Vaters; die Auswertung bleibt die eine Quelle. Kosten: eine
   Spalte und ein Endpunkt, Migration.
3. **Förder-Übungen tragen eine Herkunftsmarke** (Tag oder Titelpräfix), damit der Vater sie im Katalog findet; sie sind **normale** Katalog-Übungen
   ohne Planverweis, ein Veröffentlichen-Flag gibt es im Modell nicht und dieser Zuschnitt führt keines ein.
4. **Die Förder-Übung entsteht nur aus schwachen Wörtern des Kindes unter der Schwelle `ItemProgress.WeakBelowPercent`** und nur, wenn heute noch keine
   Förder-Übung zu diesen Wörtern vorliegt (Idempotenz je Kind und Tag).

## Akzeptanzkriterien

1. `--mode weakness --child <id>` erzeugt aus den schwach beherrschten Wörtern des Kindes eine Übung im Katalog und legt **keine** Position und keinen
   Plan an. *Rot, wenn* der Lauf eine Position anlegt oder eine Übung dem Kind zuweist.
2. Ein zweiter Lauf am selben Tag erzeugt zu denselben Wörtern keine zweite Übung. *Rot, wenn* sich die Übungen verdoppeln.
3. Ohne schwache Wörter erzeugt der Lauf nichts und meldet das. *Rot, wenn* eine leere Übung entsteht (`EmptyExerciseGuardTests`).
4. Die Zusammenfassung wird über den Endpunkt gespeichert und im Vater-Web an der Tagesauswertung gezeigt; die Sohn-App zeigt sie nicht. *Rot, wenn* ein
   Student-Endpunkt den Text liefert.
5. Fällt der Chat-Client aus (`FakeChatClient` wirft), entsteht der Tagesplan trotzdem und der Agentenlauf endet mit einer Fehlermeldung, ohne Teilstand.
   *Rot, wenn* der Planer-Dienst eine Abhängigkeit auf den Agenten oder einen Chat-Client erhält.
6. Der Planer wählt keine Förder-Übung ohne Position: ein Plan nimmt eine Übung nur auf, wenn ein Mensch sie zugewiesen hat. *Rot, wenn* der Planer eine
   Übung ohne Planposition in einen Tagesplan legt.
7. `PUT …/summary` verlangt Supervisor-Claim und Eigentum: ein Konto nur mit Creator-Profil `403`, ein fremder Vater `404`. *Rot, wenn* ein Gate fehlt.
8. Die Migration lässt `DailyEvaluation` mit allen Zeilen bestehen (`Summary` leer). *Rot, wenn* die Migration fehlt.

## Schätzung

**Größe: M** — Anker: wie der Batch-Pfad im `MediaSelector`: ein neuer Betriebsmodus im vorhandenen Agenten (Pipeline und `--use-weak` stehen), ein
Endpunkt, eine Spalte. Das Frontend ist ein Textblock in einer bestehenden Ansicht.

- **`migration: ja`** — `DailyEvaluation.Summary` (nullable Text). An die Kette hängen.
- **`vertragsbruch: nein`** — ein neuer Endpunkt, das Antwort-DTO der Auswertung bekommt ein optionales Feld (additiv).
- **`wo: beides`** — Backend zuerst: der Agent liegt in `Pugling.Agent.Creator` (eines der fünf Backend-Projekte); die Anzeige der Zusammenfassung ist ein Textblock
  in der Vater-Ansicht aus B-733 und wird dort mit gebaut (im Verlauf benennen).

### Risiken

- **Modellqualität:** C# prüft die Lösbarkeit (B-460), nicht die Didaktik; die Qualität hängt am lokalen Modell (Ollama). Darum Rahmen G: Pflicht erst nach
  einem Menschen.
- **Lauf von Hand, nicht Teil des Servers:** Der Agent braucht ein laufendes Backend und das Konto des Vaters (PIN in der Agenten-Konfiguration,
  B-681 Entscheidung 2).
- **Idempotenz:** Ohne Marke und Prüfung entstehen jede Nacht neue Förder-Übungen derselben Wörter.
- **Zusammenfassung ohne Faktenprüfung:** Der Text ist Prosa über Zahlen; er darf die Zahlen nicht ersetzen (Anzeige neben, nicht statt).
- **Fremde Sohn-Dateien:** Diese Story fasst `frontend/src/sohn/*` nicht an.

### Angriffsplan

1. Betriebsmodus `weakness` im Agenten (Wörter holen, Übung bauen, ohne Zuweisung), Marke und Idempotenz.
2. Migration und Endpunkt für die Zusammenfassung; Agentenschritt „Satz schreiben".
3. Anzeige im Vater-Web (Textblock an der Tagesauswertung).
4. Skill `ki-creator` um den Modus ergänzen (Dokumentation).

### Testweg

- `CreatorAgentTests` (vorhandene Klasse, `FakeChatClient`): neuer Modus `weakness`, keine Position, Idempotenz, leere Wortliste, Ausfall des Clients. Rote
  Probe je AK: die Positionserzeugung im Modus einhängen lässt AK 1 fallen; die Marken-Prüfung entfernen AK 2.
- `TagesplanerTests` aus [B-734](B-734-planer-kern-und-schattenmodus.md) erhalten einen Fall „Modell aus": Planer ohne Chat-Client (AK 5).
- `ZusammenfassungTests` (Integration: Endpunkt, Gates, Sohn sieht nichts), Migration `ZusammenfassungMigrationTests` nach `ActivatedAtMigrationTests`.
- Frontend: Vitest für den Textblock; E2E-Regression `frontend/e2e/auswertung-verlauf.spec.ts` um die Zusammenfassung erweitert.
- Vor der Abnahme: `pugling-reviewer`; ein Rollengang als Vater (Zusammenfassung sehen) und der Agentenlauf einmal gegen die Wegwerf-DB (`/smoke-test`-Weg),
  nie gegen `pugling.db`.

## Reihenfolge und Abhängigkeiten

Nach [B-733](B-733-tagesauswertung-und-leistungsprofil.md) (Auswertung als Träger der Zusammenfassung) und [B-737](B-737-reset-zum-stichtag.md) (scharfer
Planer); die Förder-Übungen selbst setzen nur den Katalog und das Profil voraus und könnten früher laufen. Zuletzt der Kette: ein späterer, weicher Ausbau.

## Verlauf

- **2026-11-20** — angelegt durch Teilung von B-644 (Etappe E5) und `gegrillt` → `geschaetzt` im Vorbereitungslauf (Sonnet): Eintrittsbedingung `gegrillt`
  aus B-644 geerbt. Nachgesehen: `--use-weak` ist gebaut, ein Modus `weakness` und ein Zeitplan fehlen, eine Ablage für die Zusammenfassung fehlt. M, beides,
  Migration, kein Vertragsbruch.
- **2026-12-01/03 (Nachtlauf d, Opus)** — `geschaetzt` → `in-arbeit`, **angehalten am Fünfer-Zähler** (Freigabe 3/11/12), nicht abgenommen.
  - *Tragfähigkeit:* B-644 steht auf `verworfen` nur mit `grund: geteilt`; B-739 erbt die Entscheidungen mit Nummer. Entscheidungen 21 und 25
    (führend B-681 Entsch. 7 und 10) hat der Vater am 2026-12-01 bestätigt (Commit `00411c0d`) – kein Halt nach Freigabe 8.
  - *Gebaut:* `create --mode weakness --child <id>` (`WeaknessRun.cs`): eine Katalog-Übung aus den schwachen Wörtern, Tag „Förderung JJJJ-MM-TT“
    als Marke und Idempotenzschlüssel je Kind und Tag, keine Position, Strict erzwungen; Exit 3 ohne schwache Wörter oder bei schon
    vorhandener Übung. Verb `summary --child <id> [--day]` (`DaySummaryWriter.cs`): Modell schreibt nur Sätze, C# prüft ≤ 3 Sätze, ≤ 400 Zeichen,
    nur Zahlen der Auswertung, eine Reparatur-Runde. API: `PUT supervisor/children/{id}/evaluations/{day}/summary` (409 `day_not_evaluated`,
    400 für leer/> 1000 Zeichen), `DailyEvaluationResponse.Summary` (additiv). Vater-Web: Zeile unter den Fachzeilen des Tages, als
    KI-Text gekennzeichnet. Skill `ki-creator`, Agent-README und -CLAUDE.md nachgezogen.
  - *Abweichung von Schätz-Annahme 2 (technisch, eigene Entscheidung):* keine Spalte an `DailyEvaluation`, sondern Tabelle `DailySummary`
    (Kind + Tag, unique) – ein Tag hat mehrere Fachzeilen, und ein wiedereröffneter Tag (B-1028) löscht und schreibt seine Zeilen neu.
    Kosten: der Text übersteht einen Nachtrag und kann dann veralten (B-1432). Schätz-Annahme 4 als „eine Förder-Übung je Kind und Tag“
    umgesetzt (strenger als „zu denselben Wörtern“).
  - *Migration:* `20261201221254_Tageszusammenfassung` (neue Tabelle `DailySummaries`, nichts an bestehenden Tabellen). **Nicht** an einer
    Kopie der echten DB geprobt – der Lauf endete vorher. `ZusammenfassungMigrationTests` fährt sie gegen eine Wegwerf-DB (zurück auf
    `HausaufgabenImport`, wieder vor); Spur a legt parallel eine Migration an, die Reihenfolge ordnet der Merge (`Before`-Konstante prüfen).
  - *Tests:* `ZusammenfassungTests` (6 Endpunkt- + 4 Agentenfälle), `ZusammenfassungMigrationTests`, `FoerderAgentTests` (9 Fälle),
    `TagesplanerTests.Planer_nimmt_keine_Foerder_Uebung_ohne_Position_und_braucht_kein_Modell`, Vitest `tagesZusammenfassung`, E2E-Fall in
    `frontend/e2e/auswertung-verlauf.spec.ts` (**nicht gelaufen**). Rote Proben: 17 Mutanten vorbereitet, **nicht gefahren** (Lauf-Ende).
  - *Zähler (streng nach Freigabe 11/12):* 1 `ProblemTextGuardTests` (neuer 409-Code ohne Ausnahme-Zeile, behoben), 2 `Tage_Entstehen_Nur_Im_Lerntag`
    (`{day:yyyy-MM-dd}` in der Meldung, behoben mit `{day:O}`), 3 `OwnershipMatrixTests` (erste `DateOnly`-Route, Matrix setzte „1“ und nahm
    `DateOnly` als Rumpf; behoben in der Matrix), 4 `EndpointCoverageGuard` 349→350 (nicht im Brief vorhergesagt, darum gezählt), 5 Reviewer 🟡
    Fensterprüfung → B-1430, 6 Reviewer 🟡 Datum im Zahlencheck → B-1431. **6 > 5: Lauf beendet**, 5 und 6 nicht behoben.
  - *Offen bis zur Abnahme:* B-1430, B-1431 beheben; Mutanten (`mutants.jsonl` im Lauf-Scratchpad, Liste im Protokoll); E2E; Migrationsprobe an
    einer Kopie; Rollengang Vater; `frontend-reviewer`.
- **2026-12-02 (Nachtlauf d, Sprint 2, Opus)** — `in-arbeit` → `abgenommen`.
  - *Nachgeholt:* B-1430/B-1431 behoben, B-1432 gebaut (eigene Stories). Migration `20261201221254_Tageszusammenfassung` an einer **Kopie der
    echten DB** eingespielt (`kopie-server.sh`, :5214): Kette `… → HausaufgabenImport → Tageszusammenfassung`, `DailySummaries` leer, Bestand
    unberührt.
  - *Rollengang (Kopie :5214, Browser-Pane, Frontend des Worktrees auf :5198):* echter Agentenlauf `summary --child 4 --day 2026-11-30` mit
    `gemma4:e2b` (nur per Umgebung überschrieben) → Exit 0, Text gespeichert, nur Zahlen der Auswertung („61 … richtig, 27 falsch“). Als Vater
    (Konto 1) im Kind-Hub → Auswertung: Satz steht unter den Fachzeilen des 30.11., als KI-Text gekennzeichnet. Sohn (Kind 4): Kurve und
    Heute-Ansicht ohne den Text; `GET`/`PUT` auf die Vater-Routen `403`.
  - *Förder-Übung im echten Lauf **nicht** belegt:* `create --mode weakness --child 4 --profile 1` gegen die Kopie mit `gemma4:e2b` (leeres JSON),
    `qwen3.5:latest` (kein verwertbarer JSON-Entwurf) und `glm-4.7-flash` (Ollama `500`) – jeweils Exit 1, kein Tag, keine Übung (geprüft in
    der Kopie). Das konfigurierte `qwen2.5:14b-instruct` ist nicht installiert → Frage an den Vater. Beleg bleibt `FoerderAgentTests`
    (Fake-Modell). Ohne `--profile` endet der Lauf für Kind 4 vorbestehend mit „kein Profil auf der Reihe eines Lehrbuchs“ (in B-1433 vermerkt).
  - *Rote Proben (`mutant-probe.py`, Debug, Filter `ZusammenfassungTests|FoerderAgentTests`):*

    | Mutante | Stelle | erwartet | gemessen |
    |---|---|---|---|
    | M1 Tag nicht setzen | `WeaknessRun.cs` (TagExercises) | rot | rot |
    | M2 Idempotenz aus (`> 12345`) | `WeaknessRun.cs` | rot | rot |
    | M3 ohne schwache Wörter weiter (`== 12345`) | `WeaknessRun.cs` | rot | rot |
    | M4 Tag vor dem Entwurf | `WeaknessRun.cs` | rot | rot |
    | M5 `--words` nicht abgelehnt | `AgentCommands.cs` | rot | erst **grün** (Test nahm jede Bedienfehler-Meldung), nach Testfix rot |
    | M6 nie anhängen (`>= 0`) | `DailySummaryService.AttachAsync` | rot | rot |
    | M7 Live-Schutz weg | `DailySummaryService.AttachAsync` | grün (Absichtserklärung: heute trägt nie einen Text) | grün |
    | M8 Heute-Prüfung weg | `DailySummaryService.SetAsync` | grün (Absichtserklärung: heute hat keine gespeicherte Zeile) | grün |
    | M9 Zeilen-Prüfung weg | `DailySummaryService.SetAsync` | rot | rot |
    | M10 Upsert fügt immer ein | `DailySummaryService` | rot | rot |
    | M11 Längengrenze 5000 | `ChildEvaluationsController` | rot | rot |
    | M12 Liste ohne Anhängen | `ChildEvaluationsController` | rot | rot |
    | M17 `[Authorize]` ohne Rolle | `ChildEvaluationsController` | rot | rot |
    | M13 Zahlencheck aus | `DaySummaryWriter.Validate` | rot | rot |
    | M14 Satzgrenze aus (`> 12345`) | `DaySummaryWriter.Validate` | rot | rot |
    | M15 Lückentag fragt das Modell | `DaySummaryWriter.RunAsync` | rot | rot |
    | M16 Trockenlauf schreibt | `DaySummaryWriter.RunAsync` | rot | rot |
    | F1 Live-Filter weg | `VaterAuswertung.tsx` (Vitest) | rot | rot |
    | E1 Zeile nicht rendern | `VaterAuswertung.tsx` (Playwright) | rot | rot |

    Erste Runde (`37792839`): neun Mutanten mit `if (false)` kompilierten nicht (CS0162) → mit unmöglichen Bedingungen nachgemessen
    (`d99539c8`), alle wie erwartet. Grundlinie nach jedem Zurückspielen grün.
  - *E2E:* `frontend/e2e/auswertung-verlauf.spec.ts` (Ports 5215/5176, eigene Temp-DB) **2 passed**; erster Lauf rot, weil der Aufbau „gestern“
    nur mit einer Lernkarte (ohne Urteil) anlegte → nachgetragener Test (gewertete Antwort).
  - *Reviews:* `pugling-reviewer` (Sprint 1, Re-Review über die Fixes, Schluss-Review), `frontend-reviewer`; Funde in der Sitzung gezählt.
  - *Suite:* .NET Release ganze Solution **3076/3076, Exit 0**, Vitest 1628/1628, `tsc -b` sauber.
- **2026-12-02** — Merge (Orchestrierung, `merge-1203`): Migration hinter Spur a (`Anker`, `NotenstufeNebenlaeufigkeit`) neu erzeugt als `20261202094305_Tageszusammenfassung`; `Up`/`Down` unverändert, `ZusammenfassungMigrationTests` auf die neue Vorgängerin umgestellt.
- **2026-12-02** — Merge-Review Fund 3 behoben: `DaySummaryWriter.StaleDaysAsync` las `…/evaluations` ohne `take` und bekam nur
  die ersten 100 Zeilen (`PagingExtensions.DefaultTake`); bei vier und mehr Fächern fiel ein veralteter Tag hinter die Grenze und
  wurde nie neu geschrieben. Jetzt blättert er über `skip`/`take` bis `X-Total-Count` (Client `SupervisorApi.ListEvaluationsPageAsync`,
  vorhandener Endpunkt, kein Serverumbau). Test `ZusammenfassungTests.Veraltete_Tage_werden_auch_hinter_der_ersten_Seite_gefunden`
  (fünf Fächer × 27 Tage = 135 Zeilen, veralteter Tag ganz hinten). Rote Proben: alter Aufruf ohne `take`: erwartet rot, gemessen
  rot (erwartet `[03.11.2026]`, gemessen `[]`); Schleife nach der ersten Seite abgebrochen: erwartet rot, gemessen rot (dito).
