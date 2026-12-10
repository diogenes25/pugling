---
tags: [typ/story, status/ausformuliert, bereich/klassenarbeit]
aliases: []
status: ausformuliert
prio: P3
art: Aufräumen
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

# B-1574 · Vorbereitungsfenster: Testlücken bei Grenzen, PATCH, Rolle und gleichzeitigem Abgleich

**User Story.** Als Entwickler möchte ich, dass die Regeln des Vorbereitungsfensters von Tests gehalten werden, damit eine
Änderung sie nicht lautlos aufweicht.

**Ist-Stand.**

- Obergrenze 61 nicht getestet. `Fenster_Ausserhalb_Des_Bereichs_Wird_Abgewiesen` (`VorbereitungsPflichtTests.cs:655`) prüft nur −1, und nur im POST.
- Validierung im PATCH (`KlassenarbeitenController.cs:218`): kein Test mit ungültigem Wert (`PatchSemanticsTests.cs:286` prüft nur `clearPrepWindow`).
- Rolle: `RollenschnittTests.cs:50` prüft PATCH als Lehrer-Konto, nicht als Kind.
- Gleichzeitiger Abgleich: Der Anspruch auf den Start per `ExecuteUpdateAsync` (`ClassTestPrepService.cs:236-238`) und das Nachziehen (`:265-267`) haben keinen Test mit parallelen Abgleichen. Eine Mutante, die den Anspruch entfernt, bleibt grün.

**Akzeptanzkriterien (Entwurf).**

1. Tests für 61 und 62 im POST und PATCH, für einen ungültigen Wert im PATCH und für ein Kind, das PATCHt (→ 403).
2. Ein Test mit zwei gleichzeitigen Abgleichen. Er legt genau eine Position je Kandidat an und wird rot, sobald der Anspruch fehlt (Mutantenprobe belegt das).

## Verlauf

- **2026-12-09** — aus [B-944](B-944-vorbereitungs-pflicht-restpunkte.md) herausgelöst (Nachtlauf a, Protokoll [pm-sitzung-2026-12-09-a.md](../pm-sitzung-2026-12-09-a.md)); Ist-Stand am Code des Branches `claude/nachtlauf-2026-12-09-a-a1db3e` geprüft.
