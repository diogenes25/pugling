---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student]
aliases: [Turmspiel-Anmeldung]
status: abgenommen
prio: P3
art: Defekt
groesse: "S"
wo: "game"
migration: "nein"
vertragsbruch: "nein"
quelle: "Emulator-Runde 2026-11-28, Wechsel von Friedrich zu Theodor in den Einstellungen"
unverifiziert: false
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: ""
---

# B-1049 · Turmspiel: beim Kindwechsel wird die Nummer angehängt, und das Kind tippt eine „Kind-Nr.“

Beim Wechsel des Kindes in den Einstellungen tippt man das Feld „Kind-Nr.“ an und dann eine Ziffer. Die Ziffer wird
an die alte gehängt: aus 3 und der getippten 1 wurde 31. Die Anmeldung scheiterte mit „PIN falsch oder Anmeldung
abgelaufen.“ – die PIN war richtig, das Kind 31 gibt es nicht. Erst „C“ leert das Feld.

Darüber hinaus muss ein Kind seine **Nummer** kennen (Friedrich 3, Theodor 1); einen Namen sieht es erst nach der
Anmeldung.

**Am Code:** `LoginScreen` (`game/screens/login.gd`) mit eigener Zifferntastatur; die Fehlermeldung kommt aus
`Api._problem` (401).

**Richtung:** Antippen eines gefüllten Felds ersetzt den Inhalt; nach einer Anmeldung die Kinder dieses Geräts als
Namens-Knöpfe merken; die Meldung so fassen, dass sie auch eine falsche Kind-Nummer abdeckt.

## Verlauf

- **2026-11-28** — Idee aufgenommen aus der Emulator-Runde.
- **2026-11-30** — **Gebaut (nur Spiel, kein Server):**
  - Eine Ziffer in ein frisch gewähltes Feld ersetzt den Inhalt (`LoginScreen._fresh`). Gewählt ist ein Feld beim Fokus
    und bei jedem weiteren Tippen darauf (`gui_input`). Danach wird wie bisher angehängt.
  - Jedes Kind, das sich auf dem Gerät angemeldet hat, steht als Namensknopf über der Kind-Nr. (`Settings.known_children`/
    `remember_child`). Ein Tipp setzt die Nummer, leert die PIN und fragt „Hallo …, jetzt deine PIN.“ Auch die
    selbsttätige Anmeldung merkt sich den Namen, damit Geräte, die schon angemeldet sind, die Knöpfe ohne neue Anmeldung bekommen.
  - Bei der Anmeldung heißt ein 401 jetzt „Kind-Nr. oder PIN falsch.“ (`TowerServer.LOGIN_REFUSED`). Für eine
    abgelaufene Sitzung bleibt die alte Meldung.
  - Belege: `smoke_screens` grün (neue Fälle: Ziffer ersetzt, zweiter Tipp, Bruder meldet sich an, Namensknopf, Name aus der
    selbsttätigen Anmeldung), Regeltests 121/121. Rote Probe mit 6 Eingriffen (Anhängen statt Ersetzen, zweiter Tipp,
    keine Knöpfe, PIN nicht leeren, kein Name bei selbsttätiger bzw. manueller Anmeldung): jeder wird rot an seiner
    eigenen Stelle. „PIN leeren“ blieb zuerst grün, weil das Feld schon leer war; der Smoke tippt jetzt vorher „99“.
    `smoke_api` (gegen eine echte API) nicht gefahren, dort ist nur die erwartete Meldung angepasst.
  - **Offen für die Abnahme:** Handy-Runde: Wechsel Friedrich ↔ Theodor über die Namensknöpfe.
- **2026-11-30** — **Abgenommen.** Handy-Runde (Rollengang) am Xiaomi gegen den Heimnetz-Server mit der APK
  „2026-11-30 23:36 · 68118a63“ (B-1049, B-1043, B-1044, B-1046 gemeinsam). Vorher war `tests/smoke_export.sh`
  grün: screens/writing/level mit je 0 Abweichungen. Der Vater meldete zur Prüfliste „Alles gut“, ohne Befund.
  Commit: `9249f359`. Ein `pugling-reviewer` lief nicht, weil es keine Backend-Änderung gab.
