---
tags: [typ/protokoll, bereich/lehrplan, bereich/training]
---

# PM-Sitzung: Nachtlauf c – B-1205 Bonusaufgabe im scharfen Planer

**Datum:** 2026-12-06  ·  **Moderation:** PM (autonom, Spur c von drei parallelen Nachtläufen)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** B-1205 bauen, sofern die Entscheidungen 1–4 den Bau tragen; zuerst Schätz-Annahme 1 gegen Entscheidung 4 prüfen und
Angriffsplan und Testweg ergänzen.

Rahmen: Auftrag der Orchestrierung vom 2026-12-06, Verfahren nach `pm-loop` und [nachtlauf.md](nachtlauf.md). Branch
`claude/nachtlauf-2026-12-06-c-a86fd1`, Basis `5928de71` (der Worktree stand auf `d1a29a15` und wurde per Fast-Forward auf die
beauftragte Basis gezogen). Neue Story-Ids nur aus B-1580 bis B-1589 (keine vergeben). Nicht angefasst: `Arithmetic`/Rechenweg
(Spur a), `Pugling.Agent.Creator` (Spur b), die echte `pugling.db`.

## Refinement — B-1205 gegen den Code

Auftrag laut Story: Für `geschaetzt` fehlen Angriffsplan und Testweg, und Schätz-Annahme 1 (Start über `extra-training`) ist gegen
Entscheidung 4 (die Bonusaufgabe spielt die Übung der Position, der Fortschritt zählt) neu zu prüfen.

Befund am Code, Einzelheiten mit `Datei:Zeile` im `## Verlauf` der Story:

1. **Annahme 1 ist widerlegt.** Das Bonus-Training schreibt keinen Positions-Fortschritt (kein `ApplyReview`, kein
   `ItemProgressService` in `ExtraTrainingService`). Eine Nicht-Vokabel-Übung, die schon Position eines Plans ist, steht gar nicht im
   Bonus-Pool (`knownFromPath`), ihr Start antwortet `404`.
2. **Das normale Üben der Position schreibt den Fortschritt, zahlt aber ohne Bonus-Deckel** (B-657: jede Position zahlt Basis-,
   Combo- und Tempo-Münzen). Eine Bonusaufgabe auf diesem Weg macht AK 1 rot („bucht Münzen außerhalb des Deckels“).
3. **Ein eigener Weg** (Bonus-Runde einer Position nach Vorbild der Mischwiederholung, B-764) wäre baubar, verlangt aber
   Entscheidungen, die nicht vorliegen: welche Karten (nur gelernte oder auch neue über die Tagesdosis), was bei offener Wochenpflicht
   der Position gilt (die Mischwiederholung schließt solche Positionen bewusst aus), ob die Runde für Ziel, Serie und Truhe zählt.
4. Dazu sind „schwächste Position“ (Schwäche kennt der Planer nur je Fach) und „des Fachs“ (bei Überlauf in zwei Fächern, und ob nur
   unter den übergelaufenen Positionen gewählt wird) nicht bestimmt.

Entscheidung 1 (Bonus-Deckel) ist stellvertretend und unbestätigt, Entscheidung 4 vom Vater bestätigt. Zusammen lassen sie sich mit
keinem vorhandenen Weg bauen; einen auszuwählen wäre eine neue Produktentscheidung. Der Auftrag sagt für diesen Fall: anhalten, die
Frage notieren, keine neue Entscheidung treffen.

**Ergebnis:** B-1205 bleibt `geschaetzt`, `wartet_auf` gesetzt („Vater: Widerspruch Entscheidung 1 und 4 – Fragen 4–6“). Die Story
trägt jetzt die drei Fragen mit Optionen und Größe je Option sowie das antwortunabhängige Gerüst des Angriffsplans (Regel in
`DailyPlanRules.Compose` am heutigen Überlauf-Punkt, Art-Spalte an `DailyTask` mit Migration, die elf Leser von `DailyTasks`, die
filtern müssen) und den Testweg je Antwort.

## Sprint — entfallen

Kein Sprint: die einzige Story des Auftrags ist angehalten, bevor ein Sprint-Ziel widerlegbar wäre. Darum kein Entwickler-Brief,
kein Bau, keine Migration, keine Mutanten-Probe, kein Reviewer und kein Rollengang. Es wurde kein Code geändert; Build und Suite
wurden deshalb nicht gefahren (der Stand ist `5928de71` plus zwei Markdown-Dateien).

## Runde 1 — Abnahme

Entfällt: nichts gebaut, nichts abzunehmen. Die drei Rollen sind nicht gegangen worden; die Kopie-Server-Probe an `:5203` war ohne
Increment gegenstandslos.

## Retrospektive

**Nachschau:** nicht fällig, dieser Lauf hat keinen Sprint abgeschlossen und nichts abgenommen; Index nach `backlog-index.sh`:
**634 von 729** abgenommenen nachgeschaut (unverändert).

Was die Tore durchgelassen haben: Die Story stand zweimal auf `geschaetzt`, ohne baubar zu sein (2026-12-01 und nach dem Eintrag vom
2026-12-04). Beim zweiten Mal sagte ihr Verlauf das selbst („fehlen weiterhin Angriffsplan und Testweg“), die Stufe blieb trotzdem
`geschaetzt`. Das ist dieselbe Lücke, die [nachtlauf.md](nachtlauf.md) unter „Und warum Freigabe 8 dazukam“ als Preis benennt: die
Eintrittsbedingung von `geschaetzt` (Angriffsplan, Testweg) ist eine Selbstauskunft, kein Tor.

**Vorschlag (nicht gelandet, Freigabe 3):** Der Backlog-Wächter könnte eine Story auf `geschaetzt` rot melden, deren Datei keinen
Abschnitt `## Angriffsplan` und `## Testweg` (oder gleichwertig) trägt. Gemessen am 2026-12-06 (grep über `status: geschaetzt`):
2 von 5 offenen `geschaetzt`-Stories haben keinen Abschnitt `Angriffsplan`. Ein neues Tor hielte den Lauf an, darum nur Vorschlag.

Bewusst ungedeckt: dass die Entscheidungen einer Story einander widersprechen, fängt kein Tor; das sieht nur, wer den Bau am Code
gegen jede Entscheidung durchspielt.

## Offene Roadmap · Konkreter Änderungsstand

- Offene Arbeit: [docs/backlog/](backlog/README.md); B-1205 wartet auf die Fragen 4–6 an den Vater.
- Geändert: `docs/backlog/B-1205-bonusaufgabe-im-scharfen-planer.md` (Verlauf 2026-12-06, `wartet_auf`), `docs/backlog/INDEX.md`
  (neu erzeugt), dieses Protokoll.

## Abschlussbericht

- **Abgenommen:** keine. **Angehalten:** B-1205 (Widerspruch Entscheidung 1 ↔ 4, Fragen 4–6 an den Vater).
- **Branch:** `claude/nachtlauf-2026-12-06-c-a86fd1`, letzter Commit siehe `git log` (der Commit dieses Protokolls).
- **Tests:** nicht gefahren, kein Code geändert (Stand `5928de71`).
- **Migrationen:** keine.
- **Offene Fragen an den Vater:** B-1205 Fragen 4 (Münzen: normales Üben ohne Deckel / eigene Bonus-Runde im Deckel / Bonus-Training
  ohne Fortschritt), 5 (Maß für „schwächste“), 6 (welches Fach, aus welcher Menge).
