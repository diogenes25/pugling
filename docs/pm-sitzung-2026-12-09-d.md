# PM-Sitzung: Nachtlauf Spur d – Tipp, Formel, Lückentext

**Datum:** 2026-12-09  ·  **Moderation:** PM (autonomer Backlog-Lauf, Spur d von vier parallelen)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Fünf kleine Defekte und Aufräumer rund um Tipp-Abruf, Formeln und Lückentext am Code prüfen und bauen.
**Branch:** `claude/nachtlauf-2026-12-09-d-b6f52a` (Worktree), Basis `cefb46a4`.

Rahmen: Freigabe aus [docs/nachtlauf.md](nachtlauf.md) und [Backlog-README](backlog/README.md) „Der Backlog-Lauf" – nur
`Defekt`/`Aufräumen` allein grillen, nichts pushen, nicht nach `main`. Reviere der Nachbarspuren: a = `SohnPractice.tsx`,
Tagesliste, Truhe (B-1562/1563/1567/1568); b = B-586; c = Hausaufgaben-Fotos. Neue Story-Ids dieser Spur: B-1600–B-1609.

## Refinement — am Code reproduziert

Jede der fünf Stories stand auf `idee`; vor dem Grillen am Code nachgestellt (Memory „Backlog gegen Code prüfen").

| Story | Befund am Code | Ergebnis |
| --- | --- | --- |
| [B-1510](backlog/B-1510-gefuellte-luecke-zeigt-formel-roh.md) | `ClozePrompt.tsx:69-79` setzt `{answer}` roh und `aria-label` `${label}: ${answer}` | reproduziert (Lesen) |
| [B-1542](backlog/B-1542-tipp-abruf-raender.md) | Punkt 1: neuer Test `TippAbrufWettlaufTests` rot mit **500** (Regelaufgabe, keine Lernkarte schreibt die Zeile vorher). Punkt 2: der Client fragt nur die gezeigte Karte (`SohnPractice.tsx:554`), und der Cursor gewinnt (`PositionPracticeController.cs:609-610`) | Punkt 1 reproduziert, Punkt 2 nicht im echten Weg |
| [B-1530](backlog/B-1530-ziel-loeschen-gegen-vorstufe-anlegen.md) | neuer Test `ZielLoeschenWettlaufTests` rot: `DELETE T` neben `POST X {target: T}` antwortet **500** | reproduziert |
| [B-1541](backlog/B-1541-fachzuordnung-reihenfolge-einheitlich.md) | `SchoolHomeworkService.cs:235-238` Rohname zuerst, `SchoolTimetableService.cs:45-47` Langname zuerst | reproduziert (Lesen) |
| [B-1543](backlog/B-1543-tipp-und-formel-feinschliff-frontend.md) | Punkte 1–2 liegen in `SohnPractice.tsx` (Revier Spur a) → abgetrennt nach B-1600; 3–5 am Code bestätigt | verengt auf 3–5 |

Die Entscheidungen stehen je Story unter „Entscheidungen".

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Kein gleichzeitiger Klick endet in einem 500 (Tipp-Abruf des Sohns, Ziel löschen des Creators), und der
Vater sieht eine Formel in Lücke und Editor-Vorschau so gesetzt, wie das Kind sie sieht.
**Umfang:** B-1542, B-1530, B-1541, B-1510, B-1543 (fünf).

**Entwickler-Brief:**

- **Quelle der Wahrheit:** Fortschrittszeile `PositionItemProgress` (Unique Position/Übung/Item) für B-1542; FK
  `Exercise.BuildTargetExerciseId` (`NoAction`) und die Bau-Pfad-Sperre aus B-860 (`BuildPathLockAsync`) für B-1530;
  `SchoolHomeworkService.SubjectIdsByNameAsync` als gemeinsame Fachliste für B-1541; `MathText`/`spokenMath` für B-1510.
- **Senke B-1542:** der Stempel `HintedOn` – einziger Schreiber im Tipp-Weg ist `Hint`; zweiter Schreiber derselben Zeile ist
  `Review`/`ApplyReview` (dieselbe Klasse dort, nicht in dieser Story → eigene Story B-1601). Reparatur nach Vorbild
  `ExerciseRatingsController` (Tracker leeren, neu lesen, stempeln).
- **Senke B-1530:** `Delete` nimmt dieselbe Sperre wie Anlegen/Bearbeiten mit Ziel; Nachbar-Leser des Ziels: `BuildPathProblemAsync`
  (prüft Existenz des Ziels → `invalid_reference`). Nachbar mit derselben Form, nicht gesperrt: Positions-Anlage gegen
  `ExerciseUsageQueries` (eigene Story B-1602, ungeprüft).
- **B-1541:** eine gemeinsame Regel, Rohname zuerst (B-1444 Entscheidung 1); die Anzeige-Regel der Hausaufgabe bleibt.
- **Guards:** kein neuer Fehlercode, keine neue Route, kein neuer Routen-Parametertyp, keine Datumsangabe in Meldungen.
- **Migration:** keine. **Vertrag:** unverändert.
- **Testweg:** Integrationstests (Wettläufe in Runden wie `AufbauStufeWettlaufTests`), Vitest für `ClozePrompt`/
  `FormelVorschau`/`exerciseConfig`; Mutanten-Probe nach dem letzten Edit; Rollengang über E2E auf eigenen Ports.

## Verlauf

- Worktree eingerichtet, `frontend/node_modules` als Junction auf den Haupt-Checkout.
