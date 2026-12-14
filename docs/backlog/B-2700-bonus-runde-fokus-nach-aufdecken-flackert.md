---
tags: [typ/story, status/abgenommen, bereich/test, rolle/student]
aliases: [Bonus-Fokus-Test flackert]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-14-g.md
grund: ""
ersetzt_durch: []
---

# B-2700 · `SohnBonus.test.tsx` „nach Aufdecken steht der Fokus auf dem ersten Urteil“ flackert

Gefunden im vollen Vitest-Lauf des Nachtlaufs G (1 von 2 Läufen rot, einmal auch in `src/sohn` allein). **Kein Lastproblem, ein echter Rennfall:**
in der Bonus-Runde (`SohnBonus.tsx`) setzt „Aufdecken“ die Fokus-Absicht und `revealed` zugleich; lief der Fokus-Effekt durch eine andere Abhängigkeit
(`run`) einmal dazwischen mit `revealed=false`, verbrauchte er die Absicht an der unaufgedeckten Karte, und der Fokus fiel auf `<body>`.

## Messung

Einzeltest, 30–40 Wiederholungen: vorher 1/6, 2/6 (unter Last), 9/30 Fehlschläge; Diagnose per `console.log` im Effekt (`revealed=false`, Ziel „Aufdecken“);
nachher **0/40**.

## Verlauf

- **2026-12-14** — angelegt und behoben in f42fc56a (Nachtlauf G): `revealPending`-Marke, der Effekt wartet auf `revealed`. Probe: die Messung oben. `SohnBonus.test.tsx` 38/38.
  Keine Test-Änderung nötig, der bestehende Test trägt die Absicht.
