---
tags: [typ/story, status/idee, bereich/backend, rolle/creator]
aliases: [Auftrags-Nachträge, Review-Reste B-1761]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: B-1761
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-4502 · Reste aus dem Review zu B-1761/B-1762

Funde des `pugling-reviewer` (2026-12-15), nicht im Bau behoben, **ungeprüft am laufenden Spiel**:

1. **Gleichzeitiges Materialisieren** (doppelter Klick auf „Nachziehen", oder parallel zu einem Beitritt) kann zwei Sätze anlegen: der `AnyAsync`-Check ist Check-dann-Insert, der Unique-Index `(AssignmentId, PlanPositionId)` greift nicht, weil jeder Lauf neue Positionen erzeugt. Folge: 6 statt 3 Übungen. Weg: je (Auftrag, Kind) serialisieren oder nach dem Speichern den Überschuss löschen; Test mit zwei parallelen Läufen.
2. **`List` der Aufträge** ruft je Auftrag drei Abfragen (Mitglieder, Positionen, Versuche); bei `Take(200)` bis zu 600 Roundtrips. Weg: einmal laden und gruppieren.
3. **Derselbe Auftrag zweimal** (gleiche Klasse und Unit) ist anlegbar; dann liegen alle Übungen schon im Plan und das Kind bleibt `pending`. Weg: 409.
4. **Teilfehler beim Anlegen:** speichert den Auftrag zuerst, materialisiert danach; wirft das, bleibt ein Auftrag ohne Positionen (behebbar über `materialize`, der Client sieht ein 500).
5. **Frage an den Vater:** `MixedReviewService`/`ExtraTrainingService` zahlen `ExtraTrainingCoins` auch für Karten aus Auftragspositionen (anderer Topf, Tagesdeckel). Soll „punktfrei" dort ebenfalls gelten?

## Verlauf

- **2026-12-15** — angelegt in Nachtlauf Runde 4, Spur C aus dem Review-Bericht.
