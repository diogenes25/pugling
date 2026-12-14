---
tags: [typ/story, status/abgenommen, bereich/ki-agent, rolle/creator, lerntechnik/lueckentext]
aliases: [KI-Ablenker je Lücke]
status: abgenommen
prio: P3
art: Wunsch
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: B-599 Entscheidung 10 (Grill-Runde 2026-11-16)
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-601 · Der KI-Creator schreibt Ablenker je Lücke

Mit [B-599](B-599-lueckentext-eingabearten-wie-vokabeln.md) kann eine Lücke eigene Ablenker tragen, die auf der
Stufe „Auswahl je Lücke“ Vorrang vor den Antworten anderer Lücken haben. Der KI-Creator schreibt heute nur Ablenker
für eine gemeinsame Wortbank (`ClozeStrategy`, mindestens 2). Idee: Er liefert je Lücke bis zu 4 ähnliche, falsche
Formen (*doesn't she* → *don't she*, *isn't she*, *does she*, *doesn't he*). Nach B-460 entscheidet das Programm,
was nur eine richtige Antwort hat: Die Regelprüfung muss sicherstellen, dass kein Ablenker als Lösung oder
Alternative der Lücke durchgeht (vgl. [B-461](B-461-lueckentext-ablenker-zaehlen-als-loesung.md)). Zu klären:
Prompt-Form, Anzahl, Verhältnis zur gemeinsamen Bank und ob `laden.py` dasselbe Feld lernt.

## Ist-Stand am Code

- `ClozeDraft(Title, Text, Distractors)` kannte nur die gemeinsame Bank (`ExerciseDrafts.cs`); `Gap.Distractors` (B-599) existiert am Vertrag (`ExerciseConfigs.cs:136`), der Server begrenzt auf 4 je Lücke (`BuiltInExerciseTypes.cs:306`).

## Entscheidungen

*Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten.*

1. **Das Modell liefert freiwillig `gapDistractors` (Lückennummer ab 1 + Wörter); C# bereinigt.** Entfernt werden: Einträge für eine Lücke, die es nicht gibt, leere und doppelte Formen, jede Form, die die Lücke selbst akzeptiert (Lösung oder Alternative, ohne Groß/Klein), und alles über 4 je Lücke. Begründung: B-460 – was nur eine Antwort hat, entscheidet C#; ein akzeptierter Ablenker würde eine richtige Antwort als falsch zeigen (B-461). Kosten: kein Verstoß, wenn das Modell sie weglässt – dann bleibt es bei den Antworten anderer Lücken. Verworfen: Reparatur-Runde bei Verstoß (kostet einen ganzen Modellaufruf für eine eindeutige Bereinigung).
2. **Gilt nicht im Schultest (`--schultest`)**: dort tragen deutsche `CueDistractors` den Kasten. `laden.py` bleibt unverändert.

## Akzeptanzkriterien

1. Ein Lückentext trägt je Lücke die bereinigten Ablenker. 2. Keine Form, die die Lücke akzeptiert, steht in `Gap.Distractors`. 3. Höchstens 4 je Lücke.

## Verlauf

- **2026-11-16** — angelegt aus B-599, Entscheidung 10.
- **2026-12-14** — Nachtlauf D (Sonnet): ausformuliert, entschieden und gebaut in einem Zug (Freigabe des Nutzers, Autonomer Modus, nach Empfehlung). `ClozeGapDistractorTests` 1/1 grün. Rote Probe: Filter „Form der Lücke selbst“ entfernt → erwartet 1 rot, gemessen 1 (`Expected "isn't"`, `Actual "DOESN'T"`). Ungemessen: Grenze 4 und Entwurfs-Eintrag für fehlende Lücke (im selben Test belegt, aber ohne eigenen Mutanten).
- **2026-12-14** — Nachtlauf 2/D (Sonnet), abgenommen mit Rollengang-Ersatz (reine Pipeline, keine Oberfläche): `ClozeGapDistractorTests` belegt AK 1–3 gegen die echte API. Kein weiterer Code. Ungemessen bleibt die Grenze 4 je Lücke als eigener Mutant (im selben Test mitgeprüft).
