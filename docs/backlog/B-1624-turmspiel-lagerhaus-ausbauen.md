---
tags: [typ/story, status/idee, bereich/turmspiel, rolle/student]
aliases: []
status: idee
prio: P3
art: Wunsch
groesse: ""
wo: frontend
migration: offen
vertragsbruch: offen
quelle: Chat mit dem Vater, 2026-12-10 (Turmspiel-Wünsche)
unverifiziert: true
grund: ""
ersetzt_durch: []
wartet_auf: Vater (Auslöser des Ausbaus)
---

# B-1624 · Turmspiel: Lagerhaus ausbauen (5, 6 … Plätze)

Das Lagerhaus aus [B-1621](B-1621-turmspiel-lagerhaus-in-der-mitte.md) startet mit 4 Plätzen. Später soll es
ausbaubar sein, sodass 5, 6 und mehr Wörter dauerhaft liegen können. Offen ist der Auslöser: Wellen im Lauf, Gems,
richtige Wörter oder eine Schreibrunde wie beim Turm. Je nach Antwort gilt der Ausbau nur im Lauf (reines Spiel) oder
dauerhaft (Server, dann Migration).

## Verlauf

- **2026-12-10** — als Idee angelegt; der Vater weiß den Auslöser noch nicht.
- **2026-12-10** — Hinweise aus dem Review von B-1621 (Sprint 203), für den Bau: `WordStore.places` wird nur beim
  Aufbau gesetzt, ein Ausbau im Lauf braucht ein `grow()`, das freie Plätze anhängt, ohne belegte zu verschieben. Der
  Ring wächst mit der Platzzahl: bei 8 Plätzen läge er mit Radius 3,14 außerhalb von `STORE_RADIUS` (2,5), dann muss
  der Lagerkreis mitwachsen und `StorePlace.is_free` den größeren Kreis prüfen (Abstände zu Weg, Türmen, Start).

