---
tags: [typ/story, status/in-arbeit, bereich/training, bereich/backend, rolle/student]
aliases: [Generator je Muster]
status: in-arbeit
prio: P3
art: Wunsch
groesse: M
wo: backend
migration: ""
vertragsbruch: ""
quelle: B-641
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-5103 · Generator je Aufgabenmuster, rückwärts aus glatten Lösungen

Je Muster ein Generator, der aus den Lösungen die Aufgabe baut (damit Zahlen glatt bleiben; „keine Lösung“ als eigenes Muster). Setzt [B-5102](B-5102-leitner-atom-aufgabenmuster.md) voraus; Beginn mit den Mustern des Typs „Gleichung lösen“ (B-710–B-712).

## Entscheidungen

*Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten.*

**Nachgeprüft am Code:** `QuadraticEquationConfig` trug nur feste Koeffizienten, der Löser (`QuadraticEquationSolver`) rechnet die Menge; ein Generator fehlte. Voraussetzung B-5101 steht ([Entscheidungen dort](B-5101-generierte-typen-in-positionen-spielbar.md)).

1. **Muster als Liste `Patterns` neben den festen Gleichungen, nicht als neuer Typ.** Feste Gleichungen behalten ihre Indizes, Muster-Atome folgen in Muster-Reihenfolge (Enum-Reihenfolge, nur anhängen). Grund: kein Parallel-Stack, bestehende Übungen und Leitner-Stände bleiben unberührt, die Auswahl- und Tippstufe (B-711/B-712) laufen unverändert. Kosten: eine Übung mischt feste und erzeugte Karten; wer ein Muster in der Mitte einfügt, verschiebt nichts (Enum nur am Ende erweitern).
2. **Fünf Muster, rückwärts aus glatten Lösungen:** `PureSquare` (x² = e, ±r, r ≤ 12), `MissingAbsolute` (x² − d·x = 0, d = ±2…12), `Vieta` (ganzzahlig, beide ≠ 0, |x| ≤ 9), `PqFormula` (Lösungen sind Halbe, mindestens eine ungerade, also Dezimalzahlen in p oder q), `NoSolution` ((x+b)² + k, k ≥ 1). „Keine Lösung“ ist ein eigenes Muster, wie in B-641 verlangt. Kosten: a ist immer 1; die abc-Formel (a ≠ 1) ist kein Muster (spätere Story).
3. **Toleranz fest 0,01** (`QuadraticEquationGenerator.Tolerance`): die Lösungen sind ganz oder halb, zwei Dezimalen sagen sie exakt; ein Toleranzfeld je Muster wäre Oberfläche ohne Nutzen. Kosten: ein Autor kann sie nicht verengen.
4. **Zahlen je Lerntag aus (Config, Tag, Muster)** wie B-5101 (Entscheidung 1–2). Jede Ziehung besteht `Validate` (Test über 500 Ziehungen je Muster). Kosten: ein Muster zeigt den ganzen Tag dieselbe Gleichung.
5. **Die Auswahlstufe liest die Gleichung vom Atom** (`ContentItem.Equation`), nicht mehr per Index aus der Config: eine erzeugte Gleichung gibt es nur für ihren Tag. Kosten: ein typspezifisches Feld mehr am gemeinsamen Atom (wie `Numeric`/`NumericSet`).
6. **Editor:** Checkboxen je Muster im Gleichungs-Editor; die unberührte Anfangszeile (a=1, b,c leer) zählt neben gewählten Mustern nicht als Gleichung. `patterns` geht nur in den Vertrag, wenn gewählt – bestehende Übungen speichern unverändert.

## Verlauf

- **2026-12-15** — angelegt in Nachtlauf Runde 4, Spur f aus der Teilung von [B-641](B-641-mathe-generator-je-aufgabenmuster.md) (Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten.).
- **2026-12-17** — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten (Nachtlauf e): nach B-5101 in Arbeit; Entscheidungen folgen mit dem Bau.
