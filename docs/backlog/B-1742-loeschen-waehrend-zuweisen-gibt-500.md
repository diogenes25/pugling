---
tags: [typ/story, status/abgenommen, bereich/backend, rolle/vater]
aliases: [Klassenarbeit oder Ziel gelöscht während Zuweisen gibt 500]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-b.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1690]
wartet_auf: ""
nachgeschaut: "2026-12-13"
---

# B-1742 · Klassenarbeit oder Ziel gelöscht, während Übungen, Tags bzw. Etappen hinzukommen → 500

**User Story:** Als Vater möchte ich, dass ein Zuweisen an eine Klassenarbeit oder ein Ziel, das ich gleichzeitig in
einem anderen Tab lösche, sauber „nicht gefunden" bzw. „gespeichert, dann gelöscht" sagt – und dass eine Antwort
„E ist zugewiesen" auch heißt, dass E gespeichert ist.

## Ist-Stand am Code

Nachgestellt an `515597ff` (`SchreibsperreFensterTests`, Release):

- `KlassenarbeitenController.AssignExercises` (`:293ff`) lädt die Klassenarbeit über `FindOwnedAsync` vor der Sperre
  (`:299`) und prüft danach nicht, ob sie noch existiert; `Collection().Query().LoadAsync()` lädt nur nach, entfernt keine
  veralteten Zuweisungen. Neben `DELETE class-tests/K` → **500** (`Klassenarbeit_Uebung_Zuweisen_…`).
- Nachbar, beim Lesen gefunden: `LinkTag` (`:334ff`) prüft Klassenarbeit und Tag vor der Sperre aus
  `SaveAndReconcileAsync` → **500** (`Klassenarbeit_Tag_Verknuepfen_…`).
- `ObjectiveService.AddKeyResultAsync` (`:242`) liest das Ziel vor der Sperre → **500** (`Etappe_Hinzufuegen_…`).
- Nebeneffekt: hebt ein zweiter Tab die Zuweisung von E auf, während der Vater E erneut zuweist, bleibt die veraltete
  Zeile in `k.Exercises`: Antwort 200 mit E, gespeichert ist E nicht (`Zuweisen_Nach_Aufheben_Im_Zweiten_Tab_…`).

## Entscheidungen

1. Eigentumsprüfung (`FindOwnedAsync`) bleibt vor der Sperre (Ablehnung ohne Sperre); **unter** der Sperre wird die
   Klassenarbeit frisch gelesen (`ChangeTracker.Clear()` + `WithRelations()`): fehlt sie → `404`. Das räumt auch die
   veralteten Zuweisungen weg. Kosten: ein zweites Lesen der Klassenarbeit je Zuweisen.
2. `LinkTag` speichert unter einer eigenen Transaktion mit Klassenarbeit- und Tag-Prüfung darin; `SaveAndReconcileAsync`
   bleibt für die übrigen Aufrufer.
3. `AddKeyResultAsync` prüft das Ziel nur noch unter der Sperre (`AnyAsync`): das Ziel wird danach nicht gebraucht.
   Folge im Fenster: die Etappe wird zuerst gespeichert, das Löschen nimmt sie mit (201, 204) – Reihenfolge wie
   nacheinander.

## Akzeptanzkriterien

1. Zuweisen neben Löschen der Klassenarbeit: `404` + `204`, keine Zuweisung bleibt.
2. Tag verknüpfen neben Löschen der Klassenarbeit: `404` + `204`.
3. Etappe hinzufügen neben Löschen des Ziels: `201` + `204`, keine Etappe bleibt.
4. Zuweisen von E, während ein zweiter Tab E aufhebt: `200` + `204`, E ist gespeichert.

## Angriffsplan

`KlassenarbeitenController` (`AssignExercises`, `LinkTag`), `ObjectiveService.AddKeyResultAsync`. Testweg:
`SchreibsperreFensterTests` (vier Fälle), Klassenarbeits-/Ziel-Tests, Rückspiel-Probe je Datei, volle Suite.

## Verlauf

- **2026-12-12** — angelegt aus der Nachschau von B-1690 im Nachtlauf Spur b ([Protokoll](../pm-sitzung-2026-12-12-b.md)); Backend, außerhalb des Reviers dieser
  Spur, darum nicht gebaut.
- **2026-12-13** — ausformuliert, allein gegrillt (Freigabe 1, `Defekt`) und geschätzt (S) in Spur a
  ([Protokoll](../pm-sitzung-2026-12-13-a.md)); nachgestellt: AK 1–3 je **500** an `515597ff`; `LinkTag` als Nachbar
  dazugenommen.
- **2026-12-13** — AK 1 → `SchreibsperreFensterTests` Z. 107, AK 2 → Z. 148, AK 3 → Z. 169, AK 4 → Z. 126. Rückspiel auf `HEAD` (Debug): `KlassenarbeitenController` → AK 1, 2, 4 rot (erwartet 3, gemessen 3), `ObjectiveService` → AK 3 (erwartet 1, gemessen 1); Grundlinie danach 11/11 grün. AK 3 war zuerst mit `404` erwartet: ohne Lesen vor der Sperre gewinnt der Schreiber das Fenster – Test auf `201` korrigiert (Fund 1, gezählt).
- **2026-12-13** — `pugling-reviewer`: 🟡 `LinkTag` las nach dem Commit mit `!` erneut – ein Löschen direkt danach wäre ein NRE/500; jetzt `404` (Fund 2, gezählt). Zähler Sprint 210: 2. Außerhalb des Diffs → [B-1783](B-1783-ziel-aendern-neben-ziel-loeschen.md). Volle Suite `dotnet test Pugling.sln -c Release` (1 h unter Last der Spuren b–d): 3588/3590; rot nur `ContractDocumentTests.Vertragsdokument_WirdGeschrieben…` und `OpenApiExampleTests.OpenApi_Enthaelt…` mit „client aborted“ nach 4–7 min, allein 5/5 grün.
- **2026-12-13** — abgenommen (Spur a, Sprint 210). Rollengang an der Kopie (:5211 statt :5201, um die Nachbarspuren nicht zu treffen; Server nach dem letzten Edit gestartet, danach per PID beendet): 36/36 Schritte: Zuweisen `200`, erneut Zuweisen `200` mit der Übung genau einmal im Bündel, Tag verknüpfen `200`, unbekannte Klassenarbeit `404`, Etappe `201`, unbekanntes Ziel `404`.
