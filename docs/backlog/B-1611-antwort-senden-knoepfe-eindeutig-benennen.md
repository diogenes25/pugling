---
tags: [typ/story, status/abgenommen, bereich/training, rolle/supervisor]
aliases: []
status: abgenommen
prio: P3
art: Aufräumen
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-09-merge.md
grund: ""
ersetzt_durch: []
nachgeschaut: "2026-12-11"
wartet_auf: ""
---

# B-1611 · Rückmeldungen: mehrere Knöpfe heißen nur „Antwort senden“

In `VaterRueckmeldungen.tsx` trägt jede erledigte Zeile in „Erledigt“ und „alle“ einen Knopf mit dem Namen „Antwort senden“
– für einen Screenreader nicht unterscheidbar (dasselbe Problem hat B-761 für Hausaufgaben gelöst). „Erledigt“ und
„Wieder öffnen“ folgen demselben Muster; die Tabellenzeile gibt Kontext, darum nicht dringend. Vorschlag: sichtbarer Text
bleibt, Name nach dem Muster „Antwort senden: Kind zu „Stichwort““; Tests und E2E suchen den Knopf dann per Regex.

## Entscheidungen

1. **Fünf Knöpfe je Meldung** (Antwort senden, Berechtigt, Abgewiesen, Erledigt, Wieder öffnen) heißen
   „<sichtbarer Text>: <Kind> zu „<Stichwort>““; das Antwortfeld nutzt denselben Helfer. Begründung: Label in Name, ein Muster
   wie B-761. Kosten: 18 Bestandstest-Zeilen suchen per Regex `/^X:/`.
2. **Formel-Stichwort heißt „Formel“** (`spokenMath`), wie B-1603 Entscheidung 2.

## Akzeptanzkriterien

1. Zwei Meldungen ergeben zwei verschieden benannte „Antwort senden“-Knöpfe. *Rot, wenn:* der Name wieder nur der sichtbare Text ist.
2. Berechtigt/Abgewiesen/Erledigt/Wieder öffnen nennen Kind und Stichwort. *Rot, wenn:* einer davon ohne Gegenstand heißt.
3. Ein Formel-Stichwort steht im Namen als „Formel“. *Rot, wenn:* LaTeX im Namen steht.

## Schätzung

- **Größe XS**, `wo: frontend`, keine Migration, kein Vertragsbruch. Testweg: `VaterRueckmeldungen.namen.test.tsx`, Mutante je Knopf.

## Verlauf

- **2026-12-10** — angelegt (Merge-Review der Nachtläufe 2026-12-09, `frontend-reviewer`; Spur b).
- **2026-12-10** — Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-10-c.md)): am Code bestätigt; allein gegrillt
  (Aufräumen), geschätzt XS.
- **2026-12-10** — gebaut und **abgenommen** im Nachtlauf Spur c, Sprint 1. AK 1 → `VaterRueckmeldungen.namen.test.tsx`
  „Antwort senden“ (Mutante R6 rot); AK 2 → „Erledigt, Berechtigt …“ (R7–R10 rot); AK 3 → „als ‚Formel‘“ (R1, R5 rot).
  Vorhergesagte Bestandstests (18 Zeilen in `VaterRueckmeldungen.test.tsx`) angepasst, sonst keine. Rollengang maschinell:
  E2E `rueckmeldung` und `meldung-berechtigt` drücken die Knöpfe per Namen (Teilstring) – passed.
- **2026-12-11** — nachgeschaut im Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-11-c.md)): Antwortfeld `VaterRueckmeldungen.tsx:167` und fünf Knöpfe (`:177/191/193/197/204`) über `gegenstand(f)`, Ausweich auf `exerciseTitle` geprüft. Kein Befund.
