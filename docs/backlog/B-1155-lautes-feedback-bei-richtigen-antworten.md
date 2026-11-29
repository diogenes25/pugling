---
tags: [typ/story, status/idee, bereich/motivation, rolle/student]
aliases: [Treffer-Feedback]
status: idee
prio: P2
art: Wunsch
groesse: ""
wo: frontend
migration: ""
vertragsbruch: ""
quelle: docs/blox-fruits-motivationsplan.md#a-hoher-hebel-überschaubarer-aufwand-zuerst
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-1155 · Lautes Sofort-Feedback bei richtigen Antworten

In Blox Fruits kommt auf jeden Treffer sofort Zahl, Ton und Animation. Beim Üben soll eine richtige Antwort
ebenso unmittelbar spürbar sein: „+XP“-Floater, Combo-Zähler, kurzer Ton – Ton und Bewegung vor Text. Die Boni
(Combo, Schnelle Antwort) existieren serverseitig; sichtbar gemacht werden soll, was der Server ohnehin vergibt,
nicht eine neue Rechnung im Browser. Beachten: `prefersReducedMotion` und Stummschaltung respektieren. Ist-Stand am
Code steht aus.

**Überschneidung mit [B-1158](B-1158-wissens-prozent-je-vokabel.md)** (Entscheidung 5): Der Sprung des Wissensgrads nach
jeder gewerteten Antwort („40 % → 100 %") ist die Anzeige dieser Story. Er wird dort mit dem Server-Feld gebaut und hier
nicht ein zweites Mal; hier bleiben Floater, Combo-Zähler und Ton.

## Verlauf

- **2026-11-29** — angelegt aus `docs/blox-fruits-motivationsplan.md` (Maßnahme A4).
