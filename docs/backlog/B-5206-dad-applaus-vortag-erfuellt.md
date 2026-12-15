---
tags: [typ/story, status/idee, bereich/belohnung, rolle/student]
aliases: []
status: idee
prio: P3
art: Wunsch
groesse: S
wo: beides
migration: nein
vertragsbruch: nein
quelle: "B-4200 Teil 2 / B-773 (Spur g, Nachtlauf 2026-12-15)"
unverifiziert: false
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-5206 · Learning Dad klatscht, wenn der Vortag erfüllt war

Gegenstück zur Abbuchungs-Karte ([B-773](B-773-dad-sequenz-vortag-verfehlt.md)). Braucht ein Server-Signal „der Vortag war erfüllt, noch nicht gefeiert“ – ohne Zustand würde jedes Öffnen klatschen. Entscheidungen (nach Empfehlung, noch nicht gebaut):

1. **Signal statt Zustand ohne Migration:** `GET student/me/penalty-notice`-Nachbar `…/day-praise` liefert `{ day, allMet }` für den **letzten Lerntag mit Pflicht**; das Kind-Web merkt sich „gefeiert für Tag X“ in `localStorage`. Kosten: ein zweites Gerät feiert nochmal – harmlos.
2. **Nur bei mindestens einer Pflicht und allen erfüllt;** ein Tag ohne Pflicht feiert nicht. Clip `applause`, einmal.
3. Kein Kontoeffekt, nie Münzen – nur Dad.

## Verlauf

- **2026-12-15** — angelegt in Spur g aus B-4200 Teil 2; Entscheidungen 1–3 nach Empfehlung, {FREI}
