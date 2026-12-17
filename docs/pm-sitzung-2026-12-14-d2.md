# PM-Sitzung 2026-12-14 – Nachtlauf 2/D (Creator-Spur)

Branch `claude/nl-1214b-d-creator-f00d13` (ab main 590d9494). Kein Push, kein Merge, keine Daten gegen die echte DB.
Autonomer Modus (Freigabe des Nutzers 2026-12-14, Entscheidung nach Empfehlung des Agenten) für B-1761/B-1762.

## Stories

| Story | Ergebnis | Commit |
|---|---|---|
| B-703, B-601 | abgenommen (Ersatz-Rollengang: Live-Probe gegen Wegwerf-DB :5440) | 7a273a26 |
| B-1552 Rechenaufgaben (Scheitelpunktform) | abgenommen | f68ed981 |
| B-1760 Lehrer-Klasse + Beitrittscode | abgenommen, **Migration `LehrerKlassen`** | 1496053a |
| B-1565/B-1566 Creator-Seite (Beispielsatz/Erklärung je Aufgabe) | in-arbeit, wartet auf Spur E / B-1561 | 1496053a |
| B-1546 Posteingang offener Rückmeldungen | abgenommen (Endpunkt + Kasten) | 3497fdc1 |
| B-1433 Nacht-Skript je Kind | in-arbeit (Skript, Aufgabe nicht registriert) | 386f8bcf |
| B-1761, B-1762 | gegrillt (Entscheidungen 11–14 bzw. 3–5), **nicht gebaut** | 9f9d76db |
| B-641/642/587/590/617/600 | nachgeprüft, nicht gebaut (Gründe im Verlauf) | 9f9d76db |
| B-3300 | neu als idee (Lehrer-Oberfläche Klasse; NEUTRAL_PREFIXES prüfen) | 9f9d76db |

## Rote Proben (erwartet/gemessen)

B-703: 3/3 · Rechenaufgaben: 3/3 · Erklärung je Aufgabe: 3/3 · Klassen: 3/3 · Posteingang Backend: 1/1 · Posteingang Frontend: 2/2.

## Fünfer-Zähler: 4 (Grenze erreicht)

Gezählt: B-1552-Review 🟡 ×2 (LastNumber-Überlauf, Minus-Varianten), B-1760 Parallel-Join → 409, Bestandstest Grammatik (zwei gleiche Hinweise).
Ohne Zählung (vorhergesagt): SchemaGuard-FK-Zeilen, Ratsche 374→381→382.

## Betroffene Bestandstests

`CreatorAgentTests.Uebersetzung_und_Grammatik_entstehen_ebenfalls_selbstgetestet` (dritter Hinweis geändert); `SchemaGuardTests` (3 FK-Zeilen); `EndpointCoverageGuard.FullRunTouchedActions` 374→382 (Vorhersage, ohne Volllauf nicht gemessen).

## Migration

`LehrerKlassen` (nur Erweiterung der Kette). Nicht an einer DB-Kopie geprobt.

## Review-Funde zu B-1546 – auf Wunsch des Nutzers nachträglich behoben (nicht mehr gezählt; Rest offen)

Reviewer zu B-1546/B-1565/66/Frontend, alle ohne Blocker:

- 🟡 Posteingang-Link trägt kein `subjectId`: Reihe-Select (`disabled={!subjectId}`, VaterExercises.tsx:174) ist mit URL-Reihe gesperrt.
- 🟡 Posteingang lädt alle offenen Zeilen und gruppiert im Speicher (OpenFeedbackController); Schreibrecht-Regel dupliziert statt `ExercisePermissionService`.
- 🟡 Tests: Write- vs. Execute-Grant, Admin-Zweig, Student-403; Frontend: Ausfall-Senke, Mehrzeilen-Fall, `setTimeout` im Leerfall.
- 🟡 Kasten: `<b>` statt Überschrift, Link ohne Unterscheidung bei gleichem Titel.
- 🟢 `OpenCount` ≠ `Summary.Total` (nur Open), Übersetzungs-Erklärung ohne Längenkappung, Verb-Fall bei `KeepExample`, `JoinedByAdultId` ohne FK (Absicht), kein 429-Test, keine Mitgliederobergrenze je Klasse.
- Nicht verifiziert: Erreichbarkeit von `/vater/exercises` für ein Lehrer-Konto (siehe B-3300).

## Nicht ausgeführt

Volle Release-Suite (Auftrag), Heimnetz/echte DB, Ollama-Läufe, Registrierung der Windows-Aufgabe (B-1433).

## Retro (nur Vorschlag)

(1) Reviewer-Läufe *vor* dem Test-/Zählerstand einplanen, nicht nach dem letzten Commit. (2) Posteingang-Fund-Bündel als eigene Story (B-3301) statt Zähler zu sprengen. (3) Gruppierung serverseitig, sobald ein Posteingang mehr als Familiengröße hat.

## Nachtrag: Review-Funde B-1546 behoben

Behoben: SQL-Gruppierung/Take im Posteingang, Verweis auf `CanWrite`, Doku `OpenCount` ≠ `Total`, Tests (Write- vs. Execute-Grant, Kind 403, Schnitt nach neuester Meldung; Frontend: Ausfall + Retry, Mehrzeilen, StrictMode, kein setTimeout), Reihe-Select nicht mehr gesperrt, `<h3>`, `aria-label` am Link.
Rote Probe (Grant-Filter auf „jeder Grant“ + Take ignoriert): erwartet 3, gemessen 3. Nicht behoben: Admin-Zweig ungetestet, Übersetzungs-Erklärung ohne Längenkappung, Verb-Fall `KeepExample`.
