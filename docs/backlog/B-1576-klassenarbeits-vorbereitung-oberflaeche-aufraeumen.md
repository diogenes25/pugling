---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit, rolle/supervisor]
aliases: []
status: abgenommen
prio: P3
art: Aufräumen
groesse: "S"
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

## Grill-Entscheidungen (autonom, Aufräumen, Nachtlauf a 2026-12-10)

1. **Eine Beschriftung:** beide Felder heißen „Vorbereitung (Tage)“ und tragen das ⓘ mit dem neuen Hilfethema `prepWindow`. Den Standard nennt im Editor der Platzhalter („Standard 7“), nicht die Beschriftung. Der Hilfetext sagt, was passiert: ab wann geübt wird, leer = Standard, 0 = aus, höchstens 60.
2. **Eine Prüfung:** `fensterGueltig(text)` neben `fensterWert`; beide Formulare sperren ihren Knopf damit, und `create` bricht bei ungültigem Wert stumm ab (wie bei leerem Titel, B-380).
3. **Editor nur bei geplanten Arbeiten** (`status === "Planned"`), wie `VorbereitungsZelle` und `BereitschaftZeile`.
4. **E2E:** `exact: true` an jeder Fenster-Beschriftung; der Rollenwechsel entfernt das Token (`localStorage.removeItem("pugling.token")`) statt `clearCookies()`. `localStorage.clear()` nicht, weil es den globalen Widget-Schalter mitlöschen würde. `schwache-woerter-zuweisen.spec.ts` leert schon den Speicher und bleibt unberührt.
5. **Akzeptanzkriterien gelten so, wie sie oben stehen.** Größe S. Kein Backend, keine Migration.

## Verlauf

- **2026-12-09** — aus [B-944](B-944-vorbereitungs-pflicht-restpunkte.md) herausgelöst (Nachtlauf a, Protokoll [pm-sitzung-2026-12-09-a.md](../pm-sitzung-2026-12-09-a.md)); Ist-Stand am Code des Branches `claude/nachtlauf-2026-12-09-a-a1db3e` geprüft.
- **2026-12-11** — autonom gegrillt und geschätzt (S), Nachtlauf a Sprint 2, Protokoll [pm-sitzung-2026-12-10-a.md](../pm-sitzung-2026-12-10-a.md).
- **2026-12-11** — rote Probe (Vitest, vor dem Fix): „gleiche Beschriftung“ **erwartet 2 Felder, gemessen 1**; „Bereich im Anlege-Formular“ bei „61“ **erwartet gesperrt, gemessen frei**; „kein Editor bei geschriebener Arbeit“ **erwartet kein „Fenster speichern“, gemessen eins**.
- **2026-12-11** — gebaut: `FENSTER_LABEL` + `FieldLabel topic="prepWindow"` in beiden Formularen, `fensterGueltig` sperrt Knopf und Enter des Anlege-Formulars wie den Editor, Editor nur bei `Planned`, Platzhalter „Standard N“; E2E mit `exact`/Platzhalter und `abmelden(page)` (`e2e/helpers.ts`) statt `clearCookies()`. AK 1 → `VaterClassTests.test.tsx` „beide Felder heißen gleich…“, „das Anlege-Formular prüft den Bereich…“; AK 2 → „bei Status %s gibt es keinen Fenster-Editor“ + Gegenprobe; AK 3 → die zwei E2E-Specs. Mutanten 9/9 rot (Tabelle im Protokoll).
- **2026-12-11** — `frontend-reviewer`: 6× 🟢, keiner 🟡/🔴. Eingearbeitet ohne Zählung: `aria-label` am Editor-Formular, Halbsatz „sofern im Fach ein Plan läuft“, Test in zwei Fälle geteilt, `abmelden`-Helfer. Bewusst nicht: Standard im Anlege-Platzhalter (kein Wert vor der ersten Arbeit) und Hinweis neben gefülltem Feld (Grill-Entscheidung 1).
- **2026-12-11** — Rollengang: E2E `klassenarbeit-vorbereitung.spec.ts` (Vater legt mit 12 Tagen an, sieht „etwa 2 Karten je Tag“, Sohn findet die Pflicht auf dem Pfad) und `klassenarbeit-stoff-dicht.spec.ts` (Vater speichert 11 Tage im Editor, Sohn sieht nur die erlaubte Übung) auf eigenen Ports 5202/5175 – **2 passed**; Vitest gesamt 1924/1924. **Abgenommen.**
