---
tags: [typ/story, status/idee, bereich/frontend, bereich/test, rolle/student]
aliases: [Jahreszahl-Wächter für Arcade-Tests]
status: idee
prio: P3
art: Aufräumen
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: "Retro-Vorschlag Nachtlauf b 2026-12-03, Sprint 3 (B-1417)"
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1441 · Ein Wächter gegen Jahreszahlen als Literal in Arcade-Komponententests

Aus der Retro von Nachtlauf b (Sprint 3): Vier Komponententests prüften ein Datum mit Jahr als Literal
(„16.11.2026“) bei echter Uhr. Sie fielen durch die gewollte Formatänderung von B-1417 und wären am 1.1.2027 ohnehin
gekippt. Gelandet ist am 2026-12-02 nur Freigabe 13 in `docs/nachtlauf.md`; ein Tor wird nach der Regel „Neue Regel
scharf stellen? Erst messen“ nicht ungeprüft eingeführt.

## Idee

Ein Vitest-Wächter meldet in `src/sohn/**/*.test.tsx` eine vierstellige Jahreszahl in einer Erwartung, wenn der Test
keine feste Uhr setzt (`vi.setSystemTime`).

## Vor dem Ausformulieren messen

- Wie viele Treffer gibt es heute? Jeder ist entweder ein Fund oder eine begründete Ausnahme.
- Erkennt der Wächter eine feste Uhr zuverlässig, oder braucht er eine Ausnahmeliste?

## Verlauf

- **2026-12-02** — angelegt (Orchestrierung, Merge der Nachtläufe 2026-12-03): Retro-Vorschlag aus Spur b, Freigabe 13
  gelandet, Tor zurückgestellt, bis die Zählung vorliegt.
