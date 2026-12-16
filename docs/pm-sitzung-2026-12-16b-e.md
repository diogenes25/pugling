# Sitzung 2026-12-16 (Nachtlauf b), Spur e: Sohn-Üben – Hilfe, Erklärung, Rückmeldung

Branch `claude/nachtlauf-1216b-e-ueben-481b65`. Ports 5450 (Wegwerf-Instanz), 5452/5453 (E2E). Keine Migration, kein Push.

## Entscheidungen

Freigabe des Nutzers (Autonomer Modus) 2026-12-16, Entscheidung nach Empfehlung des Agenten.

1. **B-1565/B-1566: nur das Etikett ändern, nichts Neues anzeigen.** Die Sohn-Anzeige existiert (`Lektion.tsx`, `explanation` bei richtig,
   falsch, Aufgeben). Begründung: eine zweite Anzeige wäre ein Parallelpfad. Kosten: Wortlaut „Zum Merken“ ersetzt „Regel“ überall.
2. **Ableitung von Wortart/Geschlecht ohne gepflegte Erklärung nicht bauen**, sondern als B-3700 ablegen. Begründung: Wortlaut-Frage
   (Sprache) und Gefahr, die Lösung zu verraten; berührt Bestandstests. Kosten: Altübungen bleiben ohne Zeile bis zum Datenlauf.
3. **B-1561 bleibt `in-arbeit`.** Begründung: E2E nicht grün gelaufen, Vaterprobe an der Arcade nicht erlaubt (Heimnetz). Der Rollengang
   per API steht; das reicht für „abgenommen“ nicht, weil die Spec die Oberfläche belegen soll.

## Rollengang Sohn (API, Wegwerf-Instanz)

| Schritt | Erwartet | Gemessen |
|---|---|---|
| Vokabel falsch, Lernkarte | `explanation` des Autors | „m. – En hiver, il neige. …“, `repeatsAtEnd` true |
| Regelaufgabe sofort aufgeben | 409 `give_up_too_early` | 409 |
| Tipp, dann aufgeben | 409 (leichtere Form fehlt) | 409 |
| Tipp + leichter (`stage` 101, `m_`), aufgeben | 200, Lösung, Erklärung, kein Münzgewinn | `expected` „me“, Hinweis, `awarded` 0, `repeatsAtEnd` true |

Eigener Fehler im Skript (Karte 1 statt der aktuellen Karte 0 geleaktet) erklärte ein `cannot_ease` – kein Produktfund.
Abschlusstest und Leitner nicht eigens gegangen (außerhalb der Zeit, Umfeld von B-1561 trägt sie in `AufgebenTests`).

## Proben und Zahlen

- vitest `Lektion.test.tsx` + `SohnPractice.test.tsx`: 140/140 grün (vorher mit „Regel“ rot: die vier Zusicherungen, vorhergesagt).
- E2E `hilfe-leiter.spec.ts`: Lauf 1 rot an einem Selektor (zwei Treffer, korrigiert), Läufe 2–5 scheiterten am Start des Servers unter
  Last. **Nicht grün gelaufen.**
- Fünfer-Zähler: 1 (Selektor der eigenen Spec; Test-Code geändert), keine Reviewer-Funde.
- Reviewer-Agenten nicht eingesetzt (Diff: zwei Textzeilen, vier Testzeilen, eine ungelaufene Spec) – ausdrücklich als Selbst-Check.

## Offenes

- E2E-Spec grün fahren (`PUGLING_E2E_API_PORT=… PUGLING_E2E_WEB_PORT=…`, ruhige Maschine); Vaterprobe nach Heimnetz-Neustart; Datenlauf.
- B-3700 (Idee). `tsc -b` im Worktree (Junction auf node_modules) lief durch: 0 Fehler, dauert aber über 5 Minuten.
