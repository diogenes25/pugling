---
tags: [typ/story, status/idee, bereich/training, rolle/student, lerntechnik/vokabeln]
aliases: [Akzent-Toleranz je Feld]
status: idee
prio: P3
art: Frage
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: "Review zu B-625 im Nachtlauf f, 2026-12-02 (pugling-reviewer, Fund 3)"
grund: ""
ersetzt_durch: []
---

# B-1460 · Zählt ein Akzentfehler in einem von mehreren Feldern halb?

Seit [B-625](B-625-ein-eingabefeld-je-bedeutung.md) wird ein Eintrag mit mehreren Formen Feld für Feld gewertet. Die
Akzent-Toleranz aus [B-624](B-624-akzentfehler-nicht-ganzer-fehler.md) (Position mit `AccentLenient`: falsch nur am
Akzent ⇒ halb) greift dort nicht mehr: ein Feld ohne Akzent zählt als Fehltreffer.

Beispiel: „dès que, aussitôt que“ auf einer nachsichtigen Position. Das Kind tippt „des que“ / „aussitot que“ – 0 von
2 Treffern, Kasten 1. Vor B-625 war „des que“ allein schon halb.

## Offene Frage an den Vater

Soll ein Feld, das nur am Akzent scheitert, auf einer nachsichtigen Position als Treffer für die Hälften-Schwelle
zählen (dann wäre „des que / aussitot que“ halb), oder bleibt es ein Fehltreffer, weil B-625/1 die Karten bewusst
schwerer macht? Die Entscheidungen von B-625 und B-624 sagen dazu nichts; der Nachtlauf hat es darum nicht entschieden.

## Verlauf

- **2026-12-02** — als Frage aufgenommen (Nachtlauf f, Review zu B-625).
