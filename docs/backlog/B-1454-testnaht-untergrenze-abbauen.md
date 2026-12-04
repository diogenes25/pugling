---
tags: [typ/story, status/idee, bereich/test, bereich/lehrplan, rolle/entwickler, lerntechnik/vokabeln]
aliases: [Testnaht Untergrenze abbauen]
status: idee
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
