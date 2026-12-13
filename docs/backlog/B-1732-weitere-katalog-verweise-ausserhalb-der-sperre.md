---
tags: [typ/story, status/abgenommen, bereich/katalog, rolle/creator, rolle/supervisor]
aliases: [Weitere Katalog-Verweise außerhalb der Sperre]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-a.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1710, B-1711]
wartet_auf: ""
nachgeschaut: "2026-12-13"
---

# B-1732 · Weitere Schreiber prüfen Fach, Reihe oder Unit außerhalb der Sperre

Fund aus dem Review von Sprint 1 der Spur a vom 2026-12-12 (`pugling-reviewer`, 🟡, außerhalb des Diffs), am Code
gelesen, nicht nachgestellt. Dieselbe Familie wie [B-1713](B-1713-weitere-pruefen-dann-schreiben-stellen.md) und
[B-1730](B-1730-unit-anlegen-gegen-reihe-loeschen.md): Das Löschen von Fach, Reihe und Unit sperrt
(`SubjectsController`, `TextbookSeriesController`, `SeriesUnitsController`), diese Schreiber prüfen ihren Verweis
aber davor und speichern danach:

- `StudyPlansController.Create` (Fach, Unit über `FindUnitAsync`) und `Update` – beide Fremdschlüssel `SetNull`, das
  Löschen geht also durch, und der Plan trifft beim Einfügen den Fremdschlüssel (500). Weg des **Vaters**.
- `TextbooksController.Create`/`Update` (Fach, Reihe, Unit).
- `CreatorProfilesController.Create`/`Update` (Fach, Reihe).
- `ExerciseCategoriesController.Create` (`SubjectExists`) und `GrammarTopicsController.Create` (Fach).

## User Story

Als **Vater** oder **Creator** möchte ich, dass ein Plan, ein Lehrbuch, ein Fachlehrer-Profil, eine Kategorie oder ein
Grammatik-Thema, das ich neben dem Löschen seines Fachs, seiner Reihe oder Unit anlege oder ändere, entweder gespeichert
oder sauber abgelehnt wird – nie ein Serverfehler.

## Ist-Stand am Code (geprüft 2026-12-12, Spur a, Sprint 2)

- Nachgestellt am Stand `dedb08d0` mit acht neuen Fällen in `KatalogLoeschenFensterTests` (`DeleteInWriteWindow`):
  alle acht **500** auf der Schreibseite, das Löschen schon durch (`204`).
- Ursache: Jeder dieser Wege prüft den Verweis mit `AnyAsync`/`FirstOrDefaultAsync` ohne Sperre und speichert danach.
  Alle Fremdschlüssel sind `SetNull` oder `Cascade`, das Löschen prüft sie also nicht, und das Einfügen bzw. Ändern
  trifft den Fremdschlüssel einer schon gelöschten Zeile.

## Entscheidungen

1. **Jeder der acht Wege öffnet die Transaktion unmittelbar vor der ersten Verweisprüfung** und bestätigt nach dem
   letzten Schreiben (Muster B-1713). Das Löschen sperrt schon (B-1710/B-1711), also genügt die Schreibseite.
2. **Beim Plan gehört das Abschalten des Nachbarplans (`DeactivateSameSubjectPlansAsync`) mit in die Transaktion**:
   Speichern und Abschalten werden atomar; nach außen ändert das nichts.
3. Prüfungen ohne Katalog-Verweis (Titel, Eigentum, Kind) bleiben vor der Sperre: eine Ablehnung dort nimmt keine.
   Bewusst in Kauf genommen (Review 🟢): die drei PATCH-Wege laden ihre Zeile vor der Sperre. Löscht jemand dazwischen
   den Verweis, den die Zeile schon trägt, antwortet der Weg mit veralteter Id (Lehrbuch: `400 invalid_reference` auf
   ein nicht geschicktes Feld) – nie ein 500, das Feld wird nicht geschrieben, und das Verhalten bestand schon vorher.

