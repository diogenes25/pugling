---
tags: [typ/story, status/abgenommen, bereich/plan, rolle/supervisor]
aliases: []
status: abgenommen
prio: P3
art: Aufräumen
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-efgh-merge.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1494 · Die Tests der Wortgrenze prüfen keinen Rollen- oder Eigentumsfall

`VocabWordLimitTests` deckt die neue Regel aus B-596 ab, aber keinen fremden Vater und keine Student-Rolle. Die berührten Endpunkte sind gegated (`[Authorize(Roles = Roles.Supervisor)]` mit `PlanOwnershipFilter`, `EnsureCanWrite` an den Item-Routen); ein Fall je Route würde das festhalten.

## Ist-Stand am Code (geprüft 2026-12-10, Spur b)

- Routen mit Wortgrenze: `POST …/vocabulary` (Anlegen), `PUT …/vocabulary/{id}`, `POST …/vocabulary/{id}/items`,
  `POST …/vocabulary/{id}/refs-from-tags` (Creator), `POST …/study-plans/{planId}/positions` mit Untergrenze
  (`allowShortList`, Supervisor). Ausgenommen: `positions/from-words`.
- `OwnershipMatrixTests` ruft jede Plan-Route mit fremdem Supervisor und fremdem Kind, aber ohne einen Körper, der die
  Wortgrenze erreicht; die Creator-Routen deckt sie nicht. `VocabWordLimitTests` fährt nur mit dem Eigentümer.

## Entscheidungen

1. **Ein Fall je Route, innen und außen der Grenze.** Fremder Creator und Kind gegen `PUT`, `items`, `refs-from-tags`
   (Grenze überschritten und nicht); Kind gegen das Anlegen; fremder Supervisor gegen die Untergrenze mit und ohne
   `allowShortList`. Erwartet ist eine Abweisung (`403`/`404`), nie der `400` der Grenze, und die Übung behält ihre Wörter.
   Begründung: die Grenze darf nur hinter der Rechteprüfung antworten – sonst nennt sie Fremden die Länge einer Liste.
   Kosten: zwei Testfälle, keine Produktänderung.

## Akzeptanzkriterien

1. `Fremder_Creator_Und_Kind_Kommen_An_Keiner_Wortgrenzen_Route_Vorbei`: jede Creator-Route mit Wortgrenze weist fremden
   Creator und Kind ab, innen und außen; die Übung behält 9 Wörter. *Rot, wenn* eine Route ihr Schreibrecht
   (`EnsureCanWrite`) oder die Creator-Rolle verliert.
2. `Fremder_Supervisor_Kommt_An_Der_Untergrenze_Nicht_Vorbei`: fremder Supervisor bekommt die Abweisung des Plans, mit
   und ohne `allowShortList`, und keine Position entsteht. *Rot, wenn* die Anlage ihren `PlanOwnershipFilter` verliert.

## Schätzung

- **Größe S**, `wo: backend` (nur Test), keine Migration, kein Vertragsbruch.

## Verlauf

- **2026-12-03** — angelegt bei der Orchestrierung der Nachtläufe e–h (🟢-Hinweis aus dem Merge-Review).
- **2026-12-10** — Spur b ([Protokoll](../pm-sitzung-2026-12-10-b.md)): am Code bestätigt, allein gegrillt (Aufräumen),
  geschätzt und gebaut (zwei Fälle in `VocabWordLimitTests`, grün am Bestand – Belege über Mutanten).
- **2026-12-11** — AK 1 → M7 (`EnsureCanWrite` am `PUT`, `ExerciseControllerBase.cs:557`), M8 (`refs-from-tags`,
  `ExerciseControllers.cs:164`), M9 (`items`, `:244`), M10 (Creator-Rolle → `[Authorize]`, `ExerciseControllerBase.cs:24`) → alle
  rot. Die Kind-Fälle an `PUT`/`items`/`refs-from-tags` tragen allein keine Last (`EnsureCanWrite` weist ein Kind ebenfalls ab):
  Absichtserklärung, im Kommentar benannt (Review 🟢-5). AK 2 → M11 (`PlanOwnershipFilter` weg,
  `PlanPositionsController.cs:24`) → rot. Mutanten-Probe (`.claude/scripts/mutant-probe.py`, Debug, nach dem letzten Code-Edit, Stand `dea48efb` + Arbeitsbaum, 2026-12-11 00:41; Grundlinie nach dem Zurückspielen grün).
- **2026-12-11** — abgenommen (Spur b, Sprint 1). Volle Suite Endstand `dotnet test Pugling.sln -c Release` 3483/3484, der eine Fall `ContractDocumentTests.Vertragsdokument_TraegtKeinQuelltextFormat` lief unter Last nach 3 min in ein `TaskCanceled` (Abruf des Vertragsdokuments, nicht im Diff) und war allein wiederholt grün (3/3, `exit=0`); vor den 🟢-Nachbesserungen 3484/3484 (`exit=0`).
