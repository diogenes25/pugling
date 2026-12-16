# Merge Nachtläufe 2026-12-16

Vier Spuren (Turm, Hilfe-Leiter, Lernzeit, Vater-Web) in `merge-2026-12-16` zusammengeführt, ohne Konflikte, auf Basis von main `48a4ab31`.

## Inhalt

- **Turm:** B-5208 und B-5202 (Backend, Vertrag) gebaut, `in-arbeit`; B-5216 angehalten (Frage: Strike-Schutz und Schreibrunden im Freilauf); Folgestory B-5300.
- **Hilfe-Leiter:** B-1561 an die Vater-Antworten angeglichen (halbe Münzen, Auflösung nur in Reihenfolge `give_up_too_early`, Wiederkommen), `in-arbeit`.
- **Lernzeit:** B-5212 Frontend und E2E, abgenommen.
- **Vater-Web:** B-5207 abgenommen; B-1800 Teil 2 gebaut (Wächter 40 → 0, Ausnahmeliste `VATER_ABSICHTLICH_STILL`), `in-arbeit`.
- **Migrationen:** keine neue; `StudyTimeMinimum` stammt aus main (an Kopie geprobt), `has-pending-model-changes` sauber.

## Nähte und Funde

- Volllauf (Release): 3940 grün, 1 rot: `ProblemTextGuardTests` – `give_up_too_early` ohne deutschen Text (Familie „mechanisches Tor"). Behoben in `GERMAN_PROBLEM_TEXT`, Wächter, Schema- und Konventionstore danach 65/65 grün. Der Volllauf wurde danach nicht wiederholt (Änderung nur im Frontend-Text).
- Zusätzlich meldete xUnit einen „Test Assembly Cleanup Failure" ohne roten Test; Ursache nicht untersucht.
- Frontend: `tsc -b` sauber, vitest 2310/2310.
- Review Backend: keine Funde 🔴/🟡 (Wallet, Doppelzahlung, Rollen, Heartbeat-Naht geprüft). Review Frontend: ein 🟡 (doppelte Erklärung der Mindestlernzeit, Malus-Feld ohne `FieldLabel`) behoben.
- Nicht gelaufen: Playwright-E2E nach dem Merge, Browser-Rollengang für B-5208/B-5202/B-1561/B-1800.

## Offen

- Malus-Feld und `badInput` in `StudyTimeSection` teilen ein Flag (🟢).
- `paysHalf` zahlt nur bei getippter Antwort; Auswahlstufe zahlt nichts – Produktentscheid.
- `ScopePicker` in `VaterZiele`: Ausfallkasten je Lernziel mehrfach.
- Rote Probe B-1561: Mutant „Hilfe voll statt halb" im Rechenweg-Fall unentdeckt.
- Format-Tor meldet Funde in fremden Dateien (`PushController.cs`, `WiedergutmachungTests.cs`), CRLF/LF im Arbeitsbaum.

## Retro (Vorschlag)

Der Brief hätte `give_up_too_early` als neuen 409-Code vorhersagen müssen (Lehre 4 im Skill, wurde nicht übernommen).
