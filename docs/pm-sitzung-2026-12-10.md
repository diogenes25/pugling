---
tags: [typ/protokoll, bereich/pm]
---

# PM-Sitzung: Rollengang an der DB-Kopie (ohne Turmspiel)

**Datum:** 2026-12-10  ·  **Moderation:** PM
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Aus einem Gang durch die echten Daten den nächsten Sprint schneiden. Das Turmspiel bleibt außen vor: Sprint 203
läuft dafür in einer eigenen Sitzung (`sprint/203-turmspiel`, [Protokoll](pm-sitzung-2026-12-10-turmspiel.md)).

## Ausgangslage

- Keine baureife Story außerhalb des Turmspiels: Die `geschaetzt`-Stories B-1205, B-703, B-1220 und B-31 warten auf den
  Vater oder auf ein Gerät. Der Sprint aus der [Sitzung vom 2026-12-08](pm-sitzung-2026-12-08.md) (B-1562, B-1563,
  B-1567, B-1568) ist abgenommen.
- Kein neuer Befund unter `docs/anmerkungen/` (letzter Export 2026-08-14).
- Rollengang an `kopie-server.sh` (:5201, Kopie der echten `pugling.db` vom 2026-12-10, Code `main` 99d637a9). Die
  ausstehenden Migrationen liefen beim Start der Kopie durch. Oberfläche über `kopie-web` (:5197).

## Runde 1 — Vorstellung & Feedback

### Feedback Sohn (O-Ton, Friedrich, Handy 375 × 812)

- **Mega:** Die Truhe sagt jetzt, wie viel fehlt („Noch 3 Tagesziele, dann öffnet sich die Truhe“), die Pflicht sagt,
  was sie kostet („noch 10 Std. · sonst −2 Münzen“).
- **Nervt:** „Ich mach die App auf und oben steht ‚Überfällig‘ mit drei Französisch-Listen, 20 Karten, 20 Karten,
  8 Karten. Da steht dann ‚freiwillig‘ dran. Was denn jetzt? Mein Mathe kommt erst ganz unten.“ Gemessen: Die erste
  Pflicht beginnt bei y = 1255 px. Dazu: „Heute 33 Einträge“ und „Ziele heute 0 / 11“.
- **Top-3:** (1) Das, was kostet, zuerst sehen. (2) Weniger auf einmal. (3) „Für diese Arbeit gibt es kein
  Wörter-Maß“ an der Mathe-Klassenarbeit versteht er nicht (Kleinigkeit, keine Story).

### Feedback Vater (O-Ton, Desktop)

- **Gefällt:** Die Startseite sagt je Kind Ampel, Hausaufgaben und Klassenarbeit in einer Zeile (B-1497).
- **Stört:** „Ich mach die Seite auf und sehe ‚Lade…‘. Zehn Sekunden.“ Gemessen: `supervisor/children/at-a-glance`
  warm 4,4–5,2 s, beim Seitenaufruf im Mittel 10,6 s (7 Aufrufe, erster 24,6 s). „Und dann steht da ‚Tagesziel 0 von 15‘,
  der Junge sieht 0 von 11. Welche Zahl stimmt?“ Ursache: Die Vater-Seite beschriftet `goalsTotal` (mit Wochenzielen) als
  Tagesziel.
- **Was die Ampel sagt:** Alle drei Kinder haben 5–6 von 6 Tagen verpasst, 0–6 % der Ziele. Vor einer Woche waren es 16–39 %.
- **Top-3:** (1) Startseite ohne Warten. (2) Eine Zahl für denselben Tag. (3) Klarheit, ob die Pflicht zu groß ist.

### Feedback Creator (O-Ton)

- **Baut sich gut:** Die Werkstatt zeigt 176 eigene Übungen. Die Katalog-Abfragen antworten in unter 0,2 s (`exercises`,
  `textbook-series`, `vocabulary`).
- **Fehlt/nervt:** Nichts Neues in diesem Gang. Die Stoffarbeit läuft über Skripte und den KI-Creator, B-703 und B-1220
  warten auf den Vater.
- **Top-3:** keine neuen. Standing condition bleibt: Übung vor dem Zuweisen ausprobieren können (erfüllt).

## PM-Synthese & Priorisierung (→ Entwickler)

**Roter Faden:** Die echten Daten zeigen zwei Kinder, die nicht spielen, bei wachsender Tageslast. Keine Verbesserung an der
Oberfläche wirkt, solange der Tag 11 Pflichten hat, die niemand anfasst. Das ist eine Frage an den Vater (B-1638), keine an
den Code. Bis sie beantwortet ist, baut der Sprint nur, was ohne Entscheidung falsch ist: Der Vater muss schnell und mit
der richtigen Zahl sehen, wie es steht. Nur so kann er die Frage beantworten.

