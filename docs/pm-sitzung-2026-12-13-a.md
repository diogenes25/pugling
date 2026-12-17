---
tags: [typ/protokoll, bereich/pm]
---

# PM-Sitzung: Nachtlauf Spur a – Wettläufe mit der Schreibsperre

**Datum:** 2026-12-13 (Lauf am Abend des 2026-12-12 angestoßen)  ·  **Moderation:** PM (autonomer Backlog-Lauf, Spur a von vier parallelen)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Die fünf Wettlauf-Defekte B-1731, B-1733, B-1741, B-1742, B-1743 am Code nachstellen und bauen oder begründet schließen.
**Branch:** `claude/nachtlauf-2026-12-13-a-c7f0a0` (Worktree), Basis `main` `515597ff` (der Worktree stand auf `1c6f01fe`
und wurde vor dem ersten Schritt per Fast-Forward auf `515597ff` gezogen).

Rahmen: Freigaben 1–13 aus [docs/nachtlauf.md](nachtlauf.md). Alle fünf Stories sind `art: Defekt` → autonom grillbar
(Freigabe 1). Neue Story-Ids dieser Spur: B-1780–B-1789, Sprints ab 210. Kopie-Server nur auf Port 5201. Revier:
Backend-Controller/Services der Stories samt Tests; nicht `ProbeService`, Leiter/Auszeichnungen, Frontend, `game/`.

## Refinement — am Code nachgestellt

Werkzeug: `DeleteInWriteWindow` (Spur a vom 2026-12-12). Neue Testklasse `SchreibsperreFensterTests` mit zehn Fällen,
dazu die 13 Bestandsfälle aus `KatalogLoeschenFensterTests`. Lauf an `515597ff`, Release, nur diese beiden Klassen:
**10 rot, 13 grün** (`Failed: 10, Passed: 13, Total: 23`).

| Story | Fall | erwartet | gemessen an `515597ff` |
| --- | --- | --- | --- |
| [B-1742](backlog/B-1742-loeschen-waehrend-zuweisen-gibt-500.md) | `Klassenarbeit_Uebung_Zuweisen_Neben_Klassenarbeit_Loeschen` | `404` + `204` | Zuweisen **500** |
| B-1742 (Nachbar, neu gefunden) | `Klassenarbeit_Tag_Verknuepfen_Neben_Klassenarbeit_Loeschen` | `404` + `204` | Verknüpfen **500** |
| B-1742 | `Etappe_Hinzufuegen_Neben_Ziel_Loeschen` | `404` + `204` | Hinzufügen **500** |
| [B-1733](backlog/B-1733-verweise-auf-uebung-und-fach-ausserhalb-der-sperre.md) | `Hausaufgabe_Anlegen_Neben_Fach_Loeschen` | `201` + `204`, Fach `null` | Anlegen **500** |
| B-1733 | `Recht_Vergeben_Neben_Uebung_Loeschen` | `201` + `204` | Vergeben **500** |
| B-1733 | `Bewerten_Neben_Uebung_Loeschen` | `200` + `204` | Bewerten **500** |
| B-1733 | `Uebung_Markieren_Neben_Uebung_Loeschen` | `200` + `204` | Markieren **500** |
| [B-1731](backlog/B-1731-aendern-einer-gerade-geloeschten-zeile.md) | `Reihe_Aendern_Neben_Reihe_Loeschen` | `409 concurrency_conflict` + `204` | Ändern **500** |
| B-1731 | `Klassenarbeit_Aendern_Neben_Klassenarbeit_Loeschen` | `409` + `204` | Ändern **500** |
| B-1731 (Lösch-Form) | `Zuweisung_Aufheben_Neben_Klassenarbeit_Loeschen` | `409` + `204` | Aufheben **500** |
| [B-1741](backlog/B-1741-lehrplan-prueft-fach-und-unit-ausserhalb-der-sperre.md) | `Plan_Anlegen_Neben_Fach_Loeschen`, `Plan_Unit_Setzen_…`, `Reihe_Anlegen_…`, `Reihe_Fach_Aendern_…`, `Lehrbuch_…` (2), `Profil_…` (2) | grün | **grün** – schon behoben |
| [B-1743](backlog/B-1743-uebung-in-geloeschte-unit-gibt-500.md) | `Uebung_Anlegen_Neben_Unit_Loeschen`, `Wiederholung_Aus_Woertern_Neben_Unit_Loeschen` | grün | **grün** – schon behoben |

**B-1741 und B-1743 sind gegenstandslos.** Spur b vom 2026-12-12 las ihren Code auf der Basis `b38015cb`; die Fixes
von Spur a desselben Abends (B-1713 `8ae4807a`, B-1732 `99c8a15a`) lagen erst seit dem Merge `67a0adff` auf `main`.
Am Code nachgesehen: `StudyPlansController.cs:97` und `:211` öffnen die Transaktion vor `Subjects.AnyAsync`/`FindUnitAsync`;
`TextbookSeriesController.cs:114` liegt in `ValidateReferencesAsync`, aufgerufen nach der Sperre `:139`/`:234`;
`TextbooksController.cs:71`/`:107`, `CreatorProfilesController.cs:92`/`:141` ebenso. `ExerciseControllerBase.Create`
nimmt die Sperre immer (B-1713), `WeakWordReviewService.cs:62` öffnet sie vor dem Lesen der Unit (`:83`). Die
Rückspiel-Probe dieser Fixes ist in [Spur a 12-12](pm-sitzung-2026-12-12-a.md) „Iteration 1/2“ belegt. → beide
`verworfen`, `grund: gegenstandslos …`. Die Kommentar-Behauptung `SubjectsController.cs:160-162` stimmt damit wieder.

