---
tags: [typ/protokoll, bereich/pm, bereich/lehrplan]
aliases: [Nachtlauf C 2026-12-14]
---

# Nachtlauf C 2026-12-14 – Spur Schulanbindung

Branch `claude/nl-1214-c-schule-2a93a3`. Auftrag: B-1445, B-1446, B-1447, B-1448, B-1444, B-763, B-1547, B-1590, B-1240, B-1580,
B-684; Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidungen nach Empfehlung des Agenten.

## Sprint-Ziel (Rollensicht)

Der Vater sieht in der Schul-Anbindung, was gilt (Pause, Streichen, Wiederöffnen), und kann den Stundenplan auch ohne
WebUntis-Zugang einlesen; das Kind liest „heute abhaken“ statt zwei Fristen.

## Stände

| Story | Ergebnis |
|---|---|
| B-1547 | abgenommen (Wortlaut, `fristText`) |
| B-1590 | abgenommen („offen – kein Malus (Pause)“) |
| B-1240 | abgenommen (Variante A, neutral „gestrichen am“) |
| B-1580 | abgenommen (Server lehnt Wiederöffnen fremder/gelesener Antwort ab, Rückfrage im Web, Race-Lücke geschlossen) |
| B-2300 (neu, aus B-1448) | abgenommen: `prep` in der Tagesvorschau |
| B-1448 | geteilt; Rest B-2301 (Planer-Einbau) = `idee` für die Planer-Spur; B-2302 `idee` |
| B-1446 | `in-arbeit`: iCal-Import gebaut, wartet auf echte Beispieldatei + Klick-Rollengang |
| B-1445, B-1447, B-763, B-1444 | unverändert angehalten (echter WebUntis-Zugang, Klick-Rollengang, Handy-Kamera, Datenlauf) |
| B-684 | `idee` belassen (Foto-/Datenschutz-/Datenmodellfragen, braucht Vater-Scan-Prozess) |

## Fünfer-Zähler

4 von 5: (1) B-1580 Race-Lücke 🟡; Review B-1446: (2) Größenlimit am Endpunkt 🟡, (3) `RRULE;BYDAY` 🟡, (4) Client-Größenbremse 🟡.
Nicht behoben (🟡 ohne Behebung, nicht gezählt): TZID wird als Familienzeit gelesen (jetzt im Parser-Kommentar dokumentiert),
Layout der zwei Hinweise am Stundenplan, Kommentar-Haken im Test. Ohne Zählung: Test `Wieder_oeffnen_verwirft_die_Antwort` (vorab benannt, Freigabe 13), Ratsche +1
(vorhergesagt, Freigabe 12), 🟢 Frontend-Test für überfällige Schul-Zeile.

## Rote Proben (erwartet/gemessen)

- B-1547 `fristText` immer „fällig“: 1 von 18 fällt (erwartet ≥1).
- B-1580 Prüfung auf `false`: 1 von 18 fällt.
- B-2300 Fristbedingung entfernt: 1 von 6 fällt.
- B-1446 Quellbedingung auf WebUntis festgesetzt: 1 von 4 fällt (erwartet ≥1).

## Nachgeschaut

- Reviewer-Befund „Frontend ohne Fund“ geprüft gegen Diff: Knopfnamen unverändert (`zeilenName`), E2E `schul-hausaufgabe.spec.ts` matcht darauf (Reviewer-Angabe).
- E2E-Specs (`tagesplan-eingriff.spec.ts`) **nicht gelaufen** (Ersatz: Unit-Tests).

## Migrationen

Keine. (`TimetableSource.File` ist ein neuer String-Wert, kein Schema-Umbau.)

## Offene Punkte

- B-1446: Beispieldatei aus dem echten Export, Klick-Rollengang.
- Ratsche `FullRunTouchedActions` 363 – beim Merge mit anderen Spuren neu zählen.
- B-2301 braucht die Planer-Spur; B-2302 hat die Frage „Übung direkt spielen oder nur lesen?“.

## Retro (nur Vorschlag)

- Zwei Reviewer-Läufe pro Sprint fanden je 3 🟡 erst nach dem Commit; ein Parser/Import-Brief sollte „Größenlimit, Serien-Regeln, Zeitzonen“ vorab nennen.
- Der Reviewer-Lauf fand die Race-Lücke erst nach dem Commit; der Entwickler-Brief für Server-Änderungen an `CheckChange` sollte „Claim in `FeedbackCorrectionService` mitprüfen“ nennen.
