---
tags: [typ/story, status/idee, bereich/backend, rolle/vater]
aliases: [Klassenarbeit oder Ziel gelöscht während Zuweisen gibt 500]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-b.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1690]
wartet_auf: ""
---

# B-1742 · Klassenarbeit oder Ziel gelöscht, während Übungen bzw. Schlüsselergebnisse hinzukommen → 500

Fund der Nachschau im Nachtlauf Spur b vom 2026-12-12 (`pugling-reviewer`, 🟢, nicht nachgebaut).

- `KlassenarbeitenController.cs:295` lädt die Klassenarbeit **vor** der Sperre (`:299`) und prüft danach nicht, ob sie noch
  existiert. `DELETE class-tests/{id}` dazwischen → Einfügen der Verknüpfung trifft FK 787 → 500 statt 404. Nebeneffekt: hebt
  der Vater in einem zweiten Tab gleichzeitig eine Zuweisung auf, bleibt die veraltete Verknüpfung in `k.Exercises` – die Antwort
  sagt 200 mit E, gespeichert ist E nicht.
- Dasselbe Muster in `ObjectiveService.AddKeyResultAsync:242` (Ziel vor der Sperre gelesen; paralleles Löschen → 500).

Vorschlag: unter der Sperre zuerst `AnyAsync(k => k.Id == id)` → 404 (wie b38015cb für Unit, Reihe, Fach), danach frisch laden
statt `Collection().Query().LoadAsync()`.

## Verlauf

- **2026-12-12** — angelegt aus der Nachschau von B-1690 im Nachtlauf Spur b ([Protokoll](../pm-sitzung-2026-12-12-b.md)); Backend, außerhalb des Reviers dieser
  Spur, darum nicht gebaut.