**B-1733: Umfang aus dem Modell.** Fremdschlüssel auf `Subject`, `TextbookSeries`, `SeriesUnit`, `Exercise` (38 Spalten,
`grep` über `Models/*`). Die Story nennt die Schreiber mit eigener Prüfung; nachgelesen:

- gebaut: `HomeworkController.Create` (`:50`), `ExerciseGrantsController.Add` (`:62-81`), `ExerciseRatingsController.Rate`
  (`:54`, `UpsertAsync` `:98`), `TagsController.TagExercises` (`:205-213`).
- kein Befund, Prüfpunkt benannt: `SchoolTimetableService.cs:70-79` fängt `DbUpdateException` und antwortet
  `409 concurrency_conflict` (deckt auch den Fremdschlüssel); `SchoolHomeworkImportService.cs:66-72` fängt
  `DbUpdateException` ebenso. `SubjectLevelService.cs:53-74` schreibt nur Fächer aus `ActiveSubjectMeasuresAsync`, also
  Fächer mit Übungen in einem aktiven Plan – ihr Löschen ist `409 subject_in_use`; ein Fenster gibt es nur über das
  Ende des Plans hinweg, nicht nachgestellt.
- zurückgestellt (Entscheidung 2 der Story): `RemarksController.cs:181-191` (Dev-Werkzeug, prüft Kind, Plan, Position
  und Übung außerhalb der Sperre).

Refinement: B-1731, B-1733, B-1742 als `Defekt` allein gegrillt (Freigabe 1) und geschätzt (je S).

## Sprint 210 — Ziel & Umfang

**Sprint-Ziel:** Kein Schreiber des Vaters oder Creators – Zuweisen, Verknüpfen, Etappe, Hausaufgabe, Recht, Bewertung,
Markierung, Ändern oder Aufheben – endet neben dem Löschen seiner Zeile oder ihres Verweises in einem 500; jedes Paar
antwortet wie nacheinander oder mit `409 concurrency_conflict`.
**Umfang:** B-1742, B-1733, B-1731 (drei). B-1741 und B-1743 verworfen (gegenstandslos).

**Entwickler-Brief** (vor dem ersten Edit):

- **Quelle der Wahrheit:** die Fremdschlüssel `KlassenarbeitExercise/KlassenarbeitTag → Klassenarbeit` (Cascade),
  `KeyResult → Objective`, `Homework → Subject` (SetNull), `ExerciseGrant/ExerciseRating/ExerciseTag → Exercise`
  (Cascade). Die Sperre ist die SQLite-Transaktion (`BEGIN IMMEDIATE`); SQLite hat einen Schreiber, also wartet jedes
  Löschen – mit oder ohne eigene Transaktion – auf einen Schreiber, der die Sperre hält.
- **Senke B-1742/B-1733:** die Sperre auf der Schreibseite, vor der Prüfung genommen, nach dem letzten Schreiben
  bestätigt. Bei der Klassenarbeit (`AssignExercises`, `LinkTag`) und dem Ziel (`AddKeyResultAsync`) wird die Zeile
  **unter** der Sperre noch einmal gelesen bzw. auf Existenz geprüft (`404`). Eigentumsprüfung bleibt davor.
  `AssignExercises` lädt die Zuweisungen unter der Sperre frisch (`ChangeTracker.Clear()` + erneutes `FindOwnedAsync`),
  damit eine in einem zweiten Tab aufgehobene Zuweisung nicht als veraltete Zeile im Bündel steht (Nebeneffekt aus B-1742).
- **Senke B-1731:** eine Stelle für alle – ein `IExceptionHandler` für `DbUpdateConcurrencyException`, der
  `409 concurrency_conflict` antwortet und eine Warnung loggt. Alle bewusst behandelten Stempel-Konflikte fangen ihre
  Ausnahme schon im Code (`MeController`, `ShopService`, `HomeworkService`, …) und erreichen den Handler nie; bei ihnen
  ändert sich nichts. Was heute unbehandelt ein 500 wird – Ändern/Löschen einer verschwundenen Zeile oder ein vergessener
  Stempel-Fang – wird ein 409 mit derselben Bedeutung („gleichzeitig geändert, neu laden“).
- **Drei Nachbarn je Senke:** weitere Schreiber derselben Klassenarbeit: `UnassignExercise`, `UnlinkTag`, `Update` – Form
  „Zeile weg“, deckt die Senke B-1731 (`Zuweisung_Aufheben_…` belegt die Lösch-Form). Weitere Schreiber derselben
  Übung: `ExerciseGrantsController.Remove`, `ExerciseRatingsController.Remove`, `TagsController.UntagExercise` – Lösch-Form,
  ebenfalls Senke B-1731. Verbote an derselben Stelle: `404`, `400 invalid_reference`, `409 exercise_in_use`,
  `409 last_owner`, `403 cannot_rate_own_exercise` bleiben unverändert; die Ratings-Wiederholung nach `DbUpdateException`
  (Unique-Kollision) bleibt, unter der Sperre ist sie toter Pfad, aber harmlos.
- **Kosten:** jedes Zuweisen/Verknüpfen/Etappe/Hausaufgabe/Recht/Bewertung/Markierung hält die Schreibsperre für die
  Dauer seiner Prüfungen. 409 statt 404 für ein Ändern einer eben gelöschten Zeile (Entscheidung 1 in B-1731).
- **Guards:** kein neuer Fehlercode (`concurrency_conflict` steht in `ApiErrors` und im Frontend-Text), keine neue Route,
  kein neuer Routen-Parametertyp, keine Datumsangabe in Meldungen. Vorhergesagte Pflichtzeilen: keine. Vorhergesagte
  Bestandstests, die kippen dürfen (Freigabe 13): keine (geprüft: `StichtagTests.cs:269`, `TowerUpgradeTests.cs:615`
  erwarten 500 aus `DbUpdateException` per Trigger, nicht aus einer Concurrency-Ausnahme).
