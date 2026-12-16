---
tags: [typ/story, status/idee, bereich/motivation, rolle/student]
aliases: [Karten-Rennen]
status: idee
prio: P3
art: Defekt
groesse: S
wo: backend
migration: ""
vertragsbruch: nein
quelle: Review Nachtlauf 2026-12-16b Spur a, B-1157
grund: ""
ersetzt_durch: []
---

# B-3300 · Zwei gleichzeitige Antworten auf dasselbe Wort können die Antwort-Buchung mit 500 beenden

`CardService.WinAsync` prüft „Karte schon da?“ (Local + `AnyAsync`) und legt sie an; gespeichert wird erst mit der Antwort. Treffen zwei
Antworten desselben Kindes auf dasselbe Wort gleichzeitig ein, legen beide eine Karte an; der Unique-Index (Kind, Vokabel) fängt das ab, aber als
unbehandelte `DbUpdateException` – die ganze Antwort-Buchung scheitert, obwohl die Karte nur Beiwerk ist. Ein Kind spielt seriell, darum selten
(zwei Geräte, Doppelklick am Rundenende). Behebung: die Verletzung des Karten-Index gezielt fangen (mit Begründung) oder die Karte nach dem Commit
gesondert buchen.

## Verlauf

- **2026-12-16** — angelegt aus dem Review von B-1157 (Nachtlauf 2026-12-16b, Spur a). Nicht gebaut: erst am Code ein Rennen reproduzieren.
