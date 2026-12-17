---
tags: [typ/story, status/abgenommen, bereich/punkte, rolle/supervisor, rolle/student]
aliases: []
status: abgenommen
prio: P3
art: Frage
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-h.md
unverifiziert: true
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1481 · Dieselbe Zahl, zwei Worte: „Zielbonus gesamt“ beim Vater, „Punkte im Plan“ beim Sohn

Seit [B-955](B-955-muenzen-und-zielbonus-gleiche-worte.md) Entscheidung 2 heißt `ProgressView.TotalPoints` in der Sohn-App „Punkte im Plan“.
Die Vater-Plan-Seite zeigt dieselbe Zahl als „Zielbonus gesamt“ (`frontend/src/vater/VaterPlanDetail.tsx:93`). B-955 wollte „ein Wort, eine Zahl,
überall“ – hier gilt jetzt das Umgekehrte (ein Zahl, zwei Worte). Frage an den Vater: angleichen (welches Wort?) oder bewusst verschieden lassen,
weil der Vater die Herkunft (Zielbonus) und der Sohn den Stand sieht?

Bewusst nicht in B-955 mitgenommen: die Entscheidung dort betraf nur den Chip der Sohn-App.

## Entscheidungen

1. **Ein Wort, eine Zahl: Der Vater sieht „Punkte im Plan“, wie der Sohn.** Begründung: B-955 will dasselbe Wort für dieselbe Zahl (`ProgressView.TotalPoints`); die Herkunft „Zielbonus“ steht weiter in der Spalte „Zielbonus“ der Tagestabelle direkt darunter. Kosten: die Karte verliert den Hinweis, dass es nur der Bonus und nicht alle Münzen ist – „Punkte“ gegen „Münzen“ trägt diesen Unterschied schon (B-955).

## Verlauf

- **2026-12-03** — angelegt im Nachtlauf h beim Grillen von B-955.
- **2026-12-14** — Nachtlauf 2/B ([Protokoll](../pm-sitzung-2026-12-14-b2.md)), Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten: Entscheidung 1 getroffen und gebaut (`VaterPlanDetail.tsx`, `e2e/full-flow.spec.ts` zieht nach). Rollengang: reine Beschriftung, Ersatz = E2E-Zusicherung `full-flow` (Text nur nachgezogen, nicht gelaufen, siehe Protokoll).

## Entscheidungen (Fortsetzung)

Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten:

1. **Angleichen auf das Wort des Sohns: „Punkte im Plan“.** Begründung: B-955 wollte „ein Wort, eine Zahl, überall“; der Vater
   findet die Herkunft über den Hover-Hinweis „Summe der Zielboni der Positionen“ und die Spalte „Zielbonus“ direkt darunter.
   Kosten: ein Label und eine E2E-Zusicherung (`full-flow.spec.ts`).

## Verlauf (Fortsetzung)

- **2026-12-14** — Frage nach Empfehlung entschieden und gebaut (Nachtlauf 2/F): Karte in `VaterPlanDetail.tsx` heißt „Punkte im Plan“
  mit `title`-Hinweis; `full-flow.spec.ts` nachgezogen (nicht gelaufen, Vitest `src/vater` 876/876 grün, `tsc -b` sauber).
