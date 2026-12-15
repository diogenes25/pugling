---
tags: [typ/story, status/idee, bereich/training, rolle/student]
aliases: [Einstufungstest Oberfläche]
status: idee
prio: P3
art: Wunsch
groesse: M
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/backlog/B-587-einstufungstest-vor-der-vokabel-position.md (Teilung Spur B 2026-12-15)
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-4300 · Oberfläche für den Einstufungstest einer Vokabel-Position

Der Server steht ([B-587](B-587-einstufungstest-vor-der-vokabel-position.md)): `POST student/study-plans/{planId}/positions/{positionId}/placement/start` liefert die Karten, `…/check` wertet und bucht keine Münzen.
Es fehlt der Einstieg für das Kind: ein Angebot „Schon gekonnt? Teste dich“ an einer Vokabel-Position, bevor ein Wort eingeführt ist (der Server sagt sonst `409 placement_unavailable`), und der Lauf – derselbe wie der Aufwärmlauf (`SohnBonusRun`, Muster B-3200) mit eigenen Routen und einem Ergebnistext „N Wörter kannst du schon“.

## Verlauf

- **2026-12-15** — angelegt (Spur B, Teilung von B-587).
