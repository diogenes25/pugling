---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student]
aliases: []
status: abgenommen
prio: P3
art: Defekt
groesse: XS
wo: game
migration: nein
vertragsbruch: nein
quelle: Nachtlauf d 2026-12-13 (docs/pm-sitzung-2026-12-13-d.md), GDScript-Review Sprint 241
unverifiziert: false
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1815 · Turmspiel: Schilder-Layout – Rechenlast im Gedränge und was der Smoke nicht sieht

Bewusst aus Sprint 241 (B-1811) herausgelassen: das Sprint-Ziel (kein Schild auf einem anderen, auf HUD, Knopf oder
Held) hält ohne diese Punkte; sie stammen aus dem GDScript-Review.

1. **Rechenlast.** `LabelLayout.place` prüft ein Schild ohne freien Platz an allen 200 Kandidaten (50 Schritte × 4
   Richtungen) gegen jede belegte Fläche – jedes Bild. Bei ~30 Flächen und 5–10 festsitzenden Schildern sind das
   30 000–60 000 `grow`/`intersects` je Bild; am Handy womöglich spürbar. Ungemessen. Billige Abhilfe: `_on_screen`
   vor `_collides` prüfen, die Schleife abbrechen, sobald alle vier Richtungen den Bildschirm verlassen haben.
2. **Blinder Fleck des Smokes.** `_check_signs_apart` misst `plan().signs()`, nicht das Gezeichnete: unterschätzte
   `bounds` (Pfeilspitze des Randabzeichens 12 px, Stufenring 2 px) sieht er nicht. Die Breite des
   „▲ Verbessern"-Schilds und die leere Aufheben-Liste sind in Sprint 241 repariert, aber ebenfalls **ungemessen**.
3. **Ungeprüfte Regeln.** `REACH` (300 px) und `GAP` (3 px) hält kein Test; `LabelLayout.taken()` ist unbenutzt.

## Akzeptanzkriterien (Entwurf)

- Ein Bild mit 10 festsitzenden Schildern kostet am Handy messbar keine Bildrate (Zahl im Verlauf).
- Je ein Regeltest für „ein freier Platz weiter als 300 px wird nicht genommen" und „zwei Schilder halten `GAP`".

## Ist-Stand am Code

- `game/ui/label_layout.gd:48–58` (`place`): bis zu 200 Kandidaten je Schild gegen alle belegten Flächen; `REACH`/`GAP`
  (`:10`, `:13`) hielt kein Test; `taken()` hat keinen Aufrufer (`grep`: nur die Definition).

## Entscheidungen

1. **Punkt 1 (Rechenlast) wird gemessen und nur billig entschärft.** Gemessen headless (Desktop, unter Last paralleler
   Läufe): 8 festsitzende Schilder gegen 31 belegte Flächen, Bildschirm komplett belegt (der Schlimmstfall, den es im
   Spiel nicht gibt) – **5,0 ms je Bild** (3 Läufe: 5,02 / 4,66 / 4,93). Die Abhilfe „Bildschirmtest vor dem Flächentest
   + Abbruch, sobald alle vier Richtungen draußen sind" ist gebaut; sie spart im Schlimmstfall dieser Messung **nichts**
   (4,66–4,93 ms danach, Rauschen), weil das Gedränge in der Bildschirmmitte liegt, nicht am Rand. *Kosten:* keine
   weitere Optimierung – 5 ms Schlimmstfall am Desktop sind am Handy keine Bildrate-Gefahr, die ohne Handy-Messung
   belegbar wäre; das Handy-Maß bleibt eine Beobachtung der Handy-Runde (kein eigener Blocker).
2. **Punkt 2 (blinder Fleck) bleibt eine eigene Story** (B-2100): headless gibt es kein Gezeichnetes zu messen
   (die Schilder werden mit `_draw` gemalt), die Messung braucht Bildschirmfotos.
3. **Punkt 3:** `REACH` und `GAP` bekommen je Regeltests; `taken()` bleibt (kleine öffentliche Fläche der Klasse, ein Aufrufer
   in Tests wäre künstlich) – bewusst nicht entfernt.

## Akzeptanzkriterien (final)

1. Ein freier Platz weiter als 300 px wird nicht genommen; einer innerhalb schon. (`test_a_free_spot_beyond_reach_is_not_taken`, `…within_reach_is_taken`)
2. Zwei Schilder halten 3 px Abstand. (`test_a_moved_sign_keeps_the_gap_to_the_one_it_made_way_for`)
3. Schlimmstfall-Rechenlast mit Zahl im Verlauf (kein Handy-Maß, Lücke benannt).

## Verlauf

- **2026-12-14** (Nachtlauf A) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Auftrag der Eltern-Sitzung `local_152e7a32…`, im Dialog des Nutzers am 2026-12-14 erteilt; Spur A, `art: Defekt` ist ohnehin autonom grillbar, Freigabe 1).
- **2026-12-14** — Rote Proben (Regeltests 165, Basis 0 rot): `REACH` 1000 → 1 rot (`beyond_reach`: erwartet Rect2(400,100,…), gemessen Rect2(400,508,…)); `REACH` 100 → 2 rot (`within_reach`, dazu der Randabzeichen-Fall `caught_between…`); `GAP` 0 → 2 rot (`within_reach` y 352, `keeps_the_gap` y 258 → Abstand 2 statt ≥ 3). Der erste Wurf des Abstandstests las `GAP` selbst und blieb unter dem Mutanten grün (Test mit sich selbst verglichen); nun mit dem Literal 3.0.
- **2026-12-14** — Der Abbruch „alle Richtungen draußen" ist ohne eigene rote Probe: er ändert kein Ergebnis, nur die Zeit; die Messung oben zeigt keinen Gewinn. Ehrlich beschriftet als Absichts-Zeile, nicht als belegt.
- **2026-12-14** — Rollengang: `smoke_level` mit dem neuen Layout headless, 0 Abweichungen (Lauf 00:2x, ohne zusätzliche Last). Handy nicht benutzt (Grenze des Auftrags). Review: siehe Sprintabschluss im Protokoll.
- **2026-12-14** — Review: frischer Review-Agent über den Spiel-Diff `b63b7a1d..HEAD` (**beschriftet: kein Spezial-Agent für `game/`**). Befunde 🟡 und ihre Behebung: (1) `smoke_export.sh`: `wait` ohne Kill nach Zeitablauf → Kill vor dem `wait`; (2) „Neuer Rekord!“ wäre hinter einem laufenden Banner nie erschienen → `announce(…, urgent)` leert die Warteschlange und ersetzt das laufende Banner (Smoke-Prüfung ergänzt; die rote Probe des Mutanten fiel nur über „Engine meldet Fehler (8)“, nicht über die Zielprüfung – schwacher Beleg, benannt); (3) Smoke-Prüfungen `_banners.has(…)` direkt nach dem Ereignis → `_banner_seen` wartet bis 9 s. Alle drei zählen (Fünfer-Zähler 6, siehe Protokoll). Regeltests 170/0 rot, Szenarien `_banner_queue`, `_carry_two`, `_upgrade_at_tower`, `_tower_ranks` mit `--fixed-fps 60` 0 Abweichungen; voller Smoke vor den Review-Fixes 0 Abweichungen (Projekt) und Export-Lauf `smoke_export.sh` grün.
- **2026-12-14** — Abnahme (Spur A): Rollengang = Level-Smoke/Export-Smoke headless, **kein Handy** (Grenze des Auftrags); `abgenommen` mit diesem benannten Ersatz. Commits: siehe Protokoll `docs/pm-sitzung-2026-12-14-a.md`.
