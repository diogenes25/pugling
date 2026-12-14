---
tags: [typ/story, status/abgenommen, bereich/motivation, rolle/student]
aliases: [Level-Balken wächst beim Laden von null]
status: abgenommen
prio: P3
art: Defekt
wo: frontend
migration: ""
vertragsbruch: nein
quelle: B-1156
grund: ""
ersetzt_durch: []
---

# B-1885 · Der Level-Balken wächst bei jedem Laden von 0 % auf

Fund 🟡5 aus dem `frontend-reviewer` zu [B-1156](B-1156-lern-level-mit-xp-balken.md) (Nachtlauf j, 2026-12-13). Bewusst
nicht in B-1156 behoben (Zähler-Grenze, Freigabe 3).

## Befund

`LevelChip` (`frontend/src/sohn/LernLevel.tsx`) rendert den Füllstand schon vor dem ersten Laden mit 0 %. Kommt das Level an,
animiert die `width`-Transition von 0 auf den echten Anteil. Das sieht aus wie gerade verdiente XP, obwohl nichts passiert ist.

## Reparatur (Vorschlag)

Den Füllstand erst rendern, wenn `level !== null`, damit nur echte Zuwächse animieren. Daneben aus demselben Review (🟢, ohne
eigene Story): `t` in den Deps von `refreshLevel` lädt bei Sprachwechsel neu; eine spätere Antwort kann eine frühere
überholen; die E2E wählt den Chip über die CSS-Klasse statt über die Rolle.

## Verlauf

- **2026-12-13** — angelegt aus dem Review von B-1156.
- **2026-12-14** — behoben und abgenommen in 513a37c4 (Nachtlauf G): Füllstand nur bei geladenem Level, Antworten überholen sich nicht (Zähler), `t` nicht mehr in den Deps; Tests „zeigt vor dem Laden … keinen Füllstand“ (Probe: Fill immer rendern → rot) und „lässt eine ältere Antwort die jüngere nicht überholen“ (Probe → rot). Review: `frontend-reviewer` kein 🟡/🔴 (drei 🟢 ohne Zählung).
