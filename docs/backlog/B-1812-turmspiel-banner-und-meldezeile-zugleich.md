---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student]
aliases: []
status: abgenommen
prio: P3
art: Frage
groesse: S
wo: game
migration: nein
vertragsbruch: nein
quelle: B-1047 (geteilt im Nachtlauf d 2026-12-13, docs/pm-sitzung-2026-12-13-d.md)
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1812 · Turmspiel: Banner und Meldezeile stehen zugleich

Teil 2 von [B-1047](B-1047-turmspiel-schilder-ueberdecken-sich.md) (dessen Punkt 5).

## User Story

Als **Sohn** möchte ich eine Meldung nach der anderen lesen, damit mir „Turm steigt auf Stufe 2!“ nicht unter
„Welle 2 geschafft!“ entgeht.

## Ist-Stand am Code (main `515597ff`)

- `game/ui/controls.gd:222–231` (`say`): Meldezeile bei 16 % der Höhe, 2,6 s sichtbar, dann 0,5 s Ausblenden.
- `controls.gd:236–248` (`announce`): großes Banner bei 30 % der Höhe, ersetzt ein laufendes Banner sofort.
- Aufrufer: `level/feedback.gd` – `say` bei jeder Antwort (`:93–105`), Turm-Aufstieg (`:100`, `:119`), Rang
  (`:135`), Tragkraft (`:142`); `announce` bei Welle (`:146`, `:165`, `:167`), Rang (`:134`), Tragkraft (`:140`),
  Rekord (`:174`). Rang und Tragkraft rufen **beide** – dieselbe Nachricht steht zweimal da.
- Räumlich überlappen Banner und Meldezeile nicht (16 % vs. 30 %); das Problem ist, dass zwei Meldungen
  gleichzeitig um den Blick konkurrieren.

## Die echte Lücke

Es gibt keine Regel, welche Meldung wartet. „Nacheinander“ heißt: eine von beiden kommt später – und die Meldezeile
trägt die unmittelbare Antwort auf das Zuordnen („Richtig!“/„Falsch – …“), die man nicht verzögern will.

## Offene Punkte (Frage an den Vater – im Nachtlauf nicht entscheidbar, Freigabe 1)

1. Wartet ein zweites **Banner**, bis das erste ausgeblendet ist (Warteschlange), oder ersetzt es es wie heute?
2. Was hat Vorrang, wenn Banner und **Meldezeile** zugleich kommen: wartet die Meldezeile (Antwort kommt bis zu
   2,8 s später), wartet das Banner, oder bleibt beides und nur die Doppelung bei Rang/Tragkraft fällt weg?
3. Darf das Banner kleiner werden oder höher rücken, damit es Turmschild und Held nicht verdeckt?

## Entscheidungen

Entscheidet wie der Vater (Auftrag des Nutzers, Autonomer Modus), nach Empfehlung des Agenten, zum Umstoßen:

1. **Banner warten aufeinander (Warteschlange), sie ersetzen sich nicht mehr.** Begründung: ein Banner wie „Tragkraft 2!“ ist
   ein Lob für etwas, das der Sohn getan hat; es unter „Welle 1 geschafft!“ wegzuwischen nimmt ihm genau das.
   *Kosten:* höchstens drei warten (das vierte verdrängt das älteste wartende) – sonst kämen Banner Sekunden nach dem
   Ereignis; ein Banner kann sich um bis zu ~2,8 s je vorherigem Banner verspäten.
2. **Die Meldezeile wartet nie.** Sie trägt die unmittelbare Antwort („Richtig!“/„Falsch – …“); Banner (30 % der Höhe) und
   Zeile (16 %) überdecken sich räumlich nicht, beides bleibt gleichzeitig. *Kosten:* zwei Texte konkurrieren um den Blick,
   wie bisher – hier nicht gelöst.
3. **Doppelung fällt weg:** Rang und Tragkraft erscheinen nur als Banner (Überschrift + Note tragen denselben Inhalt wie vorher
   die Zeile). *Kosten:* beim Rang-Aufstieg durch eine richtige Zuordnung fehlt die Zeile „Richtig! …“; das Banner
   („Steinturm!“ + Neuigkeit) ist die Rückmeldung. Der Turm-Aufstieg per Stufe („Turm steigt auf Stufe N!“) bleibt als Zeile (kein Banner).
4. **Größe und Lage des Banners bleiben** (Frage 3): Turmschild und Held weichen seit B-1811 selbst aus (`LabelLayout`).

## Akzeptanzkriterien (final)

1. Kommen drei Banner zugleich, zeigt sich zuerst das erste, dann nacheinander die anderen; keines geht ungelesen verloren (bis zu drei wartend).
2. Rang und Tragkraft erscheinen nicht zugleich als Banner und als Meldezeile mit demselben Inhalt.

## Schätzung

S, `wo: game`, keine Migration, kein Vertragsbruch. Plan: reine Klasse `BannerQueue` (Regeltests) → `Controls.announce` reiht ein,
`_banner_faded` zeigt das nächste → Doppelmeldungen in `level/feedback.gd` streichen → Smoke-Szenario `_banner_queue`.
Bestandstests, die die Änderung kippen kann, vorab benannt: `smoke_level.gd` (Tragkraft-Check, `_banners.has("Tragkraft 2!")`; ergänzt um die Negativprobe).

## Verlauf

- **2026-12-12** (Nachtlauf d) — angelegt durch Teilung von B-1047 und am Code ausformuliert; angehalten: `Frage`,
  die Vorrang-Regel ist eine Produktentscheidung (Freigabe 1).