- **Migration:** keine. **Vertrag:** unverändert (500 war nie Vertrag).
- **Testweg:** `SchreibsperreFensterTests` (10), Regression `KatalogLoeschenFensterTests`, `ExerciseRatingsTests`,
  Klassenarbeits-, Ziel-, Hausaufgaben-, Tag-Tests; Rückspiel-Probe je Fix-Datei (Debug, Skript im Scratchpad
  `lauf-a-1213/`); volle Suite Release.

## Verlauf

- B-1731: `Errors/ConcurrencyExceptionHandler.cs` neu, registriert in `Program.cs` nach dem Abbruch-Handler. Eine
  unbehandelte `DbUpdateConcurrencyException` wird `409 concurrency_conflict` mit Warnung im Log.
- B-1742: `KlassenarbeitenController.AssignExercises` und `LinkTag` lesen die Klassenarbeit unter der Sperre frisch
  (`ChangeTracker.Clear()` + `WithRelations()`), `404` wenn weg; `LinkTag` speichert und gleicht unter eigener
  Transaktion ab. `ObjectiveService.AddKeyResultAsync` prüft das Ziel nur noch unter der Sperre.
- B-1733: `HomeworkController.Create`, `ExerciseGrantsController.Add`, `ExerciseRatingsController.Rate`,
  `TagsController.TagExercises` öffnen die Transaktion vor der ersten Verweisprüfung, Commit nach dem Speichern.
- **Fund 1 (Selbst-Fund, Freigabe 11, zählt):** `Etappe_Hinzufuegen_Neben_Ziel_Loeschen` erwartete `404`. Nach dem
  Fix liest kein Schritt das Ziel vor der Sperre mehr, also gewinnt der Schreiber das Fenster und das Löschen nimmt die
  Etappe mit (`201` + `204`) – die richtige Reihenfolge, meine Erwartung war falsch. Test korrigiert (erwartet jetzt
  `201`, Etappe danach weg). Erster grüner Lauf davor: 690/691 der Nachbarklassen. **Zähler Sprint 210: 1.**
- Neuer Fall für den Nebeneffekt aus B-1742: `Zuweisen_Nach_Aufheben_Im_Zweiten_Tab_Speichert_Die_Uebung`.

## Iteration 1 — Belege

**Nachstellung vor dem Fix** (siehe Refinement): 10 rot von 10 neuen Fällen, alle mit Schreiber-`500`, das Löschen
jeweils durch. Der Nebeneffekt-Fall kam nach dem Fix dazu; seine Rotprobe steht in der Rückspiel-Probe.

**Rückspiel-Probe** (statt einzeiliger Mutanten: jede Sperre umfasst Beginn *und* Commit; Skript
`scratchpad/lauf-a-1213/revert_probe.py`, Debug, je Fix-Datei der `HEAD`-Stand eingesetzt, danach byteweise zurück und
gegen die eigene Kopie geprüft):

| Fix-Datei auf `HEAD` | gefallen (von 11) | erwartet |
| --- | --- | --- |
| `Program.cs` (Handler nicht registriert) | 3: `Reihe_Aendern_…`, `Klassenarbeit_Aendern_…`, `Zuweisung_Aufheben_…` | B-1731 AK 1–3 |
| `KlassenarbeitenController.cs` | 3: `Klassenarbeit_Uebung_Zuweisen_…`, `Klassenarbeit_Tag_Verknuepfen_…`, `Zuweisen_Nach_Aufheben_Im_Zweiten_Tab_…` | B-1742 AK 1, 2, 4 |
| `ObjectiveService.cs` | 1: `Etappe_Hinzufuegen_…` | B-1742 AK 3 |
| `HomeworkController.cs` | 1: `Hausaufgabe_Anlegen_…` | B-1733 AK 1 |
| `ExerciseGrantsController.cs` | 1: `Recht_Vergeben_…` | B-1733 AK 2 |
| `ExerciseRatingsController.cs` | 1: `Bewerten_…` | B-1733 AK 3 |
| `TagsController.cs` | 1: `Uebung_Markieren_…` | B-1733 AK 4 |

Grundlinie nach dem Zurückspielen: 11/11 grün. `dotnet format whitespace --verify-no-changes` über die neun
geänderten `.cs`-Dateien: sauber (exit 0).

**Review** (`pugling-reviewer`, nach dem letzten Code-Edit vor der Suite, nur lesend): kein 🔴. Geprüft und ohne Befund:
keine geschachtelte Transaktion (`prep.ReconcileAsync` prüft `CurrentTransaction`), frühe Rückgaben rollen harmlos
zurück, `ChangeTracker.Clear()` verliert nichts (`ImpersonationWall` liest erst beim Speichern), Handler-Reihenfolge,
`HasStarted`, Code-Stempel, Sprache der Meldungen; jeder Fall wird mit altem Code genau durch seine Änderung rot.

- 🟡 **im Diff, behoben, zählt (Fund 2):** `LinkTag` las nach dem Commit mit `FindOwnedAsync(id)!` neu – ein Löschen
  genau danach gab eine NullReferenceException, also wieder 500. Jetzt `null` → `404`.
- 🟢 behoben ohne Zählung: Kommentar der Unique-Wiederholung in `ExerciseRatingsController.Rate` ehrlich gemacht (unter
  der Sperre zweites Netz, kein erwarteter Weg mehr).
