---
tags: [typ/story, status/verworfen, bereich/motivation, rolle/student]
aliases: [Treffer-Feedback]
status: verworfen
prio: P2
art: Wunsch
groesse: ""
wo: frontend
migration: ""
vertragsbruch: ""
quelle: docs/blox-fruits-motivationsplan.md#a-hoher-hebel-überschaubarer-aufwand-zuerst
unverifiziert: true
grund: >
  Gegenstandslos am Code (2026-12-15): das Üben gibt jeder richtigen Antwort schon Ton und Haptik (`celebrate` → `playCelebration`, stumm und
  reduzierte Bewegung respektiert), einen Combo-Zähler (Pille „COMBO ×n“ ab 2, Feier mit Bonus), „+N 🪙“ am Ergebnisblatt und den
  Abschlussbonus (`SohnPractice.tsx` Zeilen ~347–375). Bonus-Runde und Test werten bewusst erst am Ende (kein Karte-für-Karte-Urteil, sonst
  verriete die Runde die Lösungen). Der Wissensgrad-Sprung gehört B-1158.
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

## Entscheidungen

1. **Nicht bauen, verwerfen.** Das Gewünschte (Ton, Bewegung, Zahl, Combo vor Text) steht im Üben; ein zweiter Floater läge doppelt über der Feier. Kosten: Wer ein „+XP“-Schweben je Karte will, formuliert das neu (dann gegen den Ist-Stand und B-1158).

## Verlauf (Fortsetzung)

- **2026-12-15** — Spur B, Runde 4: Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Ist-Stand am Code geprüft (Behauptung „Boni sichtbar machen“ gegen `SohnPractice.tsx:347–375`, `Celebration.tsx`, `feedback.ts`): schon vorhanden → `verworfen`.
