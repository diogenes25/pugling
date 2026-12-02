---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit, bereich/gamification]
aliases: [Notenstufe Lost Update]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: ja
vertragsbruch: nein
quelle: B-745
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1401 · Tageslauf und Klausurnote können sich bei der Notenstufe überschreiben

Gefunden vom `pugling-reviewer` beim Bau von [B-745](B-745-klausurnote-wirkt-auf-die-notenstufe.md) (🟢, Nachtlauf Spur a,
[Protokoll](../pm-sitzung-2026-12-03-a.md)); zurückgestellt, weil das Fenster Millisekunden beträgt und die Behebung eine
Nebenläufigkeitsprüfung an der Zeile braucht.

## Befund

`ChildSubjectLevel` trägt kein Concurrency-Token. Liest der erste Zugriff des Tages (Kind-Login → `EvaluateAndMeasureAsync`)
die Zeile, **bevor** die Transaktion des Vaters (`PATCH class-tests/{id}` mit Note → `ApplyExamAsync`) committet, und speichert
er danach, überschreibt `Apply` `Level`, `BestLevel` und `EvaluatedOn`. Weil EF nur geänderte Spalten schreibt, bleibt
`ExamAnchored = true` stehen: die Stufe kommt dann aus dem Lernstand, ist aber verankert – jeder Anstieg wartet sieben Tage.

## Mögliche Wege

- Concurrency-Token an `ChildSubjectLevel` (Migration) und im Tageslauf bei Konflikt neu lesen statt 500.
- Oder die Zeile im Tageslauf erst nach dem Schreib-Lock lesen (SQLite: `BEGIN IMMEDIATE`).

## Entscheidungen

*Autonom gegrillt nach Freigabe 1 (`art: Defekt`), Nachtlauf Spur a, 2026-12-02.*

1. **`EvaluatedOn` wird Concurrency-Token.** Jeder Schreiber der Zeile setzt es (Tageslauf auf den Tag, Klausur mindestens
   auf heute), und das Rennen besteht genau dann, wenn der Tageslauf einen älteren Wert gelesen hat. Ein `UPDATE … WHERE
   EvaluatedOn = <gelesen>` trifft dann keine Zeile. Verworfen: eigener Versionszähler (zweite Spalte, Zustand ohne Fachbedeutung).
2. **Bei Konflikt verwirft der Tageslauf seine Bewertung für diesen Zugriff** (Zeilen abhängen wie beim Unique-Fang), statt
   neu zu lesen oder zu werfen: die Klausur hat den Tag bereits als bewertet markiert, ein späterer Zugriff bewertet, falls
   noch fällig. Der Zugriff des Kindes scheitert nicht (kein 500).
3. Die Annotation ändert das Modell, nicht das Schema: eine leere Migration hält `SchemaGuardTests` (kein Modell-Drift).

## Akzeptanzkriterien

1. Speichert der Tageslauf eine Zeile, deren `EvaluatedOn` seit dem Lesen ein anderer gesetzt hat, bleibt der Stand des
   anderen (Stufe, Anker) erhalten. *Rot, wenn* der Tageslauf ihn überschreibt.
2. Der Zugriff, dessen Bewertung so verworfen wird, endet ohne Ausnahme. *Rot, wenn* der Konflikt als 500 durchschlägt.

## Schätzung

**Größe: S** – Annotation im `PuglingDbContext`, ein `catch` in `EvaluateAndMeasureAsync`, leere Migration, ein Test mit
einem `SaveChangesInterceptor`, der das Rennen deterministisch nachstellt.

## Verlauf

- **2026-12-01** — angelegt als `idee` aus dem Review von B-745 (Nachtlauf Spur a), ohne Zählung.
- **2026-12-02** — autonom gegrillt (Freigabe 1) und `geschaetzt` (S); Sprint 2 des Nachtlaufs Spur a.
- **2026-12-02** — gebaut und `abgenommen` (Sprint 2, Nachtlauf Spur a, [Protokoll](../pm-sitzung-2026-12-03-a.md)):
  `EvaluatedOn` ist Concurrency-Token, `EvaluateAndMeasureAsync` hängt bei `DbUpdateConcurrencyException` ab; leere
  Migration `20261202072728_NotenstufeNebenlaeufigkeit`, an einer Kopie der echten DB geprobt (sechs Bestandszeilen
  unverändert). Beleg für AK 1 und AK 2: `Tageslauf_ueberschreibt_die_Klausur_nicht` (Interceptor stellt das Rennen nach) –
  N6 (Token weg) und N7 (Fang weg) rot. Der Klausurpfad liest unter dem Schreib-Lock seiner Transaktion (Reviewer,
  `BEGIN IMMEDIATE`) und bekommt den Konflikt nicht selbst; kein eigener Test dafür (Absicht).
