---
tags: [typ/protokoll, bereich/pm]
---

# PM-Sitzung: Nachtlauf 2026-12-01 (Tagesplaner, dann Vokabeln)

**Datum:** 2026-12-01  ·  **Moderation:** PM (Nachtlauf, unbeaufsichtigt)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Den scharfen Tagesplaner für Vater und Sohn abrunden (B-1203 abnehmen, B-1206 bauen), danach offene Vokabel-Stories.

**Auftrag:** Auftragstext aus [nachtlauf.md](nachtlauf.md#der-auftragstext), Freigaben 1–11 wörtlich. Worktree
`.claude/worktrees/nachtlauf-2026-12-01-ffa129`, Branch `claude/nachtlauf-2026-12-01-ffa129`, Basis `main` `e3e35762`
(Fast-Forward vor dem Start, der Branch trug noch den Stand `7f15f72a`). Nichts gepusht, nichts nach `main`.

## Runde 1 — Auswahl

Keine neue Anmerkung unter `docs/anmerkungen/` seit dem letzten Lauf. Die Rollen-Sicht stammt aus den Stories selbst (B-738-Teilung im
Nachtlauf A 2026-11-29); ein frischer Rollengang vor dem Bau entfiel zugunsten des Rollengangs je Sprint.

| Story | Stufe/Art | Entscheidung dieses Laufs |
| --- | --- | --- |
| B-1203 Streichen | `in-arbeit`, Wunsch | fertigstellen: Dosis-Filter-Test, Mutanten, Rollengang |
| B-1206 Begründung + Kurve | `geschaetzt`, Wunsch | bauen (Entscheidung 13 vom Vater, Freigabe 8) |
| B-1205 Bonusaufgabe | `geschaetzt`, Wunsch | **angehalten** – siehe offene Fragen |
| B-647/B-648 | `in-arbeit` | Sprint 2, falls Platz |
| B-580 | – | danach |

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Vater kann eine Aufgabe des heutigen scharfen Plans streichen und sieht den Vermerk; der Sohn liest an jeder
Aufgabe, warum sie heute dran ist, und sieht seine eigene Kurve – ohne Zahlen des Bruders.
**Umfang:** B-1203, B-1206.

## Verlauf

- 2026-12-01 — Start, Fast-Forward auf `main` `e3e35762`. Höchste Story-Id 1260 → neue Ids ab B-1300.
- B-1205 angehalten (Freigabe 8): die Vorschlagsregel der Bonusaufgabe ist keine Entscheidung, nur ein Vorschlag in B-644 –
  Fragen an den Vater in der Story, `wartet_auf` gesetzt.

## Iteration 1 — umgesetzt

- **B-1203:** Test für den bisher ungedeckten Dosis-Filter; Mutanten-Probe 18 Zeilen (Tabelle in der Story).
- **B-1206 Backend:** `DailyPlanner.TaskReasonsAsync` (Senke „geltende Aufgabe“: scharf, heute, ungestrichen), `PositionStatus.TaskReason`
  additiv, gesetzt nur in `student/children/{id}/today`; `GET student/children/{id}/progress-curve` (`DailyEvaluationService.CurveAsync`,
  nur Tag + gefestigte Wörter); Client-Methode, Vertrag neu erzeugt. Keine Migration.
- **B-1206 Frontend:** Begründung unter dem Knoten des Lernpfads und im Vorlesenamen („Warum heute: …“); Karte „Meine gefestigten
  Wörter“ auf der Erfolge-Seite.
- **E2E:** `frontend/e2e/tagesplan-eingriff.spec.ts` (Sohn liest Begründung, Vater streicht) – überspringt vor 6 Uhr wie
  `tagesplan-schatten.spec.ts`; in dieser Nacht (Lauf ab 01:20 deutscher Zeit) darum nicht gelaufen.
- **Verifikation:** .NET (Release) **3004/3004**, Vitest **1609/1609**, `tsc -b` sauber.

## Runde 2 — Rollengang Sprint 1 (Kopie der echten DB, :5201, Browser-Pane)

Weil der Planer erst ab 6 Uhr komponiert, bekam der Testjunge (Kind 4) auf der **Kopie** per SQL einen scharfen Tagesplan mit zwei
Aufgaben (`seed_plan.py` im Lauf-Scratchpad; Modus `Enforced`, Leitplanken 1–4/2–6). Alles andere lief über die echte Oberfläche.

- **Sohn (Kind 4, Handy-Größe 375×812):** Startseite zeigt unter beiden Aufgaben-Knoten die Begründung, die übrigen 47 Positionen
  keine; der Vorlesename endet auf „Warum heute: …“. Erfolge-Seite: Karte „Meine gefestigten Wörter · 13 in 4 Wochen“ mit Balken an
  den Tagen mit gefestigten Wörtern. API: fremdes Kind (`children/1/progress-curve`) → `404`.
- **Vater (Konto 1):** Kind-Hub → Lerntage: beide Aufgaben mit Knopf „„…“ streichen“; Rückfrage erschien mit Übung und Kind; nach dem
  Bestätigen Banner „… gestrichen.“, die Zeile trägt den Vermerk statt des Knopfs. Zweites Streichen per API → `409`. Auswertung:
  „2 Aufgaben, 1 von dir gestrichen“. Sohn danach: Position 140 ohne Begründung, Ziele heute 0/1 statt 0/2.
- **Creator:** Regressionszeuge – kein Creator-Pfad im Diff, Suite grün.

### Reviews und Fund-Zähler Sprint 1

| # | Quelle | Einstufung | Fund | Behebung | Zähler |
|---|---|---|---|---|---|
| 1 | `pugling-reviewer` | 🟡 | Begründung trug Fehlerzahlen zum Kind (gegen Vater-Entscheidung 13) | `DailyPlanRules.ChildReason` + 2 Tests | 1 |
| 2 | `pugling-reviewer` | 🟡 | Theorie-Zeile „ohne Plan“ prüfte nur den Ausgangszustand | ersetzt durch Schattenplan des Planers | 2 |
| 3 | `frontend-reviewer` | 🟡 | Leerzustand der Kurve unerreichbar (Server schickt 28 Nullen) | Summe 0 → Hinweis, Test | 3 |
| 4 | `frontend-reviewer` | 🟡 | Einbindung der Karte und Kind-Id ungetestet | Seitentest + Balkenhöhe | 4 |
| 5 | eigener Fund | (🟡) | E2E-Spec für den scharfen Plan nicht herstellbar (Stichtag friert leeren Plan ein) | Spec entfernt, B-1301 | 5 |

🟢 ohne Zählung: Vater liest die Kurve (Test), Hilfsmethode entfernt, Plural `curveLabel`, kein Abschneiden der Begründung. 🟢 als Story:
B-1300 (Kindersprache/Übersetzung). Zähler **5**, Grenze „mehr als 5“ nicht überschritten → der Lauf geht weiter.

**Mutanten:** B-1203 18 Zeilen (16 rot, M3 grün mit Begründung, M14b als Schnellweg grün erwartet), B-1206 20/20 rot. **Suite am
Ende:** .NET (Release) 3006/3006, Vitest 1611/1611, `tsc -b` und `dotnet format --verify-no-changes` sauber.

**Abgenommen:** B-1203 (`93e4f544`), B-1206 (`6a8fdf8e`). **Angehalten:** B-1205 (Frage an den Vater). **Neu:** B-1300, B-1301 (`idee`).

## Retrospektive Sprint 1

**Nachschau:** B-737 (Stichtag, zuletzt abgenommenes Planer-Increment, Nachtlauf A) an drei benannten Punkten geprüft – Spec
`stichtag.spec.ts` heute grün, Rennen um den zweiten Stichtag über den bedingten Moduswechsel als ersten Schreibschritt
(`PlannerCutoffService.cs:58–63`), leerer Plan am Stichtag ist B-1039-Entscheidung (`:80–84`). Kein Fund, `nachgeschaut: 2026-12-01`.
Index: Nachgeschaut 609 von 669 (vor dieser Nachschau gezählt).

**Was die eigenen Tore durchgelassen haben:**

1. Die Fehlerzahlen in der Begründung: das AK sagte „Fehlerarten“, die User Story „ohne die Fehlerstatistik“. Gebaut und getestet wurde
   gegen das AK. Die Regel steht schon im README („Entscheidung gegen die User Story rechnen, nicht nur gegen die AKs“, B-257/B-327) –
   sie greift beim Ausformulieren, nicht bei einer Story, die schon `geschaetzt` ankommt. Gefunden hat es der Reviewer, weil sein
   Brief die Entscheidung 13 wörtlich nannte.
2. Umsetzungsannahme 3 („nicht ausgewertete Tage fehlen“) stand ohne `Datei:Zeile`; ein Blick in `EvaluateMissingDaysAsync` hätte
   gezeigt, dass alle 28 Tage ausgewertet werden.
3. Die E2E-Spec wurde geschrieben, bevor geprüft war, ob ein scharfer Plan mit Aufgaben am selben Tag herstellbar ist.

**Vorgeschlagener Mechanismus (nur Vorschlag, Freigabe 3):** In `pm-loop` Step 5 bekommt jeder Reviewer-Brief die **Ausschlüsse der
User Story** („ohne …“, „nie …“) und die Vater-Entscheidungen als eigene Prüfzeilen mitgegeben, nicht nur die AKs. Begründung: Fund 1
wurde genau deshalb gefunden, weil der Brief die Entscheidung nannte; das war Zufall des Briefs, keine Regel. Kosten: ein Absatz in
`pm-loop`. Kein Tor möglich – der Abgleich Story↔Ausgabe ist eine Lese-, keine Maschinenfrage. Alternativ (stärker, teurer):
Umsetzungsannahmen beim Bauen wie ein Ist-Stand mit `Datei:Zeile` belegen (hätte Fund 3 verhindert).

**Bewusst ungedeckt:** ein wiederholbarer Weg durch den scharfen Plan im Browser (B-1301).
