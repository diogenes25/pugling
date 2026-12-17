---
tags: [typ/story, status/in-arbeit, bereich/training, bereich/backend, rolle/student]
aliases: [Generierte Typen in Positionen]
status: in-arbeit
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
3. **Atom = Muster, Index = Rang der Rechenart (Enum-Reihenfolge), doppelte Einträge zählen einmal.** Der Index hängt nicht an der Reihenfolge der Autorenliste. Kosten: wer eine Rechenart ergänzt, die in der Enum-Reihenfolge vor einer vorhandenen liegt, verschiebt deren Index um eins (ein Kind verliert den Kasten dieses Musters) – für Drills ohne gespielte Positionen folgenlos, bei laufenden zu beachten.
4. **Keine Migration.** Der Leitner-Stand (`PositionItemProgress.ItemIndex`) hängt ohnehin am Atom; ist das Atom das Muster, braucht es keine neue Spalte. Kosten: [B-5102](B-5102-leitner-atom-aufgabenmuster.md) hat damit keinen eigenen Inhalt mehr und ist hier zusammengelegt.
5. **Kataloganwendung unberührt.** `generate`/`check` mit Seed (`CatalogGenerateCheck`) bleiben, ebenso `ProblemCount` dort; in der Position zählt `ProblemCount` nicht (eine Aufgabe je Muster und Tag).
6. **`wo: beides` ohne Oberflächenbau:** Die Karten rendert der Sohn-Bildschirm aus dem Server-Manifest; der Drill-Editor kennt Operationen schon. Rollengang als Integrationstest (Ersatzbeleg, benannt).

## Verlauf

- **2026-12-15** — angelegt in Nachtlauf Runde 4, Spur f aus der Teilung von [B-641](B-641-mathe-generator-je-aufgabenmuster.md) (Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten.).
- **2026-12-17** — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten (Nachtlauf e). Nachgeprüft, gebaut (Entscheidungen 1–6). Rote Probe: `ArithmeticDrillPositionTests` vor dem Bau 1/1 rot (`card` ist `null`), danach grün; Mutante „Seed ohne Tag“ lässt `ArithmeticDrillItemsTests.Gleicher_Tag_…` fallen (1 von 6 rot, erwartet 1).
