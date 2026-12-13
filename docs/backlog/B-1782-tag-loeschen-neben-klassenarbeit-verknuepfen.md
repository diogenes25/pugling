---
tags: [typ/story, status/abgenommen, bereich/backend, rolle/student]
aliases: [Kind löscht Tag, während der Vater ihn an eine Klassenarbeit hängt]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-13-a.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1742]
wartet_auf: ""
---

# B-1782 · Das Kind kann ein Tag löschen, das gerade Klassenarbeits-Stoff wird

`TagsController.Delete` (`:137-146`) prüft über `ClassTestLockAsync` (`:56`) ohne Schreibsperre, ob das Tag an einer Klassenarbeit hängt. Verknüpft der Vater per `LinkTag` genau dazwischen (seit B-1742 unter der Sperre), löscht das Kind ein Tag, das schon Stoff der Klassenarbeit ist – eine Grenze, die nur an einem Ende gilt (Muster B-543). Kleines Fenster. Vorschlag: Sperre vor `ClassTestLockAsync` im Löschen.

## Entscheidungen

1. `Delete` nimmt die Sperre vor `FindOwnedAsync`, die Klassenarbeits-Sperre wird unter ihr geprüft.
2. ~~`UntagExercise` bleibt ohne Sperre~~ – verworfen nach dem Review (Fund 2 Sprint 211): Im Vorbereitungsfenster friert
   das Verknüpfen das Bündel ein (`prep.ReconcileAsync` in `LinkTag`). Läuft es zwischen Prüfung und Löschen, steht die
   Übung als Pflicht im Plan, obwohl das Kind `204` fürs Entmarkieren bekam – ein Zustand, den keine der beiden
   Reihenfolgen ergibt. **`UntagExercise` nimmt dieselbe Sperre** wie `Delete`. Kosten: eine Transaktion mehr je
   Entmarkieren.

## Akzeptanzkriterien

1. Kind löscht das Tag, während der Vater es mit einer geplanten Klassenarbeit verknüpft: Kind `204`, Vater `400 invalid_reference`.
2. Kind entmarkiert eine Übung, während der Vater das Tag im Vorbereitungsfenster verknüpft: Kind `204`, Vater `200`, keine
   Pflicht-Position für die Übung.

## Verlauf

- **2026-12-13** — angelegt aus dem Review von Sprint 210 (Spur a, [Protokoll](../pm-sitzung-2026-12-13-a.md),
  `pugling-reviewer`, 🟢, außerhalb des Diffs), am Code gelesen, nicht nachgestellt.
- **2026-12-13** — Vater delegierte die Entscheidung an Claude: **bauen**, zuletzt (kleinstes Fenster; eine Löschsperre, die nur an einem Ende gilt, deckt die Senke B-1784 nicht).
- **2026-12-13** — Sprint 211 (Spur a): ausformuliert, allein gegrillt (Freigabe 1, `Defekt`) und geschätzt (S); nachgestellt an `645d0979` mit `SchreibsperreNachzugTests`: Kind `204`, Vater `200` – die Verknüpfung verschwindet mit dem Tag.
- **2026-12-13** — AK 1 → `SchreibsperreNachzugTests` Z. 117, AK 2 → Z. 146. Rückspiel `TagsController` auf `HEAD` (Debug): beide rot (2/2); Mutant „`UntagExercise` ohne Sperre“ → nur AK 2 (1/1).
- **2026-12-13** — `pugling-reviewer`: 🟡 Entscheidung 2 („Entmarkieren braucht keine Sperre“) war falsch – im Vorbereitungsfenster friert das Verknüpfen das Bündel ein; behoben mit Sperre und AK 2 (Fund 2 Sprint 211, gezählt). Volle Suite `dotnet test Pugling.sln -c Release` nach dem letzten Code-Edit: **3619/3619**, exit 0 (18 min).
- **2026-12-13** — abgenommen (Spur a, Sprint 211). Rollengang an der Kopie (:5211, nach dem letzten Edit gestartet, per PID beendet): 29/29 Schritte: Kind entmarkiert `204`, löscht Tag `204`, löscht ein mit Klassenarbeit verknüpftes Tag `409 tag_locked_by_class_test` (die Sperre greift unter der Transaktion weiter).
