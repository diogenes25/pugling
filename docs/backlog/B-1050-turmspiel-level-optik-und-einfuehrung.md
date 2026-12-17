---
tags: [typ/story, status/in-arbeit, bereich/turmspiel, rolle/student]
aliases: [Turmspiel-Level-Optik, Turmspiel-Einführung]
status: in-arbeit
prio: P2
art: Wunsch
groesse: ""
wo: "game"
migration: ""
vertragsbruch: ""
quelle: "Emulator-Runde 2026-11-28; Anspruch des Vaters im selben Gespräch: Mix aus Brawl Stars, Bloons TD und Duolingo, Animationen, hochwertiges Design"
unverifiziert: false
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: ""
---

# B-1050 · Turmspiel: das Level sieht aus wie ein Prototyp, und der erste Lauf erklärt nichts

Gemessen am Anspruch „Brawl Stars, Bloons TD, Duolingo“ fällt das Level gegenüber der eigenen Startseite ab:

- **Boden:** eine grellgrüne, flache Fläche mit Sechseck-Linien, ohne Abstufung, Gras oder Wegrand-Details.
- **Held:** im Level fast weiß überstrahlt; auf der Startseite ist derselbe Ritter farbig und plastisch.
- **Lager:** besteht aus wenigen winzigen Kisten und ist als Ort nicht zu erkennen (siehe auch B-1046).
- **Bewegung:** Türme stehen starr, bis sie schießen; Wörter erscheinen und verschwinden ohne Übergang.
- **Kampf abseits:** Die ersten Abschüsse und Wortabwürfe passieren außerhalb des Bildes; nach 14 Sekunden war der
  vorderste Turm leer, ohne dass der Spieler etwas davon gesehen hatte.
- **Einführung:** Der erste Lauf erklärt weder, dass Türme Wörter brauchen, noch Aufheben, Geben, Werfen oder Lager.
  Ein Kind, das nur schießt, verliert in Welle 4 und weiß nicht, warum (so gespielt als Friedrich).

**Wunsch, in dieser Reihenfolge zu bereden:** eine geführte erste Welle (ein Wort, ein Turm, ein Pfeil dorthin);
Licht und Material des Helden; Boden und Lager; Bewegung an Türmen und Wörtern.

Verwandt: B-953 (Zielwahl und Grafik), B-1035 (eigener animierter Held).

## Entscheidungen

Entscheidet wie der Vater (Autonomer Modus), nach Empfehlung des Agenten; am Code nachgeprüft: es gab keinerlei Einführung (`wave_note` kennt nur neue Gegner), Boden/Held/Lager/Bewegung sind reine Optik.

1. **Zuerst die Einführung, dann die Optik** (Reihenfolge der Story, aber die Einführung ist ohne Bild prüfbar). *Kosten:* Boden, Heldlicht, Lager und Bewegung bleiben offen – sie brauchen Augen am Gerät und neues Material.
2. **Einführung als Banner-Hinweise der ersten zwei Wellen, nicht als geführte Szene mit Pfeil:** Welle 1 „Türme brauchen Wörter: Hebe eins auf und gib es einem Turm!“, Welle 2 „Ein leerer Turm schießt nicht mehr – bring ihm neue Wörter!“. *Kosten:* weniger anschaulich als ein Pfeil auf den Turm; dafür ohne neue Spielregel und ohne Zustand im Level.
3. **Sie gilt für die ersten `Balance.INTRO_RUNS` = 2 Läufe je Gerät** (`Settings.runs`), danach die gewohnten Texte; neue Gegner-Meldungen (Welle 3/4/6, Boss) gehen vor. *Kosten:* ein zweiter Lauf wiederholt den Hinweis; ein neues Gerät zeigt ihn wieder.
4. **Der Pfeil-Einführungsschritt (ein Wort, ein Turm, ein Pfeil dorthin) bleibt offen** – er braucht eine Szene, die nur das Handy beurteilt (B-1811/B-1813 warten dort).

## Verlauf

- **2026-11-28** — Idee aufgenommen aus der Emulator-Runde.
- **2026-12-14** (Nachtlauf 3/a) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Entscheidungen 1–4; Einführung (2/3) gebaut: `LevelFeedback.wave_note(number, runs_played)`, `Settings.runs/count_run`, `Balance.INTRO_RUNS`, 5 Regeltests (222 grün). Rote Proben: `<` → `<=` an der Läufe-Schwelle: 2 Fälle rot (erwartet „Die Skelette kommen!“, gemessen der Hinweis); Welle 1 → 0 vertauscht: 2 rot. `smoke_level --only=_waves` 0 Abweichungen. Optik (Boden, Held, Lager, Bewegung) und der Pfeil bleiben offen, Status `in-arbeit`.
- **2026-12-15** (Nachtlauf Runde 4/D) — Rollengang versucht, **nicht abgenommen**: das Turmspiel ist ein Godot-Projekt (`game/`), im Browser-Rollengang nicht spielbar; auf dieser Maschine liegt keine Godot-Konsole (`GODOT=…` für `game/tests/run_tests.gd` und `smoke_*` fehlt: nicht im PATH, nicht unter `Program Files`/`AppData`). Die Abnahme braucht den Bildschirm-/Handy-Beleg (Stufe bleibt wie sie ist), Regeltests der Vorläufe stehen im Verlauf darüber. Befund, kein Fehler im Code.
- **2026-12-17** (Nachtlauf a) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Nachgeprüft: weiter kein Godot (`GODOT=…` fehlt, im Nutzerprofil und unter `Program Files` gesucht), also kein Regeltest und kein Bild; der Rest ist Optik am Gerät. Nicht gebaut, Stufe unverändert.
