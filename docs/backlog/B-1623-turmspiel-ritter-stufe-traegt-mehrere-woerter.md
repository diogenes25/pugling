---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student]
aliases: [Ritter trägt mehrere Wörter]
status: abgenommen
prio: P2
art: Wunsch
groesse: L
wo: frontend
migration: nein
vertragsbruch: nein
quelle: Chat mit dem Vater, 2026-12-10 (Turmspiel-Wünsche)
grund: ""
ersetzt_durch: []
nachgeschaut: "2026-12-12"
wartet_auf: ""
---

# B-1623 · Turmspiel: Der Ritter steigt durch Abschüsse auf und trägt mehrere Wörter

## User Story

Als Kind möchte ich, dass mein Ritter durch eigene Abschüsse im Lauf aufsteigt und dann mehrere Wörter zugleich
tragen kann, damit sich Zielen lohnt und ich weniger hin- und herlaufen muss. Trage ich mehrere, gehe ich zum Turm und
wähle dort aus, welches Wort er bekommt.

## Ist-Stand am Code

- Der Ritter trägt genau **ein** Wort (`game/heroes/hero.gd:10`, `carry` `:61`); Aufheben eines zweiten legt das
  erste ab (`game/level/level.gd:447-458`, B-822).
- Mit Wort in der Hand wirft der Zielstick es auf einen Turm, wenn die Ziellinie ihn trifft (`level.gd:310-334`);
  der Knopf „geben“ erscheint neben einem fragenden Turm (`level.gd:435-444`).
- Ablegen/Einlagern: `_lay_down` (`level.gd:463-476`) legt *das* getragene Wort ab.
- Eine Ritter-Stufe gibt es schon, aber **dauerhaft aus Trophäen** (`game/core/hero_level.gd`): sie verkürzt das
  Nachladen und erhöht den Schaden.
- Eigene Abschüsse zählt `tally.hero_kill()` (`level.gd:390-391`); Punkte je Gegner stehen in der `.tres`
  (Skelett 10, Läufer 15, Krieger 30, Schild 45, Heiler 60, Boss 300).
- Der Server bewertet ein Wort je Aufruf (`_session.assign`, `level.gd:495`); `_busy` sperrt währenddessen.

## Entscheidungen des Vaters (2026-12-10)

1. Die neue Stufe gilt **je Lauf**: jeder Lauf beginnt bei 1 (ein Wort). Die Trophäen-Stufe bleibt daneben für
   Nachladen/Schaden. *Kosten:* zwei Stufen am Ritter – die neue heißt im Spiel „Tragkraft“ bzw. zeigt Bücher, damit
   sie nicht mit der Trophäen-Stufe verwechselt wird.
2. Punkte bringen **nur die eigenen Abschüsse** des Ritters (Punktwert des Gegners). *Kosten:* keine.
3. Stufe = Zahl der tragbaren Wörter, **höchstens 4**. *Kosten:* keine.
4. Volle Hand und ein weiteres Wort aufheben: das **älteste** wird an der Stelle abgelegt (wie heute). *Kosten:* keine.
5. Trägt er **mehr als ein Wort**, wirft der Zielstick keine Wörter mehr – er muss zum Turm gehen; dort erscheint die
   Auswahl der getragenen Wörter. Mit einem Wort bleibt alles wie heute. *Kosten:* neue Auswahl-UI.
6. **Schwellen:** Stufe 2 ab **50**, Stufe 3 ab **200**, Stufe 4 ab **500** Abschuss-Punkten im Lauf.
   *Grund:* Vorschlag übernommen; Stufe 2 kommt etwa in Welle 1–2, Stufe 4 erst nach einigen Wellen.
   *Kosten:* Werte in `Balance`, beim Handy-Test nachjustieren.
7. **Ablegen mit mehreren Wörtern:** dieselbe Auswahl wie am Turm – ein Tipp legt genau dieses Wort ab bzw. lagert es
   ein. *Grund:* eine Bedienregel für alles, was ein Wort aus der Hand gibt. *Kosten:* Auswahl einmal bauen, zweimal nutzen.
8. Die Stufe bleibt **rein im Spiel**; Server-Lauf, Abrechnung und Rekord kennen sie nicht. *Kosten:* keine;
   kein Vertrag, keine Migration.

## Akzeptanzkriterien

1. Stufe 2/3/4 ab 50/200/500 eigenen Abschuss-Punkten; Turm- und Burgabschüsse zählen nicht.
2. Stufe und Weg zur nächsten sind am Ritter sichtbar (Bücher-Leiste o. ä.); ein Aufstieg wird angezeigt (Banner/Klang).
3. Über dem Kopf schwebt je getragenem Wort ein Buch.
4. Volle Hand + Aufheben legt das älteste Wort an der Stelle ab.
5. Mit mehr als einem Wort wirft der Zielstick nichts; am fragenden Turm erscheint die Auswahl; ein Tipp gibt genau
   dieses Wort ab, die übrigen bleiben in der Hand. Falsch zugewiesen verhält sich wie heute.
6. Ablegen und Einlagern nutzen dieselbe Auswahl.
7. Mit genau einem Wort ist alles wie heute (Werfen, „geben“, „ablegen“) – Regression im Smoke.
8. Regeltests für Schwellen und Tragkraft (reine Klasse, nicht `LevelFeedback` laden); Level-Smoke: zwei Wörter tragen,
   am Turm eines auswählen, eines ablegen.

