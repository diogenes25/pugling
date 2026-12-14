---
tags: [typ/story, status/abgenommen, bereich/katalog, rolle/creator]
aliases: [Creator-Posteingang Rückmeldungen]
status: abgenommen
prio: P2
art: Wunsch
wo: beides
groesse: S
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

## Entscheidungen

*Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten.*

1. **Neuer Endpunkt `GET creator/feedback/open-exercises`: die Übungen, die der Aufrufer ändern darf (Owner/Write, Admin: alle), mit offenen Meldungen – Titel, Reihe, Unit, Zahl, jüngster Zeitpunkt, gezählte Gründe – neueste zuerst.** Begründung: die Übungsliste zeigt keine Zählung (nachgesehen), ein Filter genügt also nicht; die Sicht liest nur, was `exercises/{id}/feedback` schon freigibt. Kosten: eine zweite Abfrage über alle Meldungen des Erstellers (indiziert über `ExerciseId`, bei der heutigen Größe unkritisch; `take` bis 200).
2. **Datenschutz konservativ: keine Kindernamen, keine Kind-Id, kein Freitext** (B-623 Entscheidung 7). Begründung: ein Lehrer-Konto liest nicht, was fremde Kinder schrieben. Kosten: wer eine Meldung im Wortlaut lesen will, bleibt auf den Betreuer-Weg (`supervisor/feedback`) angewiesen. Verworfen: Kinderalias aus der Klasse (B-1760) – würde die Klasse an die Meldung koppeln.
3. **Oberfläche: ein Kasten „Offene Rückmeldungen" oben in „Übungen verwalten" (nur sichtbar, wenn etwas offen ist); die Zeile führt in die Übungsliste der Unit.** Kosten: kein Sprung auf die einzelne Übung, nur auf ihre Unit – die Liste kennt keinen Filter auf eine Übungs-Id.

## Verlauf

- **2026-12-04** — angelegt im PM-Loop (Creator-Sitz an der Kopie), `unverifiziert`, weil die Übungsliste nicht geöffnet war.
- **2026-12-14** — Nachprüfung (Nachtlauf D, Sonnet): nicht gebaut. Am Code: `creator/exercises/{id}/feedback` liefert nur **Zählungen** je Grund und Karte, ohne Kind und Text, und nur mit Schreibrecht (`ExerciseFeedbackSummaryController.cs:16-35`, B-628/B-623 Entscheidung 7: ein Lehrer-Konto liest nicht, was fremde Kinder schrieben). Eine Sammelsicht wäre also ein neuer Endpunkt „meine Übungen mit offenen Meldungen (Zahl, neueste zuerst)“ plus Frontend; die Übungsliste zeigt keine Zählung (nicht gefunden). Das ist `wo: beides` samt Route-Ratsche und Frontend-Review – im Rahmen dieser Nacht nicht mehr gebaut, bleibt `idee`.
- **2026-12-14** — Nachtlauf 2/D (Sonnet): ausformuliert, entschieden, geschätzt (S, `wo: beides`, keine Migration, additiv) und gebaut. `OpenFeedbackController`, `OpenFeedbackExercise`, Kasten `OpenFeedbackInbox`. Test `Ersteller_Posteingang_Listet_Offene_Meldungen_Ohne_Kind_Und_Text` (Zahl, Gründe, kein Text/Kind, Fremder sieht nichts, erledigte Meldung verschwindet) grün; Frontend `OpenFeedbackInbox.test.tsx` 2/2, `vitest run src/vater` 876 grün, `tsc -b` sauber. Rote Proben: Eigentumsfilter entfernt → erwartet 1 rot, gemessen 1; Link-Ziel und Leerfall geändert → erwartet 2, gemessen 2 (die erste Fassung des Leerfall-Tests fiel nicht, weil sie vor dem Rendern prüfte – umgeschrieben). Vorhergesagte Pflichtzeile: `FullRunTouchedActions` 381→382, ohne Zählung. Rollengang-Ersatz: HTTP-Test mit Vater- und Fremd-Token; kein Browserlauf (kein Chrome in dieser Nacht).
