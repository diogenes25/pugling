---
tags: [typ/story, status/idee, bereich/frontend, rolle/supervisor]
aliases: [„noch keine Einschätzung“ doppelt]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: frontend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-13-g.md (Rollengang an der Kopie, Sprint 270)
unverifiziert: false
grund: ""
ersetzt_durch: []
entgangen_bei: []
---

# B-1851 · „noch keine Einschätzung“ steht auf der Vater-Karte zweimal

Rollengang an der Kopie der echten DB am 2026-12-13 (375 px): Friedrichs nächste Arbeit ist Mathe (WebUntis-Import), für Mathe gibt es
keine Notenstufe. Die Karte sagt darum zweimal dasselbe – „📊 Notenstufe: noch keine Einschätzung“ und auf der Arbeitszeile
„Mathe: Klassenarbeit · in 3 Tagen … · noch keine Einschätzung“. Ursache: `BlickZeilen` (`frontend/src/vater/VaterDashboard.tsx`)
hängt `chanceText(test)` an die Arbeitszeile, auch wenn `lernstandText` die fehlende Stufe schon nennt. Richtig wäre wohl: den
Zusatz an der Arbeit nur zeigen, wenn die Notenstufen-Zeile ein **anderes** Fach nennt (heute nie, weil die Stufe dem Fach der Arbeit
folgt) – also ganz streichen und AK 5 von B-748 über die Notenstufen-Zeile halten. Bewusst nicht im Lauf g behoben: der
Freigabe-Zähler stand bei 5, das Sprint-Ziel hält ohne die Änderung (AK 5 erfüllt, nur doppelt).

## Verlauf

- **2026-12-13** — angelegt aus dem Rollengang des Nachtlaufs g (Sprint 270).
