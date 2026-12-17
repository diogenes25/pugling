---
tags: [typ/story, status/verworfen, bereich/auswertung, rolle/supervisor]
aliases: [Tempo vor B-732]
status: verworfen
prio: P2
art: Wunsch
groesse: ""
wo: beides
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-11-26.md#runde-4--re-review--abnahme
grund: "wächst sich binnen 28 Tagen aus (bis 2026-12-24), Entscheidung 1"
ersetzt_durch: []
---

# B-1031 · Gefestigt und Tempo sind für Tage vor B-732 unbekannt, nicht null

Beobachtet im Abnahmegang von Sprint 193 an der Kopie der echten DB (2026-11-26): Friedrich und Theodor zeigen in der Auswertung
(B-733) an jedem Tag „gefestigt 0“, „zurückgefallen 0“ und im Profil „Tempo 0 / Tag“ – obwohl Friedrich am 24.11. 198 Antworten
richtig hatte. Grund: diese Zahlen brauchen die Box vor der Antwort (`ItemReviewEvent.BoxBefore`, B-732); alle bisherigen Zeilen
sind älter und tragen keine. Die Zahl ist nicht falsch gerechnet, liest sich für den Vater aber wie „kein Fortschritt“.

Zu entscheiden: die Tageszeile merkt sich, ob ihre Antworten eine Box trugen, und Verlauf/Profil zeigen sonst „–“ statt 0 – oder
eine Erklärung am Feld („gezählt ab dem 26.11.“). Wächst sich binnen 28 Tagen nach dem Heimnetz-Neustart aus.

## Entscheidungen

1. **Nicht bauen.** Begründung: Die Auswertung rechnet über ein Fenster von 28 Tagen; mit dem Heimnetz-Neustart am 2026-11-26 ist das Fenster am 2026-12-24 vollständig mit Boxdaten gefüllt, das „Tempo 0“ im Profil verschwindet von selbst. Eine Tageszeile mit „–“ bräuchte eine Spalte (Migration) für ein Problem, das sich in zehn Tagen erledigt hat. Kosten: bis dahin liest sich die Tabelle alter Tage wie „kein Fortschritt“; der Vater weiß es aus dem Protokoll.

## Verlauf

- **2026-12-14** — Nachtlauf 2/B ([Protokoll](../pm-sitzung-2026-12-14-b2.md)), Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten: als Entscheidung 1 verworfen; Behauptung „wächst sich binnen 28 Tagen aus“ nachgerechnet: 26.11. + 28 Tage = 24.12.
