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
