---
tags: [typ/protokoll, bereich/pm]
---

# Nachtlauf Runde 4, Spur D (Belohnung/Arcade/Level) – 2026-12-15

Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Runde 4 am 2026-12-15 freigegeben; Entscheidungen nach Empfehlung des Agenten, je Story nummeriert in der Story selbst.

| Story | Ergebnis |
| --- | --- |
| B-1032 Münzen-Tagessumme | gebaut und `abgenommen` (Rollengang `tagessumme-karte.spec.ts` grün) |
| B-594 Streak-Schutz/Wiedergutmachung | `geschaetzt` → `abgenommen`: Etappe A und B gebaut, Vater-Zeile, Preis (15 bleibt), Mutantenprobe, Migrationen an Wegwerf-DB, E2E-Rollengang |
| B-779 mehr Arcade-Zufall | `geschaetzt` (Größe L), nicht gebaut |
| B-1157 Sammelkarten | `geschaetzt` (XL, in drei Stufen geteilt), nicht gebaut |
| B-1045, B-1050 Rollengang | **nicht abgenommen**: Godot-Spiel, keine Godot-Konsole auf der Maschine, Browser-Gang nicht möglich; Befund in beiden Stories |

Commits: `0e95d14d` (Stories), `b2d958c2` (Bau).

## Migration

`20261215071921_PenaltyMadeGood`: zwei nullable Spalten `MadeGoodAt`. Verlängert die Kette; nur auf der Wegwerf-DB des E2E-Laufs angewandt, nicht an einer Kopie der echten DB.

## Bestandstests, die die Änderung berührte

`BeuteBild.test.tsx`, `SohnPractice.test.tsx`, `TestResult.test.tsx` (Pflichtfeld `coinsToday` im Loot-Literal), `tagessichtWeg.test.tsx`, `sparzielLob.test.tsx`, `fachStufe.test.tsx` (Pflichtfelder im `TodayResponse`-Literal), `Lektion.test.tsx` (kleiner Betrag erscheint nicht mehr je Antwort), `BeuteTests` (erweitert). Nicht vorhergesagt, aber zählend nach Freigabe 11: keine, die Anpassungen kamen aus Pflichtfeldern der Verträge.

## Vorhergesagte Zähler

Etappe A: keine neue Route, keine neue Fremdschlüsselbeziehung. Etappe B: zwei neue Student-Routen, eine FK-Zeile (`StreakShield.ChildId`, eingetragen), ein neuer 409-Code (deutscher Text in `api.ts`/`de.ts`; Docs-Capture listet ihn als nicht mitgeschnitten). Neue 409-Meldungen: keine.

## Fünfer-Zähler

2 Funde mit Codeänderung (mein Test von B-594 am Eindeutigkeitsindex; E2E-Wettlauf in der Klick-Schleife), beide eigene Spec-Fehler.

## Offen / Retro-Vorschlag

- B-594: abgenommen (siehe Story); neuer Zähler: `ChildDay` trägt zwei Felder mehr, eine neue Route-Familie ist nicht dazugekommen. B-779 und B-1157 bauen (Server vor Oberfläche).
- Vorschlag: neue E2E-Specs nicht unter dem Namen einer vorhandenen Datei anlegen (`muenzen-heute.spec.ts` gehört B-955 und wurde fast überschrieben, rechtzeitig per `git checkout` zurückgeholt).
- Volle Release-Suite und Mutantenprobe der neuen Spalten nicht gefahren; die Spalten werden über zwei getrennte Anfragen gelesen (der Test fällt, wenn die Marke nicht aus der DB kommt).
