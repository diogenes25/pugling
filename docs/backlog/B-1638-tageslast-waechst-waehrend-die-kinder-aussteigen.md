---
tags: [typ/story, status/verworfen, bereich/training, rolle/supervisor, rolle/student]
aliases: []
status: verworfen
prio: P1
art: Frage
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-10.md
grund: "beantwortet: Vater-Entscheidung 2026-12-11 (Altlasten beenden + Regel) → Skript tageslast-2026-12-11 und B-1694"
ersetzt_durch: []
wartet_auf: ""
---

# B-1638 · Die Tageslast wächst, während die Kinder aussteigen

**Beobachtet** an der DB-Kopie, zweimal im Abstand einer Woche:

| Stand | Kinder mit verpasster Pflicht | geschaffte Ziele | Tagesziele je Kind |
|---|---|---|---|
| 2026-12-03 (B-1497) | alle drei, 6 von 6 Tagen | 16–39 % | 5–9 |
| 2026-12-10 (diese Sitzung) | alle drei, 5–6 von 6 Tagen | 0–6 % | 9–15 (Friedrich: 11 Tagesziele + 4 Wochenziele, „Heute 33 Einträge“) |

Friedrich hat 876 Münzen und Serie 0; heute stehen für ihn 33 Einträge unter „Was steht an?“. B-1497 hat die Frage schon
gestellt („Entweder hängen die Kinder wirklich hinterher, oder die Tagespflicht ist zu groß geschnitten – das entscheidet
der Vater“), aber nicht als Story. Seitdem ist die Tageslast gewachsen und die Spielquote gefallen.

Das ist keine Frage an den Code, sondern eine an den Vater: Pläne und Pflichten legt er selbst an (oder der Planer,
B-734). Der PM schlägt vor, darüber zu sprechen, bevor weitere Funktionen für den Sohn gebaut werden: Keine
Oberflächenverbesserung wirkt, solange der Tag 11 Pflichten hat und keine davon gespielt wird.

## Verlauf

- **2026-12-10** — angelegt (PM-Sitzung 2026-12-10); fasst die offene Beobachtung aus B-1497 mit der Messung von heute
  zusammen.
- **2026-12-11** — dritte Messung an der DB-Kopie (PM-Sitzung 2026-12-11), feiner als „die Kinder steigen aus“:
  - **Theodor** übt fast täglich (Antworten 4.12.: 76, 7.12.: 37, 9.12.: 60, 10.12.: 14), aber nur **Englisch**
    (Positionen 100 und 103). Die zwei Latein-Tagesziele (193, 195) hat er seit mindestens 2.12. nie gespielt; sie kosten
    ihn je Tag −40. Am 9.12. hat er Position 103 20 Karten lang geübt (18 richtig) und vor dem Test aufgehört – der Knopf
    „weiter zum Test“ war da; das Tagesziel zählt nur den bestandenen Test, also −20 am Folgetag. Dazu stehen seit dem 6.12.
    elf Englisch-Wochenziele an (15 Ziele heute).
  - **Friedrich** hat seit dem 5.12. nichts geübt (letzte Punkte 7.12.). Beim ersten Öffnen an der Kopie: −166 Münzen
    auf einmal, siehe [B-1692](B-1692-sohn-sieht-nicht-was-beim-oeffnen-abgebucht-wurde.md).
  - WebUntis-Hausaufgaben: neun von zehn ohne „Ja“, je −2.
  Für die Frage an den Vater heißt das: bei Theodor ist es weniger die Menge als ein Fach, das er meidet.
- **2026-12-11** — Vater: „Tageslast kleiner machen“, auf Rückfrage „Altlasten beenden + Regel“. Befund: Die Last
  besteht großenteils aus Vorbereitungen auf schon geschriebene Arbeiten (Friedrich 6 von 11 Tageszielen, Contrôle 8.12.;
  Theodor 10 von 11 Wochenzielen, Englischarbeit 7.12.), per Skript angelegt ohne Ende und ohne `SourceKlassenarbeitId`.
  `scripts/tageslast-2026-12-11.ps1` beendet die 18 Pflichten (Taktung → None, frühere Perioden bleiben), prüft je
  Position Titel und Taktung und sichert vorher. An der Kopie geprobt: Friedrich 11 → 5 Tages-, 4 → 2 Wochenziele;
  Theodor 11 → 1 Wochenziel; zweiter Lauf überspringt alles. Die Regel ist
  [B-1694](B-1694-vorbereitung-endet-nach-der-klassenarbeit.md).
- **2026-12-11** — Vater hat das Skript am Heimnetz gestartet: Sicherung `pugling.db.bak-vor-tageslast-20261211`, alle 18
  Positionen beendet (264–269, 167, 168, 104–107, 256–261). Danach: Friedrich 5 Tages- / 2 Wochenziele, Theodor 4 / 1,
  Testjunge 5 / 4. Die Regel für künftige Vorbereitungen bleibt [B-1694](B-1694-vorbereitung-endet-nach-der-klassenarbeit.md).
- **2026-12-14** — Als beantwortet geschlossen: Frage wurde am 2026-12-11 entschieden, 18 Pflichten beendet, Regel B-1694 abgenommen. Die Spielquote bleibt Beobachtung der PM-Sitzungen, keine Story.
