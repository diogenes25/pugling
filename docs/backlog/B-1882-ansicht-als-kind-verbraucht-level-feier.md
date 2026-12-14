---
tags: [typ/story, status/abgenommen, bereich/motivation, rolle/student, rolle/supervisor]
aliases: [Ansicht als Kind verbraucht die Level-Feier]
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

# B-1882 · „Ansicht als Kind“ verbraucht die Level-Feier des Kindes

Fund 🟡2 aus dem `frontend-reviewer` zu [B-1156](B-1156-lern-level-mit-xp-balken.md) (Nachtlauf j, 2026-12-13). Bewusst
nicht in B-1156 behoben: der Fünf-Funde-Zähler (Freigabe 3) stand nach dem 🔴 bei 5.

## Befund

`SohnApp.refreshLevel` (`frontend/src/sohn/SohnApp.tsx`) entscheidet über die Feier und schreibt die Marke
`pugling.learnLevel.<childId>` auch dann, wenn der Vater die Arcade über „Ansicht als Kind“ öffnet. Öffnet der Vater sie am
selben Gerät nach einem Aufstieg, sieht **er** die Feier, und das Kind bekommt sie danach nicht mehr.

## Reparatur (Vorschlag)

Wie bei den Nachbarn `LobOverlay.tsx:41` und `AbbuchungsHinweis.tsx:33`: unter `ansicht` weder feiern noch die Marke schreiben.
Test: ein Komponenten- oder E2E-Fall „Ansicht als Kind nach Aufstieg → Marke unverändert“.

## Verlauf

- **2026-12-13** — angelegt aus dem Review von B-1156.
- **2026-12-14** — behoben und abgenommen in 513a37c4 (Nachtlauf G): `useLernLevel`: unter `ansicht` weder Feier noch Marke; `LernLevel.test.tsx` „feiert in der Ansicht als Kind nicht…“, Probe `if (ansicht) return;` entfernt → rot (1 failed). Review: `frontend-reviewer` kein 🟡/🔴 (drei 🟢 ohne Zählung).
