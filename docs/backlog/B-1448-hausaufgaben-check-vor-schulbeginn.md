---
tags: [typ/story, status/idee, bereich/lehrplan, rolle/supervisor]
aliases: [Hausaufgaben-Check vor Schulbeginn]
status: idee
prio: P1
art: Wunsch
wo: backend
quelle: docs/plan-stundenplan-tagesvorbereitung.md (Chat 2026-12-03, Schritt 2 N4)
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-1448 · Hausaufgaben-Check vor Schulbeginn

Als **Supervisor** möchte ich, dass vor einem Schultag geprüft wird, ob die Hausaufgabe jedes Fachs erledigt ist, und
dass eine offene Hausaufgabe zu einer Vorab-Übung zum Stoff der Stunde führt, damit das Kind vorbereitet in die Stunde geht.

## Ist-Stand am Code (nicht ausformuliert)

- Die Abgabe und Abnahme mit Malus ist gebaut (B-760 abgenommen). Der Malus entfällt bei einer Pause (B-1023).
- Eine Vorab-Übung zu einer offenen Hausaufgabe ist nicht gefunden. Der Malus bestraft, bereitet aber den Stoff nicht vor.

## Offen

- Ausformulieren: Zeitpunkt des Checks festlegen (Abend vor dem Schultag).
- Regel: Vorab-Übung statt zweiter Strafe. Empfehlung aus dem Plan: nur der bestehende Malus aus B-760.
- Abhängig von B-1447 (Tagesvorschau) und B-656 (Übung aus Hausaufgabe).

## Entscheidungen

1. **Unerledigte Hausaufgabe: nur der bestehende Malus, keine zweite Strafe.** Dazu kommt eine Übung zum Stoff der Stunde,
   damit das Kind vorbereitet in die Stunde geht. Folge: Die Vorab-Übung ist eine Hilfe, kein zweiter Malus. Kosten: Der
   Check muss die Übung erzeugen und den bestehenden Malus unverändert lassen (B-760).

## Verlauf

- **2026-12-03** — angelegt aus dem Plan `docs/plan-stundenplan-tagesvorbereitung.md`, Schritt 2 (N4). `unverifiziert` bleibt bis zum Ausformulieren.
- **2026-12-03** — Entscheidungen übernommen: alle fünf Empfehlungen aus `docs/fragen-vater-stundenplan-2026-12-03.md`, bestätigt durch den Nutzer (Quelle: Chat 2026-12-03). Stufe bleibt `idee`, bis ausformuliert.