## Akzeptanzkriterien

Je Fall: Schreiber und Löschen im Fenster zwischen Prüfen und Schreiben. Erwartet: Schreiber zuerst, dann das Löschen
mit `204`; der Verweis ist danach `null` (SetNull) bzw. die Zeile weg (Cascade). *Rot, wenn:* der Weg den Verweis
außerhalb der Sperre prüft (dann antwortet er 500).

1. `POST study-plans {subjectId}` neben `DELETE subject` → `201`, `204`, `SubjectId` null.
2. `PATCH study-plans/{P} {seriesUnitId}` neben `DELETE unit` → `200`, `204`, `SeriesUnitId` null.
3. `POST children/{C}/textbooks {seriesId}` neben `DELETE textbook-series` → `201`, `204`, `SeriesId` null.
4. `PATCH children/{C}/textbooks/{B} {subjectId}` neben `DELETE subject` → `200`, `204`, `SubjectId` null.
5. `POST creator/profiles {subjectId}` neben `DELETE subject` → `201`, `204`, `SubjectId` null.
6. `PATCH creator/profiles/{P} {seriesId}` neben `DELETE textbook-series` → `200`, `204`, `SeriesId` null.
7. `POST subjects/{S}/categories` neben `DELETE subject` → `201`, `204`, Kategorie weg.
8. `POST grammar-topics {subjectId}` neben `DELETE subject` → `201`, `204`, Thema weg.

## Schätzung

- **Größe S**, `wo: backend`, keine Migration, kein Vertragsbruch, kein neuer Fehlercode.
- **Angriffsplan:** wie B-1713 – Transaktion vor die Prüfung, `CommitAsync` nach dem Speichern.
- **Testweg:** acht Fälle in `KatalogLoeschenFensterTests`, Rückspiel-Probe je Datei, volle Suite.

## Verlauf

- **2026-12-12** — angelegt in Spur a ([Protokoll](../pm-sitzung-2026-12-12-a.md)) aus dem Review von Sprint 1.
- **2026-12-12** — Sprint 2 der Spur a: am Code nachgestellt (acht Fälle, alle **500** auf der Schreibseite), allein
  gegrillt (Defekt, Freigabe 3) und geschätzt (S); gebaut.
- **2026-12-12** — AK 1–8 → `KatalogLoeschenFensterTests` Z. 206, 225, 248, 267, 287, 305, 324, 342. Rückspiel je Datei auf `HEAD` (Debug): `StudyPlansController` → genau Plan_Anlegen + Plan_Unit_Setzen rot, `TextbooksController` → die zwei Lehrbuch-Fälle, `CreatorProfilesController` → die zwei Profil-Fälle, `ExerciseCategoriesController` → Kategorie, `GrammarTopicsController` → Grammatikthema; Grundlinie danach 13/13 grün.
- **2026-12-12** — `pugling-reviewer`: kein 🔴/🟡; 🟢 Kommentar-Absatz in `ExerciseCategoriesController` behoben (ohne Zählung), 🟢 veraltete Id in den PATCH-Wegen → Entscheidung 3 ergänzt, 🟢 nur ein Verweis je Weg getestet (Sperre steht vor beiden Prüfungen) belassen; weitere Schreiber außerhalb des Diffs → [B-1733](B-1733-verweise-auf-uebung-und-fach-ausserhalb-der-sperre.md). Zähler Sprint 2: 0. Volle Suite `dotnet test Pugling.sln -c Release` (45 min unter Last): 3548/3549, wieder nur `ImpersonationTests.Lesegang_…` mit HTTP-Timeout; allein mit den Fenster-Tests 30/30 grün.
- **2026-12-12** — abgenommen (Spur a, Sprint 2). Rollengang an der Kopie (:5201): alle acht Wege im Normalfall und mit unbekanntem Verweis (201/200/400 `invalid_reference`/409/404), Fach löschen danach `204`, der Plan behält seine Unit und verliert das Fach.
