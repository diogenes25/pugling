---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student]
aliases: [Lagerhaus, Wort-Lebensdauer]
status: abgenommen
prio: P2
art: Wunsch
groesse: M
wo: frontend
migration: nein
vertragsbruch: nein
quelle: Chat mit dem Vater, 2026-12-10 (Turmspiel-Wünsche)
grund: ""
ersetzt_durch: []
nachgeschaut: "2026-12-12"
wartet_auf: ""
---

# B-1621 · Turmspiel: Lagerhaus in der Kartenmitte, abgelegte Wörter kürzer

## User Story

Als Kind möchte ich bis zu vier Wörter in ein Lagerhaus in der Mitte legen, wo sie **nie verschwinden**, damit ich
mir Wörter für später aufheben kann. Überall sonst abgelegte Wörter sollen kürzer liegen bleiben als heute, aber
länger als fallen gelassene.

## Ist-Stand am Code

- Drei Lebensdauern (`game/data/balance.gd:86-91`): fallen gelassen 30 s, abgelegt 90 s, eingelagert 300 s.
- Ein Lager gibt es schon: `store_spot` je Karte nahe der Burg (`game/data/level_def.gd:27-28`; Werte in
  `burgberg/flussfurt/lichtung/schlucht.tres`), Radius 2,5, **8** Plätze (`balance.gd:93-96`), Plätze in zwei Spalten
  (`game/words/word_books.gd:50-53`). Das Zelt ist ein Hindernis in `MapInfo` (`game/world/map_info.gd:14`).
- Ablaufen prüft `WordBook.expired()` (`game/words/word_book.gd:35-46`).
- Eingelagerte Wörter zählen nicht gegen `MAX_LOOSE_WORDS` (`word_books.gd:39-42`).

## Entscheidungen des Vaters (2026-12-10)

1. Das Lagerhaus steht in der **Kartenmitte**, abseits der Skelett-Wege; der Platz an der Burg entfällt.
   *Kosten:* je Karte einen neuen `store_spot` suchen, Zelt-Hindernis und Wege prüfen.
2. **4 Plätze**, Wörter darin **verschwinden nie** (bis der Ritter sie herausholt). *Kosten:* Heute sind es 8 Plätze à
   300 s – das Kind kann weniger lagern, dafür sicher.
3. Abgelegte Wörter liegen **60 s** (heute 90 s), fallen gelassene bleiben bei 30 s. *Grund:* Vorschlag übernommen,
   die Mitte zwischen beiden. *Kosten:* keine.
4. Die Platzzahl wird ein **Wert, den der spätere Ausbau hochsetzt** ([B-1624](B-1624-turmspiel-lagerhaus-ausbauen.md)),
   nicht eine feste Konstante im Code verteilt. *Kosten:* `WordBooks` nimmt die Platzzahl beim Aufbau entgegen.
5. Eingelagerte Wörter zählen **weiter nicht** gegen `MAX_LOOSE_WORDS`. *Grund:* Sonst füllt ein volles Lager das Feld
   und die Träger würfen nur noch Funken. *Kosten:* keine, wie heute.
6. **Anordnung der Plätze:** im Kreis um das Zelt, gleichmäßig verteilt – trägt 4 wie 8 Plätze ohne neue Regel.
   *Kosten:* `slot_position` neu, Abstand so, dass die Wortschilder sich nicht überdecken.

## Akzeptanzkriterien

1. Auf jeder der vier Karten steht das Lagerhaus mittig, nicht auf einem Weg, und der Ritter kommt von allen Seiten hin
   (Gleiten aus B-1046 hält ihn nicht am Zelt fest).
2. Eingelagerte Wörter laufen nie ab und blinken nicht.
3. Ein volles Lagerhaus (4) nimmt nichts mehr; das Wort wird daneben abgelegt (wie heute).
4. Abgelegte Wörter laufen nach 60 s ab; fallen gelassene bleiben bei 30 s.
5. Die Anzeige am Lagerhaus zeigt „belegt/Plätze“.
6. Regeltest (`test_word_book.gd`): eingelagert läuft nie ab, abgelegt nach 60 s; Level-Smoke: einlagern, Zeit
   vorspulen, Wort ist noch da.

## Schätzung

- **Größe M**, nur Spiel (`balance.gd`, `word_book.gd`, `word_books.gd`, vier Karten-`.tres`, Anzeige im `overlay.gd`).
  Keine Migration, kein Vertrag – das Lager kennt der Server nicht.
