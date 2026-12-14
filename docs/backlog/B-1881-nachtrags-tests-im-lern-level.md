---
tags: [typ/story, status/verworfen, bereich/motivation, rolle/supervisor, rolle/student]
aliases: [Nachtrags-Tests im Lern-Level]
status: verworfen
prio: P3
art: Frage
wo: backend
migration: nein
vertragsbruch: nein
quelle: B-1156
grund: "Entscheidung 2026-12-14: bleibt wie entschieden (B-542); kein Defekt, keine Änderung"
ersetzt_durch: []
---

# B-1881 · Zählen Nachtrags- und Selbstcheck-Tests als „bestanden“ für Lern-Level, Missionen und Leiter?

Fund aus dem Backend-Review von [B-1156](B-1156-lern-level-mit-xp-balken.md) (Nachtlauf j, 2026-12-13), nicht entschieden.

## Frage

`MetricsService.TestsPassed` (`backend/Pugling.Api/Services/Shared/MetricsService.cs:67-70`) zählt jeden abgeschlossenen
Versuch mit `TestAttempt.CountsAsPassed`. Das Lern-Level (B-1156, 25 XP je Test), die Missionen und die Leiter (B-221) lesen
diese eine Zählung. Sie filtert **nicht**:

- `BySupervisor`: ein Test, den der Vater für das Kind startet (Nachtrag, B-542), zählt für das Kind – ohne die
  Tagesgrenze von zwei Versuchen, die nur für das Kind gilt (`PositionProgressService.cs:230`). Die Ansicht als Kind (B-1442)
  ist dagegen sauber ausgefiltert.
- die Regel der Pflicht (`PositionProgressService.cs:290-293`): ein Selbstcheck-Test auf einer Position ohne
  `RequireTypedTest` und ein Test einer Vorstufe des Aufbau-Wegs zählen ebenfalls.

Heute ist das stimmig mit Münzen und Missionen (der Nachtrag zählt für das Kind, so entschieden in B-542). Zu entscheiden:
bleibt es so, oder filtert `TestsPassed` künftig `!BySupervisor` (und ggf. die Pflicht-Regel) – dann für alle drei Leser
zugleich, weil sie dieselbe Zählung teilen.

## Entscheidung (Nachtlauf G, 2026-12-14)

1. **Es bleibt so: Nachtrags- und Selbstcheck-Tests zählen für Lern-Level, Missionen und Leiter.** Begründung: B-542 hat entschieden,
   dass der Nachtrag des Vaters für das Kind zählt (der Vater trägt nach, was das Kind getan hat); ein Filter `!BySupervisor` träfe
   drei Leser zugleich und machte das Level inkonsistent zu den Münzen. Die XP-Gewichte sind ohnehin ungemessen (B-1156 Entscheidung 2) –
   die Zwei-Wochen-Nachschau am Bestand prüft, ob Nachträge das Level verzerren, und erst dann lohnt ein Filter. Kosten: ein Vater könnte
   per Nachtrag XP „erzeugen“; er hat dazu ohnehin die Münzen in der Hand, es ist kein Anti-Cheat-Loch gegen das Kind.

## Verlauf

- **2026-12-13** — angelegt aus dem `pugling-reviewer`-Fund 2 zu B-1156 (🟡). In B-1156 als gelesene Regel dokumentiert
  (Service-Doku `LearnLevelService`), nicht geändert: eine Änderung träfe Missionen und Leiter mit.
- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten: bleibt wie entschieden, verworfen mit Grund (Nachtlauf G).
