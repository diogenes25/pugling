---
tags: [typ/story, status/abgenommen, bereich/backend, rolle/vater, rolle/creator]
aliases: [Fremdschlüssel-Senke 409]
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
entgangen_bei: [B-1710, B-1713, B-1732, B-1733]
wartet_auf: ""
---

# B-1784 · Ein Schreiber, dessen Verweis gerade gelöscht wurde, antwortet 409 statt 500 – an einer Stelle für alle

Als **Vater oder Creator** will ich, dass ein Speichern, dessen Fach, Übung oder Klassenarbeit im selben Moment
gelöscht wird, mit „neu laden“ antwortet statt mit einem Serverfehler – auch bei Schreibern, die noch niemand
unter die Sperre gezogen hat.

## Ist-Stand

Jede Runde seit B-1710 findet weitere Schreiber, die ihren Verweis außerhalb der Schreibsperre prüfen (B-1713 →
B-1732 → B-1733 → B-1780–1783). Ein Insert gegen eine gerade gelöschte Zeile wirft `DbUpdateException` mit
`SqliteException { SqliteExtendedErrorCode: 787 }` (FOREIGN KEY) und endet ohne lokalen Fang als `500`. Einzelne Stellen
unterscheiden 787 schon heute (`Data/SaveRace.cs:26`, `Services/Supervisor/DailyTaskAddService.cs:100`); B-1731 hat für
`DbUpdateConcurrencyException` bereits eine Senke (`Errors/ConcurrencyExceptionHandler.cs`).

## Entscheidungen

Vom Vater am 2026-12-13 an Claude delegiert („nach deiner Empfehlung“); Vorschlag (EC) der Retro Sprint 210.

1. **Senke statt Suche:** `ConcurrencyExceptionHandler` beantwortet zusätzlich eine unbehandelte `DbUpdateException`,
   deren innere `SqliteException` den erweiterten Code **787** trägt. Grund: die Menge der Schreiber ist offen, die
   Senke schließt die 500-Klasse für alle künftigen. Kosten: ein Zweig in einem vorhandenen Handler.
2. **Vorhandener Code `409 concurrency_conflict`, kein neuer:** für den Client heißt beides „das, worauf du dich
   beziehst, hat sich gerade geändert – neu laden“. Grund: kein neuer Vertragscode, keine neue Meldungsübersetzung.
   Kosten: der Client kann „geändert“ und „Verweis weg“ nicht unterscheiden – braucht er auch nicht.
3. **Nur 787.** Unique (2067/1555) und Trigger-Abbrüche (1811) bleiben 500 bzw. Sache der Schreiber: ein Unique-Treffer
   ohne Fang ist ein Programmierfehler, kein Wettlauf. Die zwei 500-Erwartungen `StichtagTests.cs:269` und
   `TowerUpgradeTests.cs:615` sind keine 787 und bleiben.
4. **Die Einzel-Sperren bleiben, wo der Schreiber ein besseres Ergebnis kennt** (`404`, `null` setzen, idempotent
   `200`) – die Senke ist das Netz, nicht der Ersatz. B-1780–1783 werden darum trotzdem gebaut (keiner von ihnen ist ein
   reiner 500).
5. **Kein reflexiver Fenster-Test (Vorschlag ED abgelehnt):** er prüfte je Route nur „kein 500“, und genau das garantiert
   die Senke; das fachlich richtige Ergebnis (404/201/null) kann eine Tabelle nicht beurteilen. Dazu ≈ 3 s je Fall
   auf einer Suite, die unter Last schon eine Stunde braucht.

## Akzeptanzkriterien

1. Unbehandelte `DbUpdateException` mit innerer `SqliteException` (Code 19, erweitert 787) → `409 concurrency_conflict`,
   Warnung im Log, `traceId` gestempelt.
2. Dieselbe Ausnahme mit erweitert 2067, 1555 oder 1811 → die Senke lehnt ab (`false`), es bleibt beim 500.
3. Lokale Fänge (`SaveRace`, `DailyTaskAddService`, die 26 `catch (DbUpdateException …)`) antworten unverändert – volle
   Suite grün.
4. Ein echter Wettlauf an einem Schreiber ohne eigene Sperre endet mit `409` + `204` (Fenster-Test mit
   `DeleteInWriteWindow`): gewählt ist `POST remarks` mit Übungs-Kontext, in B-1733 bewusst zurückgestellt.

## Angriffsplan

Zweig in `ConcurrencyExceptionHandler.TryHandleAsync` (Name dann passend verallgemeinern), Handler-Test mit
konstruierter `SqliteException(message, 19, 787)` für AK 1–2, ein Fenster-Fall für AK 4. Rückspiel-Probe je AK.

## Verlauf

- **2026-12-13** — angelegt aus Vorschlag (EC) der Retro Sprint 210 ([Protokoll](../pm-sitzung-2026-12-13-a.md));
  Entscheidungen vom Vater an Claude delegiert und nach dessen Empfehlung getroffen (1–5); Prämisse am Code geprüft
  (787 wird schon an zwei Stellen unterschieden, keine `RAISE(ABORT)`-Trigger außerhalb der Migrationen).
- **2026-12-13** — Sprint 211 (Spur a): ausformuliert, allein gegrillt (Freigabe 1, `Defekt`) und geschätzt (S); nachgestellt an `645d0979` mit `SchreibsperreNachzugTests`: AK 1 **rot** (Senke lehnt ab), AK 2 grün als Absicht (rot wird es erst, wenn die Senke auf Code 19 oder jede `DbUpdateException` hört), AK 4 **500**.
- **2026-12-13** — AK 1 → `SchreibsperreNachzugTests` Z. 253, AK 2 → Z. 270 (drei Fälle), AK 4 → Z. 282; AK 3 → volle Suite. Rückspiel `ConcurrencyExceptionHandler` auf `HEAD` (Debug): AK 1 + AK 4 rot (2/2); Mutant „Senke hört auf Primärcode 19“ → die drei AK-2-Fälle (3/3). Der Name `ConcurrencyExceptionHandler` bleibt (er deckt beide verlorenen Wettläufe).
- **2026-12-13** — `pugling-reviewer`: 🟡 ein 787, der kein Wettlauf ist (ungeprüfte Client-Id, fehlende Belegt-Prüfung), wird jetzt auch ein 409 mit Warnung statt eines 500 – hingenommen, im Handler-Kommentar benannt (Fund 3 Sprint 211, gezählt); 🟢 nur `SaveChanges`-Schreiber, Bulk-Befehle bleiben 500 – benannt. Volle Suite `dotnet test Pugling.sln -c Release` nach dem letzten Code-Edit: **3619/3619**, exit 0 (18 min).
- **2026-12-13** — abgenommen (Spur a, Sprint 211). Rollengang an der Kopie (:5211, nach dem letzten Edit gestartet, per PID beendet): 29/29 Schritte: Anmerkung mit Übungs-Kontext `201` im Normalfall; der Wettlauf selbst ist nur im Fenster-Test erreichbar.
