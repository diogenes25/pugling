---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student]
aliases: [Turmspiel-Rekord ohne Lernen]
status: abgenommen
prio: P2
art: Defekt
groesse: "S"
wo: "game"
migration: "nein"
vertragsbruch: "nein"
quelle: "Emulator-Runde als Friedrich, 2026-11-28 (Gerätelog: ende CastleFallen 0/0 richtig, Welle 4, Punkte 1125)"
unverifiziert: false
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: ""
---

# B-1043 · Turmspiel: ein verlorener Lauf ohne eine einzige Vokabel wird als „Neuer Rekord!“ gefeiert

Ein Lauf, in dem die Burg fällt und **keine** Vokabel zugeordnet wurde, endet mit dem Banner „Neuer Rekord!“ und
derselben Zeile zweimal auf dem Ergebnisbildschirm. Die 1.125 Punkte kamen nur aus Abschüssen (525) und Wellen
(600). Münzen und Trophäen zahlt der Server dafür richtigerweise nicht – aber das Spiel selbst lobt genau das
Verhalten, das der Vater nicht will: schießen statt lernen.

**Am Code:** `Level._end` (`game/level/level.gd`) meldet jeden Lauf mit mehr als 0 Punkten an `Records.submit`;
`RunScore` zählt Abschüsse und Wellen unabhängig von richtigen Wörtern.

**Zu entscheiden:** Zählt ein Lauf erst ab einer Mindestzahl richtiger Vokabeln als Rekord? Oder wiegen Wörter in
den Punkten so viel mehr, dass ein Lauf ohne Lernen keinen Rekord halten kann? Und soll „Neuer Rekord!“ nach einer
gefallenen Burg überhaupt gefeiert werden?

## Verlauf

- **2026-11-28** — Idee aufgenommen aus der Emulator-Runde.
- **2026-11-30** — Entscheidung des Vaters: **ein Rekord zählt erst ab 5 richtigen Vokabeln** (`Balance.RECORD_MIN_WORDS`);
  eine gefallene Burg bleibt erlaubt, weil sie im Endlos-Spiel das normale Ende ist. **Gebaut:** `RunScore.may_set_record`,
  `Level._end` meldet nur solche Läufe an `Records`. Auf dem Ergebnis steht statt „Rekord N“ dann „Rekord zählt ab 5
  Vokabeln“. Zusammen mit [B-1044](B-1044-turmspiel-rekord-je-geraet-statt-je-kind.md) gebaut.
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