- **2026-12-14** (Nachtlauf A) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Auftrag aus der Eltern-Sitzung `local_152e7a32…`, im Dialog des Nutzers am 2026-12-14 erteilt; Spur A Turmspiel). Entscheidungen 1–4 oben; `ausformuliert → gegrillt → geschaetzt → in-arbeit` in einem Zug (S, Entscheidungen tragen den Bau vollständig).
- **2026-12-14** — Bau: `ui/banner_queue.gd` (neu), `ui/controls.gd` (`announce`, `_banner_faded`), `level/feedback.gd` (zwei `say` gestrichen), `tests/test_banner_queue.gd` (4 Regeltests), `tests/smoke_level.gd` (Szenario `_banner_queue`, Negativprobe Tragkraft).
- **2026-12-14** — Rote Proben (Regeltests 169, Basis 0 rot): Kappe 3 → 9: 1 rot (`fourth_waiting…`: erwartet 3, gemessen 5); LIFO statt FIFO: 1 rot (`come_out_in_the_order…`: erwartet „Welle 2 geschafft!“, gemessen „Tragkraft 2!“); Smoke `_banner_queue` ohne Warteschlange (`if false:`): 2 rot (zuerst sichtbar „QA drei“ statt „QA eins“; Reihenfolge nur „QA drei“); Tragkraft-Doppelzeile wieder eingebaut: Smoke `_carry_two` 1 rot (erst nach `_note_feedback()` vor dem Check, vorher war die Probe leer: der Test las `_messages` ohne sie zu füllen, 0 rot gemessen).
- **2026-12-14** — Rang-Doppelung (`say(rank.news)`) ist **ohne eigene rote Probe**: Banner-Note und Zeile tragen denselben Text, der Smoke (`UiDriver.texts`) kann sie nicht unterscheiden. Nur durch Lesen des Codes belegt, als solches beschriftet.
- **2026-12-14** — Review: frischer Review-Agent über den Spiel-Diff `b63b7a1d..HEAD` (**beschriftet: kein Spezial-Agent für `game/`**). Befunde 🟡 und ihre Behebung: (1) `smoke_export.sh`: `wait` ohne Kill nach Zeitablauf → Kill vor dem `wait`; (2) „Neuer Rekord!“ wäre hinter einem laufenden Banner nie erschienen → `announce(…, urgent)` leert die Warteschlange und ersetzt das laufende Banner (Smoke-Prüfung ergänzt; die rote Probe des Mutanten fiel nur über „Engine meldet Fehler (8)“, nicht über die Zielprüfung – schwacher Beleg, benannt); (3) Smoke-Prüfungen `_banners.has(…)` direkt nach dem Ereignis → `_banner_seen` wartet bis 9 s. Alle drei zählen (Fünfer-Zähler 6, siehe Protokoll). Regeltests 170/0 rot, Szenarien `_banner_queue`, `_carry_two`, `_upgrade_at_tower`, `_tower_ranks` mit `--fixed-fps 60` 0 Abweichungen; voller Smoke vor den Review-Fixes 0 Abweichungen (Projekt) und Export-Lauf `smoke_export.sh` grün.
- **2026-12-14** — Abnahme (Spur A): Rollengang = Level-Smoke/Export-Smoke headless, **kein Handy** (Grenze des Auftrags); `abgenommen` mit diesem benannten Ersatz. Commits: siehe Protokoll `docs/pm-sitzung-2026-12-14-a.md`.
- **2026-12-14** (Nachtlauf 2/A, Härtung der schwachen Belege) — Freigabe-Rahmen wie oben. Neu: `LevelControls.line()`/`banner_note()` trennen die Rückmeldezeile von der Banner-Note (der Smoke las beide über `UiDriver.texts` als eine Menge); Smoke sammelt die Zeile getrennt (`_lines`).
  - **Rang-Doppelung** (vorher ohne rote Probe): `_upgrade_at_tower` prüft jetzt `banner_note() == "Der Turm feuert jetzt Kanonenkugeln!"` **und** `not _lines.has(…)`. Mutant `say(rank.news, …)` in `_rank_up`: erwartet grün, gemessen 1 rot („Verbessern: die zweite Runde macht Stufe 3 …“); Basis 0 rot. Dasselbe für die Tragkraft: Mutant `say("Du kannst jetzt 2 Wörter tragen.")`: 1 rot (`_carry_two`).
  - **„Neuer Rekord!“ trotz laufendem Banner** (vorher nur über „Engine meldet Fehler“ rot): eigenes Szenario `_record_banner` (ein Banner „QA läuft“ liegt, Lauf endet mit Rekord): Mutant `announce(…, false)` in `_on_level_ended`: erwartet grün, gemessen 1 rot (gezeigt nur „QA läuft“), Basis 0 rot, gezeigt „QA läuft, Neuer Rekord!“.
  - **dringendes Banner**: `_banner_queue` erweitert (altes Banner läuft schon 2,5 von 2,75 s, dann dringend, dann „QA nachher“ nach 2,0 s). Mutant ohne `_banner_tween.kill()`: **2 rot** („danach wartet“: gezeigt „QA nachher“ statt „QA dringend“, und „QA dringend“ fehlt in den gezeigten); Mutant ohne `_banner_queue = BannerQueue.new()`: 1 rot („QA wartet“ erschien). **Ehrlicher Zwischenstand:** die erste Fassung (altes Banner 2,0 s alt, Prüfung nach 1,5 s) ließ den `kill()`-Mutanten *überleben* (0 rot) – die Lücke zwischen altem und neuem Ende war zu kurz; erst 2,5 s/2,0 s fassen ihn.
