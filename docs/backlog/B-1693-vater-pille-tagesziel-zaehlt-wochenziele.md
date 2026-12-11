---
tags: [typ/story, status/abgenommen, bereich/supervisor, rolle/supervisor]
aliases: [Pille Tagesziel gegen Ziele-Zeile]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-11.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1636]
nachgeschaut: ""
wartet_auf: ""
---

# B-1693 · Die Pille „Tagesziel“ auf der Vater-Startseite zählt die Wochenziele mit

Fund aus der Nachschau von Sprint 204 (`pugling-reviewer`, 🟢), am Code bestätigt: `VaterDashboard.tsx:156-159`
entscheidet die Pille über `c.goalsTotal` und `c.dutyDone`, beide samt Wochenzielen. Seit B-1636 steht darunter
„Ziele heute n/m · Woche n/m“.

- Drei Tagesziele erfüllt, ein Wochenziel offen: Zeile „Ziele heute 3/3 · Woche 0/1“, Pille „dran“ bzw. „offen“
  statt „✓ Tagesziel geschafft“.
- Nur Wochenziele: die Pille sagt nie „kein Tagesziel“.

Die Logik der Pille ist älter; B-1636 hat den Widerspruch sichtbar gemacht. Zu entscheiden beim Ausformulieren: Pille
aus `dailyGoalsTotal`/`dailyGoalsMet` ableiten oder die Pille umbenennen. Achtung: `erfolg` (Hervorhebung, B-377
Entscheidung 8) hängt ebenfalls an `dutyDone`.

## User Story

Als **Vater** möchte ich auf meiner Startseite „✓ Tagesziel geschafft“ sehen, sobald mein Kind seine Tagesziele geschafft
hat – auch wenn ein Wochenziel noch läuft –, damit Pille und Zeile „Ziele heute 3/3 · Woche 0/1“ dasselbe sagen und ich
das Kind für den geschafften Tag lobe.

## Ist-Stand am Code

- `frontend/src/vater/VaterDashboard.tsx:156-159`: `goalsTotal === 0` → „kein Tagesziel“, `dutyDone` → „✓ Tagesziel
  geschafft“, `practiced` → „dran“, sonst „offen“. `:150` `erfolg = c.dutyDone` (Hervorhebung, „Loben“ als Hauptknopf).
- `dutyDone` ist „jedes Ziel aller Pläne erfüllt“: `PositionProgressService.cs:686` (`goalsTotal > 0 && goalsMet == goalsTotal`).
- Die Aufteilung liegt schon im Vertrag (`ChildDay.dailyGoalsTotal/Met`, `weeklyGoalsTotal/Met`, B-1636, `:681-682`).
- B-1636 Entscheidung 1 (Vater, 2026-12-10): ein Kind nur mit Wochenzielen zeigt seine Woche statt „kein Tagesziel“; die
  Pille behält ihren Namen. Gehalten von `VaterDashboard.test.tsx:76`.

## Die echte Lücke

Nur der erste Spiegelstrich ist ein Defekt. Der zweite („nur Wochenziele: nie ‚kein Tagesziel‘“) ist die Entscheidung 1
von B-1636 und bleibt.

## Offene Punkte

1. ~~Pille aus den Tageszielen ableiten oder umbenennen?~~ → Entscheidung 1.
2. ~~Folgt die Hervorhebung `erfolg`?~~ → Entscheidung 2.
3. ~~Ändert sich die Sohn-Seite mit?~~ → Entscheidung 3.

## Entscheidungen

Allein gegrillt (Defekt, Freigabe 1), gebunden an B-1636 Entscheidung 1.

1. **„Geschafft“ heißt die Tagesziele, wo es welche gibt.** Ein Kind mit Tageszielen hat sein Tagesziel geschafft, wenn alle
   Tagesziele erfüllt sind (`dailyGoalsMet === dailyGoalsTotal`); ein Kind nur mit Wochenzielen wie bisher, wenn alle Ziele
   erfüllt sind (`dutyDone`). „dran“/„offen“/„kein Tagesziel“ bleiben. *Begründung:* Umbenennen schließt B-1636 E1 aus; die
   Auswahl folgt derselben Logik wie `RewardObligations` (Tagesziele, sonst alle). *Kosten:* an einem Tag „Tage fertig,
   Woche offen“ steht beim Vater ✓, beim Sohn kein „Heute geschafft“ (Entscheidung 3).
2. **`erfolg` liest dieselbe Funktion.** B-377 Entscheidung 8 trennte „geschafft“ von „geübt“, nicht Tag von Woche; ihr Test
   heißt „hebt nur die Zeile mit geschafftem Tagesziel hervor“. *Begründung:* eine grüne Pille in einer nicht
   hervorgehobenen Zeile wäre der nächste Widerspruch. *Kosten:* keine.