- 🟢 als Entscheidung festgehalten (B-1731, Entscheidung 1): Die Senke macht auch einen echten Programmierfehler
  (Update auf eine falsch angehängte Zeile) zum 409 mit Warnung statt zum 500. Ein Weg mit zwei `SaveChanges` ohne
  Transaktion sagt „neu laden und erneut versuchen“, obwohl die erste Hälfte gespeichert ist – wie vorher beim 500.
- 🟢 belassen: Die fünf Fälle, in denen der Schreiber die Sperre hält, warten je die vollen 3 s (≈ 15 s je Lauf der
  Klasse); der Fall „Tag wird neben `LinkTag` gelöscht“ hat keinen eigenen Test (die Sperre steht vor beiden Prüfungen).
- Außerhalb des Diffs (nicht gezählt, Freigabe 3) → eigene Stories: 🟡 [B-1780](backlog/B-1780-schul-hausaufgaben-import-verschluckt-fach-loeschen.md)
  (Hausaufgaben-Import verwirft still bei gelöschtem Fach – meine Refinement-Zeile „kein Befund“ war zu kurz gegriffen,
  der Fang deckt nur den 500), 🟢 [B-1781](backlog/B-1781-letzten-owner-gleichzeitig-entfernen.md) (letzter Owner),
  🟢 [B-1782](backlog/B-1782-tag-loeschen-neben-klassenarbeit-verknuepfen.md) (Kind löscht Tag neben `LinkTag`),
  🟢 [B-1783](backlog/B-1783-ziel-aendern-neben-ziel-loeschen.md) (`eval!` nach Ziel-Löschen).

**Zähler Sprint 210: 2** (Fund 1 Selbst-Fund Testerwartung, Fund 2 Review 🟡).

**Suite, erster Versuch:** in mein eigenes `timeout 3500` gelaufen (exit 124, ≈ 58 min, vier Spuren parallel), also
**nicht fertig** und kein Beleg. Bis dahin vier Fälle rot, alle mit Laufzeiten von 2–6 min je Fall
(`SchreibwegMessungTests.Messung_Verlauf`, drei `ContractDocumentTests`) – Last, nicht nachgewiesen. Die Suite schrieb
`docs/api-examples/*` und `openapi-examples.generated.json` nur mit anderen Zeilenenden neu → zurückgesetzt. Zweiter
Lauf ohne Zeitgrenze.

**Suite, zweiter Versuch** (`dotnet test Pugling.sln -c Release`, ohne Zeitgrenze, nach dem letzten Code-Edit gebaut,
`echo exit` = 1): **3588/3590** in 1 h 1 min. Rot nur `ContractDocumentTests.Vertragsdokument_WirdGeschrieben_UndIstZwischenZweiHostsByteGleich`
(7 min) und `OpenApiExampleTests.OpenApi_EnthaeltVerifizierteRequestUndResponseBeispiele` (4 min), beide mit
„The client aborted the request“ – Zeitablauf unter der Last von vier Spuren, keine Zusicherung. Allein nachgefahren
(`--filter ContractDocumentTests|OpenApiExampleTests`): **5/5 grün**, exit 0. Die Suite schrieb wieder `docs/api-examples/*`,
`openapi-examples.generated.json` und `docs/openapi/v1.json` nur mit anderen Zeilenenden (`--ignore-cr-at-eol` leer) →
zurückgesetzt. `dotnet format whitespace --verify-no-changes` über die nach dem Review geänderten Dateien: exit 0.

## Runde 2 — Rollengang / Abnahme Sprint 210

Kopie der echten DB über `kopie-server.sh` auf **:5211** (nicht :5201: vier Spuren laufen parallel, :5201 ist der
Vorgabeport der Nachbarn), nach dem letzten Code-Edit gebaut und gestartet, danach per PID beendet. Maschinengang
`rollengang.py` (Scratchpad) mit Vater (Adult 1) und einem frisch angelegten zweiten Creator; alles Angelegte ist
am Ende wieder gelöscht. Ergebnis **36/36 Schritte wie erwartet** – der erste Lauf stand bei 35/36, weil das Skript
ein falsches Antwortfeld las (`exercises` statt `assignedExercises` von `KlassenarbeitDetail`), kein Produktfehler.

- **Vater (Supervisor) – abgenommen:** Hausaufgabe mit Fach `201`, mit unbekanntem Fach `400 invalid_reference`;
  Übung der Klassenarbeit zuweisen `200`, ein zweites Mal `200` mit der Übung genau einmal im Bündel; Tag verknüpfen
  `200`; unbekannte Klassenarbeit `404`; Ziel mit Etappe `201`, Etappe an unbekanntes Ziel `404`; Klassenarbeit
  ändern `200`, Zuweisung aufheben `204`. „Im Normalfall ändert sich für mich nichts; das Gleichzeitige kann ich nicht
  klicken, das tragen die Fenster-Tests.“
- **Creator – abgenommen:** Reihe ändern `200`; Recht vergeben `201`, erneut `200`, auf unbekannte Übung `404`;
  fremde Übung bewerten `200`, Bewertung überschreiben `200`, eigene `403 cannot_rate_own_exercise`; Übung markieren
  `200`, unbekannte Übung `400 invalid_reference`.
- **Sohn (Student) – Regressionszeuge:** kein Student-Pfad im Diff; Suite grün bis auf die zwei nachgefahrenen
  Zeitabläufe. Eigene Schritte im Gang: keine.

## Retrospektive

