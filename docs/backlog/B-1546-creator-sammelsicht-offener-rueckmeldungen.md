---
tags: [typ/story, status/idee, bereich/katalog, rolle/creator]
aliases: [Creator-Posteingang Rückmeldungen]
status: idee
prio: P2
art: Wunsch
wo: beides
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-04.md
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-1546 · Der Creator sieht offene Rückmeldungen nur Übung für Übung

Gesehen am 2026-12-04: Theodor hat 10 offene Rückmeldungen (älteste vom 19.11.), alle mit Reichweite „Everyone“, darunter
eine „falsch übersetzt“ („sich drehen“ → „(to) turn“). Gesammelt liest sie nur der Betreuer
(`GET supervisor/feedback`, `[Authorize(Roles = Roles.Supervisor)]`). Der Creator sieht sie im
`ExerciseFeedbackPanel` – je Übung, die er dafür erst öffnen muss (`creator/exercises/{id}/feedback`). Ein Creator ohne
Betreuungsauftrag (Lehrer-Konto, „Herr Schmidt“) erfährt also nicht, **welche** seiner Übungen Meldungen tragen.

Wunsch aus dem Creator-Sitz: eine Liste „offene Meldungen zu meinen Übungen“, neueste zuerst, mit Sprung zur Karte.

Vor dem Ausformulieren am Code prüfen: ob die Übungsliste des Creators schon eine Zählung offener Meldungen zeigt
(dann wäre es ein Filter, keine neue Sicht).

## Verlauf

- **2026-12-04** — angelegt im PM-Loop (Creator-Sitz an der Kopie), `unverifiziert`, weil die Übungsliste nicht geöffnet war.
- **2026-12-14** — Nachprüfung (Nachtlauf D, Sonnet): nicht gebaut. Am Code: `creator/exercises/{id}/feedback` liefert nur **Zählungen** je Grund und Karte, ohne Kind und Text, und nur mit Schreibrecht (`ExerciseFeedbackSummaryController.cs:16-35`, B-628/B-623 Entscheidung 7: ein Lehrer-Konto liest nicht, was fremde Kinder schrieben). Eine Sammelsicht wäre also ein neuer Endpunkt „meine Übungen mit offenen Meldungen (Zahl, neueste zuerst)“ plus Frontend; die Übungsliste zeigt keine Zählung (nicht gefunden). Das ist `wo: beides` samt Route-Ratsche und Frontend-Review – im Rahmen dieser Nacht nicht mehr gebaut, bleibt `idee`.
