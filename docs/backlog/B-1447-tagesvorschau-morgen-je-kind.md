---
tags: [typ/story, status/idee, bereich/lehrplan, rolle/supervisor]
aliases: [Tagesvorschau morgen je Kind]
status: idee
prio: P1
art: Wunsch
wo: beides
quelle: docs/plan-stundenplan-tagesvorbereitung.md (Chat 2026-12-03, Schritt 2 N3)
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-1447 · Tagesvorschau „morgen“ je Kind

Als **Supervisor** und als **Kind** möchte ich sehen, welche Fächer und welches Thema morgen in der Schule dran sind,
damit das Kind am Abend genau den Stoff für den nächsten Tag übt.

## Ist-Stand am Code (nicht ausformuliert)

- Eine Tagesvorschau „morgen“ ist nicht gefunden. Der Stundenplan wirkt heute nur als Gewichtung der Tagesmission
  (`DailyPlanRules.cs:200`).
- Ein Thema je Schulstunde ist im Code nicht gefunden. Ob WebUntis es liefert, ist nicht geprüft.

## Offen

- Ausformulieren: Quelle des Themas festlegen (WebUntis-Eintrag, sonst Unit des Fachs von Hand). Empfehlung aus dem Plan: WebUntis zuerst, Unit als Fallback.
- Ausgabe für Vater und Kind festlegen.
- Abhängig von B-1445 oder B-1446 (Stundenplan-Quelle).

## Entscheidungen

1. **Thema der Stunde: der WebUntis-Eintrag zuerst, sonst die Unit des Fachs, die von Hand angegeben wird.** Folge: Die
   Zuordnung Fach → Unit muss es als Pflegedaten geben. Kosten: manuelle Pflege je Fach, wenn WebUntis kein Thema liefert.
2. **Stundenplan-Pflicht: zunächst nur ein Vorschlag.** Erst wenn die Tagesvorschau zwei Wochen lang ohne Fehler läuft,
   wird neu entschieden, ob daraus eine Pflicht mit Malus wird (B-621). Folge: Die Tagesvorschau erzeugt keinen Malus.

## Verlauf

- **2026-12-03** — angelegt aus dem Plan `docs/plan-stundenplan-tagesvorbereitung.md`, Schritt 2 (N3). `unverifiziert` bleibt bis zum Ausformulieren.
- **2026-12-03** — Entscheidungen übernommen: alle fünf Empfehlungen aus `docs/fragen-vater-stundenplan-2026-12-03.md`, bestätigt durch den Nutzer (Quelle: Chat 2026-12-03). Stufe bleibt `idee`, bis ausformuliert.