**Nachschau:** Commits des Vorsprints der Spur a (12-12) gelesen: `e0795a37` (B-1712), `8ae4807a` (B-1713/B-1730),
`99c8a15a` (B-1732) – in den gebauten Wegen steht die Sperre vor jeder Prüfung, kein Neu-Lesen mit `!` nach dem
Commit. **Entgangen:** die Übungs-Schreiber Recht vergeben, Bewerten, Markieren lagen im Suchauftrag von B-1713 →
B-1713 in `entgangen_bei` von [B-1733](backlog/B-1733-verweise-auf-uebung-und-fach-ausserhalb-der-sperre.md) ergänzt
(dort schon B-1710/1711/1732). `nachgeschaut: 2026-12-13` auf B-1712, B-1713, B-1730, B-1732. Index: **Nachgeschaut
683 von 794**.

**Was die eigenen Tore durchgelassen haben:** nichts von außen; beide Funde kamen aus der Schleife (Selbst-Fund der
Testerwartung, Review-🟡 `LinkTag`). Aber die Kette zeigt ein Muster: B-1710 → B-1713 → B-1732 → B-1733 →
B-1780–1783 – jede Runde findet weitere Schreiber mit Prüfung außerhalb der Sperre, weil die Suche per Hand läuft
(Grep nach `AnyAsync` vor `SaveChanges`) und die Menge der Schreiber nicht abgeschlossen ist.

**Vorschlag (nur vorgeschlagen, Freigabe: Retro-Mechanismen nicht selbst einbauen):**

- **(EC) Senke für verschwundene Verweise:** analog zu B-1731 ein `IExceptionHandler` für `DbUpdateException` mit
  SQLite-Fehler 787 (FOREIGN KEY) → `409` mit eigenem Code (z. B. `reference_vanished`, „neu laden“). Das beendet die
  500-Klasse für **alle** künftigen Schreiber auf einmal; die Einzel-Sperren bleiben nötig, wo der Schreiber ein
  besseres Ergebnis kennt (`404`, `null` setzen). Gegenargument: Ein Trigger-Abbruch (`StichtagTests.cs:269`,
  `TowerUpgradeTests.cs:615` erwarten dort heute 500) muss sauber unterschieden werden – darum Entscheidung des Vaters.
- **(ED) Reflexiver Fenster-Test:** je schreibender Route mit Verweis im Body ein `DeleteInWriteWindow`-Lauf aus
  einer Tabelle, mit Ratsche „jede Route mit FK-Feld im DTO hat einen Fall“ – teurer (≈ 3 s je Fall), aber schließt
  die Menge.

**Bewusst ungedeckt:** B-1780 (Import verwirft still bei gelöschtem Fach, 🟡) und B-1781–1783 (🟢) – als Stories auf
`idee`, nicht gebaut (Lauf-Ende erreicht, siehe unten).

## Offene Roadmap (priorisiert)

[docs/backlog/](backlog/README.md). Nächste Kandidaten derselben Spur, in dieser Reihenfolge, weil B-1780 als einziger
ein sichtbares Fehlverhalten statt eines 500 trägt:
[B-1780](backlog/B-1780-schul-hausaufgaben-import-verschluckt-fach-loeschen.md) →
[B-1783](backlog/B-1783-ziel-aendern-neben-ziel-loeschen.md) →
[B-1781](backlog/B-1781-letzten-owner-gleichzeitig-entfernen.md) →
[B-1782](backlog/B-1782-tag-loeschen-neben-klassenarbeit-verknuepfen.md) (alle `Defekt`, voraussichtlich S;
Refinement-Notizen im Abschnitt Review oben).

## Schlussbericht

- **Abgenommen:** [B-1731](backlog/B-1731-aendern-einer-gerade-geloeschten-zeile.md) (Senke `DbUpdateConcurrencyException` → `409 concurrency_conflict`),
  [B-1733](backlog/B-1733-verweise-auf-uebung-und-fach-ausserhalb-der-sperre.md) (Hausaufgabe, Recht, Bewertung, Markierung unter der Sperre),
  [B-1742](backlog/B-1742-loeschen-waehrend-zuweisen-gibt-500.md) (Zuweisen, Tag verknüpfen, Etappe unter der Sperre).
- **Verworfen (gegenstandslos):** [B-1741](backlog/B-1741-lehrplan-prueft-fach-und-unit-ausserhalb-der-sperre.md),
  [B-1743](backlog/B-1743-uebung-in-geloeschte-unit-gibt-500.md) – schon behoben durch B-1732/B-1713 auf `main`; Spur b
  las den Code auf dem älteren Stand `b38015cb`.
- **Neu (idee):** B-1780, B-1781, B-1782, B-1783.
- **Branch:** `claude/nachtlauf-2026-12-13-a-c7f0a0` (Basis `515597ff`), ungemergt, ungepusht; letzter Commit im Git-Log
  der Branch (je Story ein Commit plus ein Doku-Commit).
- **Tests:** volle Suite 3588/3590, die zwei roten (Zeitablauf unter Last) allein 5/5 grün; neue Klasse
  `SchreibsperreFensterTests` 11/11; Rückspiel-Probe je Datei mit genau den erwarteten roten Fällen (Tabelle oben).
- **Migrationen:** keine.
- **Zähler Sprint 210:** 2 von 5.
- **Fragen an den Vater:** (1) Vorschlag (EC) – eine Senke `FOREIGN KEY` → `409` für alle Schreiber? (2) Vorschlag (ED) –
  reflexiver Fenster-Test mit Ratsche? (3) Sollen B-1780–1783 im nächsten Lauf gebaut werden?

## Nachtrag — Entscheidungen zu den Fragen an den Vater

Der Vater hat die drei Fragen am 2026-12-13 an Claude delegiert („nach deinen eigenen Empfehlungen“). Prämisse vorher
am Code geprüft: der FK-Fehler ist eindeutig unterscheidbar (erweitert 787, schon in `SaveRace.cs:26` und
`DailyTaskAddService.cs:100` genutzt), außerhalb der Migrationen gibt es keine `RAISE(ABORT)`-Trigger.

