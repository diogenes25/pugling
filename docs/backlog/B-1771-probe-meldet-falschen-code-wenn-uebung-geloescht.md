---
tags: [typ/story, status/idee, bereich/klassenarbeit, rolle/student]
aliases: [Probe-409 nach Übungs-Löschen]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-merge.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1771 · Die Probeklausur meldet „schon beantwortet“, wenn eine Übung mitten in der Runde gelöscht wird

`ProbeService` Answer (~Z. 137) und Submit (~Z. 185): Löscht der Vater die Übung einer geladenen Karte zwischen Laden und Speichern (Cascade auf `ProbeCards`), kommt die `DbUpdateConcurrencyException` als `probe_out_of_order` („schon beantwortet“) bzw. `probe_completed` („schon abgegeben“) zurück. Nichts geht kaputt, der nächste Aufruf läuft, aber der Satz stimmt nicht. Vorschlag: bei einem Stempel-Konflikt die Runde neu laden und nach ihrem tatsächlichen Stand antworten.

## Verlauf

- **2026-12-12** — angelegt im Review des Merges der Nachtläufe a–d ([Protokoll](../pm-sitzung-2026-12-12-merge.md)), nur am Code gelesen.