3. **Die Sohn-Seite bleibt** (`SohnHome.tsx:137`, „✓ Heute geschafft!“ an `dutyDone`). Sie verspricht den ganzen Tag, zeigt
   die Wochenziele daneben getrennt und ist nicht Gegenstand dieses Funds. *Kosten:* zwei Wörter für zwei Dinge.

## Akzeptanzkriterien

1. Tagesziele 3/3, Wochenziel 0/1 (`dutyDone: false`): Pille „✓ Tagesziel geschafft“, Zeile hervorgehoben, „Loben“ Hauptknopf.
   *Rot, wenn:* Pille oder `erfolg` an `dutyDone` hängen.
2. Nur Wochenziele, 0/1 offen (`dailyGoalsTotal: 0`): **nicht** „geschafft“. *Rot, wenn:* `dailyMet === dailyTotal` ohne
   Blick auf `dailyTotal > 0` gilt (0 = 0).
3. Nur Wochenziele, 1/1 erfüllt (`dutyDone: true`): „✓ Tagesziel geschafft“ wie bisher. *Rot, wenn:* nur noch Tagesziele zählen.
4. Bestand bleibt: 2/3 heute, 1/1 Woche, geübt → „dran“, nicht hervorgehoben; ohne Ziel → „kein Tagesziel“.

## Schätzung

- **Größe S**, `wo: frontend`, keine Migration, kein Vertragsbruch (Felder liegen seit B-1636 im Vertrag).
- **Risiken:** keine Datenänderung; einziger weiterer Leser derselben Zahl im Vater-Web ist `erfolg`.
- **Angriffsplan:** Funktion `tageszielGeschafft(c)` exportiert in `VaterDashboard.tsx`; Pille und `erfolg` lesen sie.
- **Testweg:** Vitest `VaterDashboard.test.tsx` (AK 1–3, Mutanten je AK), E2E `vater-tagesziel-woche.spec.ts` als Rollengang
  (echtes Kind mit Tages- und Wochenziel, Tagesziel per Test erfüllt), `lob`, `heute-dran-nach-antworten` als Zeugen.

## Verlauf

- **2026-12-11** — angelegt aus der Nachschau (PM-Sitzung 2026-12-11).
- **2026-12-11** — ausformuliert, allein gegrillt (Defekt, Freigabe 1) und geschätzt S im Nachtlauf Spur c
  ([Protokoll](../pm-sitzung-2026-12-11-c.md)); zweiter Spiegelstrich ist B-1636 E1, kein Defekt.
- **2026-12-11** — gebaut im Nachtlauf Spur c, Sprint 1. Rote Probe `VaterDashboard.test.tsx` „Tagesziel geschafft trotz offenem
  Wochenziel“: erwartet 1 rot (AK 1) + 2 grün (Gegenfälle AK 2/3), gemessen 1 rot / 20 grün.
  - AK 1, Tage 3/3 + Woche 0/1, Pille → Fall „Tagesziele 3/3 …“, Mutante F3 (`: c.dutyDone ?` an `VaterDashboard.tsx:166`) rot;
    Hervorhebung/Loben → derselbe Fall, Mutante F2 (`erfolg = c.dutyDone`, `:159`) rot.
  - AK 2, nur Woche 0/1 → Fall „nur ein offenes Wochenziel“, Mutante F4 (`dailyMet === dailyTotal` ohne `> 0`, `:146`) rot.
  - AK 3, nur Woche 1/1 → Fall „nur ein erfülltes Wochenziel“, Mutante F5 (`: false` statt `: c.dutyDone`, `:146`) rot.
  - AK 4 → Bestandsfälle B-749 („Tagesziel geschafft“ bei Theodor 2/2) und B-377 (Friedrich 2/3 nicht hervorgehoben) grün.
  - Reviews: `frontend-reviewer` + `web-design-guidelines` – keine 🔴/🟡; 🟢 verwaiste JSDoc behoben (ohne Zählung).
- **2026-12-11** — **abgenommen**. Rollengang maschinell: E2E `vater-tagesziel-woche` passed (echtes Kind, Tagesziel erfüllt,
  Wochenziel offen → Pille geschafft, `data-erfolg`, Loben lime), Zeugen `heute-dran-nach-antworten`, `lob`, `muenzen-heute`
  passed (Ports 5203/5193, 10 passed). Commit siehe Branch `claude/nachtlauf-2026-12-11-c-640c2f`.
