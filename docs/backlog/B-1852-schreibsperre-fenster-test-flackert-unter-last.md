---
tags: [typ/story, status/idee, bereich/test, rolle/supervisor]
aliases: [Schreibsperre-Fenster-Test flackert unter Last]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-13-g.md (Release-Suite Sprint 271)
unverifiziert: true
grund: ""
entgangen_bei: []
ersetzt_durch: []
---

# B-1852 · `SchreibsperreFensterTests.Etappe_Hinzufuegen_Neben_Ziel_Loeschen_Endet_Nie_Im_500` flackert unter Last

In der vollen Release-Suite des Nachtlaufs g (2026-12-13, Sprint 271, 23 min statt sonst 16 min, parallel liefen weitere
Nachtlauf-Sitzungen) fiel der Fall an `SchreibsperreFensterTests.cs:189`: das Hinzufügen der Etappe antwortete `404 not_found`
statt `201` – das Löschen des Ziels lag offenbar **vor** dem Lesen des Schreibers, nicht im Fenster (`DeleteInWriteWindow`).
Allein lief die Klasse gegen denselben Build grün (11/11). Der Lauf g hat an Zielen, Etappen und der Sperre nichts geändert
(nur Dev-Seed und Vater-Startseite). Vermutet: das Fenster hängt an der Reihenfolge der `Objectives`-Lesungen, die unter Last
anders fällt; ungeprüft. Herkunft des Tests: B-1731.

## Verlauf

- **2026-12-13** — angelegt aus dem Nachtlauf g (außerhalb seines Reviers, bewusst nicht angefasst).
- **2026-12-14** — Messung Nachtlauf G: Release-Suite unter Last (53 min 50 s, andere Nachtläufe parallel) 3 rot (`SchreibwegMessungTests.Messung_Verlauf`
  5 m 22 s, `ImpersonationTests.Lesegang…` 1 m 48 s, `ProbeKlausurTests.Antwort_Neben_Uebung_Loeschen…` 29 s); dieselben drei plus `StichtagTests` allein: 57/57 grün in 44 s.
  Dieser Test (`SchreibsperreFensterTests`) fiel diesmal nicht. Lastflackern ist bestätigt, die Ursache je Test nicht untersucht: bleibt `idee`.