| Prio | Story | Rolle | Größe (vorläufig) | Wo | Art |
|---|---|---|---|---|---|
| P1 | [B-1635](backlog/B-1635-vater-startseite-wartet-sekunden-auf-at-a-glance.md) Vater-Startseite wartet 5–10 s | Vater | S–M | backend | Defekt |
| P1 | [B-1638](backlog/B-1638-tageslast-waechst-waehrend-die-kinder-aussteigen.md) Tageslast wächst, Kinder steigen aus | Vater/Sohn | – | – | Frage |
| P2 | [B-1636](backlog/B-1636-vater-tagesziel-zaehlt-wochenziele-mit.md) „Tagesziel 0 von 15“ zählt Wochenziele mit | Vater | S | beides | Defekt |
| P2 | [B-1637](backlog/B-1637-ueberfaellig-freiwillig-schiebt-pflicht-unter-den-rand.md) Freiwilliges unter „Überfällig“ schiebt die Pflicht nach unten | Sohn | S | frontend | Frage |

Weiter offen und zitiert, nicht neu: B-1580 und B-1590 (Fragen an den Vater), B-1205 und B-703 (warten auf den Vater).

## Refinement (nicht Teil der Sprintgröße)

Messung und Grill-Runde mit dem Nutzer am 2026-12-10, alle Entscheidungen nach Empfehlung:

| Story | Stufe | Größe | Wo | Migration | Entscheidungen |
|---|---|---|---|---|---|
| [B-1635](backlog/B-1635-vater-startseite-wartet-sekunden-auf-at-a-glance.md) | `geschaetzt` | M | backend | nein | schlanke Tagesrechnung für die Rückschau; < 1 s warm, Verlauf mit |
| [B-1636](backlog/B-1636-vater-tagesziel-zaehlt-wochenziele-mit.md) | `geschaetzt` | M | beides | nein | „heute n/m · Woche n/m“; Regel im Server, Vater und Sohn lesen dort |

Die Messung hat die Lage verschoben: Allein braucht `at-a-glance` warm 1,8–2,5 s, davon ~90 % für die Sieben-Tage-Rückschau.
Zwei gleichzeitige Abrufe (wie beim Seitenaufruf) kosten 10,6–19,3 s und ziehen die sonst schnelle Tagesübersicht
(0,15 s) auf 1–4 s. Daher kommt das „Lade…“ unter „Heute“.

## Sprint 204 — Ziel & Umfang

**Sprint-Ziel (Vater-Sicht):** Der Vater öffnet die Startseite und sieht in unter einer Sekunde je Kind dieselben Zahlen
für heute, die sein Sohn sieht.

**Umfang:** B-1635, B-1636 (in dieser Reihenfolge).

**Entwickler-Brief:**

- **Quelle der Wahrheit:** `PositionProgressService` – die Regeln `CadenceOn`/`IsGoalMetInAsync` und der Positionsfilter von
  `ComputeDayAsync` (`:438`) für B-1635, `ChildDayRollup` für die Aufteilung heute/Woche in B-1636. Der Client rechnet keine
  Zielzahl mehr selbst (außer `fachStand`, bewusst zurückgestellt).
- **Senken und Nachbarn:** B-1635 – Leser von `ChildDaysAsync` sind `ChildrenGlanceService.DutyAsync` und
  `ChildrenDashboardService.TimelineAsync`; der schlanke Pfad steht neben `DutyStateAsync` (Serie), der dieselben Regeln
  schon verkürzt nutzt. B-1636 – Leser der Zielzahlen: `VaterDashboard.tsx:156/187`, `SohnHome.tsx:105` (`zielZaehler`) und
  `:195` (`goalsTotal === 0` am Bonus-Einstieg, bleibt), `fachStand` (`tagessicht.ts:52`).
- **Reihenfolge:** B-1635 zuerst: der Gleichheitstest sichert `ChildDaysAsync` ab, bevor B-1636 am Rollup Felder ergänzt.
- **Guards:** neue Vertragsfelder → `DocsCaptureTests`-Diff ansehen, `gen:contract`; keine neue Route, kein neuer Fehlercode.
- **Migration:** keine.
- **Testweg:** je Story im Abschnitt „Schätzung“; Messung und Rollengang an `kopie-server.sh` (:5201), nie gegen :5200.

## Offene Roadmap (priorisiert)

Siehe `docs/backlog/`. Sprint 204 (B-1635, B-1636) ist baureif. Daneben wartet B-1638 auf den Vater: seine Antwort
entscheidet, ob B-1637 und weitere Sohn-Arbeit überhaupt lohnt.
