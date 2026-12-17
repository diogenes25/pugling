---
tags: [typ/story, status/gegrillt, bereich/turmspiel, rolle/student]
aliases: [Turmspiel-Bildschirme gestalten]
status: gegrillt
prio: P2
art: Wunsch
groesse: ""
wo: "game"
migration: ""
vertragsbruch: ""
quelle: "Emulator-Runde 2026-11-28; Anspruch des Vaters im selben Gespräch: professionelles Handling und hochwertiges Design"
unverifiziert: false
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: ""
---

# B-1045 · Turmspiel: Anmeldung, Wörterliste und Ergebnis sehen aus wie Godot-Standard

Die Startseite ist gestaltet (Burg, Ritter, Symbole, farbige Knöpfe). Die drei anderen Bildschirme sind es nicht:
grauer Hintergrund, dunkelgraue Standard-Knöpfe über die ganze Breite, reiner Text. Am meisten fällt das beim
**Ergebnis** auf – dem Moment, in dem das Kind seine Belohnung sieht: Punkte, Trophäen und „Neuer Rekord!“ stehen
als Textzeilen untereinander, ohne Symbol, ohne Animation, ohne Zählen der Punkte.

**Am Code:** Alle drei bauen auf `Page` (`game/screens/page.gd`, ein `ScrollContainer` mit `add_text`/`add_action`);
die Bausteine der Startseite (`ui/ui_kit.gd`, `ui/chip.gd`, `ui/icon.gd`, `screens/home_stage.gd`) nutzen sie nicht.

**Wunsch:** Ergebnis zuerst (Sterne/Trophäen einzeln einblenden, Punkte hochzählen, Fortschritt zur nächsten
Trophäen-Stufe und zur Spiel-Truhe als Balken), dann Wörterliste (siehe auch B-1048), zuletzt die Anmeldung.

## Ist-Stand am Code (2026-12-14)

- `game/screens/result.gd:46–61`: das Ergebnis ist eine Folge von `add_text(…, 24–34)` auf `Page` (`game/screens/page.gd:27`) – Punkte,
  Zeilen je Punktart, „x von y Vokabeln“, Münzen, Trophäen, „Dein Held steigt auf Stufe N!“ in Gold, sonst nichts Gestaltetes.
- `game/screens/login.gd`/`positions.gd` bauen ebenso auf `Page`; die Startseite nutzt `ui/ui_kit.gd`, `ui/chip.gd`, `ui/icon.gd`, `screens/home_stage.gd`.

## Die echte Lücke

Das Ergebnis ist der Moment der Belohnung und sieht nach Standard aus; Zählen und Einblenden gibt es nicht.

## Entscheidungen

Entscheidet wie der Vater (Autonomer Modus), nach Empfehlung des Agenten:

1. **Reihenfolge Ergebnis → Wörterliste → Anmeldung** wie in der Story. *Kosten:* die Anmeldung (einmal je Gerät) bleibt noch länger grau.
2. **Ergebnis in Etappen:** (a) Punkte hochzählen (ca. 1,2 s) und der Trophäen-/Rekord-Block mit `UiKit`-Bausteinen statt Textzeilen, (b) Fortschrittsbalken zur nächsten Trophäenstufe und zur Spiel-Truhe, (c) Sterne/Trophäen einzeln einblenden. Jede Etappe einzeln abnehmbar. *Kosten:* sichtbar erst am Gerät/Foto beurteilbar – der Rollengang ist ein Bildschirmfoto-Vergleich, kein Regeltest.
3. **Das Hochzählen bricht per Tipp ab** und zeigt den Endstand sofort: ein Kind, das schnell weiter will, wartet nicht. *Kosten:* ein weiterer Tipp-Zustand im Ergebnis.
4. **Keine neue Schrift und kein Fremdmaterial;** Symbole aus `ui/icon.gd`.

## Akzeptanzkriterien (final)

1. Ergebnis: Punkte zählen hoch, ein Tipp zeigt den Endstand; Trophäen und Rekord stehen als gestaltete Chips (gleiche Bausteine wie die Startseite).
2. Fortschritt zur nächsten Trophäenstufe und zur Truhe als Balken mit Zahlen.
3. Die Werte stimmen mit dem Server-Ergebnis überein (Regeltest auf der reinen Formatierung/Berechnung, nicht auf dem Bild).

## Schätzung

Noch nicht geschätzt (Größe M je Etappe; `wo: game`, keine Migration). Bleibt `gegrillt` – gebaut werden soll mit Bildschirmfotos als Beleg.

## Verlauf

- **2026-11-28** — Idee aufgenommen aus der Emulator-Runde.
- **2026-12-14** (Nachtlauf A) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Auftrag aus der Eltern-Sitzung `local_152e7a32…`, im Dialog des Nutzers am 2026-12-14 erteilt; Spur A Turmspiel). Am Code ausformuliert (`result.gd`, `page.gd`) und Entscheidungen 1–4; nicht gebaut: der Beleg ist ein Bild, der Lauf hat keinen Bildschirm/Handy.
- **2026-12-14** (Nachtlauf 2/A) — Teil (a) gebaut: `CountUp` (1,2 s, Tipp zeigt Endstand), 6 Regeltests, Proben rot, in `result.gd` verdrahtet. Bild/Tipp am Gerät offen (smoke_screens bricht schon davor mit 5 Abweichungen ab, auch ohne die Änderung). Teil (b) Chips offen; Story bleibt gegrillt.
- **2026-12-14** (Nachtlauf 3/a) — Teil (b) gebaut: Ergebnis zeigt Trophäen/Münzen/Gems als `Chip`s, darunter zwei Balken (nächste Trophäenstufe, Spiel-Truhe) mit den Zahlen des Servers (`main.gd` holt nach dem Ende die Übersicht neu; `GameProgress.trophy_note/chest_note/…_fraction`, 7 Regeltests). Rote Proben: Trophäen-Rest 20 → gemessen 30 (rot), geöffnete Truhe Füllung 1,0 → 0,0 (rot), Truhen-Anteil 0,25 → 0,2308 (rot); Suite 214/214 grün, `smoke_screens` 0 Abweichungen (auf der Kopie der Erwartung des Ergebnis-Texts angepasst). Etappe (c) Sterne einblenden und alles Bildliche bleibt am Gerät offen; Story bleibt `gegrillt`.
- **2026-12-15** (Nachtlauf Runde 4/D) — Rollengang versucht, **nicht abgenommen**: das Turmspiel ist ein Godot-Projekt (`game/`), im Browser-Rollengang nicht spielbar; auf dieser Maschine liegt keine Godot-Konsole (`GODOT=…` für `game/tests/run_tests.gd` und `smoke_*` fehlt: nicht im PATH, nicht unter `Program Files`/`AppData`). Die Abnahme braucht den Bildschirm-/Handy-Beleg (Stufe bleibt wie sie ist), Regeltests der Vorläufe stehen im Verlauf darüber. Befund, kein Fehler im Code.
- **2026-12-17** (Nachtlauf a) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Nachgeprüft: weiter kein Godot (`GODOT=…` fehlt, im Nutzerprofil und unter `Program Files` gesucht), also kein Regeltest und kein Bild; der Rest ist Optik am Gerät. Nicht gebaut, Stufe unverändert.
