---
tags: [typ/protokoll, bereich/pm]
---

# PM-Sitzung: Nachtlauf R – Rückmeldungen der Kinder wirken und stimmen

**Datum:** 2026-11-28  ·  **Moderation:** PM (unbeaufsichtigter Nachtlauf nach [nachtlauf.md](nachtlauf.md))
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Den offenen Backlog außerhalb der Tagesplaner-, Pflicht- und Malus-Strecke abarbeiten. Diese Strecke gehört dem parallelen Lauf Q.
**Arbeitsort:** Worktree `.claude/worktrees/nachtlauf-2026-11-28-r-ee8f8e`, Branch `claude/nachtlauf-2026-11-28-r-ee8f8e` von `main`
(`703c33b9`). Sprints heißen hier **R1, R2, …**, damit die Nummern nicht mit Lauf Q kollidieren. Neue Story-Ids nur aus B-1150..B-1199.

## Runde 1 — Findung

Ausgeschlossen: B-1037..B-1041 und die Planer-Etappen (B-737, B-738, B-739), die Stundenplan- und Fächer-Pflicht (B-618, B-619, B-621,
B-622), Erinnerung und Malus (B-592, B-594) sowie alles zum Turmspiel (`game/`).

Nach Priorität bleiben drei P1-Stories auf `geschaetzt`:

- **B-630** (KI-Creator liest Rückmeldungen) ist baubar: Die Entscheidungen E2 und E3 aus B-623 tragen sie, die API aus B-628 steht.
- **B-703** (Vorstufen per KI) bleibt angehalten wie am 2026-11-22: Die Auswahlregel von `build --existing` und das Verhalten beim
  zweiten Lauf tragen ihre `## Entscheidungen` nicht (Freigabe 8).
- **B-580** (Plan aus Unit, L) setzt die Wochen- und Tagespflicht eines neuen Plans. Seit dem Tagesplaner (B-734, B-1036) entscheidet
  der Planer über die Pflicht des Tages. Die Story ist vor dem Leitbild Privatlehrer geschätzt und reicht damit in die Pflicht-Strecke
  von Lauf Q. Sie wird in diesem Lauf nicht gebaut.

Danach folgen die Defekte ohne Ausformulierung. B-1029 und B-971 liegen im selben Dienst wie B-630 (Rückmeldungen) und bilden Sprint R2.

## Sprint R1 — Ziel & Umfang

**Sprint-Ziel (Creatorsicht):** Erzeuge ich mit dem KI-Creator eine Übung für eine Unit, zu der die Kinder etwas gemeldet haben, stehen
die passenden Rückmeldungen als Regeln im Briefing. Gründe am Kind gelten nur für dieses Kind, Gründe an der Übung für jeden Lauf.
Widerlegt, wenn eine Meldung von Kind A im Briefing für Kind B oder in einem `--general`-Lauf auftaucht oder eine übungsbezogene Meldung
in einem Lauf ohne Kind fehlt.
**Umfang:** B-630.
**Entwickler-Brief:** *Quelle der Wahrheit* sind die zwei Sichten aus B-628: die gezählte Creator-Sicht (alle Familien, ohne Kind und
Text) und die Supervisor-Liste (eigene Kinder). Die Reichweite kommt aus `FeedbackReasons.ReachOf`. *Senke* ist das `CreatorBriefing`:
`create`, `plan`, `exam` und `briefing` lesen es. *Guards:* keine Supervisor-Sicht ohne Kind, keine Kindertexte im Prompt, Obergrenze
15 Karten, eine Regel je Grund. Keine Migration. *Testweg:* `FeedbackBriefingTests` gegen die echte API im Prozess.

## Iteration R1 — umgesetzt

- **Agent:** `Briefing/FeedbackFacts.cs` (Notizen, eine Regel je Grund, Kappe 15 Karten, summiert je Karte),
  `BriefingBuilder.LoadFeedbackAsync` (Creator-Zählung + Vorschau-Prüfung für die Karte, Supervisor-Liste für die eigenen Gründe des
  Kindes und als Rückfall ohne Schreibrecht), `CreatorBriefing` druckt den Abschnitt. Skill `ki-creator` beschreibt ihn.
- **Verifikation:** `FeedbackBriefingTests` 13/13 grün, Mutanten-Probe 12/12 rot nach der letzten Änderung. Volle Suite (Release):
  2776 grün, 1 rot außerhalb des Diffs (Turmspiel-Missionstest fällt seit dem Datumswechsel auf Sonntag → B-1150).
- **Review** (`pugling-reviewer`): 0 🔴, 2 🟡 behoben (Kappe zählte Zeilen statt Karten; `--general` mit Kind verlor den Rückfall),
  🟢 teils behoben, B-1151 neu. **Fünfer-Zähler Sprint R1: 2.**

## Runde 2 — Abnahme Sprint R1

- **Creator — abgenommen.** An der Kopie der echten DB (:5231) zeigt `briefing --child 1` für Access Unit 1 Theodors echte
  Meldungen als drei Regeln mit den Karten; `--general` dieselben, weil sie an der Übung liegen. Für Unit 24 sieht nur der
  Testjunge sein „Gut angekommen“. Offen und als Mensch-Check benannt: ob das Sprachmodell die Regeln in `create` befolgt
  (kein Ollama in der Nacht).
- **Vater — Regressionszeuge.** Kein Pfad des Vater-Webs im Diff, Supervisor-Endpunkte unverändert, ihre Suite grün.
- **Sohn — Regressionszeuge.** Kein Pfad der Sohn-App im Diff, Melden unverändert (`ExerciseFeedbackTests` grün).

## Retrospektive Sprint R1

**Nachschau:** B-1025 und B-1026 (zuletzt abgenommen außerhalb der Tagesplaner-Strecke, beide ohne Befund, Prüfpunkte in den
Stories); B-1036 aus Sprint 198 gehört zur Strecke von Lauf Q und bleibt dort. Index: 598 von 646.

- **Was die eigenen Tore durchließen:** Beide 🟡 fand erst der Reviewer. Der Kappen-Test fütterte nur verschiedene Karten, obwohl
  die Quelle (Supervisor-Liste) eine Karte als mehrere Zeilen liefert. Der Rückfall-Test lief nur ohne `--general`, obwohl der
  Rückfall an einer zweiten Größe hing (`dressedChild` statt `child`).
- **Vorschlag (CR-1, nicht gelandet):** pm-loop Step 5 um einen Satz ergänzen: *Eine Obergrenze oder Zusammenfassung über eine Quelle
  mit Zusammenlege-Schlüssel bekommt einen Fall mit Dubletten dieser Quelle.* Ein Tor dafür sehe ich nicht: Ob eine Quelle Dubletten
  liefert, steht nicht im Typ.
- **Bewusst ungedeckt:** die Wirkung der Regeln auf das Sprachmodell.
