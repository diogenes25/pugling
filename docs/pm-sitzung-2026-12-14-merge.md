---
tags: [typ/protokoll, bereich/pm]
aliases: [Merge Nachtläufe a–g 2026-12-14]
---

# Merge der Nachtläufe a–g vom 2026-12-14

Sieben parallele Spuren (Auftrag des Nutzers: Backlog in seiner Rolle abarbeiten, offene Fragen nach Empfehlung
des Agenten entscheiden). Je Spur ein Protokoll `pm-sitzung-2026-12-14-<a..g>.md` (F schrieb keins).

| Spur | Thema | Ergebnis |
| --- | --- | --- |
| a | Turmspiel | B-1812/1628/1814/1815/1816 abgenommen (headless), mehrere verworfen; Halt am Zähler (6) |
| b | Planer/Stichtag | B-1861/1700/1660/1791/1772 abgenommen; 7 Fragen geschlossen; Migration `HandGebundeneVorbereitung` |
| c | Schule/WebUntis | B-1547/1590/1240/1580/2300 abgenommen; B-1446 (.ics-Import) gebaut, wartet auf echte Datei |
| d | Creator | B-703/B-601 gebaut (`in-arbeit`); 13 Stories unberührt |
| e | Sohn-Üben | B-1540/1520/991 abgenommen; B-1490–1492 verworfen; B-1493 geschätzt |
| f | Beute | B-1154 weitergebaut, Frontend-Funde behoben, Migration an Kopie geprobt; bleibt `in-arbeit` (Mutanten M3–M5 überleben, Streak-Spalten ungelesen) |
| g | Level/XP | B-1156, B-1880, B-1882–1885 abgenommen; B-2700 (Flackern) behoben; Migration `LearnXpCarried` |

## Nähte und Funde beim Merge

- **Konflikte (3):** `SohnProbe.tsx` (`childId` + `nochmal`-Retry), `Tagesplaene.tsx` (`vermerk(t)` + „gestrichen am"),
  `EndpointCoverageGuard` (373 + 1 = 374).
- **Rot nach dem Merge:** zwei Bestandstests widersprachen B-1540 (Spur e lief nur gefiltert); Tor
  `Tage_Entstehen_Nur_Im_Lerntag` meldete `TimeOnly.FromDateTime` im ICS-Parser (Spur c). Beides behoben, mit Zahlen
  im Commit.
- **Vertrag:** `docs/openapi/v1.json` kannte `TimetableSource.File` erst nach dem Testlauf; `gen:contract` danach.
- **`beute.spec.ts`:** hing in Spur f, weil `goto /sohn/practice/<id>` den gemerkten Plan umgeht (B-686) – Klick auf den
  Knoten statt `goto`.
- **Reviews:** Backend – Migrationen additiv, Wallet-Invariante nicht berührt, keine Blocker; Frontend – nur 🟢.
- **Migrationen neu (3):** `BeuteSitzungsReferenz` (älterer Zeitstempel als `NotenschluesselJeArbeit`, EF wendet
  fehlende Glieder in Id-Reihenfolge an – unkritisch), `HandGebundeneVorbereitung`, `LearnXpCarried`. Nur
  `BeuteSitzungsReferenz` wurde an einer DB-Kopie geprobt; die beiden anderen **vor dem Heimnetz-Start proben**.

## Offen

- Handy-Runden (B-1811, B-1622, B-1626, B-1813), Echtdaten-Läufe (B-648/649/1312/1444), echte `.ics`-Datei (B-1446).
- B-1154 abnehmen (Mutanten M3–M5, Story für die ungelesenen Streak-Spalten anlegen); B-1100/B-1637/B-1793 sind
  gegrillt und warten auf den Bau; B-1201 (Trophäen überleben den Stichtag) braucht Migration.
- Spur d: B-1552, B-1433, B-1760–1762, B-641/642, B-587/590/617, B-600, B-1565/1566 unberührt.
