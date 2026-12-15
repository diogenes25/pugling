---
tags: [typ/story, status/abgenommen, bereich/backend, rolle/creator]
aliases: [Auftrags-Nachträge, Review-Reste B-1761]
status: abgenommen
prio: P3
art: Defekt
groesse: ""
wo: ""
migration: "nein"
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
- **2026-12-15** — Nachtlauf Runde 4, Spur f (Sonnet): Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten. Alle fünf Punkte am Code nachgeprüft (vorhanden wie beschrieben) und behoben, ohne Migration.

## Entscheidungen

*Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten.*

1. **Punkt 5: ja, punktfrei auch in Bonustraining und Mischrunde.** Ein Auftrag ist Schulpflicht ohne Münzen (B-1761); die Wiederholung derselben Karten im Bonus sonst als Münz-Hintertür. Mischrunde: je Position (Auftragspositionen zahlen nicht, Boxen bewegen sich weiter). Bonustraining: je Übung – zahlt nichts, wenn das Kind sie NUR über einen Auftrag hält; hält ein eigener Plan sie auch, zahlt es wie immer. Kosten: ein Kind kann mit Auftragsübungen keinen Bonus verdienen.
2. **Punkt 1 per Sperre je Auftrag (Prozess), nicht per Unique-Index:** Unique über (Auftrag, Kind) geht nicht (ein Kind hält drei Positionen); ein Index über die Positionen ändert nichts. Kosten: gilt nur für eine Server-Instanz – so läuft die App.
3. **Punkt 3 als 409 `assignment_exists`** (nicht als Unique-Index): Bestandsdubletten in der echten DB könnten die Migration brechen; die Race beim Anlegen schließt eine Sperre je Klasse (Review-Fund, siehe unten).
4. **Punkt 4 per Kompensation:** schlägt das Materialisieren fehl, wird der Auftrag zurückgenommen (nach dem Commit, `CancellationToken.None`); der Client sieht weiter den Ursprungsfehler. Kein Test für den Pfad (Fehlerinjektion unverhältnismäßig) – **bewusst ungetestet**.
5. **Punkt 2:** die Liste lädt Mitglieder, Positionen und bestandene Tests einmal (`CompletionsManyAsync`).

## Nachschau

- Nachgeschaut: Mischrunde bucht nur an einer Stelle (`ChildPointsEntry` mit `coins` aus `earned`), `earned` wird nur im geprüften Zweig gefüllt – kein zweiter Zahlpfad (Reviewer-Frage 🟡, Zeilen 365–410 sind die Kartenauswahl, keine Buchung).
- Rote Proben: Sperre je Auftrag auf 1000 Plätze gestellt → erwartet 1 rot (`Gleichzeitiges_Nachziehen…`), gemessen 1 rot von 5; Mischrunden-/Bonus-/Duplikat-Prüfung ausgebaut → je rot (3 von 3); Sperre je Klasse auf 1000 Plätze → `Gleichzeitiges_Anlegen…` rot (1 von 2), mit Sperre 67 von 67 grün.
- Review (`pugling-reviewer`): 3 🟡 + 2 🟢. Zählend: Anlege-Race (Code+Test), Kompensation maskiert Ursprungsfehler (Code) → **Zähler 2 von 5**. Ohne Zählung: Kommentar zu `Locks` (🟢), Zusammenziehen der zwei Bonus-Abfragen (🟢, belassen).
- Bestandstests: kein Bestandstest geändert (359 Tests der Familien Lehrer/Mischrunde/ExtraTraining/Guard/Docs/Problem grün vor dem Review-Fix, 67 danach in Lehrer+ConventionGuard).
