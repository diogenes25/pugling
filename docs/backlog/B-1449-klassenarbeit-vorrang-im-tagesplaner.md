---
tags: [typ/story, status/idee, bereich/lehrplan, rolle/supervisor]
aliases: [Klassenarbeit-Vorrang im Tagesplaner]
status: idee
prio: P1
art: Wunsch
wo: backend
quelle: docs/plan-stundenplan-tagesvorbereitung.md (Chat 2026-12-03, Schritt 3 N5)
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-1449 · Klassenarbeit-Vorrang im Tagesplaner

Als **Vater** möchte ich, dass die Vorbereitungs-Übungen einer Klassenarbeit immer vor der Tagesvorbereitung stehen und
nie durch sie verdrängt werden, damit das Kind den gesamten Stoff der Arbeit parat hat und der Plan nicht unterbrochen wird.

## Ist-Stand am Code (nicht ausformuliert)

- Die Klassenarbeit-Vorbereitungs-Pflicht ist gebaut: Bündel, Fenster, Malus und Deckel (B-752, B-758 abgenommen).
- Eine Regel, die Bündel-Übungen gegenüber Tagesübungen vorrangig macht, ist nicht gefunden.
- B-1034 („Klassenarbeit ohne Übungen und der Planer“) ist verworfen. Die Begründung im Index lautet „Kein Druck ohne Stoff (Option 1)“.

## Offen

- Ausformulieren: Prüfen, wie der Planer das Tageskontingent füllt und wo das Bündel eingefügt wird.
- Akzeptanz: Ein Fall, in dem das Tageskontingent voll ist und das Bündel trotzdem vollständig im Plan steht.
- Entscheidung des Vaters: Die Klassenarbeit gewinnt immer; die Tagesübung wird gekürzt. Das ist die Empfehlung aus dem Plan.
- Die Sperre von B-621 (Stundenplan-Pflicht, wartet auf B-644) ist mit dieser Story zu klären.

## Entscheidungen

1. **Klassenarbeit gewinnt immer gegen die Tagesübung.** Die Tagesübung wird gekürzt, nicht die Arbeit. Folge: Das Bündel
   der Arbeit steht vollständig im Plan, auch wenn das Tageskontingent voll ist. Kosten: an schweren Tagen fällt die
   Tagesübung kürzer aus.

## Verlauf

- **2026-12-03** — angelegt aus dem Plan `docs/plan-stundenplan-tagesvorbereitung.md`, Schritt 3 (N5). `unverifiziert` bleibt bis zum Ausformulieren.
- **2026-12-03** — Entscheidungen übernommen: alle fünf Empfehlungen aus `docs/fragen-vater-stundenplan-2026-12-03.md`, bestätigt durch den Nutzer (Quelle: Chat 2026-12-03). Stufe bleibt `idee`, bis ausformuliert.
