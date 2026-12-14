---
tags: [typ/story, status/gegrillt, bereich/lernen, bereich/hausaufgaben, rolle/supervisor]
aliases: [Hausaufgabe-zu-Unit-Zuordnung]
status: gegrillt
prio: P2
art: Wunsch
groesse: L
wo: beides
migration: "ja"
vertragsbruch: nein
quelle: B-1553
unverifiziert: false
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-3100 · Hausaufgabe zeigt auf einen Stoffbereich: Vorschlag per Regel, der Vater bestätigt

Eine Hausaufgabe (`Homework`, nur Freitext) bekommt eine **bestätigte Zuordnung** zu einer `SeriesUnit` und einem Wortbereich (von/bis, Reihenfolge der Wortliste der Unit).

## Entscheidungen

1. **Regelbasierter Vorschlag, kein KI-Creator; der Vater bestätigt oder ändert, nie eine stille Zuordnung.** Erkannt werden „Kapitel/Unit n“, „Vokabeln a bis b“, „S. n“ gegen die Seiten/Reihenfolge der Unit des Fachs. Begründung: ein falsch gelesenes „1 bis 5“ verfälscht den Nenner des Soll-Stands; Regeln sind prüfbar, ein Modell nachts nicht. Kosten: Texte, die keine Regel trifft, bleiben ohne Vorschlag und warten auf die Hand des Vaters.
2. **„Vokabeln 1 bis 5“ meint die Wortnummern der Unit-Liste (Reihenfolge der `ExerciseItem`-Position).** Eine Nummer ohne Anker in der Wortliste zählt nicht; dann steht der Vorschlag nicht. Begründung: die App kennt je Unit nur diese Reihenfolge.
3. **Quellen:** Freitext des Vaters und WebUntis-Import laufen durch dieselbe Erkennung; bei Unklarheit kein Vorschlag statt Raten.
4. **Rückwirkend: ja, als Vorschläge** für vorhandene Hausaufgaben, nie als bestätigte Zuordnung.
5. **Nur Vokabelfächer.** Nicht-Vokabel-Fächer (Mathe) haben kein Wort-Soll; dort entsteht keine Zuordnung.

## Akzeptanzkriterien

1. Aus „Kapitel 3, Vokabeln 1 bis 5“ schlägt die App Unit und Bereich vor; der Vater bestätigt, ändert oder setzt von Hand. *Rot, wenn* eine Zuordnung ohne Bestätigung zählt.
2. Ein Text ohne treffende Regel liefert keinen Vorschlag und keine Zuordnung.
3. Migration verlängert die Kette; vorhandene Hausaufgaben bleiben unverändert (Zuordnung leer).


## Verlauf

- **2026-12-14** — Nachtlauf 2/B ([Protokoll](../pm-sitzung-2026-12-14-b2.md)): aus [B-1553](B-1553-soll-stand-aus-hausaufgaben-und-unterrichtsstoff.md) geteilt und gegrillt, Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Nicht gebaut: zu groß für diese Nacht, die Teile bauen aufeinander auf (B-3100 → B-3101 → B-3102).
