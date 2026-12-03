---
tags: [typ/story, status/abgenommen, bereich/frontend, bereich/lehrplan, rolle/supervisor, lerntechnik/vokabeln]
aliases: [Assistent und kurze Liste]
status: abgenommen
prio: P2
art: Defekt
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-e.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1453 · Der Plan-Assistent bricht an einer Vokabelliste unter fünf Wörtern ab – ohne Rückfrage

Gefunden vom `frontend-reviewer` zu B-596 (Nachtlauf Spur e, Sprint 1b, 🟡). Eine Regression durch B-596 selbst (vorher nahm der Assistent kurze Listen an) – darum im selben Sprint behoben (Freigabe 3).

## Ist-Stand am Code

`frontend/src/vater/wizardFinish.ts` (um Zeile 157–198) legt erst den Plan an und dann je gewählter Übung eine Position, ohne
`allowShortList`. Seit B-596 lehnt der Server eine Vokabelliste unter 5 Wörtern mit `vocabulary_list_too_short` ab.

- Der Vater wählt im Assistenten eine 4-Wort-Liste (etwa die ganze Unit eines Buchs): der Plan ist angelegt, die Schleife bricht
  an der Liste ab, der Rest fehlt. Der einzige Ausweg ist „nimm die Übung ab und versuche es erneut“ – dann fehlt die Liste.
- Das Hinzufügen-Panel am Plan (`PlanPositions.tsx`) bietet „Trotzdem zuweisen (kurze Liste)“ an; der Assistent nicht.

## Vorschlag (vom Reviewer)

Vor dem Abschluss **eine** `confirmAction` (vor dem `run`), die die kurzen Vokabellisten der Auswahl nennt (`itemCount` und Typ hat
der Assistent schon, `VaterWizard.tsx` zeigt sie als Umfang). Auf „Ja“ trägt `WizardInput` die Ids, und `wizardFinish` setzt für genau
diese `allowShortList: true`. Rot, wenn eine bestätigte kurze Liste ohne das Feld geschickt wird oder eine unbestätigte mit.

## Testabdeckung (ehrlich)

- `wizardFinish.test.ts` („runWizardFinish – kurze Vokabellisten“): welche Listen als kurz gelten und dass `allowShortList` nur für
  bestätigte Ids mitgeht (Mutanten F4–F7 rot).
- `e2e/assistent-klassenarbeit.spec.ts`: die Rückfrage in `VaterWizard.tsx` kommt vor dem Anlegen, nennt die Liste, Abbrechen
  schickt kein `POST study-plans`, OK legt an (rote Probe ohne Rückfrage rot). Ob das Feld dabei mitgeht, sieht E2E nicht – dort
  ist die Untergrenze im Server aus.
- Rollengang am Kopie-Server (2026-12-03): Abbrechen schickt nichts, OK legt beide Positionen an (201/201).
- **Ungetragen:** der Reset der Rückfrage beim Wechsel der Übung im Hinzufügen-Panel (`PlanPositions.tsx`, Radio-`onChange`) – nur
  das Review.

## Verlauf

- **2026-12-03** — angelegt (Nachtlauf e, Sprint 1b, Frontend-Review-Fund 🟡 zu B-596; im selben Sprint behoben, im Fünfer-Zähler als Fund 4 gezählt).
- **2026-12-03** — **abgenommen** (Nachtlauf e, Sprint 1b). `confirmAction` vor dem Abschluss nennt die kurzen Listen; `allowShortList` nur für
  bestätigte Ids. Tests in `wizardFinish.test.ts` (Mutanten F4–F7 rot); die Verdrahtung in `VaterWizard.tsx` belegen `e2e/assistent-klassenarbeit.spec.ts`
  (rote Probe rot) und der Rollengang am Kopie-Server (Abbrechen: kein Request; OK: Plan mit beiden Positionen, 201/201).
