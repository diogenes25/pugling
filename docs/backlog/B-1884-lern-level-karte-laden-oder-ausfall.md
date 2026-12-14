---
tags: [typ/story, status/abgenommen, bereich/vater-web, rolle/supervisor]
aliases: [Lern-Level-Karte im Kind-Hub ohne LadenOderAusfall]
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

# B-1884 · Die Lern-Level-Karte im Kind-Hub folgt nicht dem Muster `LadenOderAusfall`

Fund 🟡4 aus dem `frontend-reviewer` zu [B-1156](B-1156-lern-level-mit-xp-balken.md) (Nachtlauf j, 2026-12-13). Bewusst
nicht in B-1156 behoben (Zähler-Grenze, Freigabe 3).

## Befund

`LernLevelKarte` (`frontend/src/vater/VaterKindUebersicht.tsx`) zeigt `ListenAusfall` und daneben ein eigenes „Lade…“ unter
`!level.error`. Die Regel aus `frontend/CLAUDE.md` (B-369, B-1745) verlangt dort `LadenOderAusfall` mit `inhaltBereit(level)`:
während „Erneut laden“ kann sonst der alte Inhalt neben dem Ausfall stehen.

## Reparatur (Vorschlag)

Auf `LadenOderAusfall` umstellen wie die Nachbarkarten der Seite; den Fall „Ausfall während Erneut laden“ im
`VaterKindUebersicht.test.tsx` zusichern.

## Verlauf

- **2026-12-13** — angelegt aus dem Review von B-1156.
- **2026-12-14** — behoben und abgenommen in 513a37c4 (Nachtlauf G): Karte auf `LadenOderAusfall` + `inhaltBereit`; Test „lässt den Ausfall stehen, während Erneut laden läuft“, gegen den alten Stand (HEAD~) rot (1 failed), mit der Reparatur grün. Review: `frontend-reviewer` kein 🟡/🔴 (drei 🟢 ohne Zählung).
