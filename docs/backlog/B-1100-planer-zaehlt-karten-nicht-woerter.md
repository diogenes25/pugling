---
tags: [typ/story, status/abgenommen, bereich/lehrplan, rolle/supervisor]
aliases: [Planer zählt Karten, Wörter oder Karten im Tagesplan]
status: abgenommen
prio: P2
art: Frage
wo: backend
quelle: B-1040
grund: ""
ersetzt_durch: []
---

# B-1100 · Meinen Deckel, Budget und Meldung des Tagesplaners Wörter oder Karten?

Aus dem Grillen von [B-1040](B-1040-termin-druck-zaehlt-woerter-doppelt.md) (Lauf Q, 2026-11-28) bewusst ausgelagert: Der Planer rechnet den
Pool einer Position in **Karten** (`PositionPlayService.PoolSize` über die Items; bei Richtung „beide“ sind zwei Karten ein Wort, vgl. die
Dosis `NewItemsPerDay`), die Leitplanken des Vaters heißen „neue Wörter pro Tag“ und die Meldung sagt „… neue Wörter pro Lerntag … fehlen
etwa N Wörter“. **An der Kopie belegt (2026-11-28):** Friedrichs Position 165 (Übung 111, 10 Wortpaare) trägt 20 eingeführte
Fortschrittszeilen – der Pool zählt Karten. Der Planer meldete an der Kopie für die Arbeit am 04.12. „54 neue Wörter pro Lerntag“; das sind
54 Karten aus Übung 78 (206 Karten, 33 eingeführt), 79 (88/17) und 131.

## Die Frage an den Vater

Soll der Deckel „neue Wörter“ Wörter zählen (eine Karte je Richtung zählt halb), oder ist „Karten“ gemeint und nur die Beschriftung falsch?

## Entscheidungen

1. **Der Deckel zählt Karten, die Beschriftung wird ehrlich.** Begründung: Die Dosis `NewItemsPerDay` zählt Karten (bei Richtung
   „beide“ sind 4 Karten 2 Wörter, Memory „Dosis zählt Karten“), der Planer rechnet über `PositionPlayService.PoolSize` in Karten;
   Wörter zu zählen hieße, überall Richtungen umzurechnen und Pool, Budget und Meldung gleichzuziehen. Kosten: das Wort „Wörter“
   im Vater-Web und in den Meldungen wird „Karten“; die Vertragsfelder `dailyNewWords*` behalten ihren Namen (Umbenennen wäre ein
   Vertragsbruch ohne Gegenwert).

## Akzeptanzkriterien

1. Meldungen des Planers (`DailyPlanRules.cs:94`, `:206`, Budget/„noch frei“) sagen „Karten“ statt „Wörter“; `PlanerTerminRegelnTests` und die Vater-Texte (`Tagesplaene.tsx`, `ChildCarePanels.tsx`, `fieldHelp.ts`) ziehen nach.
2. Die Hilfe an „Neue je Tag“ nennt den Zusammenhang „8 Karten = 4 Wörter hin und zurück“ (steht schon in `fieldHelp.ts:53`).
3. Kein Vertragsfeld wird umbenannt.

## Verlauf

- **2026-11-28** — angelegt aus B-1040 (Lauf Q); Frage an den Vater, nicht entschieden. Karten-Zählung an der Kopie belegt (siehe oben).
- **2026-12-14** — Frage entschieden und gegrillt; Bau braucht das Vater-Web (nicht diese Spur). Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Nachtlauf b, [Protokoll](../pm-sitzung-2026-12-14-b.md)).
- **2026-12-14** — Nachtlauf 2/B ([Protokoll](../pm-sitzung-2026-12-14-b2.md)), Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten: gebaut. `DailyPlanRules` (Begründung je Aufgabe, Deckel-Warnung, Boden-Warnung, Hand-Aufgabe) sagt „Karte/Karten“; Vater-Web (Leitplanken-Felder, Fehlertext, Tagesplan-Tabelle, Hilfe, Sperrgrund) zieht nach, Vertragsfelder unverändert. Absichtlich „Wörter“ geblieben: „Position ohne bekannte Wörter“ (der Wortschatz der Position, keine Zählung). Rote Probe: Bestandstests pinnen die Literale („34 neue Karten pro Lerntag“, „2 neue Karten (Boden 2 …)“) – gegen den Ausgangstext erwartet „Karten“, geliefert „Wörter“. Belege: 89 Planer-Tests grün, vitest `Tagesplaene`/`LerntagePanels` grün. Rollengang: kein neues Verhalten, nur Texte; Ersatz = diese Tests plus E2E `tagesplan-schatten`/`lerntage-und-pause` (Labels). Review 🟡: Fehlertext „neuen Wörtern“ übersehen – behoben (zählt).
