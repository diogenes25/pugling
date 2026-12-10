---
tags: [typ/story, status/idee, bereich/training, rolle/supervisor]
aliases: []
status: idee
prio: P3
art: Aufräumen
groesse: ""
wo: frontend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-09-merge.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1611 · Rückmeldungen: mehrere Knöpfe heißen nur „Antwort senden“

In `VaterRueckmeldungen.tsx` trägt jede erledigte Zeile in „Erledigt“ und „alle“ einen Knopf mit dem Namen „Antwort senden“
– für einen Screenreader nicht unterscheidbar (dasselbe Problem hat B-761 für Hausaufgaben gelöst). „Erledigt“ und
„Wieder öffnen“ folgen demselben Muster; die Tabellenzeile gibt Kontext, darum nicht dringend. Vorschlag: sichtbarer Text
bleibt, Name nach dem Muster „Antwort senden: Kind zu „Stichwort““; Tests und E2E suchen den Knopf dann per Regex.

## Verlauf

- **2026-12-10** — angelegt (Merge-Review der Nachtläufe 2026-12-09, `frontend-reviewer`; Spur b).
