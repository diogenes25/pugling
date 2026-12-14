---
tags: [typ/protokoll, bereich/pm, bereich/turmspiel]
aliases: [Nachtlauf A 2026-12-14]
---

# Nachtlauf A 2026-12-14: Turmspiel

Spur A der sieben parallelen Läufe vom 2026-12-14 (Branch `claude/nl-1214-a-turm-aa2a17`, ab `main` b63b7a1d, ungemergt,
ungepusht). Auftrag aus der Eltern-Sitzung `local_152e7a32…`, im Dialog des Nutzers am 2026-12-14 erteilt: in dieser Spur
auch `Wunsch`/`Frage` selbst grillen, nach eigener Empfehlung, in der Rolle des Vaters. Jede so entschiedene Story trägt im
`## Verlauf` „Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten“ samt Herkunft.
**Der Prüfweg am Morgen:** diese Zeilen stammen aus einem Auftrag der Eltern-Sitzung, nicht aus der Nacht selbst – Freigabe 9
(eigene Zeilen zählen nicht) ist hier durch die ausdrückliche Nutzer-Freigabe im Dialog ersetzt, nicht umgangen.

Grenzen eingehalten: kein Handy, kein Heimnetz/`pugling.db`, kein Push/Merge, keine Migration, kein Backend-Code. Godot nur
im Projekt (`--headless`), keine Ports gebraucht (Smokes laufen gegen `FakeApi`).

## Sprint-Ziel (Rollensicht Sohn, widerlegbar)

„Der Sohn liest jedes Banner (keines wird weggewischt), steht am Lager nie zugleich in Reichweite eines Turms, und die Spiel-Prüfungen
werden nicht zufällig rot, wenn die Maschine belastet ist.“ Widerlegbar: Smoke `_banner_queue`, Regeltest `…within_a_towers_reach`,
Smoke unter erzwungener Last.

## Iteration

| Story | Stand | Commit | Belege |
| --- | --- | --- | --- |
| B-1815 Schilder-Regeltests, Rechenlast gemessen | `abgenommen` | 8e03b75b | 3 neue Regeltests, 3 rote Proben, Messung 5,0 ms/Bild |
| B-1814 Export-Smoke hängt am adb | `abgenommen` | 8e03b75b | Stand-in: altes Skript > 30 s (Exit 124), neues 11 s; echter Export-Lauf grün, Skript endet |
| B-1812 Banner-Warteschlange | `abgenommen` | b43f2410 | 4 Regeltests + Smoke-Szenario, 4 rote Proben |
| B-1628 Lager hält Turm-Reichweite | `abgenommen` | ab8062dd | 1 neuer Regeltest, 2 rote Proben |
| B-1816 Smoke unter Last | `abgenommen` | 6433b4de | erzwungene Last: ohne Flagge 2 rot, mit `--fixed-fps 60` 0 rot |
| B-1813 Zielstick über der Burg | `gegrillt`, `wartet_auf` Handy-Runde | b43f2410 | Entscheidungen 1–2 |
| B-1625 Knöpfe in der linken Hälfte | `verworfen` (so lassen) | b43f2410 | Entscheidung 1 |
| B-952 Buchstaben-Modus | `verworfen` (Schreibrunde trägt) | 80067361 | am Code belegt |
| B-1042 Skelettmünzen | `gegrillt` (Entscheidungen 1–9), nicht gebaut | 80067361 | – |
| B-1045 graue Bildschirme | `gegrillt` (Entscheidungen 1–4), nicht gebaut | 80067361 | – |
| B-822/B-850/B-853 | `verworfen` (geteilt / gegenstandslos durch GDScript-Port) | 7c8d5dd7 | `game/Scripts` existiert nicht mehr |
| B-851 | `in-arbeit`, `wartet_auf` Handy-Runde an der echten Instanz | 7c8d5dd7 | Controller/Service am Code |
| B-852 | `idee`, nicht angefasst (Planer-Kern, Spur B, Migration) | 7c8d5dd7 | – |
| B-2100 (neu) | `idee` | 8e03b75b | Teilung aus B-1815 Punkt 2 |

