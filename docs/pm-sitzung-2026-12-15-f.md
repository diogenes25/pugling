---
tags: [typ/protokoll, bereich/pm]
---

# Nachtlauf Runde 4, Spur f (Sohn-Üben), 2026-12-15

Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten. Vater-Rolle: Entscheidungen stehen nummeriert in den Stories.

| Story | Ergebnis |
| --- | --- |
| B-4501 | verworfen – kein Defekt: `Review` in Info/Frei ist bewusst 204, die Lösung steht auf der Karte (`FreelyShowable`, `FreiUebenGateTests`) |
| B-4502 | abgenommen (5 Punkte, keine Migration); Punkt 5 entschieden: punktfrei auch in Bonus und Mischrunde |
| B-600 | gegrillt (Entscheidungen 1–4), `idee`, nicht gebaut: Fläche mit Spur E, Entscheidung 3 braucht Nachlesen |
| B-641 | geteilt in B-5101, B-5102, B-5103 |
| B-642 | Entscheidungen 1–3, hängt an B-5101; nicht gebaut |

Fünfer-Zähler: 2 von 5. Migrationen: keine. Neuer Fehlercode `assignment_exists` (deutscher Text in `api.ts`).
Vorhergesagte Pflichtzeilen: keine (keine neue Route/Beziehung). Offen: Kompensationspfad ungetestet.

## Retrospektive (nur Vorschlag)

Eine Check-dann-Insert-Stelle ohne Index braucht je Fall die Sperre UND einen parallelen Test; der Reviewer fand die zweite Race (Anlegen) erst nach der ersten. Vorschlag: im Brief für Nebenläufigkeits-Stories beide Stellen (Anlegen, Nachziehen) von Anfang an nennen.
