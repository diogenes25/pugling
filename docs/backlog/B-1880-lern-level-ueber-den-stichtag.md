---
tags: [typ/story, status/idee, bereich/motivation, rolle/student, rolle/supervisor]
aliases: [Lern-Level über den Stichtag]
status: idee
prio: P2
art: Frage
wo: beides
migration: ""
vertragsbruch: nein
quelle: B-1156
grund: ""
ersetzt_durch: []
---

# B-1880 · Soll das Lern-Level den Stichtag überleben?

Fund aus dem Backend-Review von [B-1156](B-1156-lern-level-mit-xp-balken.md) (Nachtlauf j, 2026-12-13), nicht entschieden.

## Frage

Das Lern-Level wird nach Entscheidung 1 von B-1156 beim Lesen aus dem Bestand gerechnet und nicht gespeichert. Der
Stichtag (B-737, `PlannerCutoffService.RunAsync`, `backend/Pugling.Api/Services/Supervisor/PlannerCutoffService.cs:76-78`)
löscht aber genau diesen Bestand: Testversuche, Übungssitzungen samt Antworten und die Pläne samt erfüllten Pflichten. Nach
dem Umschalten auf „verbindlich“ fällt das Kind darum auf Level 1 mit etwa 0 XP zurück – entgegen der Entscheidung 4 von
B-1156 („das Level sinkt nie“). Für die Leiter (B-221) bucht der Stichtag vorher jede erreichte Stufe; für das Lern-Level
gibt es nichts Entsprechendes.

Dazu im Frontend: die am Gerät gemerkte Marke (`pugling.learnLevel.<childId>`) bleibt auf dem alten Level. Das Kind steigt
danach durch die Level 2 … n, ohne dass eine Feier kommt, bis es die alte Marke überholt.

Zu entscheiden:

1. **XP-Untergrenze am Kind** (etwa `LearnXpCarried`), die der Stichtag vor dem Löschen schreibt und die Rechnung dazuzählt.
   Kostet eine Migration (Kette verlängern), widerspricht dem „nichts gespeichert“ aus Entscheidung 1 nur an dieser einen
   Stelle.
2. **Zurücksetzen ist gewollt:** der Stichtag ist ein Neuanfang wie bei Serie und Turm-Trophäen. Dann die Marke am Gerät
   mit zurücksetzen (sonst fehlen die Feiern beim zweiten Aufstieg) und den Satz „sinkt nie“ in B-1156 einschränken.

Stand am 2026-12-13: Vertrag (`LearnLevelResponse`) und Service-Doku nennen den Stichtag als einzige Stelle, an der das Level
fällt. Ob für Theodor und Friedrich der Stichtag schon gelaufen ist, steht im Protokoll `docs/pm-sitzung-2026-12-13-j.md`.

## Verlauf

- **2026-12-13** — angelegt aus dem `pugling-reviewer`-Fund 1 zu B-1156 (🟡), als Entscheidung an den Vater (Freigabe 8:
  nicht selbst entschieden).
