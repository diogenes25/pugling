---
tags: [typ/protokoll, bereich/pm]
---

# Sitzung 2026-12-17, Spur c: Sohn-Üben (Bewertung, Hilfe, Feedback)

Branch `claude/nachtlauf-2026-12-17-c-11ea42`, Rolle: Vater; Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach
Empfehlung des Agenten (Entscheidungen stehen je Story unter `## Entscheidungen`). Eigene Ports 5430–5439 vorgesehen, es lief keine
Instanz: alle Belege sind Integrationstests (Wegwerf-DB der Testfabrik) und Komponententests – kein Heimnetz, keine echte DB.

## Ergebnis je Story

| Story | Stand | Beleg |
|---|---|---|
| B-3300 Karten-Rennen | abgenommen | Senke `ConcurrencyExceptionHandler.IsCardRace`: 409 statt 500; rote Probe erwartet 1, gemessen 1 |
| B-3700 Wortart als Ersatz-Erklärung | abgenommen | `WordClassNote`; 6 Fälle, rote Probe erwartet 3, gemessen 3 |
| B-4300 Einstufungstest-Oberfläche | abgenommen | `PlacementOffered` + Link + Lauf; rote Proben erwartet 1/3, gemessen 1/3; **keine E2E** |
| B-587 Einstufungstest (Server) | abgenommen | Nachweis „bekannte Wörter fehlen in der Runde“ (total 2 statt 5) |
| B-1565 / B-1566 | `in-arbeit` | Anzeige steht (Spur e), Ersatz-Erklärung neu; wartet auf die Arcade-Probe von B-1561 |
| B-600 | `idee` | nachgeprüft: Stufen-Gerüst trägt nicht unverändert → geteilt (Server/Oberfläche), nicht gebaut |
| B-642 | `idee` | hängt an B-5101 (`idee`) |
| B-1157 | `in-arbeit` | Stufe c wartet auf Messung am Kind |
| B-1850, B-1852 | `idee` | nicht erneut gemessen, keine neue Vermutung |

## Funde und Zähler (Freigabe 10/11)

Zähler **3** von 5, alle 🟡 aus Reviews: (1) Label-in-Name am Einstufungs-Link, (2) „1 Wörter“, (3) Angebot nicht deckungsgleich mit
`placement/start` bei Fortschritt auf einer anderen Übung der Position (Test mit Mutante: gemessen rot). Ohne Zählung (🟢, billig behoben):
Münzen-Guard im Ergebnis, Vertragstext „nur heute“. Offen als 🟢: Zurück-Text nutzt den Aufwärm-Schlüssel, fehlende E2E.
Wächter-Lauf (Konvention/Schema/ProblemText/OpenAPI/DocsCapture/Endpunkt-Abdeckung/Karten/Turm/Mischrunde): 188/188 grün; keine neue
Pflichtzeile nötig (keine neue Route, keine neue Spalte, keine Migration).

## Betroffene Bestandstests

Keiner musste angepasst werden (vorhergesagt: keiner). `PositionStatus` bekam ein Feld mit Vorgabe am Ende.

## Nahtstellen zur Hilfe-Leiter (B-1561)

Nicht angefasst: `Review`-Antwort und `Explanation`-Kanal bleiben, die Wortart-Zeile reist darin; kein Eingriff in Stufenwahl oder Aufgeben.

## Retrospektive (nur Vorschlag)

1. **Nachschau zuerst:** B-1565/B-1566 trugen `wartet_auf: Spur E`, obwohl Spur e die Anzeige schon gebaut hatte – das Feld wurde nicht
   nachgezogen. *Vorschlag:* ein Lauf, der eine Teilarbeit abschließt, schreibt `wartet_auf` im selben Commit neu.
2. Ein E2E für neue Pfad-Knoten-Links fehlt (Abnahme mit benanntem Ersatz). *Vorschlag:* Einstufung → Lauf → Ergebnis als eigene Spec
   `e2e/einstufung.spec.ts` (Eintritt über `.pfad-knoten`-Nachbar) in der nächsten Sohn-Spur.
3. Ein Flag, das ein Angebot steuert, muss seine Bedingung **aus derselben Quelle** wie der Start lesen (hier gefunden: zwei Lesarten von
   „eingeführt“). *Vorschlag:* ein gemeinsamer Helfer `PlacementService.IsAvailable(pos)`.
