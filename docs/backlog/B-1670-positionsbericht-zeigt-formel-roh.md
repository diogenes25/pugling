---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/supervisor]
aliases: [Positionsbericht zeigt Formel roh]
status: abgenommen
prio: P3
art: Defekt
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-10-c.md
grund: ""
ersetzt_durch: []
nachgeschaut: "2026-12-11"
wartet_auf: ""
---

# B-1670 · Der Positionsbericht zeigt Inhalt und Lösung einer Formel-Karte roh

`frontend/src/vater/PlanPositions.tsx:1171-1172` (Bericht einer Position: „Inhalt“, „Lösung“) und `:1214-1215` (Nacharbeit:
„Vorgabe“, „Lösung“) setzen `prompt`, `answer` und `remediation.cue` als Zeichenkette; `schreibweise` (`:1138`) ebenso. Eine
Mathe-Karte steht dort als LaTeX. Vorbild: `MathText` wie im Testmodus (`ExercisePreviewModal.tsx:354`).

Abgetrennt aus [B-1603](B-1603-lernstand-verlauf-zeigt-formel-roh.md): dort ging es um die Antwort des Kindes; dies ist
Katalog-Inhalt in einer anderen Ansicht.

## User Story

Als **Vater** möchte ich im Bericht einer Position Inhalt und Lösung einer Mathe-Karte gesetzt sehen, damit ich weiß, was
das Kind gerade übt.

## Entscheidungen

1. **`MathText` an allen fünf Zellen und an der Schreibweise-Zeile** (`schreibweise` bleibt eine Zeichenkette, gesetzt wird sie
   beim Anzeigen). Begründung: `MathText` lässt Text ohne `$` als nackten Textknoten – jede Vokabelzeile bleibt, wie sie ist.
   Kosten: keine.
2. **`PositionReportPanel` wird exportiert**, damit ein Komponententest ihn rendern kann. Kosten: ein Export mehr.

## Akzeptanzkriterien

1. Im Positionsbericht stehen `prompt` und `answer` einer Formel-Karte gesetzt. *Rot, wenn:* eine der beiden Zellen roh bleibt.
2. Die Schreibweise-Zeile („geschrieben: … → …“) setzt die Formel. *Rot, wenn:* `sw` als Zeichenkette ausgegeben wird.
3. Im Nacharbeit-Bericht stehen `remediation.cue` und `answer` gesetzt. *Rot, wenn:* eine der beiden roh bleibt.

## Schätzung

- **Größe XS**, `wo: frontend`, keine Migration, kein Vertragsbruch.
- **Testweg:** neuer Vitest `PlanPositions.bericht.test.tsx` (Abruf gefälscht), Mutante je Zelle.

## Verlauf

- **2026-12-10** — angelegt im Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-10-c.md)), Grep zu B-1603.
- **2026-12-10** — allein gegrillt (Defekt), geschätzt XS; in Sprint 1 der Spur c aufgenommen.
- **2026-12-10** — gebaut und **abgenommen** im Nachtlauf Spur c, Sprint 1. AK 1/2 → `PlanPositions.bericht.test.tsx`
  „setzt Inhalt, Schreibweise und Lösung“ (Mutanten P1, P2, P3 rot); AK 3 → „Nacharbeit-Bericht“ (P4, P5 rot). Rollengang
  maschinell: E2E `nacharbeit-bis-erledigt` passed (Bericht einer Position mit Nacharbeit).
- **2026-12-11** — nachgeschaut im Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-11-c.md)): AK 1/2 an `PlanPositions.tsx:1173-1174` (`prompt`, Schreibweise, `answer` über `MathText`), AK 3 an `:1216-1217`; Grep roher `{x.prompt|answer|cue|…}` im Vater-Web: nur Editoren und Freitexte. Kein Befund.
