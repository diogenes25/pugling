---
tags: [typ/story, status/abgenommen, bereich/test, bereich/lehrplan, rolle/entwickler, lerntechnik/vokabeln]
aliases: [Testnaht Untergrenze abbauen]
status: abgenommen
nachgeschaut: "2026-12-05"
prio: P3
art: Aufräumen
groesse: M
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-e.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1454 · Testnaht `Exercises:MinWordsOnAssignEnabled` abbauen

Ausgelagert aus [B-1452](B-1452-b596-feinschliff.md) Punkt 4 (Nachtlauf e, Sprint 1b): dort bewusst nicht gebaut, weil es die
Fixtures der ganzen Suite anfasst.

## User Story

Als **Entwickler** möchte ich, dass Testsuite und E2E-Server mit der Untergrenze beim Zuweisen laufen wie das Produkt, damit
ein neuer Zuweisungsweg, der sie umgeht, im Test rot wird statt erst im Review aufzufallen – und es keinen Schalter gibt, der
sie in einer Umgebung still abschaltet.

## Ist-Stand am Code

- `PlanPositionsController` liest den Schalter `Exercises:MinWordsOnAssignEnabled` direkt aus `IConfiguration`; die übrigen Schalter
  laufen über Options-Typen.
- Die Test-Fabrik (`PuglingWebAppFactory`) und die Playwright-Konfiguration schalten die Untergrenze von B-596 ab, weil rund 90
  Zuweisungen in der Suite Übungen mit weniger als 5 Wörtern anlegen (`TestApi.CreateVocabExerciseAsync` und Verwandte). Nur
  `WordLimitWebAppFactory` (`VocabWordLimitTests`, `ShortListAgentTests`) schaltet sie ein.
- Folge: Jeder neue Zuweisungsweg läuft in der Suite ungeprüft gegen die Untergrenze – genau so blieben B-1450 und B-1451 in
  Sprint 1 unsichtbar, bis das Review sie fand.

## Idee

Fixture-Vorgabe auf 5 Wörter heben (Messlauf vorab: welche Tests brauchen wirklich weniger?), danach den Schalter entfernen oder
wenigstens auf einen Options-Typ umstellen. E2E-Seeds ebenso.

## Die echte Lücke

Gemessen 2026-12-04 (Messlauf: Schalter in Test-Fabrik und `playwright.config.ts` entfernt, sonst nichts): `dotnet test`
**138 rot** in 21 Klassen, volle E2E **44 failed**. So viele Zuweisungen liefen bisher an der Regel vorbei – und jeder neue
Weg hätte es ebenso getan.

## Akzeptanzkriterien

1. Es gibt keinen Schalter mehr: `grep -rn MinWordsOnAssign` über `backend/` und `frontend/` ist leer; `PlanPositionsController`
   liest keine Konfiguration für die Untergrenze.
2. Die Suite läuft auf der Standard-Fabrik mit Untergrenze: `VocabWordLimitTests` und `ShortListAgentTests` brauchen keine
   eigene Fabrik mehr, und eine Mutante, die die Untergrenze abschaltet, macht Tests **außerhalb** dieser zwei Klassen rot.
3. Eine Fixture, die über die API zugewiesen wird, hat mindestens fünf Wörter (`TestApi.AssignableVocab`; Store-Verweis-Übungen
   werden hinten aufgefüllt); eine bewusst kurze Liste trägt ausdrücklich `allowShortList`. Direkt in die DB gesäte
   Positionen behalten ihre zwei Wörter – sie berührt die Untergrenze nicht.
4. `DocsCaptureTests` schneidet `vocabulary_list_too_short` mit (keine Ausnahmebegründung mehr).
5. Volle Release-Suite `exit=0`, Vitest grün, volle E2E ohne `failed` (an „N passed“ gelesen).

## Schätzung

- **Größe M** (rund 25 Testdateien, 40 Specs, eine Produktdatei). `migration: nein`, `vertragsbruch: nein`.
- **Angriffsplan:** Messlauf → Fixture-Regel → je Datei die kleinste ehrliche Änderung → Schalter entfernen → volle Suite →
  Mutanten (Untergrenze aus; Regeln, die nur `400` ohne Code prüfen) → E2E.

## Entscheidungen

