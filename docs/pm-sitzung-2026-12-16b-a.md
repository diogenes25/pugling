---
tags: [typ/protokoll, bereich/motivation]
---

# Nachtlauf 2026-12-16b, Spur a (Belohnung/Planer, Backend)

Branch `claude/nachtlauf-1216b-a-belohnung-1ae33a`. Rolle: Vater (Autonomer Modus, Entscheidung nach Empfehlung des Agenten).

## Ergebnis

| Story | Ausgang |
| --- | --- |
| B-1157 Sammelkarten | Stufe a nachgezogen (überlebender Mutant geschlossen), **Stufe b gebaut** (`/sohn/album`); Stufe c (Set-Boni, Glanz) wartet auf Messung, ob das Album zieht. Bleibt `in-arbeit`. |
| B-1153 Pflichtkalender | **verworfen**, begründet: gerechnet statt gemessen (echte DB ohne Planer), Obergrenze ~1 800 Zeilen/Jahr in zwei Projektionen; ein Fenster je Aufrufer birgt Abgrenzungsfehler. |
| B-3300 (neu, `idee`) | Rennen zweier gleichzeitiger Antworten auf dasselbe Wort → 500 (Fund aus dem Review). |

## Belege (Auflagen 4 und 5)

- Rote Probe Fehlerzahl: `WinAsync(…, 0, …)` fest → erwartet (5, Epic), gemessen Common/0, rot; zurückgespielt, `SammelkartenTests` 4/4 grün.
- `SohnAlbum.test.tsx` 2/2; Vitest gesamt 2311 grün + 1 Zeitüberschreitung im ersten Lauf (Last), zweiter Lauf ohne rote Zeile; `tsc -b` ohne Ausgabe.
- Nachgeschaut: Behauptung des Backend-Reviewers „`prior` ohne ungespeicherte Zeilen“ gegen `ItemProgressService.cs:146-150` gelesen – `AnswersOfWordAsync` nimmt `ChangeTracker`-Zeilen mit; Befund trifft nicht zu.
- Rollengang: E2E `album.spec.ts` grün (1 passed, 1,8 min, Ports 5412/5413, Wegwerf-DB): Kind tippt das Wort in zwei Runden (Lernkarte, dann freie Abfrage; `knowledge.to` ≥ 80), Album über die Erfolge-Seite zeigt „1 von 3“ und „gewöhnlich“. Vier Fehlversuche davor waren Spec-Fehler (`goto` verliert die Sitzung, Antwort ist die Vorderseite, erste Runde ist eine Lernkarte), kein Produktfehler.

## Fünfer-Zähler

Zählende Funde: 0 (Reviewer: keine 🟡/🔴 mit Codeänderung; B-3300 zurückgestellt). Ohne Zählung: 🟢 Test-Docstring (Doku).

## Vorhersagen für den Merge

- Neue Route `GET student/children/{childId}/cards` ist schon aus Stufe a bekannt (`EndpointCoverageGuard`-Zeile dort gezogen); Stufe b ändert die API nicht.
- Migration: keine neue; `CollectedCards` (Stufe a) wartet an der Kopie der echten DB auf den Heimnetz-Start.
- Betroffene Bestandstests: keine; neuer Frontend-Pfad `/sohn/album`, neue i18n-Schlüssel `album.*`, `progress.myAlbum` (de/en).

## Retro (nur Vorschlag)

- E2E-Start unter Parallellast: `PUGLING_E2E_START_TIMEOUT` hilft für die API, der Vite-Start hat fest 60 s – Vorschlag: ebenfalls aus der Umgebung lesbar machen.
