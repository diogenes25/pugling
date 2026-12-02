---
tags: [typ/protokoll, bereich/pm, bereich/ki-agent]
---

# PM-Sitzung: Nachtlauf d 2026-12-03 (KI-Creator: Förder-Übungen und Zusammenfassung)

**Datum:** 2026-12-01 (Uhr des Rechners; Lauf „2026-12-03-d“)  ·  **Moderation:** PM (Nachtlauf, unbeaufsichtigt, Spur d von vier)
**Teilnehmer:** Creator (KI-Creator) · Vater (Supervisor) · Entwickler
**Auftrag:** [nachtlauf.md](nachtlauf.md#der-auftragstext), Freigaben 1–12, Spur d: Sprint 1 = B-739, danach Schluss. Worktree
`.claude/worktrees/nachtlauf-2026-12-03-d-9eb320`, Branch `claude/nachtlauf-2026-12-03-d-9eb320`, Basis per Fast-Forward `main` `46ae88ad`
(der Branch trug `7f15f72a`, Freigabe 12 und die Bestätigung von B-681 lagen erst auf `main`). Nichts gepusht, nichts nach `main`.

## Runde 1 — Tragfähigkeit von B-739

- B-644 steht auf `verworfen`, aber mit `grund: geteilt` und `ersetzt_durch` inklusive B-739: kein Verwerfen der Sache, sondern die Teilung
  in E0–E5. B-739 trägt die geerbten Entscheidungen 10, 21, 25 und Kriterium 14 wörtlich.
- 21 und 25 waren „stellvertretend, unbestätigt“; führend ist B-681 (Entsch. 7 und 10), und dort hat der Vater am 2026-12-01 bestätigt
  (`00411c0d`). Damit trägt `## Entscheidungen` den Bau – **kein Halt nach Freigabe 8**.
- Die Schätz-Annahmen 1–4 sind technisch; Annahme 2 (Spalte an `DailyEvaluation`) habe ich durch eine eigene Tabelle ersetzt (Begründung
  in der Story). Keine Produktfrage offen.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Vater findet morgens im Katalog eine Förder-Übung zu den Wörtern, an denen sein Kind hängt (Pflicht erst, wenn er sie
übernimmt), und liest unter den Zahlen des Vortags zwei Sätze dazu – das Kind sieht davon nichts.
**Umfang:** B-739.
**Entwickler-Brief (nachgetragen, nicht vorher geschrieben):** neue FK `DailySummary.ChildId` → Zeile in `SchemaGuardTests` (gesetzt);
eine neue Route → Ratsche `FullRunTouchedActions` +1. Die Ratsche stand **nicht** vorher im Brief und zählt darum nach Freigabe 12.

## Verlauf

- Fast-Forward auf `main` `46ae88ad`; Sibling-Notiz von Spur a gelesen (gleicher Basis-Hinweis).
- Gebaut: API (Tabelle `DailySummaries`, Migration `20261201221254_Tageszusammenfassung`, `DailySummaryService`, `PUT …/evaluations/{day}/summary`,
  `DailyEvaluationResponse.Summary`), Client, Agent (`WeaknessRun`, `DaySummaryWriter`, `create --mode weakness`, `summary`), Vater-Web
  (Zeile unter dem Tag), Doku (Skill `ki-creator`, Agent-README, Agent-CLAUDE.md). Einzelheiten in
  [B-739](backlog/B-739-foerder-uebungen-und-zusammenfassung.md).
- Erste volle Suite (Release): **3069 grün, 3 rot** + Cleanup-Fehler des `EndpointCoverageGuard` (349 → 350). Alle vier aus meinem Diff,
  behoben: `ProblemTextGuardTests` (Ausnahme-Zeile für `day_not_evaluated` – nur der Agent schreibt), `Tage_Entstehen_Nur_Im_Lerntag`
  (`{day:O}` statt `{day:yyyy-MM-dd}`), `OwnershipMatrixTests` (erste `DateOnly`-Route: Datum als Routenwert, `DateOnly` nie Rumpf),
  Ratsche auf 350.
- Frontend: Vertrag neu erzeugt, `tsc -b` sauber, Vitest **1628/1628**.
- `pugling-reviewer` (früh, über den Backend-Diff): bestätigte die drei Tore, dazu 🟡 Fensterprüfung fehlt (→ B-1430), 🟡 Datum im Zahlencheck
  (→ B-1431), 🟢 veraltete Zusammenfassung nach Nachtrag, `int.Parse`-Überlauf, Rechneruhr im Agenten (→ B-1431/B-1432). Gates, Upsert,
  Migration, AK 1–3, 5–8 geprüft und für richtig befunden.
- **Zähler (streng):** 1 ProblemText, 2 Lerntag-Tor, 3 Eigentumsmatrix, 4 Ratsche (nicht vorhergesagt), 5 B-1430, 6 B-1431 → **6 > 5, der Lauf
  endet** (Freigabe 3). B-1430/B-1431 nicht behoben; kein `frontend-reviewer`, keine Mutanten, kein E2E-Lauf, kein Rollengang, keine
  Migrationsprobe an einer DB-Kopie.

## Retrospektive

- **Nachschau:** entfällt als Sprint-Schluss – der Sprint ist nicht abgeschlossen; B-739 bleibt `in-arbeit`.
- **Was den Zähler gesprengt hat:** vier der sechs Funde sind Tore, die ein neues Element *erstmals* trifft (erster 409 nur für den Agenten,
  erste `DateOnly`-Route, Ratsche, Datumsformat in einer Meldung). Drei davon hätte ein vorher geschriebener Entwickler-Brief vorhersagen
  können (Ratsche sicher; 409-Ausnahme und Lerntag-Muster als bekannte Pflichtzeilen).
- **Vorschlag (nicht gelandet, Freigabe 3):** (DB) Vor dem ersten Edit den Entwickler-Brief als Abschnitt ins Protokoll schreiben, mit einer
  Prüfliste „neuer Fehlercode → `GERMAN_PROBLEM_TEXT` oder `ProblemTextGuardTests.Exceptions`; neue Route → Ratsche; neuer Routen-Parametertyp →
  `OwnershipMatrixTests.RouteWerte`; Datum in einer Meldung → `{x:O}`“. Ob die Prüfliste in `pm-loop` gehört, entscheidet der Vater.

## Abschlussbericht

- **B-739:** **angehalten** auf `in-arbeit` (Fünfer-Zähler bei 6, Freigabe 3) – gebaut und grün, nicht abgenommen.
- **Branch:** `claude/nachtlauf-2026-12-03-d-9eb320` (ungepusht, nicht gemergt); letzter Commit: der Commit dieses Protokolls.
- **Tests am Ende:** .NET (Release, ganze Solution) **3072/3072 grün, Exit 0** (Lauf 27 min, parallel zu drei anderen Spuren);
  `dotnet build Pugling.sln -c Release` 0 Warnungen; Vitest **1628/1628**; `tsc -b` sauber. **Nicht gelaufen:** E2E (neuer Fall in
  `auswertung-verlauf.spec.ts`), Mutanten (17 vorbereitet), Rollengang.
- **Migration:** `20261201221254_Tageszusammenfassung` (neue Tabelle `DailySummaries`), **nicht** an einer Kopie der echten DB geprobt.
  Spur a legt parallel eine Migration an; beim Merge die Kette ordnen und `ZusammenfassungMigrationTests.Before` prüfen.
- **Geteilte Ratschen:** `EndpointCoverageGuard.FullRunTouchedActions` 349 → 350 (eine neue Route); `SchemaGuardTests` +1 Zeile
  (`DailySummary.ChildId` Cascade); `ProblemTextGuardTests.Exceptions` +1 (`day_not_evaluated`); `OwnershipMatrixTests` kennt jetzt
  `DateOnly`-Routenwerte.
- **Neue Stories:** B-1430 (Defekt, Fensterprüfung), B-1431 (Defekt, Datum im Zahlencheck + `int.Parse`), B-1432 (Wunsch, veraltete
  Zusammenfassung nach Nachtrag).
- **Fragen an den Vater:** (1) B-1432: veraltete Zusammenfassung ausblenden, kennzeichnen oder beim Nachtrag löschen? (2) Retro-Vorschlag (DB)
  landen? (3) Die Windows-Aufgabenplanung für `create --mode weakness` und `summary` je Kind richtet der Lauf bewusst nicht ein – willst du
  sie, sobald B-739 abgenommen ist?

## Antworten der Orchestrierung (2026-12-02)

Stellvertretend auf Anweisung des Nutzers (Orchestrierung, 2026-12-02): (1) B-1432 **kennzeichnen** („geschrieben vor dem Nachtrag“, Flag vom
Server; Agent-„heute“ in der Zone des Lerntags), (2) Retro-Vorschlag (DB) landet die Orchestrierung nach dem Merge in `pm-loop` – hier
nicht angefasst, (3) Aufgabenplanung gewünscht nach Abnahme und Merge → [B-1433](backlog/B-1433-naechtliche-aufgabenplanung-ki-creator.md)
(`idee`, Befehle je Kind). Auftrag: neuer Sprint, Fünfer-Zähler neu.

## Sprint 2 — Ziel & Umfang

**Sprint-Ziel:** Der Vater liest unter den Zahlen eines Tages nur Sätze, die zu diesen Zahlen passen – oder sieht, dass sie vor einem Nachtrag
geschrieben wurden; der nächtliche Lauf scheitert nicht am Datum. Dazu B-739 bis zur Abnahme nachweisen.
**Umfang:** B-1432, B-1430, B-1431; Nachweise für B-739 (Migrationsprobe an einer DB-Kopie, 17 Mutanten, E2E, Rollengang :5214, Re-Review).

**Entwickler-Brief (vor dem ersten Edit, Freigabe 12):**
- B-1432: `DailyEvaluationResponse` + `SummaryStale` (letzter optionaler Parameter, additiv) → `docs/openapi/v1.json` und `contract.ts`
  neu erzeugen; **keine** neue Route (Ratsche `FullRunTouchedActions` bleibt 350), **keine** Migration (`EvaluatedDay.CreatedAt` und
  `DailySummary.WrittenAt` stehen), kein neuer Fehlercode, keine `SchemaGuardTests`-Zeile. `AgentOptions` + `TimeZone`.
- B-1430: Fensterprüfung in `DailySummaryService.SetAsync`; keine Torzeile.
- B-1431: `DaySummaryWriter.AllowedNumbers`/`Validate`; keine Torzeile.
- Vorhergesagte Pflichtzeilen dieses Sprints: **keine**. Jede rote Wächter-Meldung zählt darum nach Freigabe 11.


## Verlauf Sprint 2

- B-1432 gebaut (Flag `summaryStale` vom Server, Hinweis im Vater-Web, Agent-„heute“ in `Agent:TimeZone`), B-1430 und B-1431 behoben – je mit
  roter Probe vor dem Fix (Zahlen in den Stories). Brief-Vorhersage hielt: keine neue Route, keine Migration, keine Torzeile.
- Mutanten: 26 + 10 Nachmessungen + M24 + E1, alle wie erwartet (Tabelle in B-739); M7/M8 bewusst grün (defensive Zeilen, als
  Absichtserklärung beschriftet).
- Migration `Tageszusammenfassung` an einer Kopie der echten DB eingespielt (:5214), Rollengang Vater im Browser und Sohn per API (B-739).
- Echter Modelllauf: `summary` mit `gemma4:e2b` gelungen; `create --mode weakness` mit allen drei installierten Modellen gescheitert
  (Exit 1, nichts geschrieben) – Beleg beim Fake-Modell.
- **Zähler Sprint 2 (Freigabe 3/11): 4** – (1) `frontend-reviewer` 🟡 Hinweistext behauptete „Zahlen geändert“, (2) Mutante M5 zeigte einen
  zu weiten Bedienfehler-Test, (3) Re-Review 🟡 Nachtlauf schrieb nur gestern, (4) E2E-Aufbau ohne gewertete Antwort. Ohne Zählung: 🔴 des
  Re-Reviews = nicht neu erzeugtes `docs/openapi/v1.json` (generiertes Artefakt, kein Code/Test), 🟢 sr-only-Datum, 🟢 „ohne Gewähr“ in der
  E2E, 🟢 E2E-Kommentar, 🟢 Zeitzonen-Meldung, 🟢 doppelte Meldung in `WeaknessRun`, 🟢 Seitenlimit → B-1434. Zwei Fehlschläge der dritten
  Suite (`ContractDocumentTests`, HttpClient-Timeout unter der Last des 30B-Modells) gezielt nachgemessen: 3/3 grün, keine Codeänderung.

## Retrospektive Sprint 2

- **Nachschau (erste Pflichthandlung):** B-739 nach der Abnahme gegen AK 1–8 gehalten: AK 1–3 (`FoerderAgentTests`, M1–M4), AK 4
  (`Sohn_sieht_die_Zusammenfassung_nicht`, Rollengang, F1/E1), AK 5/6 (`Planer_nimmt_keine_Foerder_Uebung…`, `Modell_aus…`), AK 7
  (`Schreiben_prueft_Rolle_und_Eigentum`, M17), AK 8 (`ZusammenfassungMigrationTests` + Kopie-Probe). Nicht belegt: AK 1 mit einem echten
  Modell (siehe oben).
- **Was geholfen hat:** der Entwickler-Brief vor dem ersten Edit – null Torzeilen-Überraschungen in Sprint 2 gegenüber vier in Sprint 1.
- **Was gekostet hat:** `if (false)`-Mutanten kompilieren unter `TreatWarningsAsErrors` nicht (CS0162); neun Probe-Zeilen mussten neu.
- **Vorschlag (nicht gelandet, Freigabe 3):** (DC) `make_mutants`-Muster „Bedingung unmöglich machen“ (`== 12345`, `DateOnly.MinValue`) als
  Beispielzeile in den Kopf von `.claude/scripts/mutant-probe.py` statt `false` – das Skript nennt es erst in der Fehlermeldung.

## Abschlussbericht Sprint 2

- **Abgenommen:** B-739, B-1430, B-1431, B-1432.
- **Angelegt:** B-1433 (`idee`, Aufgabenplanung nach Merge), B-1434 (`idee`, Seitenlimit veralteter Tage, 🟢).
- **Branch:** `claude/nachtlauf-2026-12-03-d-9eb320`, ungepusht, nicht gemergt; letzter Commit = der Commit dieses Protokolls.
- **Tests:** .NET Release ganze Solution **3076/3076, Exit 0** (24 min); Vitest **1628/1628**; `tsc -b` sauber; E2E `auswertung-verlauf.spec.ts`
  **2 passed** (Ports 5215/5176).
- **Migration:** `20261201221254_Tageszusammenfassung`, an einer Kopie der echten DB geprobt. Beim Merge mit Spur a die Kette ordnen und
  `ZusammenfassungMigrationTests.Before` prüfen.
- **Geteilte Ratschen:** unverändert seit Sprint 1 (`FullRunTouchedActions` 350, `SchemaGuardTests` +`DailySummary.ChildId`,
  `ProblemTextGuardTests.Exceptions` +`day_not_evaluated`, `OwnershipMatrixTests` kennt `DateOnly`-Routen).
- **Fragen an den Vater:** (1) Das konfigurierte Modell `qwen2.5:14b-instruct` ist nicht installiert, keines der installierten liefert für die
  Förder-Übung brauchbares JSON – Modell nachziehen oder `Agent:Model` umstellen? (2) Retro-Vorschlag (DC) landen?
