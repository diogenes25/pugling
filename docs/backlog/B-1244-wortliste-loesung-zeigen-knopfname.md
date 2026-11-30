---
tags: [typ/story, status/idee, bereich/training, rolle/student]
aliases: []
status: idee
prio: P3
art: Aufräumen
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: "frontend-reviewer, Merge-Review merge-1129 (2026-11-29)"
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1244 · Sohn-Wortliste: „Lösung zeigen“ nennt das Wort nicht

`frontend/src/sohn/WortZeile.tsx` ([B-1158](B-1158-wissens-prozent-je-vokabel.md)): Der Knopf „Lösung zeigen“ steht in
jeder Zeile gleich (mit `aria-expanded`). Ein Screenreader hört die Zeilen nicht auseinander. Vorschlag:
`aria-label` mit dem Wort über `t()` (Platzhalter, `de.ts`/`en.ts` parallel).

## Verlauf

- **2026-11-29** — angelegt aus dem Merge-Review `merge-1129` (Nachtläufe a–d + B-1158).
