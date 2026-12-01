---
tags: [typ/story, status/ausformuliert, bereich/vokabeln, bereich/training, rolle/creator]
aliases: [Landeskunde auf Vokabeln]
status: ausformuliert
prio: P2
art: Aufräumen
groesse: ""
wo: daten
migration: nein
vertragsbruch: nein
quelle: B-604
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1312 · Die sechs Landeskunde-Zuordnungen fragen Vokabeln statt Sachwissen ab

Seit [B-604](B-604-sprachuebungen-fragen-nur-sprache.md) fragen neue Sprachübungen nur Sprache ab. Im Bestand der echten `pugling.db`
stehen sechs Zuordnungsübungen, die Sachwissen abfragen: #17 Tube-Farben, #18 Sehenswürdigkeiten London, #40 Orte in
Frankreich/Belgien/Schweiz, #95 Australien, #104 Neuseeland, #162 Aboriginal-Begriffe (Liste aus dem Nachtlauf vom 2026-12-01).

## User Story

Als *Vater* möchte ich, dass auch die vorhandenen Übungen zur Landeskunde Vokabeln üben, damit meine Söhne in jeder Sprachübung Sprache lernen.

## Entscheidungen

1. **Umschreiben, nicht zurückziehen:** dasselbe Thema, jedes Paar wird Wort ↔ Übersetzung (bzw. Begriff ↔ deutsches Wort) aus der
   Wortliste der Unit. Positionen in den Plänen und der Lernstand bleiben. Verworfen: zurückziehen, lassen. Vater, 2026-12-01.
2. **Über die Creator-API**, nicht per SQL; vorher an einer Kopie der echten DB proben (Kopie-Server), dann gegen `:5200` nur mit
   Freigabe des Vaters zum Zeitpunkt des Laufs.

## Offene Punkte

- Ob ein Paar, das in der Wortliste fehlt, als neue Vokabel in den Store kommt oder entfällt.
- Ob der Lernstand je Paar (Item) beim Umschreiben verloren geht und ob das hinnehmbar ist.

## Verlauf

- **2026-12-01** — angelegt aus der Bestandsliste von B-604 nach der Entscheidung des Vaters (umschreiben); `ausformuliert`; die zwei offenen Punkte sind vor dem Grillen zu klären.
