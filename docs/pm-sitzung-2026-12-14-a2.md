# PM-Sitzung 2026-12-14, Nachtlauf 2/A (Spur Turmspiel)

Branch `claude/nl-1214b-a-turm-013022`. Keine Migration, kein Push, kein Merge, keine Telefon- oder Heimnetz-Probe.

## Sprint-Ziel

Das Turmspiel bekommt eine Lauf-Währung (Skelettmünzen) mit Turm-Ausbauten, Lagerausbau und Zielwahl; die schwachen Belege der Runde 1 werden gehärtet.

## Iterationen

| Story | Stand | Commit |
|---|---|---|
| Härtung Runde 1 (B-1811/1812/1814) | abgenommen, rote Proben mit Zahlen | 9f6600ad |
| B-1042 Skelettmünzen + Ausbauten | abgenommen | 921372c4, 2c1531a0, 92bb50ba |
| B-1624 Lagerausbau | abgenommen | 92bb50ba |
| B-953 Zielwahl je Turm | abgenommen | e5b96a56 |
| B-1045 Ergebnis (a): Punkte hochzählen, Tipp überspringt | gebaut, Regelklasse `CountUp` + 6 Tests + 2 Proben rot; Bild und Tipp am Gerät offen | siehe Commit |

Nicht angefasst: B-1813, B-1035 (Handy / externes Modell), B-852 (Planer-Kern, andere Spur), B-1050, B-851 (nicht geprüft, Zeit), B-1045 Teil (b) Chips.

## Nachschau

- Regeltests 207 grün. Rote Proben je neuer Regel benannt rot.
- `smoke_screens` hat 5 Abweichungen im Wortwahl-Schritt, **auch ohne diese Änderung** (gemessen am Stand ohne `CountUp`); das Ergebnis-Bild wird dadurch im Smoke nicht erreicht. Offen, nicht aus dieser Spur.
- Volles `smoke_level` nach allen Zusätzen nicht gelaufen, nur die Einzelszenarien.
- Offener Balancepunkt: Munitionskosten des Doppelpfeils (schlimmster Fall Welle 5 statt 27) am Telefon messen.

## Fünfer-Zähler

Sprint „Ausbau": 3 gezählte Funde, alle behoben. Kein Halt.

## Review

Reviewer-Agent zu B-1042 gelaufen (3 Funde behoben). B-953 und B-1045 ohne eigenen Reviewer-Lauf.

## Retro (nur Vorschläge)

- Ein Smoke, der vor dem Ziel-Bildschirm abbricht, belegt nichts für diesen Bildschirm: Abbruch früh melden.
- Äquivalente Mutanten (`>=` gegen `>` bei stetiger Formel) früh erkennen und durch einen wirksamen ersetzen.