1. **(EC) Senke für verschwundene Verweise – ja**, als [B-1784](backlog/B-1784-fremdschluessel-senke-409.md) (`gegrillt`):
   nur Code 787, Antwort mit dem vorhandenen `409 concurrency_conflict` statt eines neuen Codes, Einzel-Sperren bleiben
   dort, wo der Schreiber ein besseres Ergebnis kennt.
2. **(ED) Reflexiver Fenster-Test – nein.** Er prüfte nur „kein 500“, und genau das garantiert B-1784; das fachlich
   richtige Ergebnis kann er nicht beurteilen, und er kostete ≈ 3 s je Fall. Als Entscheidung 5 in B-1784 festgehalten.
3. **B-1780–1783 – alle vier bauen**, denn keiner ist ein reiner 500 und die Senke deckt keinen davon. Reihenfolge im
   nächsten Sprint der Spur, zusammen mit B-1784 (fünf Stories, alle S, ein Revier): B-1780 (stilles Verwerfen) →
   B-1781 (Übung ohne Owner) → B-1783 (NRE) → B-1782 (kleinstes Fenster) → B-1784 (Netz zuletzt, damit sein
   Fenster-Fall einen Schreiber wählt, der danach wirklich noch ohne Sperre ist).

## Sprint 211 — Ziel & Umfang

Gestartet am 2026-12-13 auf „Ja, Sprint fahren“ des Vaters, Branch `claude/entscheidungen-spur-a-2026-12-13` (Basis `main`
`901b3c7a` + Entscheidungs-Commit `645d0979`). Der Worktree liegt unter demselben Pfad wie der von Sprint 210 (der
alte war nach dem Merge entfernt; der Schreibschutz der Sitzung hängt am Pfad). Freigaben wie in Sprint 210, Zähler neu
bei 0.

**Sprint-Ziel (Vater):** „Was ich oder ein zweiter Tab gleichzeitig löschen, macht keinen Speichern-Knopf mehr zum
Serverfehler und keine Antwort mehr zur Lüge – der Import verschluckt nichts, eine Übung bleibt nie ohne Owner.“

**Umfang:** [B-1780](backlog/B-1780-schul-hausaufgaben-import-verschluckt-fach-loeschen.md),
[B-1781](backlog/B-1781-letzten-owner-gleichzeitig-entfernen.md),
[B-1783](backlog/B-1783-ziel-aendern-neben-ziel-loeschen.md),
[B-1782](backlog/B-1782-tag-loeschen-neben-klassenarbeit-verknuepfen.md),
[B-1784](backlog/B-1784-fremdschluessel-senke-409.md) – alle `Defekt`, S, `geschaetzt`.

**Refinement** (am Code nachgestellt an `645d0979`, Release, `SchreibsperreNachzugTests` + `SchulImportFensterTests`):
**8 von 8** Fenster-/Senken-Fällen rot (Import 2× `taken` 0, Owner beide `204`, Tag Vater `200`, Ziel 2× 500,
Senke lehnt ab, Anmerkung 500); die drei AK-2-Fälle von B-1784 grün als Absicht (sie werden erst rot, wenn die Senke zu
breit hört). `DeleteInWriteWindow` bekam `FireOnAnyCommand` (für das Fenster *nach* dem Commit bei B-1783).

**Entwickler-Brief:**

- **Quelle der Wahrheit:** die SQLite-Schreibsperre (`BEGIN IMMEDIATE` über `db.Database.BeginTransactionAsync`); eine
  Prüfung gilt nur, wenn sie unter derselben Sperre liest, unter der gespeichert wird.
- **Reihenfolge:** B-1780 (Import: Sperre nach dem Abruf, Fächer unter ihr neu prüfen) → B-1781 (`Remove`: Sperre vor
  `EnsureOwnerAsync`) → B-1783 (`eval is null` → 404, Controller-`Create` ohne `value!`) → B-1782 (`TagsController.Delete`:
  Sperre vor `FindOwnedAsync`; `UntagExercise` bewusst nicht, Entscheidung 2) → B-1784 (Senke: Zweig für
  `DbUpdateException` mit `SqliteExtendedErrorCode` 787).
- **Drei Nachbarn je Senke/Feld:** *Schreiber* des Owner-Bestands: nur `ExerciseGrantsController.Add/Remove` (grep
  `ExerciseGrants.Remove`, `LastOwner`). *Schreiber* der Hausaufgaben mit Fach: `HomeworkController.Create` (B-1733, unter
  Sperre) und der Import. *Andere Regeln an derselben Ausgabe* der Senke: die 26 lokalen `catch (DbUpdateException …)`
  laufen vorher (u. a. `SaveRace.cs:26` mit 787, `DailyTaskAddService.cs:100` mit 787) und bleiben; die zwei
  500-Erwartungen (`StichtagTests.cs:269`, `TowerUpgradeTests.cs:615`) sind `RAISE(ABORT)` = 1811.
- **Guards:** kein neuer Fehlercode (beide Antworten nutzen `concurrency_conflict`, `invalid_reference`, `not_owner`), keine
  neue Route, kein neuer Routenparameter-Typ, keine Migration.
- **Testweg:** je AK-Fall ein Test oben; danach Rückspiel je Fix-Datei auf `HEAD` (Debug); volle Suite Release; Rollengang
  an der Kopie (:5211).

## Iteration Sprint 211 — umgesetzt

**Backend:**

- `SchoolHomeworkImportService`: frühe Rückgabe ohne Kandidaten, dann Sperre nach dem Abruf. Unter ihr wird geprüft,
  was schon übernommen ist, und die Fächer werden ein zweites Mal gelesen (ein gelöschtes wird `null`). Der Fang ist
  auf 2067/1555/787 verengt.
