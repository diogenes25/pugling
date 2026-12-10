---
tags: [typ/story, status/ausformuliert, bereich/klassenarbeit, rolle/supervisor]
aliases: []
status: ausformuliert
prio: P3
art: Aufräumen
groesse: ""
wo: "frontend"
migration: ""
vertragsbruch: ""
quelle: "B-944 (geteilt im Nachtlauf a 2026-12-09, Befunde am Code geprüft)"
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1576 · Klassenarbeits-Vorbereitung: Oberfläche und E2E aufräumen

**User Story.** Als Vater möchte ich die Vorbereitungs-Einstellung überall gleich benannt und gleich geprüft sehen, damit ich
nicht rätseln muss, ob zwei Felder dasselbe meinen.

**Ist-Stand** (`frontend/src/vater/VaterClassTests.tsx`):

- Zwei Beschriftungen für dieselbe Einstellung: „Vorbereitung (Tage)“ (`:117`) und „Vorbereitung (Tage, leer = Standard N)“ (`:270`). In `fieldHelp.ts` gibt es keinen Eintrag dazu.
- Das Anlege-Formular prüft den Bereich nur per HTML `min`/`max` (`:118`). Die Sperre fragt nur Titel und Termin ab (`:121`). Der `FensterEditor` prüft dagegen mit `gueltig` (`:259`).
- Den Fenster-Editor gibt es auch bei geschriebenen Arbeiten (`:146-147`, `:330` ohne Statusprüfung).
- E2E: `e2e/klassenarbeit-vorbereitung.spec.ts:51` nutzt `getByLabel("Vorbereitung (Tage)")` ohne `exact` (Teiltreffer auf die Editor-Beschriftung). `clearCookies()` an `:75` und in `klassenarbeit-stoff-dicht.spec.ts:88` tut nichts, weil die Sitzung im `localStorage` liegt (`src/lib/api.ts:47-51`).

**Akzeptanzkriterien (Entwurf).**

1. Eine Beschriftung mit Feldhilfe, und beide Formulare prüfen den Bereich gleich.
2. Kein Fenster-Editor bei geschriebenen oder abgesagten Arbeiten.
3. E2E mit `exact`, Rollenwechsel ohne das wirkungslose `clearCookies()` (eigener Kontext oder `localStorage` leeren).

## Verlauf

- **2026-12-09** — aus [B-944](B-944-vorbereitungs-pflicht-restpunkte.md) herausgelöst (Nachtlauf a, Protokoll [pm-sitzung-2026-12-09-a.md](../pm-sitzung-2026-12-09-a.md)); Ist-Stand am Code des Branches `claude/nachtlauf-2026-12-09-a-a1db3e` geprüft.
