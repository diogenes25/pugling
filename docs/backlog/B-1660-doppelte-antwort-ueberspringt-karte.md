---
tags: [typ/story, status/abgenommen, bereich/training, rolle/student]
aliases: [Doppelte Antwort überspringt Karte]
status: abgenommen
prio: P3
art: Frage
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-10-b.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1660 · Eine doppelt geschickte Antwort rückt den Cursor zweimal vor und überspringt die nächste Karte

Hinweis aus dem Review von [B-1601](B-1601-review-doppelt-auf-frischer-karte.md) (`pugling-reviewer`, 🟢), am Code
gelesen, nicht nachgestellt: `PositionPracticeController.ReviewOnceAsync` rückt den Server-Cursor nach jeder Antwort
unbedingt um eins vor (Hauptweg nach „Server cursor: onto the card just answered…“, Lernkarte ebenso). Eine zweite
Antwort auf dieselbe Karte – nacheinander geschickt oder seit B-1601 als Verlierer eines Wettlaufs neu gerechnet – zahlt
nichts, schreibt aber ein ungewertetes `ReviewEvent` (bricht die Combo) und überspringt die nächste Karte der Runde.

Zu klären (Frage, nicht allein zu entscheiden): soll eine Antwort auf eine Karte **hinter** dem Cursor den Cursor stehen
lassen? Für den Sohn sichtbar (Karte fehlt in der Runde, Combo reißt); der Client sperrt den Doppeltipp per `useAction`,
erreichbar also über einen zweiten Tab oder ein Offline-Bündel. Vor der Entscheidung nachstellen.

## Verlauf

- **2026-12-10** — angelegt in Spur b ([Protokoll](../pm-sitzung-2026-12-10-b.md)) aus dem Review von B-1601; nicht in
  B-1601 behoben: das Sprint-Ziel (kein 500) ist ohne diese Frage erfüllt, und das Verhalten bestand vorher schon.
- **2026-12-11** — Spur b ([Protokoll](../pm-sitzung-2026-12-11-b.md)), beim Bau von [B-1691](B-1691-test-antwort-auf-frischer-karte-doppelt.md):
  der **Abschlusstest** hat dieselbe Frage. `PositionTestsController.Answer` beantwortet immer die Frage unter dem Cursor
  (`AnswerDto.ItemIndex` wird nicht gelesen); eine doppelt geschickte Antwort beantwortet nacheinander also die **nächste**
  Frage (meist falsch). Gemessen in `TestAntwortWettlaufTests`: zwei gleichzeitige Antworten enden teils mit Cursor 1 und 2,
  teils beide mit Cursor 1 (die zweite las den Versuch vor dem Speichern des ersten und beantwortete dieselbe Frage noch
  einmal). Nicht entschieden – gehört zu dieser Frage.
- **2026-12-14** — Nachtlauf b: entschieden (Kopie einer Antwort für eine passierte Karte lässt den Cursor stehen; Test: Kopie der zuletzt beantworteten Frage wird nur bestätigt) und gebaut. Rote Probe: Cursor erwartet 1, gemessen 2 (Üben bekannt + Lernkarte). Reviewer fand 🔴 (Test-Wache schluckte Antworten ohne `itemIndex`), 🟡 (`Done`), Selbstfund `ErstbegegnungTests` rot – alle behoben, 3 Tests schicken jetzt `itemIndex`. **abgenommen**; Commit siehe Git-Log des Branches.
