---
tags: [typ/story, status/verworfen, bereich/klassenarbeit]
aliases: [Bündel je Zeile in der Klassenarbeits-Liste]
status: verworfen
prio: P3
art: Aufräumen
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-13-b.md
unverifiziert: true
grund: "entschieden 2026-12-14: kein Gewinn bei realen Listen, erst bei messbarer Trägheit wieder aufmachen"
ersetzt_durch: []
wartet_auf: ""
---

# B-1792 · Die Klassenarbeits-Liste des Vaters liest das Bündel jeder Zeile einzeln

Gemessen am 2026-12-13 (Sprint 222, `ProbePrognoseMessungTests` mit Befehlsausgabe): `GET supervisor/class-tests` mit acht
geplanten Arbeiten schickt 21 Befehle, mit einer Arbeit 7 – je Zeile zwei (`KlassenarbeitExercises` und `ExerciseTags`
über `ClassTestBundle.ExerciseIdsAsync(db, [k.Id], ct)` in `ClassTestPrepService.SummariesAsync`). B-1575 Entscheidung 2
hat das bewusst offen gelassen („eine echte Bündelung bliebe eine eigene Story, wenn die Messung sie verlangt“). Vorschlag:
`ClassTestBundle.ExerciseIdsAsync` für alle Zeilen der Seite einmal aufrufen (die Funktion nimmt schon eine Id-Liste) und
je Zeile aufteilen; erst messen, ob es bei realen Listen (zwei Söhne, je eine Handvoll Arbeiten) überhaupt spürbar ist.

## Entscheidungen

1. **Die Liste liest das Bündel je Zeile weiter einzeln.** Begründung: 2 von 7 Befehlen je Zeile, SQLite im selben Prozess, reale
   Listen haben eine Handvoll Zeilen (zwei Söhne) – die Ersparnis liegt weit unter dem, was ein Vater spürt; eine Bündelung berührt
   `SummaryAsync` und die geteilten Nachschlagen (B-1575) für nichts Sichtbares. Kosten: bei einer sehr langen Liste bleibt der
   lineare Anstieg (gemessen 7 → 21 Befehle bei 1 → 8 Arbeiten). Wiederaufmachen, wenn die Seite messbar träge wird.

## Verlauf

- **2026-12-13** — angelegt in Sprint 222 (Spur b, [Protokoll](../pm-sitzung-2026-12-13-b.md)), bewusst nicht mitgebaut:
  älter als die Probe-Prognose, das Sprint-Ziel hängt nicht daran.
- **2026-12-14** — Entscheidung, nichts gebaut → `verworfen`. Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Nachtlauf b, [Protokoll](../pm-sitzung-2026-12-14-b.md)).