Nicht bearbeitet, mit Grund: **B-1811, B-1622, B-1626** (gebaut, hängen an der Handy-Runde), **B-1624** (Auslöser des Ausbaus ist
Vaterentscheidung, hier nicht ohne Spielgefühl entschieden), **B-1035** (braucht ein 3D-Modell/Lizenz), **B-953** und **B-1050**
(Sichtprüfung nötig: Zielwahl-Optik, Licht, Boden, geführte erste Welle – kein Bildschirm in dieser Nacht).

## Nachschau (erste Pflicht der Retro)

Nachgeschaut wurde *nach* den Commits am Diff `b63b7a1d..HEAD`: (1) Behauptung „der Abbruch in `LabelLayout.place` ändert kein Ergebnis“
gegen den Regeltest-Stand 165 → 165 (keine Änderung im Verhalten, nur die drei neuen Tests); (2) Behauptung „nur Flussfurt zieht um“
gegen `test_every_map_has_its_store…` (nach der Änderung nur dieser Fall rot, vor dem Anpassen von `flussfurt.tres`).

## Fünfer-Zähler (Sprint = diese Nacht, ein Themengebiet)

Zählt, was durch Selbst-Fund oder Reviewer-Einstufung 🟡/🔴 Code oder Tests ändert (Freigaben 10/11):

1. GAP-Test verglich `GAP` mit sich selbst (grün unter dem Mutanten) → Test umgeschrieben. **Zählt (1).**
2. `--fixed-fps` für alle drei Smokes machte `smoke_screens` rot → Flagge nur für `smoke_level`. **Zählt (2).**
3. Tragkraft-Negativprobe las `_messages` ohne `_note_feedback()` (leere Probe, 0 rot gemessen) → Aufruf ergänzt. **Zählt (3).**
4.–6. Drei Review-Befunde 🟡 (siehe unten), je Code/Test geändert. **Zähler = 6 > 5: der Lauf endet hier**, nachdem die Funde behoben sind; B-953, B-1050, B-1624, B-1035 und die Handy-Stories bleiben unberührt.

Ohne Zählung (kein Code/Test geändert): Lastmessung ohne Gewinn beim Abbruch-Zweig (nur Story-Text).

## Review

Frischer Review-Agent (beschriftet, kein Spezial-Agent für `game/`) über `b63b7a1d..HEAD`: drei 🟡-Funde, alle behoben –
`smoke_export.sh` (`wait` ohne Kill nach Zeitablauf), „Neuer Rekord!“ hinter laufendem Banner (neu: `announce(…, urgent)`),
Smoke-Prüfungen auf Banner direkt nach dem Ereignis (`_banner_seen`). Dazu 🟢: Tween-Lebenszyklus, Layout, Lagerplätze (alle vier
Karten nachgerechnet: 6,18–6,7 gegen nötige 6,1), Warteschlange – ohne Fund. Nicht prüfbar: Verhalten des Konsolen-Starters beim `kill`
unter Windows (Waise möglich).

## Retro – nur Vorschlag (nicht gelandet, Freigabe 3)

- (CY) **Last reproduzierbar machen:** Smokes unter einer gepinnten Last (Godot + Rechenprozesse auf einen Kern, `ProcessorAffinity`)
  als Standard-Probe für jede Zeit-Prüfung – ersetzt „kein Smoke neben einem Build“. Skript lag in dieser Nacht nur im
  Scratchpad; Vorschlag: nach `game/tools/` mit Aufruf-Hinweis in `docs/turm-spiel-plan.md`.
- (CZ) **Probe-Regel für Zusicherungen mit Konstanten:** ein Test, der die geprüfte Konstante selbst zur Erwartung macht, kann unter einem Mutanten dieser Konstante nie rot werden (heute `GAP`); beim Schreiben das Literal einsetzen.
