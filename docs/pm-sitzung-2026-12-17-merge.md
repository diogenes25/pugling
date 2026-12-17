---
tags: [typ/pm-sitzung, bereich/prozess]
---

# Merge der Nachtläufe a–e vom 2026-12-17

Koordinator-Sitzung, Worktree `merge-1217` von main (042ea987). Reihenfolge: e, b, c, d, a.

## Spuren

| Spur | Branch | Ergebnis |
| --- | --- | --- |
| a Turm | `…-a-db62a2` | nur Doku; keine Godot-Konsole, B-5210 geteilt (B-6101–6103) |
| b Planer | `…-b-620f4e` | B-6200 gebaut (in-arbeit), Migration `DailyTaskHomework` |
| c Sohn-Üben | `…-c-11ea42` | B-3300, B-3700, B-4300, B-587 abgenommen |
| d Schule/Vater-Web | `…-d-5291e9` | B-3500, B-3501, B-5300, B-5203 abgenommen, B-5205 verworfen; Migration `AnsichtBonusLaeufe` |
| e Generator | `…-e-0daea8` | B-5101, B-5103 abgenommen, B-5102 mit B-5101 zusammengelegt |

## Nähte

- Konflikt B-600 (Verlaufszeilen von c und e): beide behalten.
- Konflikt `SohnBonus.tsx` (c `einstufung`/`ohneMuenzen` gegen d `zaehltNicht`): beide Zweige vereint, Frontend-Review bestätigt die Auflösung.
- Konflikt `SohnHome.test.tsx` (B-4300 und B-5300): beide Tests behalten.

## Review-Funde (behoben)

- 🟡 Einstufungs-Link stand in der Ansicht als Kind, der Start ist dort geschlossen (`impersonation_read_only`): Link ausgeblendet, Test mit roter Probe (1 von 1).
- 🟡 Fehlender Eigentums-Test für `daily-plans/next` und `homework/exercise-requests`: ergänzt (`OwnershipTests`).

## Offen (nicht gelandet)

- Aufwärmen in der Ansicht als Kind scheitert ebenfalls an `impersonation_read_only` (`MorgenKarte`, `Warteschlange`): vorbestehend.
- Wächter gegen `ItemsOfAsync` ohne Lerntag in Schüler-Pfaden; `day` steht hinter dem Default-`ct`.
- `PlacementOffered` fragt je Vokabel-Position einzeln ab (N+1); Streichen und Löschen einer Hausaufgabe ohne Transaktion.
- `arithmetic-drill`-Bestandsübungen liefern jetzt Atome: beim Heimnetz-Start beobachten.
- GET `daily-plans/next` kann Auswertungszeilen vergangener Tage schreiben (dokumentiert).
- Handy-Runde B-5216, Godot-Konsole auf dieser Maschine.

## Prüfung am letzten Stand

- `dotnet test Pugling.sln -c Release`: 4000 von 4000 grün, allein gefahren (der erste Lauf war durch eine parallel vom Reviewer gestartete zweite Suite verfälscht und wurde verworfen).
- `tsc -b` sauber, `vitest` 2326 von 2326 (ein Lauf mit zwei Fokus-Tests rot, einzeln und im Wiederholungslauf grün).
- E2E auf Ports 5461/5462: `einstufung.spec.ts`, `ansicht-als-kind.spec.ts` grün.
- Migrationen `TowerFreeRun` … `AnsichtBonusLaeufe` an einer Kopie der echten DB: `integrity_check` ok, `foreign_key_check` leer, Zeilenzahlen gleich (Kinder 4, Positionen 260).

## Retro-Vorschläge

- Reviewer-Briefs sagen ausdrücklich: keine eigene Test-Suite im selben Worktree starten.
- Turm-Stories vor dem Spur-Schnitt auf eine vorhandene Godot-Konsole prüfen.
