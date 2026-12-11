---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/student]
aliases: [Tipp-Knopf Kosten und Fokus]
status: abgenommen
prio: P3
art: Aufräumen
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: B-1543
grund: ""
ersetzt_durch: []
nachgeschaut: "2026-12-11"
wartet_auf: ""
---

# B-1600 · Tipp-Knopf: Kosten vorher nennen, Fokus nach einem Fehlschlag zurück

Abgetrennt aus [B-1543](B-1543-tipp-und-formel-feinschliff-frontend.md) (Punkte 1 und 2), weil `SohnPractice.tsx` im
Nachtlauf vom 2026-12-09 im Revier der Spur a lag.

1. Der Tipp-Knopf nennt die Kosten erst nach dem Abruf (`SohnPractice.tsx`, `practice.hintCost`). AK 8 von B-223 verlangt
   genau das; ein `aria-describedby` mit `practice.hintCost` würde sie vorher nennen.
2. Scheitert der Abruf, fällt der Fokus auf `<body>` (der Knopf war `disabled`). Im `catch` den Fokus zurücksetzen.

## User Story

Als **Sohn mit Screenreader** möchte ich hören, was der Tipp kostet, bevor ich ihn hole, und nach einem gescheiterten Abruf
dort weitermachen können, wo ich war.

## Ist-Stand am Code (geprüft 2026-12-10, Spur c, Stand `dea48efb`)

`wartet_auf` ist erledigt: Spur a vom 2026-12-09 ist in `main`. `SohnPractice.tsx:650` – der Knopf „Tipp“ trägt keine
Beschreibung; die Kosten stehen erst nach dem Abruf da (`:646`). `holeTipp` (`:550–562`) setzt im `catch` nur den Toast;
der Knopf war während des Abrufs `disabled`, der Fokus fällt auf `<body>`.

## Entscheidungen

1. **Kosten als Beschreibung des Knopfs** (`aria-describedby` auf ein `hidden`-Element mit `practice.hintCost` samt
   „zählt nicht“ der Ansicht als Kind). Begründung: der Vorschlag der Story; sichtbar ändert sich nichts. Kosten: der
   Bestandstest `SohnPractice.test.tsx:530` sucht den Kostentext im ganzen DOM und findet die Beschreibung – er wird auf die
   sichtbare Tippzeile (`div.sub`) eingeengt (im Brief vorhergesagt).
2. **Nach einem Fehlschlag zurück auf den Knopf**, sobald die Sperre fällt (Effekt nach `action.busy`, Muster
   `fokusNachTipp`) – nur, wenn der Fokus wirklich auf `<body>` gefallen ist (Review-🟢: wer inzwischen ins Antwortfeld
   getippt hat, bleibt dort). Begründung: der Knopf bleibt für den zweiten Versuch stehen (B-223 AK 8). Kosten: keine.

## Akzeptanzkriterien

1. Der Knopf „Tipp“ ist mit „Kostet die Hälfte der Münzen“ beschrieben. *Rot, wenn:* die Beschreibung fehlt.
2. In der Ansicht als Kind trägt die Beschreibung den Zusatz „zählt nicht“. *Rot, wenn:* der Zusatz fehlt.
3. Nach einem gescheiterten Abruf liegt der Fokus auf „Tipp“. *Rot, wenn:* er auf `<body>` fällt – oder wenn die Rückgabe
   ihn auch von einem anderen Feld wegzieht (Gegenfall).

## Schätzung

- **Größe XS**, `wo: frontend`, keine Migration, kein Vertragsbruch.
- **Testweg:** Vitest `SohnPractice.test.tsx`; Mutante je AK.

## Verlauf

- **2026-12-09** — abgetrennt im Nachtlauf Spur d ([Protokoll](../pm-sitzung-2026-12-09-d.md)); nach dem Merge der
  Spur a am Code prüfen.
- **2026-12-10** — Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-10-c.md)): `wartet_auf` erledigt, am Code bestätigt;
  allein gegrillt (Aufräumen), geschätzt XS.
- **2026-12-11** — gebaut und **abgenommen** im Nachtlauf Spur c, Sprint 2 ([Protokoll](../pm-sitzung-2026-12-10-c.md)).
  AK 1 → `SohnPractice.test.tsx` „beschreibt den Knopf mit den Kosten“ (Mutante T1 rot); AK 2 → „Ansicht als Kind“ (T2 rot);
  AK 3 → „gibt dem Knopf nach einem Fehlschlag den Fokus zurück“ (T3, T4 rot) und Gegenfall „lässt den Fokus stehen“ (T5 rot).
  Rollengang maschinell: E2E `tipp-kostet` prüft die Beschreibung im echten Browser (`toHaveAccessibleDescription`) – passed,
  nach der letzten Änderung.
- **2026-12-11** — nachgeschaut im Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-11-c.md)): AKs erfüllt (Beschreibung `SohnPractice.tsx:680-681`, Fokus nur bei `activeElement === body`). **Befund 🟢:** „Mach's mir leichter“/„Nächster Schritt“ (`:729-736`) verlieren nach Fehlschlag denselben Fokus → [B-1720](B-1720-leichter-knopf-verliert-fokus-nach-fehlschlag.md).