## Schätzung

- **Größe L**, nur Spiel: `hero.gd` (Liste statt eines Worts), neue reine Klasse für die Lauf-Stufe in `core/`, `level.gd`
  (Aufheben, Geben, Ablegen, Werfen), `controls.gd` (Auswahl), `overlay.gd` (Bücher, Stufe). Keine Migration, kein Vertrag.
- **Risiken:** (a) `hero.carried` wird an vielen Stellen gelesen (Overlay, Zielstick-Knauf, `aimed_tower`) – alle Leser
  finden (`grep carried`); (b) `_busy` und das Buchen des Worts nach der Server-Antwort müssen das *gewählte* Wort
  treffen, nicht das erste; (c) beim Laufende getragene Wörter zurück in den Pool (heute eines); (d) die Auswahl
  überdeckt den Zielstick – Knopf-Zonen aus B-1620 beachten.
- **Angriffsplan:** nach B-1620 und B-1621. 1. Lauf-Stufe als reine Klasse + Regeltests. 2. Ritter trägt eine Liste,
  Verhalten mit einem Wort unverändert (Smoke grün halten). 3. Aufheben mit voller Hand. 4. Auswahl am Turm und beim
  Ablegen. 5. Anzeige. 6. Export-Smoke, APK.
- **Testweg:** Regeltests, `smoke_level` (neue Szenarien), `smoke_export.sh`; Rollengang = Handy-/Emulator-Runde, in der
  Stufe 2 erreicht und zwei Wörter am Turm ausgewählt werden.

## Verlauf

- **2026-12-10** — angelegt; Entscheidungen 1–5 vom Vater im Chat.
- **2026-12-10** — `ausformuliert` → `gegrillt` → `geschaetzt`: Der Vater hat die Vorschläge zu den offenen Punkten
  übernommen (Entscheidungen 6–8); Sprint 203.
- **2026-12-10** — `in-arbeit` → `abgenommen` (Sprint 203). Commits `a8511d02` (Bau), `4d460be3` (Review-Fixes:
  Wahlknöpfe nennen ihr Wort, „Verbessern“ über den Zeilen, Ansage „Tragkraft n“, totes `hero.release()` entfernt).
  AK 1 → `test_a_run_starts_with_one_word_and_steps_up_at_fifty_two_hundred_and_five_hundred` (Probe Schwellen → rot);
  Smoke `_carry_two`: eigene Abschüsse heben auf 2, Turm-Abschuss zählt nicht (Probe → rot).
  AK 2 → `test_adding_kill_points_reports_each_new_step_once`, `test_the_progress_runs_from_the_last_step_to_the_next`
  (Proben rot); Smoke „mit Banner“. AK 3 → Smoke „zwei Bücher über dem Kopf“ (Probe → rot). AK 4 → Smoke „volle Hand –
  das älteste Wort liegt an der Stelle“. AK 5 → Smoke „wirft nichts“, „je Wort ein geben“, „gibt genau dieses Wort“
  (Probe `first()` statt Token → rot). AK 6 → Smoke Einlagern und Ablegen über die Wahl. AK 7 → bestehende Smoke-Fälle
  mit einem Wort (Werfen, geben, ablegen). Höchstens 4 → `test_he_never_carries_more_than_four_words` (Probe → rot).
  Regeltests 148/0 (`run_tests.gd`), `smoke_level` 0 Abweichungen und 0 Engine-Fehler, `smoke_screens` 0,
  `smoke_writing` 0, `tests/smoke_export.sh` grün (alle drei exit 0) auf `8e1bb81f`. Reviewer: **frischer
  Review-Agent über den Diff** (reine Spieländerung, kein `pugling-reviewer`); seine Funde sind in `4d460be3` behoben,
  Rest als B-1625–B-1628 bzw. in B-1624 notiert.
  **Rollengang** im Emulator: Lichtung und Flussfurt je `tragkraft 2 bei 50 Punkten` im Log, Leiste zeigt zwei Plätze.
  Ein Wort: Einzelknöpfe „„quay“ geben/ablegen“, Zielstick wirft (`assign 'quay' -> 'abgelegen…': falsch`). Zwei
  Wörter („intonation“, „in my view“ aus dem Lager) am Turm „Fuchs“: zwei Bücher über dem Kopf, je Wort eine Zeile
  „geben/ablegen“; Tipp „„intonation“ geben“ → `assign 'intonation' -> 'Fuchs': falsch, erwartet fox`, „−3 Schuss“
  wie bisher, „in my view“ bleibt in der Hand, danach wieder Einzelknöpfe. Schwellen 50/200/500 kippten das Spiel
  nicht (Stufe 2 in Welle 2, beide Läufe); 200/500 im Emulator nicht erreicht.
- **2026-12-12** (Nachtlauf d, Nachschau Retro Sprint 240) — die 4 Proben carry_strength in rote_probe.sh:104-107 gelesen; Leiste unter den Füßen (overlay.gd:141-155) überdeckt von Lagerwörtern = B-1626, vor der Abnahme gemeldet (kein Entgangen).
