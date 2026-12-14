---
tags: [typ/story, status/abgenommen, bereich/motivation, bereich/a11y, rolle/student]
aliases: [Level-Aufstieg ohne Ansage]
status: abgenommen
prio: P2
art: Defekt
wo: frontend
migration: ""
vertragsbruch: nein
quelle: B-1156
grund: ""
ersetzt_durch: []
---

# B-1883 · Der Level-Aufstieg erreicht Screenreader und „Bewegung reduzieren“ nicht

Fund 🟡3 aus dem `frontend-reviewer` zu [B-1156](B-1156-lern-level-mit-xp-balken.md) (Nachtlauf j, 2026-12-13). Bewusst
nicht in B-1156 behoben (Zähler-Grenze, Freigabe 3).

## Befund

Die Feier läuft über `CelebrationLayer`, der `aria-hidden` ist und bei „Bewegung reduzieren“ ganz wegfällt (B-151). Der
Aufstieg ist dann nur noch am `aria-label` des Level-Chips ablesbar, das niemand ansagt.

## Reparatur (Vorschlag)

Beim Aufstieg zusätzlich eine `role="status"`-Ansage („Lern-Level N!“), wie `SavedNotice` es für verlassene Bildschirme tut.

## Verlauf

- **2026-12-13** — angelegt aus dem Review von B-1156.
- **2026-12-14** — behoben und abgenommen in 513a37c4 (Nachtlauf G): `<p role="status" class="sr-only">` in `SohnApp`, Text beim Aufstieg; Test „sagt den Aufstieg an“, Probe `setAnsage` entfernt → rot. Review: `frontend-reviewer` kein 🟡/🔴 (drei 🟢 ohne Zählung).
