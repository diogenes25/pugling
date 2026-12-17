---
tags: [typ/story, status/abgenommen, bereich/training, bereich/backend, rolle/student]
aliases: [Generierte Typen in Positionen]
status: abgenommen
prio: P3
art: Wunsch
groesse: L
wo: beides
migration: ""
vertragsbruch: ""
quelle: B-641
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-5101 · Generierte Übungstypen in Plan-Positionen spielbar machen

Heute scheint `ArithmeticDrill` nur am Katalog-Endpunkt spielbar, ohne einzeln adressierbare Inhalte (`ItemsOf` leer) – **ungeprüft**. Ziel: ein generierter Typ (frische Aufgaben je Lauf) lässt sich als Position in einen Plan legen und spielen, mit Üben und Abschlusstest. Erst nachlesen, was heute fehlt (Items, Leitner-Zeilen, Test-Ablauf), dann schätzen. Voraussetzung für B-5102, B-5103 und B-642.

## Entscheidungen

*Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten.*

**Nachgeprüft am Code (2026-12-17, Spur e):** `ArithmeticDrillExerciseType.ItemsOf` gab `[]`; eine Position des Typs liefert in der Probe keine Karte (`/next` → `card: null`, roter Test `ArithmeticDrillPositionTests`, 1 von 1 rot). Alle Spielwege (Üben, Test, Bericht, Dosis) lösen Aufgaben über `PositionPlayService.ItemsOfAsync(pos, day)` → `ExerciseContentResolver.ItemsOfAsync` auf, und `Sitzung.Day` / `Versuch.Day` sind beim Start festgeschrieben.

1. **Ein erzeugter Typ stellt seine Muster als Atome und die Zahlen des Lerntags als reine Funktion.** Neue Schnittstelle `IDailyItemsExerciseType.ItemsOn(config, day)`; der Resolver reicht den Tag der Runde durch, `ItemsOf(config)` ohne Tag liest einen festen Referenztag. Grund: Alle 43 Aufrufer behalten ihre Signatur, und was die Karte zeigte, leitet die Bewertung aus demselben (Config, Tag) wieder ab. Kosten: eine Runde zeigt je Muster den ganzen Tag dieselbe Aufgabe (frische Zahlen je Tag, nicht je Runde); Aufrufer ohne Tag (Vorschau, Probe, Mischwiederholung, Extra-Training) sehen eine feste Aufgabe.
2. **Tag, nicht Uhr oder Zähler.** Der Seed ist FNV-1a über Config, `Day.DayNumber` und Muster, nie `Random.Shared`. Eine Runde über Mitternacht bewertet gegen den Tag, an dem sie begann (die Sitzung trägt ihren `Day`). Kosten: eine feste `seed` der Config friert die Zahlen über Tage ein (gewollt, zum Reproduzieren).
3. **Atom = Muster, Index = Platz in der Autorenliste, doppelte Einträge zählen einmal** (geändert nach Review, Fund 3: erst war es der Enum-Rang, dann hätte eine angehängte Rechenart die Box einer vorhandenen geerbt). Anhängen verschiebt nichts. Kosten: wer die Liste umordnet oder vorn einfügt, verschiebt Indizes und damit die Kästen; der Längenschutz beim Speichern fängt das nicht.
4. **Keine Migration.** Der Leitner-Stand (`PositionItemProgress.ItemIndex`) hängt ohnehin am Atom; ist das Atom das Muster, braucht es keine neue Spalte. Kosten: [B-5102](B-5102-leitner-atom-aufgabenmuster.md) hat damit keinen eigenen Inhalt mehr und ist hier zusammengelegt.
5. **Wege ohne Lerntag bieten erzeugte Übungen nicht an** (Review, Fund 2): Bonus-Training, Probeklausur und Aufwärmen laufen über `FixedCheckedStage`, das für `IsGenerated` `null` liefert – sonst zahlten sie auf die eine feste Referenz-Aufgabe, die ein Kind auswendig lernt. Feedback liest die Karte am Tag der Meldung. Der Seed hasht nur die zahlformenden Regeln, nicht die ganze Config (Fund 4). Kosten: erzeugte Übungen gibt es nur in Positionen, nicht im Bonus-Training.
6. **Kataloganwendung unberührt.** `generate`/`check` mit Seed (`CatalogGenerateCheck`) bleiben, ebenso `ProblemCount` dort; in der Position zählt `ProblemCount` nicht (eine Aufgabe je Muster und Tag).
7. **`wo: beides` ohne Oberflächenbau:** Die Karten rendert der Sohn-Bildschirm aus dem Server-Manifest; der Drill-Editor kennt Operationen schon. Rollengang als Integrationstest (Ersatzbeleg, benannt).

## Verlauf

- **2026-12-15** — angelegt in Nachtlauf Runde 4, Spur f aus der Teilung von [B-641](B-641-mathe-generator-je-aufgabenmuster.md) (Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten.).
- **2026-12-17** — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten (Nachtlauf e). Nachgeprüft, gebaut (Entscheidungen 1–6). Rote Probe: `ArithmeticDrillPositionTests` vor dem Bau 1/1 rot (`card` ist `null`), danach grün; Mutante „Seed ohne Tag“ lässt `ArithmeticDrillItemsTests.Gleicher_Tag_…` fallen (1 von 6 rot, erwartet 1).
- **2026-12-17** — **abgenommen** (Nachtlauf e). Commits 4dbb5d53, d40a79c0, 28ac21e2, fbacb73f und der Review-Fix-Commit. Belege: 147/147 gezielt (Drill, Gleichung, Konventionswächter), 289 mit Feedback/Extra/Probe/Warm-up bis auf den hier behobenen Index-Test; Frontend vitest 2316/2316, tsc sauber. Rollengang: Integrationstest `ArithmeticDrillPositionTests` (Ersatzbeleg, kein Browser: Sohn spielt die Position, Vorschau zeigt je Muster eine Aufgabe). `pugling-reviewer`: 3 🟡 + 1 🟢, alle behoben (Feedback-Tag, Wege ohne Lerntag, Index = Listenreihenfolge, Seed nur Regeln). Rote Probe: Drill-Position vor Bau 1/1 rot; Seed ohne Tag 1/6 rot (erwartet 1). Nicht belegt: volle Suite (Lauf unter Parallellast nicht gefahren), E2E, Browser.
