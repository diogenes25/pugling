---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/supervisor]
aliases: [Lernstand-Verlauf zeigt Formel roh]
status: abgenommen
prio: P3
art: Defekt
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-09-d.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-638]
nachgeschaut: "2026-12-11"
wartet_auf: ""
---

# B-1603 · Der Antwort-Verlauf im Lernstand des Vaters zeigt eine Formel-Antwort roh

`frontend/src/vater/VaterLernstand.tsx:346` setzt die Antwort des Kindes als Zeichenkette in den Satz
`` · geantwortet „${h.givenAnswer}" `` – eine Formel-Antwort (`$\frac{1}{2}$`) steht dort als LaTeX. Die Ergebnisliste des
Testmodus (`ExercisePreviewModal.tsx:354`) setzt sie schon mit `MathText`. Vorschlag: `SatzMitFormel`/`MathText` wie dort.
Gefunden vom `frontend-reviewer` zu B-1510, außerhalb des Diffs; nicht mitgenommen, weil das Sprint-Ziel (Lücke und
Editor-Vorschau) ohne diese Stelle erfüllt ist.

## User Story

Als **Vater** möchte ich jede Antwort meines Kindes im Vater-Web so sehen, wie das Kind sie gesehen hat – eine Formel als
Formel –, damit ich beurteilen kann, ob sie stimmt.

## Ist-Stand am Code (geprüft 2026-12-10, Spur c, Stand `dea48efb`)

1. `VaterLernstand.tsx:346` – Verlauf eines Vorkommens, `givenAnswer` roh.
2. Grep nach derselben Satzart (Antwort des Kindes, Vater-Web): `VaterRueckmeldungen.tsx:140` zeigt `childAnswer` roh, und
   `:135` die Karte dazu (`cue → solution`) ebenfalls. Der Name des Antwortfelds (`:152`) trägt `cue` als Quelltext.
3. `PlanPositions.tsx:1172/1215` (Lösung im Positionsbericht) ist Katalog-Inhalt, nicht die Antwort des Kindes → eigene Story
   [B-1670](B-1670-positionsbericht-zeigt-formel-roh.md).

## Entscheidungen

1. **Verlauf und Rückmeldungen beide jetzt**, über `MathText`. Begründung: dieselbe Satzart; eine Fläche zu lassen hieße,
   dass der Vater dieselbe Antwort einmal gesetzt und einmal roh sieht. Kosten: zwei Dateien statt einer.
2. **Im Rückmeldungen-Feldnamen die Formel als „Formel“** (`spokenMath`, wie in der Arcade). Begründung: ein Name wird
   vorgelesen, LaTeX-Quelltext ist dort Lärm. Kosten: zwei Formel-Karten heißen gleich „Formel“ – die Zeile trägt den
   Unterschied.
3. **Positionsbericht als eigene Story** (Ist 3), gebaut im selben Sprint. Begründung: andere Ansicht, anderer Inhalt
   (Katalog statt Antwort). Kosten: eine Story-Datei mehr.

## Akzeptanzkriterien

1. Der Verlauf eines Vorkommens zeigt eine Formel-Antwort gesetzt (kein `$` im Text), eine Antwort ohne `$` unverändert.
   *Rot, wenn:* `givenAnswer` wieder als Zeichenkette in den Satz geht.
2. Die Rückmeldungen zeigen `childAnswer` gesetzt. *Rot, wenn:* die Spalte roh bleibt.
3. Die Rückmeldungen zeigen `cue` und `solution` gesetzt. *Rot, wenn:* eines davon roh bleibt.

## Schätzung

- **Größe XS**, `wo: frontend`, keine Migration, kein Vertragsbruch.
- **Testweg:** Vitest an `VaterLernstand` (Verlauf) und `VaterRueckmeldungen`; Prüfung „kein `$` im Text, `.formel` da“.
  Mutante je Stelle.

## Verlauf

- **2026-12-09** — angelegt im Nachtlauf Spur d ([Protokoll](../pm-sitzung-2026-12-09-d.md)), Review-Fund 🟢 zu B-1510.
- **2026-12-10** — Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-10-c.md)): am Code bestätigt, um die Rückmeldungen
  erweitert (Grep derselben Satzart), Positionsbericht als B-1670 abgetrennt; allein gegrillt (Defekt), geschätzt XS.
- **2026-12-10** — gebaut und **abgenommen** im Nachtlauf Spur c, Sprint 1 ([Protokoll](../pm-sitzung-2026-12-10-c.md)).
  AK 1 → `VaterLernstand.namen.test.tsx` „setzt eine Formel-Antwort im Verlauf“ (Mutante L3 rot); AK 2/3 →
  `VaterRueckmeldungen.namen.test.tsx` „setzt Stichwort, Lösung und Antwort“ (R2, R3, R4 rot). Review-🟡: die Wortzellen des
  Lernstands (Wort/Übersetzung, Vorder-/Rückseite) ebenfalls gesetzt, Test „Wort und Übersetzung“/„Vorder- und Rückseite“
  (W1–W4 rot). Rollengang maschinell: E2E `formel`, `rueckmeldung`, `meldung-berechtigt`, `schwache-woerter-zuweisen`,
  `responsive-vater` passed (Ports 5233/5183, nach der letzten Änderung).
- **2026-12-11** — nachgeschaut im Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-11-c.md)): AK 1 an `VaterLernstand.tsx:360` (`givenAnswer` über `MathText`, Test `VaterLernstand.namen.test.tsx:74-75`), AK 2/3 an `VaterRueckmeldungen.tsx:146/151`; Wortzellen des Review-Funds `:245-246`, `:492-493` gesetzt. Kein Befund.
