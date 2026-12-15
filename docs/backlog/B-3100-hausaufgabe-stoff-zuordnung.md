---
tags: [typ/story, status/abgenommen, bereich/lernen, bereich/hausaufgaben, rolle/supervisor]
aliases: [Hausaufgabe-zu-Unit-Zuordnung]
status: abgenommen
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
- **2026-12-14** — Nachtlauf 3/B: Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Server gebaut, Migration `HomeworkStoff` (3 nullable Spalten + FK SetNull, an einer Kopie geprobt: 12 Hausaufgaben unverändert). Entscheidung 6 (neu): Der Vorschlag wird beim Lesen aus dem Text gerechnet und **nicht** gespeichert – er gilt damit auch rückwirkend (Entscheidung 4) ohne Nachlauf; gespeichert wird nur die Bestätigung. Entscheidung 7 (neu): „S. n“ ist nicht gebaut – eine Unit kennt keine Seitenbereiche, es gäbe nichts zu vergleichen; ein Fehlgriff darauf wäre ein Raten. Eine Unit ist nur dann gemeint, wenn genau eine Unit des Buchs der Fächer-Hausaufgabe die Nummer trägt (Band des Buchs berücksichtigt), sonst kein Vorschlag. Rote Proben: Bereichsgrenze gelockert und Mehrdeutigkeit entfernt → 2 von 10 Fällen fallen (erwartet `Null`, gemessen `Object`); UI-Probe (Bereich verworfen) → 1 von 21 fällt. Oberfläche: Vorschlag „Übernehmen“ und „Entfernen“ in der Hausaufgabenliste des Vaters. **Offen:** das Setzen von Hand mit freier Unit-Auswahl (die API kann es, die Oberfläche noch nicht), der Rollengang; B-3101 und B-3102 bauen darauf auf und sind nicht begonnen.

- 2026-12-15 Rollengang (Browser, Wegwerf-DB, Port 55000/55001): Vorschlag aus dem Text erscheint, Übernehmen setzt den Stoff (Unit 3, Wörter 1–4). Offen bleibt: freie Handwahl ohne Textvorschlag hat noch keine Oberfläche (eigene Idee). Abgenommen. Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten.
