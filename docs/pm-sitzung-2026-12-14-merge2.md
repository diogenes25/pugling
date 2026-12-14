---
tags: [typ/protokoll, bereich/pm]
aliases: [Merge Nachtläufe Runde 2 2026-12-14]
---

# Merge der Nachtläufe Runde 2 vom 2026-12-14

Sechs Spuren (2/A Turm, 2/B Planer, 2/C Vater-Web, 2/D Creator, 2/E Üben, 2/F Beute); je Spur ein Protokoll
`pm-sitzung-2026-12-14-<a2..f2>.md`. Basis war main 590d9494 (Runde 1, Suite 3724 grün).

## Ergebnis je Spur (laut Spurbericht)

- **2/B:** B-1100, B-1637, B-1793, B-1201, B-1577, B-1481/1482, B-1205 gebaut/abgenommen; B-1553 in B-3100–3102 geteilt;
  Migrationen `TowerTrophiesCarried`, `DailyPlanBonus`.
- **2/F:** B-1154 abgenommen (Spalten `LootStreak*`/`LootChestEarned` der Abgabe gestrichen, Migration
  `BeuteSerieSpaltenGestrichen`), B-1481, B-1560.
- **2/D:** B-1546 Posteingang (neuer Endpunkt, Gruppierung in SQL), Lehrer-Klassen (Migration `LehrerKlassen`), B-703/B-601.
- **2/C:** Vater-Web-Robustheit (B-1801 `inhaltBereit`), B-1482, Messung B-1852 (nicht reproduziert).
- **2/E:** B-1493 (Migration `PartlyRight`), B-980, B-992, B-1152, B-970, B-664; B-784 verworfen.
- **2/A:** Turmspiel-Stories (game/), keine Migration.

## Nähte und Funde beim Merge

- **Doppelt gebaut:** B-1481 (B und F, gleicher Wortlaut), B-1482 (B und C), B-1560 (E und F, verschiedene Regeln – 2/F
  gewählt: ReviewCount 0, deckt die falsche Antwort; E-Fassung aus dem Controller entfernt). Doppelarbeit entsteht, wo
  Spurgrenzen Stories der Nachbarspur mitberühren – die Briefe sollten Eigentum je Story nennen.
- **🔴 Frontend-Review:** `ExerciseFeedbackPanel` (D) rief `useInhaltBereit`, das C mit B-1801 entfernt hatte – `tsc` rot,
  Seite `/vater/exercises` wäre abgestürzt. Auf `inhaltBereit` umgestellt.
- **Rotes Tor:** `ProblemTextGuardTests` – neuer 409-Code `already_in_class` (D) ohne deutschen Text; Satz in
  `GERMAN_PROBLEM_TEXT` ergänzt.
- **Backend-Review:** keine 🔴/🟡; Migrationen additiv bzw. Drop ungelesener Spalten, Wallet-Invariante nicht berührt,
  `TrophiesAsync` (A/B) ohne Kollision.
- **Tests:** Volllauf 3780 grün (20 min allein), Vitest 2199, E2E beute/full-flow/vater-zeitachse/tagesplan-schatten/
  lerntage-und-pause grün.
- **Migrationen:** alle fünf neuen Glieder (`PartlyRight` … `DailyPlanBonus`) an einer Kopie von
  `pugling.db.bak-auto-20261214-081947` angewandt: integrity ok, foreign_key_check leer, Zeilen erhalten. Die echte DB blieb unberührt.

## Offen

- Handy-Runden Turm; Datenläufe; B-1157, B-779, B-773, B-1550, B-594 (Belohnung, nicht angefasst); B-821, B-1151, B-1155,
  B-1300, B-1740 (E); Spur D: B-1760–1762/B-1552/B-1433/B-641/B-642 laut D2-Protokoll; B-3100–3102 (Planer-Teilung).
- Retro-Vorschlag: Eigentum je Story im Brief; Mutantenprobe „wird die Spalte aus der DB gelesen?".