- `ExerciseGrantsController.Remove`: Sperre vor der Eigentumsprüfung.
- `TagsController.Delete` und `UntagExercise`: Sperre vor `FindOwnedAsync`.
- `ObjectiveService.Create/Update`: `eval is null` → nicht gefunden; `ObjectivesController.Create`: `null` → `404`.
- `ConcurrencyExceptionHandler`: zweiter Zweig für `DbUpdateException` mit innerem SQLite-Code 787.

**Tests:** `SchreibsperreNachzugTests` (11 Fälle), `SchulImportFensterTests` (2); `DeleteInWriteWindow.FireOnAnyCommand`.

**Rückspiel- und Mutantenprobe** (Debug, nach dem letzten Code-Edit, je Lauf beide Klassen, 12 Fälle):

| Probe | rot (gemessen) | erwartet |
|---|---|---|
| `SchoolHomeworkImportService` auf `HEAD` | Import AK 1 + AK 2 | 2 |
| Mutant: kein zweiter Blick auf die Fächer | nur Import AK 1 | 1 |
| Mutant: keine Sperre im Import | Import AK 1 + AK 2 | 2 |
| `ExerciseGrantsController` auf `HEAD` | Owner-Fall | 1 |
| `TagsController` auf `HEAD` | Löschen + Entmarkieren | 2 |
| Mutant: `UntagExercise` ohne Sperre | nur Entmarkieren | 1 |
| `ObjectiveService` auf `HEAD` | Ziel anlegen + ändern | 2 |
| `ObjectivesController` auf `HEAD` | Ziel anlegen | 1 |
| `ConcurrencyExceptionHandler` auf `HEAD` | Senke 409 + Anmerkung | 2 |
| Mutant: Senke hört auf Primärcode 19 | drei AK-2-Theoriefälle | 3 |

Grundlinie nach dem Zurückspielen: 12/12 grün. Ein erster Mutant („jede `DbUpdateException`“) kompilierte nicht
(IDE0005, der `Sqlite`-Using wurde unbenutzt) und zählt nicht als Beleg; er ist durch den Primärcode-Mutanten ersetzt.
Release-Lauf der Fenster- und Nachbarklassen (`SchreibsperreNachzugTests`, `SchulImportFensterTests`,
`SchreibsperreFensterTests`, `SchoolHomeworkImportTests`, `VorbereitungsBuendelSperreTests`): **46/46**.
`dotnet format whitespace` und `style --verify-no-changes` über alle geänderten `.cs`-Dateien: sauber (ein Umbruch in
der Testdatei nachgezogen).

**Funde Sprint 211:**

- **Fund 1 (Selbst-Fund, Test, gezählt):** Die erste Probe ließ Import AK 2 auch beim Mutanten ohne zweiten Blick auf
  die Fächer rot werden. Die Ursache: `SchoolHomeworkService.FetchAsync` liest die Import-Tabelle schon vor der Sperre
  (`:116`), das Fenster öffnete sich also bei der Sperre statt unter ihr, und AK 2 prüfte dasselbe wie AK 1. Jetzt öffnet
  das zweite Lesen das Fenster; dazu die Zusicherung „Fach danach leer“.
- **Review** (`pugling-reviewer`, nur lesend, parallel zur Probe): kein 🔴.
  - 🟡 **Fund 2, gezählt:** Entscheidung 2 in B-1782 war falsch. Im Vorbereitungsfenster friert `LinkTag` das Bündel
    ein; ein Entmarkieren zwischen Prüfung und Löschen ließ eine Pflicht für eine Übung stehen, die das Kind mit `204`
    entfernt hatte. `UntagExercise` nimmt jetzt die Sperre, mit eigenem Test (AK 2).
  - 🟡 **Fund 3, gezählt:** Die Senke macht auch einen 787 zum 409, der kein Wettlauf ist (ungeprüfte Client-Id, fehlende
    Belegt-Prüfung an einem `Restrict`-Schlüssel). Das ist hingenommen und besser als ein 500, steht aber jetzt im
    Handler-Kommentar: zu suchen unter den Warnungen, nicht unter den Fehlern.
  - 🟢 behoben: Fang im Import verengt (2067/1555/787; ein echter Fehler hieß sonst still „0 übernommen“), frühe
    Rückgabe vor der Sperre ohne Kandidaten, Kommentar „nur `SaveChanges`-Schreiber“ (Bulk-`ExecuteUpdate/Delete`
    werfen eine nackte `SqliteException`).
  - 🟢 belassen: AK 2 von B-1784 prüft den Ausgangszustand (als Absicht beschriftet, Mutant „Primärcode 19“ macht ihn
    rot); das Anlege-Fenster bei B-1783 setzt voraus, dass zwischen `INSERT Objectives` und dem Commit kein weiterer
    Befehl läuft (ohne Etappen im Request wahr).
  - Geprüft ohne Befund: alle 26 lokalen `catch (DbUpdateException …)` laufen vor der Senke; nichts verlässt sich auf
    einen 787 als 500; keine geschachtelte Transaktion an den fünf Stellen; Timer und Fehlerweg des Imports unverändert.

**Zähler Sprint 211: 3 von 5.**

**Volle Suite** (`dotnet test Pugling.sln -c Release`, nach dem letzten Code-Edit, ohne Zeitgrenze): **3619/3619**,
exit 0, 18 min. `docs/api-examples/*`, `docs/openapi/v1.json` und `openapi-examples.generated.json` wieder nur mit
anderen Zeilenenden neu geschrieben (`--ignore-cr-at-eol` leer) → zurückgesetzt.