- **Risiken:** (a) die Kartenmitte liegt auf einer Karte auf dem Weg – dann den nächsten freien Platz nehmen und im Verlauf
  begründen; (b) `test_balance.gd` misst ggf. mit Lagerzeiten – prüfen; (c) Export-Falle: Werte in `.tres` am exportierten
  Paket prüfen (`smoke_export.sh`).
- **Angriffsplan:** 1. Lebensdauern und Regeltest. 2. Platzzahl als Wert, Anordnung im Kreis. 3. `store_spot` je Karte,
  im Editor-Screenshot bzw. Smoke prüfen. 4. Anzeige. 5. Export-Smoke, APK.
- **Testweg:** Regeltests, `smoke_level` (Szenario einlagern), `smoke_export.sh`; Rollengang = Handy-/Emulator-Runde
  auf mindestens zwei Karten.

## Verlauf

- **2026-12-10** — angelegt; Entscheidungen 1, 2 und 4 vom Vater im Chat.
- **2026-12-10** — `ausformuliert` → `gegrillt` → `geschaetzt`: Der Vater hat die Vorschläge zu den offenen Punkten
  übernommen (Entscheidungen 3, 5, 6); Sprint 203.
- **2026-12-10** — `in-arbeit` → `abgenommen` (Sprint 203). Commits `df8df8c7` (Bau), `4d460be3` (Zelt unverdreht,
  Ring-/Wegtests), `b39481da` (Smoke-Laufprobe sucht Feld rechts und oben – lief je nach Last ins Zelt),
  `8e1bb81f` (AK 5: Schild über dem Zelt; vorher nur HUD-Zeile).
  AK 1 → `test_every_map_has_its_store_on_the_free_spot_nearest_to_its_middle`, `test_a_store_spot_on_or_beside_a_road_is_not_free`
  (Proben Lichtung/Schlucht verschoben, Wegabstand 0 → rot); Smoke `_check_store`: je Karte erreichbar aus ≥ 4 Richtungen
  (gemessen 7/7/7/8). Plätze: Lichtung (22,5|15,5), Flussfurt (16|20,5), Burgberg (26,5|20), Schlucht (24|20,5).
  AK 2 → `test_a_stored_word_never_expires_and_never_blinks` (Probe `INF`→300 → rot); Smoke: eingelagert, eine Stunde
  vorgespult, Wort da. AK 3 → `test_a_full_store_takes_nothing_more_and_a_freed_place_takes_again` (2 Proben rot);
  Smoke „volles Lager – daneben abgelegt“. AK 4 → `test_a_laid_word_lasts_sixty_seconds`, `test_a_dropped_word_lasts_thirty_seconds`
  (Probe 90 → rot). AK 5 → Smoke „Schild über dem Zelt“ (Probe Schild in HUD-Ecke → rot genau dort).
  Entscheidung 4/6 → `test_a_run_starts_with_four_store_places`, `test_the_places_stand_evenly_on_a_ring…` (Proben rot).
  Regeltests 148/0 (`run_tests.gd`), `smoke_level` 0 Abweichungen und 0 Engine-Fehler, `smoke_screens` 0,
  `smoke_writing` 0, `tests/smoke_export.sh` grün (alle drei exit 0) auf `8e1bb81f`. Reviewer: **frischer
  Review-Agent über den Diff** (reine Spieländerung, kein `pugling-reviewer`); seine Funde sind in `4d460be3` behoben,
  Rest als B-1625–B-1628 bzw. in B-1624 notiert.
  **Rollengang** im Emulator: Lichtung – „quay“ aufgehoben, im Zelt „„quay“ einlagern“, Log `eingelagert 'quay'`,
  „Lager 1/4“; später wieder herausgeholt. Flussfurt – Zelt am linken Ufer erreicht, „in my view“ eingelagert, über die Aufheben-Liste wieder
  herausgenommen. Schild „Lager 0/4“ über dem Zelt auf `8e1bb81f` gesehen. Befunde:
  [B-1626](B-1626-turmspiel-lagerschild-auf-tragkraft-leiste.md) (Wortschild auf der Tragkraft-Leiste),
  [B-1628](B-1628-turmspiel-lager-flussfurt-dicht-am-turm.md) (Flussfurt: Lager dicht am Turm, Frage).
- **2026-12-12** (Nachtlauf d, Nachschau Retro Sprint 240) — AK 5 (Schild über dem Zelt) gegen smoke_level.gd:735-739 gelesen und im Lauf 16:16 grün gesehen (0 Abweichungen, 0 Engine-Fehler); B-1626 war vor der Abnahme gefunden (kein Entgangen).
