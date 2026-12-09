---
tags: [typ/story, status/ausformuliert, bereich/klassenarbeit]
aliases: []
status: ausformuliert
prio: P3
art: Defekt
groesse: ""
wo: "backend"
migration: ""
vertragsbruch: ""
quelle: "B-944 (geteilt im Nachtlauf a 2026-12-09, Befunde am Code geprüft)"
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1571 · Vorschau und Start der Vorbereitung rechnen die Tagesdosis verschieden

**User Story.** Als Vater möchte ich, dass die Karten je Tag in der Klassenarbeits-Liste dieselbe Zahl sind, die das Kind
nach dem Start der Vorbereitung täglich spielen muss, damit ich die Last vor dem Anlegen richtig einschätze.

**Ist-Stand.** Die Vorschau teilt durch das ganze Fenster: `DailyCards(c, WindowOf(k))`
(`Services/Shared/ClassTestPrepService.cs:161`). Der Start teilt durch die Resttage: `days = ScheduledDate − today`,
`DailyCards(c, days)` (`:315`, `:320`).

**Die echte Lücke.** Eine Arbeit, die 3 Tage vorher angelegt wird (Fenster 7), oder eine Vorbereitung, die spät startet, zeigt
ceil(n/7) Karten und verlangt danach ceil(n/3).

**Akzeptanzkriterien (Entwurf).**

1. Vor dem Start rechnet die Vorschau mit denselben Tagen, die der Start an diesem Tag nähme (`min(Fenster, Resttage)`).
2. Regressionstest: Arbeit 3 Tage voraus, Fenster 7. Die Vorschau zeigt dieselbe Zahl wie `NewItemsPerDay` der angelegten Position.

**Offene Punkte.**

- Welche Zahl soll die Vorschau zeigen, solange das Fenster noch nicht offen ist? Vorschlag: die Dosis am ersten Fenstertag, denn dann startet die Vorbereitung.

## Verlauf

- **2026-12-09** — aus [B-944](B-944-vorbereitungs-pflicht-restpunkte.md) herausgelöst (Nachtlauf a, Protokoll [pm-sitzung-2026-12-09-a.md](../pm-sitzung-2026-12-09-a.md)); Ist-Stand am Code des Branches `claude/nachtlauf-2026-12-09-a-a1db3e` geprüft.