## Runde 3 — Rollengang / Abnahme Sprint 211

Kopie der echten DB auf **:5211**, nach dem letzten Code-Edit gebaut und gestartet, danach per PID beendet;
`rollengang211.py` (Scratchpad) mit Vater (Adult 1), einem neuen zweiten Creator und dem Testkind (Child 4):
**29/29 Schritte wie erwartet**, alles Angelegte am Ende gelöscht.

- **Vater (Supervisor) – abgenommen:** Ziel anlegen `201`, ändern `200`, löschen `204`, gelöschtes ändern `404`; Tag mit
  geplanter Klassenarbeit verknüpfen `200`. Der Import lief an der Kopie bewusst **nicht** (er riefe das echte WebUntis);
  stattdessen ein Blick auf die importierten Zeilen der Kopie: 11 Einträge → 10 Hausaufgaben, **7 davon ohne Fach**
  (Eintrag ohne passendes Pugling-Fach). Ein inzwischen gelöschtes Fach landet in genau dieser Form, die der Vater schon
  kennt. „Dass der Import still nichts übernimmt, sehe ich nicht mehr kommen – das tragen die Fenster-Tests.“
- **Creator – abgenommen:** zweiten Owner eintragen `201`, entfernen `204`, letzten Owner entfernen `409 last_owner`;
  Anmerkung mit Übungs-Kontext `201`.
- **Sohn (Student) – abgenommen (Testkind):** Übung aus dem eigenen Tag nehmen `204`, Tag löschen `204`; ein Tag, das
  an einer geplanten Klassenarbeit hängt, löschen `409 tag_locked_by_class_test` – die Sperre greift unter der neuen
  Transaktion weiter.

## Retrospektive Sprint 211

**Nachschau:** die drei Commits von Sprint 210 (`ff15f9fd` B-1742, `b4dce0ad` B-1733, `e7da5c8c` B-1731, auf `main`
seit dem Merge) – in Sprint 211 kam kein neuer Defekt in ihrem Code heraus; das einzige Entgangene (der Import, B-1780)
steht schon mit `entgangen_bei: [B-1733]`. `nachgeschaut: 2026-12-13` auf B-1731, B-1733, B-1742. Index: **Nachgeschaut
700 von 810**.

**Was die eigenen Tore durchgelassen haben:** Fund 1 – ein Fenster-Test, der sich an der falschen Stelle öffnete (vor
der Sperre statt unter ihr), war grün und sah gültig aus; erst die Mutantenprobe („ohne zweiten Blick“ machte *beide*
Import-Fälle rot) zeigte, dass AK 2 die Sperre gar nicht prüfte. Fund 2 – eine Entscheidung „kein Test kann es
unterscheiden“, die ich ohne den Nachbarn `prep.ReconcileAsync` getroffen hatte; der Brief nannte die Schreiber des
Bündels nicht. Kein Fund kam von außerhalb der Schleife.

**Vorschlag (nur vorgeschlagen, Freigabe):**

- **(EE) `DeleteInWriteWindow` meldet, wo es feuerte:** eine Eigenschaft `FiredUnderLock` (gesetzt, wenn das Feuern in
  einem Befehl *innerhalb* einer Transaktion geschah, nicht bei deren Start oder bei einem Schreiben ohne Transaktion).
  Ein Fall, der „das Löschen wartet auf die Sperre“ behauptet, sichert `Assert.True(window.FiredUnderLock)` zu – dann
  wäre Fund 1 beim ersten grünen Lauf rot gewesen statt erst in der Mutantenprobe. Kosten: eine Eigenschaft, je
  Sperr-Fall eine Zeile.
- **(EF) Brief-Zeile für „kein Test kann es unterscheiden“:** eine solche Entscheidung nennt die Effekte, die der
  verglichene Schreiber *zusätzlich* zum Speichern auslöst (hier `ReconcileAsync`), sonst gilt sie als offen.

**Bewusst ungedeckt:** 787 aus Bulk-Befehlen (`ExecuteUpdate/Delete`) bleibt 500 (B-1784 Entscheidung, im Kommentar
benannt); `RemarksController` prüft seinen Kontext weiter außerhalb der Sperre (B-1733 Entscheidung 2), antwortet beim
Wettlauf aber jetzt `409` statt `500`.

## Schlussbericht Sprint 211

- **Abgenommen:** [B-1780](backlog/B-1780-schul-hausaufgaben-import-verschluckt-fach-loeschen.md),
  [B-1781](backlog/B-1781-letzten-owner-gleichzeitig-entfernen.md),
  [B-1782](backlog/B-1782-tag-loeschen-neben-klassenarbeit-verknuepfen.md),
  [B-1783](backlog/B-1783-ziel-aendern-neben-ziel-loeschen.md),
  [B-1784](backlog/B-1784-fremdschluessel-senke-409.md).
- **Branch:** `claude/entscheidungen-spur-a-2026-12-13` (Basis `main` `901b3c7a`), ungemergt, ungepusht; je Story ein
  Commit plus ein Doku-Commit.
- **Tests:** volle Suite 3619/3619; neue Klassen `SchreibsperreNachzugTests` (11) und `SchulImportFensterTests` (2), 46/46
  mit den Nachbarklassen; Probe-Tabelle oben.
- **Migrationen:** keine.
- **Zähler Sprint 211:** 3 von 5.
- **Fragen an den Vater:** (1) Vorschlag (EE) – soll der Fenster-Helfer melden, ob er unter der Sperre feuerte? (2)
  Vorschlag (EF) – Brief-Zeile für „nicht unterscheidbar“-Entscheidungen? Die Kette B-1710 → B-1784 ist mit der Senke
  geschlossen; neue Stories aus Sprint 211: keine.