Stellvertretend auf Anweisung des Nutzers (Orchestrierung, 2026-12-04), Antwort auf die Frage aus Nachtlauf l.

1. **`art: Aufräumen`.** Das Produkt behält die Untergrenze; nur Fixtures und Schalter ändern sich.
2. **Den Schalter `Exercises:MinWordsOnAssignEnabled` ganz entfernen, kein Options-Typ**, damit jeder Zuweisungsweg in der Suite
   gegen die Untergrenze läuft.

## Verlauf

- **2026-12-03** — angelegt (Nachtlauf e, Sprint 1b; aus B-1452 Punkt 4 ausgelagert).
- **2026-12-03** — Nachtlauf l ([Protokoll](../pm-sitzung-2026-12-04-l.md)): **angehalten.** Der Sache nach Aufräumen (das
  Produkt bleibt mit Untergrenze, nur Fixtures und Schalter ändern sich), aber `art: Wunsch` steht und trägt keine
  Freigabe-Zeile des Nutzers; die Art selbst umzuschreiben wäre eine Selbstfreigabe (vgl. B-1153 im Nachtlauf g). Frage an
  den Vater: darf B-1454 als `Aufräumen` laufen? Falls ja, zusätzlich: Schalter ganz entfernen oder auf einen Options-Typ
  umstellen (die Story nennt beides)?
- **2026-12-04** — stellvertretend auf Anweisung des Nutzers (Orchestrierung, 2026-12-04): `art` von `Wunsch` auf `Aufräumen` (Entscheidung 1); der Schalter wird ganz entfernt, kein Options-Typ (Entscheidung 2). `wartet_auf` geleert. Die Stufe bleibt `idee`; ein Nachtlauf grillt sie autonom.
- **2026-12-04** — Nachtlauf l, Sprint 3 ([Protokoll](../pm-sitzung-2026-12-04-l.md)): am Code gemessen (138 rot / 44 E2E
  failed ohne Schalter), ausformuliert, autonom gegrillt (Freigabe 1, `art: Aufräumen` aus den Entscheidungen), geschätzt
  (M), `in-arbeit`.
- **2026-12-04** — gebaut. Fixture-Regel zweimal am Messwert korrigiert (Helfer-Vorgabe auf fünf brach 48 DB-gesäte
  Tests, Auffüllen im Verweis-Helfer 12): jetzt `TestApi.AssignableVocab` / `TestApi.AssignableKeysAsync` dort, wo über die
  API zugewiesen wird; `allowShortList = true` mit Begründung, wo die kurze Liste der Gegenstand ist. Schalter,
  `IConfiguration` und `WordLimitWebAppFactory` entfernt; 38 E2E-Specs mit API-Zuweisung schicken `allowShortList`,
  `vater-von-null` klickt die echte Rückfrage „Trotzdem zuweisen“.
  - AK 1 → `grep -rn MinWordsOnAssign` über `backend/`/`frontend/` leer.
  - AK 2 → Mutante M1 (Untergrenze aus) rot in `VocabWordLimitTests` **und** `DocsCaptureTests`; M2–M7 (je eine
    Anlege-Prüfung nach der Untergrenze aus) alle rot – keine wird aus dem falschen Grund gehalten.
  - AK 3 → Fixture-Regel oben; AK 4 → Capture „Zu kurze Vokabelliste zuweisen“, Codes 35 / 115.
  - AK 5 → `dotnet test Pugling.sln -c Release` **3361/3361, `exit=0`**; Vitest **1839/1839**; `tsc -b` grün; E2E voll
    **225 passed** (Ports 5274/5194, kein `failed`/`flaky`).
- **2026-12-04** — Reviews: `pugling-reviewer` 1 🟡, `frontend-reviewer` 3 🟡, alle behoben; Zähler Sprint 3: 4.
- **2026-12-04** — **abgenommen** (Rollengang Entwickler + Vater über `vater-von-null`).
- **2026-12-05** — nachgeschaut (Retro Sprint 1, PM-Sitzung 2026-12-04, Diff `1cf1db5b` gelesen): der Produktionspfad verliert nur den Schalter, die Bedingung `allowShortList == true || MinWordsToAssign … is not int` bleibt sonst gleich; die Fixtures füllen auf oder tragen `allowShortList` mit Grund. Kein Fund.
