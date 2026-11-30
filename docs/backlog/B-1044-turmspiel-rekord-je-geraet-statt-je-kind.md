---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student]
aliases: [Turmspiel-Rekord je Kind]
status: abgenommen
prio: P2
art: Defekt
groesse: "S"
wo: "game"
migration: "nein"
vertragsbruch: "nein"
quelle: "Emulator-Runde als Theodor nach Friedrich, 2026-11-28 (Startseite ★ 1125, Ergebnis „Rekord 1125“)"
unverifiziert: false
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: ""
---

# B-1044 · Turmspiel: der Rekord gilt je Gerät statt je Kind

Nach Friedrichs Lauf (1.125 Punkte) meldete sich Theodor auf demselben Gerät an. Seine Startseite zeigte ★ 1125,
sein Ergebnisbildschirm „Rekord 1125“ – Friedrichs Rekord als seinen eigenen.

**Am Code:** `Records` (`game/data/records.gd`) speichert in `user://records.cfg` nur nach dem Kartentitel; das
angemeldete Kind kommt im Schlüssel nicht vor.

**Zu entscheiden:** Rekord lokal je Kind (Schlüssel um die Kind-Nummer erweitern) oder auf dem Server führen – das
zweite wäre zugleich die Grundlage für eine Bestenliste zwischen den Brüdern (offene Frage im
`docs/turm-spiel-ausbau-plan.md`).

## Verlauf

- **2026-11-28** — Idee aufgenommen aus der Emulator-Runde.
- **2026-11-30** — Entscheidung des Vaters: **Rekord auf dem Gerät je Kind**, nicht auf dem Server (eine Bestenliste bleibt
  eine eigene Idee). **Gebaut:** `Records.best/submit` nehmen die Kind-Nummer, jedes Kind hat einen eigenen Abschnitt
  `best-<Nr>` in `user://records.cfg`. Die alten gemischten Rekorde (Abschnitt `best`) gehören keinem Kind sicher und
  bleiben liegen; jedes Kind fängt bei 0 an. Startseite und Ergebnis lesen das angemeldete Kind (`Settings.child()`).
  Zusammen mit [B-1043](B-1043-turmspiel-rekord-ohne-vokabeln.md) gebaut.
  - Belege: Regeltests 124/124 (neu: `test_records.gd` mit 2 Fällen, `test_run_score` + 1 Fall), `smoke_level` und
    `smoke_screens` grün. Rote Probe mit 6 Eingriffen (Rekord nicht je Kind, Schwelle 6, Wörter ignoriert, Hinweis
    weg, Level ohne Regel, Level speichert unter einem anderen Kind): jeder rot an seinem Fall. Der erste Eingriff „nicht je
    Kind“ traf zuerst gar nicht, der zweite wurde nur über einen Engine-Fehler rot, also am falschen Ort. Erst der dritte
    (gemeinsamer Abschnitt `best`) machte die Zusicherung selbst rot.
    Nebenbefund: die Bogen-Prüfung „Steinturm wirft im Bogen“ in `_tower_ranks` wackelte im vollen Level-Smoke einmal
    (höchster Punkt 4,3 statt 6,0); allein dreimal grün, auf HEAD grün, im zweiten vollen Lauf grün.
  - **Offen für die Abnahme:** Handy-Runde (Friedrich und Theodor nacheinander auf einem Gerät).
- **2026-11-30** — **Abgenommen.** Handy-Runde (Rollengang) am Xiaomi gegen den Heimnetz-Server mit der APK
  „2026-11-30 23:36 · 68118a63“ (B-1049, B-1043, B-1044, B-1046 gemeinsam). Vorher war `tests/smoke_export.sh`
  grün: screens/writing/level mit je 0 Abweichungen. Der Vater meldete zur Prüfliste „Alles gut“, ohne Befund.
  Commit: `309dca95`. Ein `pugling-reviewer` lief nicht, weil es keine Backend-Änderung gab.
