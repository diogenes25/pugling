---
tags: [typ/story, status/idee, bereich/test, rolle/student]
aliases: [Rückmeldung-E2E hängt unter Volllast]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: frontend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-13-g.md (volle E2E-Suite, Sprint 270)
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-1850 · Rückmeldungs-E2E bleibt in der vollen Suite bei „Runde wird geladen…“ stehen

Im vollen E2E-Lauf des Nachtlaufs g (2026-12-13, eigene Ports 5311/5181, 237 Tests, 16 min) fiel
`e2e/rueckmeldung.spec.ts:35` an Zeile 62: nach `pfadStart(page, "practice")` stand die Arcade 10 s lang auf „Runde wird
geladen…“, das Feld „Deine Antwort“ kam nie. Allein gestartet lief dieselbe Spec gegen denselben Stand grün (2 von 2 mit
`vater-morgenblick.spec.ts`). Der Lauf g hat keine Sohn-Rundenbildschirme berührt; vermutet ist Last oder die gewachsene geteilte
E2E-DB (vgl. Merge-Naht 901b3c7a), ungeprüft.

## Verlauf

- **2026-12-13** — angelegt aus dem Nachtlauf g (außerhalb seines Reviers, bewusst nicht angefasst).
- **2026-12-14** — Nachtlauf G: nicht gemessen (volle E2E-Suite lief nicht, nur zwei Specs allein grün); bleibt `idee`.
- **2026-12-14** — Nachtlauf 2/C: nicht gemessen. Die volle E2E-Suite braucht unter Parallellast eine Stunde und eigene Ports/DB; in dieser Spur nicht gefahren (Auftrag: keine volle Suite). Bleibt `idee`.
- **2026-12-14** — Nachtlauf 3/C: nicht gemessen; zwei Messungen ohne Befund liegen vor, keine neue Vermutung, die Volllast ohne Stunde Parallelbetrieb prüfbar machte. Bleibt `idee`.
- **2026-12-15** (Nachtlauf h) — Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten. Nachgeprüft: kein neues Rot seit 2026-12-13, und eine volle E2E-Suite unter Last (eine Stunde, eigene Ports) ist in dieser Spur nicht gefahren worden (Auftrag: keine Handy-/Heimnetz-Läufe, Suite nicht voll). Ohne Messung keine Ursache, ohne Ursache keine Änderung. Bleibt `idee`.

## Entscheidungen

1. **Nicht durch längere Wartezeit kaschieren:** die 10 s auf „Deine Antwort“ bleiben; erst wenn ein Rot reproduziert ist (Konsole/Netz der Seite), wird die Ursache behoben. *Kosten:* ein Flackern bleibt möglich.

- **2026-12-16** (Nachtlauf 1216b/f) — Freigabe des Nutzers (Autonomer Modus) 2026-12-16, Entscheidung nach Empfehlung des Agenten. Messung: `e2e/rueckmeldung.spec.ts` dreimal (`--repeat-each=3`, eigene Ports 5460/5461, Release) unter 12 Rechenprozessen neben fünf parallelen Nachtläufen: **3 von 3 grün**, 49,6 s / 34,9 s / 33,9 s (Testfrist 60 s). Ein erster Versuch unter 40 Prozessen kam gar nicht bis zum Test: die frische Wegwerf-DB brauchte für die Migrationskette länger als 600 s (`Timed out waiting 600000ms from config.webServer`) – das ist die bekannte Startfrist, nicht die 10-s-Erwartung. Folge: Bei 12 Prozessen ist die Spec stabil, die 10 s auf „Deine Antwort“ reichen; erste Ladung eines Laufs liegt mit 50 s aber am nächsten an der 60-s-Frist. Keine Codeänderung (Entscheidung 1 gilt: nicht kaschieren). Bleibt `idee`.

- **2026-12-17** — Nachtlauf Spur c (Sonnet), Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Nicht erneut gemessen: seit der Messung vom 2026-12-16 (3 von 3 grün) kam am Rundenbildschirm nur die Hilfe-Leiter (B-1561) dazu; keine neue Vermutung, Entscheidung 1 (nicht kaschieren) gilt. Bleibt `idee`.
