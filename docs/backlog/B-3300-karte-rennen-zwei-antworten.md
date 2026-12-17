---
tags: [typ/story, status/abgenommen, bereich/motivation, rolle/student]
aliases: [Karten-Rennen]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: ""
vertragsbruch: nein
nachgeschaut: ""
quelle: Review Nachtlauf 2026-12-16b Spur a, B-1157
grund: ""
ersetzt_durch: []
---

# B-3300 · Zwei gleichzeitige Antworten auf dasselbe Wort können die Antwort-Buchung mit 500 beenden

`CardService.WinAsync` prüft „Karte schon da?“ (Local + `AnyAsync`) und legt sie an; gespeichert wird erst mit der Antwort. Treffen zwei
Antworten desselben Kindes auf dasselbe Wort gleichzeitig ein, legen beide eine Karte an; der Unique-Index (Kind, Vokabel) fängt das ab, aber als
unbehandelte `DbUpdateException` – die ganze Antwort-Buchung scheitert, obwohl die Karte nur Beiwerk ist. Ein Kind spielt seriell, darum selten
(zwei Geräte, Doppelklick am Rundenende). Behebung: die Verletzung des Karten-Index gezielt fangen (mit Begründung) oder die Karte nach dem Commit
gesondert buchen.

## Verlauf

- **2026-12-16** — angelegt aus dem Review von B-1157 (Nachtlauf 2026-12-16b, Spur a). Nicht gebaut: erst am Code ein Rennen reproduzieren.

## Entscheidungen

*Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten.*

1. **Ein Rennen auf der Karte wird `409 concurrency_conflict`, kein 500** – in der einen Senke (`ConcurrencyExceptionHandler`), nur für den Karten-Index (Meldungstext enthält `CollectedCards.`); jede andere Unique-Verletzung bleibt ein 500 (Bug, kein Rennen). *Kosten:* die Antwort des Verlierers wird nicht gebucht, das Kind sendet sie nochmals und trifft die schon vorhandene Karte; statt die Buchung an allen fünf Schreibwegen einzeln abzufangen, fängt die Senke alle. Die Haupt-Antwortwege (Üben, Test) wiederholen ohnehin über `SaveRace` (Unique 2067) – dort kommt der Fall nie bis zur Senke.

- **2026-12-17** — Nachtlauf Spur c (Sonnet), Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. **Am Code nachgeprüft:** `PositionPracticeController.Review` und `PositionTestsController` fangen Unique 2067 schon über `SaveRace` und rechnen die Antwort neu – dort war es nie ein 500. Ungeschützt waren Turm (`TowerGameService.Assign` ruft `SaveChangesAsync` ohne Fang), Mischrunde und Upgrade-Antwort: dort endete das Rennen als 500. Gebaut: `IsCardRace` in der Senke, Test `Senke_Beantwortet_Karten_Rennen_Mit_409`; der bestehende Fall `Senke_Laesst_Andere_Constraints_Durch` (2067/1555/1811 ohne Tabellenname) bleibt unverändert grün. Rote Probe (`IsCardRace` → `false`): erwartet 1 rot, gemessen 1 (`Senke_Beantwortet_Karten_Rennen_Mit_409`). Reviewer `pugling-reviewer`: 🟢 „korrekt, begründet gefangen“. Belegt als Integrationstest an der Senke (kein Rennen im echten Parallelbetrieb erzeugbar; Ersatz für Rollengang, ausdrücklich benannt). Tore `ConventionGuardTests`/`SchemaGuardTests`/`ProblemTextGuardTests` mit 188 Tests der Familie grün. Commit 4670c251.
