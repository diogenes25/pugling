---
tags: [typ/story, status/abgenommen, bereich/training, lerntechnik/vokabeln]
aliases: [Platzhalter-Art qc/qn]
status: abgenommen
prio: P3
art: Frage
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
quelle: docs/backlog/B-994-falsche-platzhalter-art-als-falsch-geschrieben.md
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-1152 · Gilt die falsche Platzhalter-Art auch im Französischen und Deutschen nicht als Schreibfehler?

B-994 behandelt einen Tausch von `sb`/`sth` nicht mehr als „falsch geschrieben“. Die französischen und deutschen Platzhalter
(`qc`/`qn`, `jdn`/`jdm`/`etw.`) kennt die Kürzel-Abbildung von B-990 nicht; sie war ausdrücklich nur für Englisch gedacht. So
erscheint „marcher sur qn“ für „marcher sur qc“ (ein Zeichen) weiter als Schreibfehler. Zu klären: ob Friedrichs Französisch
dieselbe Regel braucht und welche Kürzel die Schulen dort verwenden. Aus dem Review von B-994 (🟢, ohne Zählung).

## Verlauf

- **2026-11-29** — angelegt im Nachtlauf R aus dem Review von B-994.
- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Nachtlauf 2/E).

  ## Entscheidungen

  1. **Ja: ein Tausch der Platzhalter-Art im Französischen (`qc`/`qn`) und Deutschen (`jd`, `jdm`, `jdn`, `jds`, `etw`) ist kein
     Schreibfehler.** *Begründung:* wie B-994 – das Kind hat die Art gewählt, nicht sich vertippt. *Kosten:* nur die Maske
     (`AnswerVariants.CanonicalSlot`); die Schul-Kürzel werden nicht abgebildet (B-990 AK 6 bleibt), die Antwort bleibt falsch.

  Gebaut und abgenommen: `AnswerGraderTests.Falsche_Platzhalter_Art_Ist_Nicht_Falsch_Geschrieben` um drei Zeilen. Rote Probe
  (Regex zurück auf `sth|sb`): 2 von 3 neuen Zeilen rot; die Zeile `jdm`→`etw` ist vakuös (zu weit für die Toleranz) und
  steht als Absichtserklärung da. 146 gefilterte Tests grün (Debug).
