# Sitzung 2026-12-16, Spur B: Hilfe-Leiter (Nachtlauf 1)

Branch `nachtlauf/2026-12-16-hilfe`, Port 5202 (nicht gebraucht: keine Migration, nur gezielte Testläufe, keine Kopie-DB nötig).

## B-1561 – Etappen 2 bis 4 gegen die bestätigten Vorschläge nachgezogen

Etappen 2–4 standen seit 2026-12-07/08 gebaut da, wichen aber in drei Punkten von den Antworten des Vaters ab
(Backlog-Verlauf 2026-12-16). Alle drei Befunde der Vorprüfung am Code verifiziert, dann behoben:

| Regel | Ist-Stand vorher | Jetzt |
|---|---|---|
| Hilfe 1+2 zahlt halbe Münzen ohne Speed-Bonus | leichter geschaltete Karte / aufgedeckter Schritt zahlte nichts | halbe Basis (wie der Tipp, `hinted: true`), kein Speed, kein Combo, keine Neu-Punkte, Kasten bleibt; Stempel verhindert Doppelzahlung am Tag; nicht in der Nacharbeit-Runde (dort zahlt der Abschluss-Bonus) |
| Auflösung erst nach Hilfe 1+2 oder Fehlversuch | nur das Blatt versteckte den Knopf | Server: `409 give_up_too_early`, solange der Tipp (falls die Karte einen hat) nicht abgerufen ist, die leichtere Form (falls angeboten) nicht einmal genutzt ist oder noch ein Rechenweg-Schritt offen liegt; die Karte meldet `canGiveUp` entsprechend |
| angehängte Karte zählt erst beim richtigen Wiederkommen | Wiederkommen falsch oder mit Hilfe beendete die Runde trotzdem | eine aufgegebene Karte wird erneut angehängt, bis sie ohne Hilfe richtig (oder als halbrichtig mit Akzentfehler) kommt |

Auslegung „oder einen Fehlversuch": Ein Fehlversuch zeigt die Lösung ohnehin; ein Wiederkommen einer aufgegebenen Karte gilt
als bereits versuchter Platz und ist sofort aufgebbar (`IsRepeat`). Der Nachtrag des Vaters unterliegt der Reihenfolge nicht
(kein Tipp-Stempel, keine Leiter für ihn).

- Vertrag: additiv – neuer Fehlercode `give_up_too_early`; `canGiveUp` strenger; keine neue Eigenschaft.
- Migration: keine.
- Oberfläche: `SohnPractice.tsx` unverändert (liest `canGiveUp` des Servers); Text `lektion.withHelp` (de/en) sagt „halbe Münzen".
- Tests: `AufgebenTests` (3 neu, 3 angepasst: Hilfe vor dem Aufgeben), je ein Fall auf halbe Münzen in `HilfeLeiterTests`,
  `RechenwegSchritteTests`, `RemediationPositionTests` (vorher „zahlt nichts"); `SohnPractice.test.tsx` Mock auf `awarded: 2`.
- Rote Proben (Release, je Mutant): Tipp-Prüfung entfernt → `Aufgeben_Verlangt_Erst_…` rot; Ease-Prüfung entfernt →
  `Aufgeben_Nur_Mit_Tipp_…` + `Aufgeben_Zeigt_Loesung…` rot; Anhängen nur beim Aufgeben → `Aufgegebene_Karte_Zaehlt_…` rot;
  Hilfe voll statt halb bezahlt → `HilfeLeiterTests.Sortierter_Satz…` rot (der Rechenweg-Fall fiel dabei **nicht** –
  Zahlen dort ungünstig, siehe Offenes).
- Testzahlen: gezielt 61/61 (Aufgeben, Hilfe-Leiter, Rechenweg, Nacharbeit), 235 im weiteren Umfeld (Lernkarte, Aufbau-Stufe,
  Eingabefeld, Fehlerart) bis auf die sechs angepassten grün, Wächter/Schema/OpenApi/Tipp 123/123, vitest SohnPractice 94/94.
  Volle Suite nicht gefahren (Parallellast, Vorgabe).

## Offenes

- Rollengang an der laufenden Arcade und E2E-Spec fehlen weiter; `abgenommen` damit nicht gesetzt (Story bleibt `in-arbeit`).
- Der Mutant „Hilfe voll bezahlt" wird im Rechenweg-Test nicht gefangen (nur im Übersetzungs-Test).
- `tsc` im Worktree meldet 155 Fehler (Junction auf node_modules des Haupt-Checkouts, Typen alt); `dotnet format
  --verify-no-changes` ist in fremden Dateien (`PushController`, `WiedergutmachungTests`) rot – beides nicht aus dieser Spur.
