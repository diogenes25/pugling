---
tags: [typ/story, status/idee, bereich/frontend]
aliases: [Fach wählen und üben, Freiwillig-Zeilen]
status: idee
prio: P2
art: Wunsch
groesse: ""
wo: "frontend"
migration: ""
vertragsbruch: ""
quelle: "Sitzung 2026-12-16 (Vater, Handy-Test als Testjunge)"
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-5215 · Jederzeit ein Fach üben: feste Einstiegsstelle statt „freiwillig"-Zeilen in der Warteschlange

Der Vater sah beim Testjungen „3 freiwillige Sachen" und hielt sie für die Vokabeltürme. Gemeint ist: **Es muss jederzeit möglich
sein, ein Fach (Deutsch, Französisch, Mathe, …) zu üben**, ohne dass dieses „Freiwillige" als Zeile in der Aufgabenliste steht.
Die Liste zeigt, was **dran ist**.

## Ist-Stand (gelesen, noch nicht gegrillt)

- „freiwillig" entsteht in `Warteschlange.tsx:151` an jeder Zeile ohne Pflicht oder jeder Karten-Zeile (`kind == cards`); Quelle
  sind fällige Leitner-Karten einer Position ohne Tagespflicht (`ChildQueueService`).
- Was die drei Zeilen beim Testjungen genau waren (Karten? Bonus? Turm-Positionen?), ist **nicht belegt**; zuerst auf dem Handy oder
  per API nachsehen.
- Eine Einstiegsstelle „Fach wählen → üben" neben der Warteschlange kenne ich nicht; der Spielpfad läuft über die Positionen.

## Offene Punkte

- Wo sitzt der Einstieg (Startseite, Tab)? Zeigt er je Fach die nächste Übung oder die ganze Fächerliste?
- Münzen/Punkte für freies Üben: wie heute (Leitner, `ScoringService`) oder gedeckelt, damit Pflicht nicht umgangen wird?
- Zählt freies Üben für die Mindestzeit aus [B-5212](B-5212-mindestlernzeit-als-pflicht.md)?
- Bleiben „freiwillig"-Zeilen in der Warteschlange, oder wandern sie in den neuen Einstieg?

## Entscheidungen (Vater, 2026-12-16)

1. **Eigener Tab „Üben“** mit der Fächerliste und der nächsten Übung je Fach.
2. **Die „freiwillig“-Zeilen wandern dorthin**; die Warteschlange zeigt nur, was dran ist.
3. **Freies Üben zählt für die Mindestzeit** ([B-5212](B-5212-mindestlernzeit-als-pflicht.md)); Münzen wie heute (Leitner, `ScoringService`).
   *Kosten:* die Pflicht lässt sich nicht über freies Üben umgehen, weil die Pflichtpositionen eigene Ziele behalten – beim Bau gegen B-5212 prüfen.

## Verlauf

- **2026-12-16** — angelegt (Quelle: Handy-Test, Vater).
- **2026-12-17** — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten (Spur b): reine Kinder-Web-Story (`wo: frontend`, Tab „Üben“ mit Fächerliste und nächster Übung je Fach) – gehört zur Sohn-Üben-Spur (c), kein Backend nötig, die Daten liefert die Tagesübersicht (`student/children/{id}/today`, je Position `SubjectName`). Nicht von Spur b gebaut; bleibt `idee`.
