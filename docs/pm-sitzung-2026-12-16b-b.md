# Sitzung 2026-12-16 – Nachtlauf 1b, Spur b (Vater-Web-Robustheit)

Branch `claude/nachtlauf-1216b-b-vaterweb-fe96e3`, keine Migration, nichts gepusht.

- **B-1800** abgenommen: Teil 1–3 standen aus Spur D (Wächter 0); heute der fehlende Rollengang als E2E (`b1800-auswahlfelder-fallen-aus.spec.ts`, Ports 5420/5421): 2/2 grün, rote Probe (`ListenAusfall` der Fächer in `VaterExercises` entfernt) → 1 von 2 rot. `ScopePicker`-Mehrfachkasten bewusst belassen (Entscheidung 1 in der Story).
- **B-1740** abgenommen: `b1740-arcade-lesefehler.spec.ts` grün gegen Wegwerf-Instanz.
- **B-1443** nicht gebaut: bleibt geteilt (B-5203/4/5); Begründung in der Story.
- Betroffene Bestandstests: keine (nur neue Spec, kein Produktcode geändert). Neue Routen/Pflichtzeilen: keine.
- Offen: Ernte weiterer Ideen im Revier nicht gefahren (kein Browser-Handgang über die E2E hinaus).
