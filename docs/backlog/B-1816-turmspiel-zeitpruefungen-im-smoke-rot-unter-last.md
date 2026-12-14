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
quelle: Nachtlauf d 2026-12-13 (docs/pm-sitzung-2026-12-13-d.md), Rollengang Sprint 241
unverifiziert: false
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1816 · Turmspiel: Zeit-Prüfungen in `smoke_level` werden rot, wenn die Maschine belastet ist

Im Nachtlauf d (2026-12-12, 16:48–17:31) liefen neben den eigenen Smokes die Builds und Tests paralleler Läufe
(ein Dutzend `dotnet`-Prozesse, gestartet 17:10–17:20). `smoke_level` kam dabei auf 3, 1, 0, 11 (Mutant ohne
Schilder-Suche) und 3 Abweichungen; jedes Mal andere Prüfungen, alle mit Zeitfenster oder Bild-Abtastung:

- „Katapult: Feuerbälle mit Feuer, Rauch und Rückstoß" – der Rückstoß wird je Bild abgetastet; in einem Lauf war die
  Welle schon geräumt, bevor das Katapult schoss.
- „Waffen: die Kanone springt beim Schuss zurück" (Rückstoß 0.00), „Steinturm: flacher Bogen", „Armbrust: …" (3 Fälle),
  „Held Stufe 5 lädt in 1,6 s" (1.81 s).
- „Wellen: während der Pause von 5 s kommt niemand" – allein aus dem Export-Paket 2 von 2 rot, allein aus dem
  Projekt 1 von 2 rot (dort zusätzlich „Banner Welle 1 geschafft").

Ohne die Last (HEAD `4545412d`, 17:09) lief `smoke_level` mit 0 Abweichungen. Die Lehre „kein Godot-Smoke neben
einem Build" (pm-loop Step 5) gilt; in einem Nachtlauf mit parallelen Spuren lässt sie sich nicht einhalten.

## Mögliche Richtung (zu grillen)

Zeitprüfungen nach Spielzeit statt Bildern messen (Ereignis-Zähler statt Abtastung, vgl. B-602), oder die
Smokes mit fester Bildzeit (`--fixed-fps`) fahren – letzteres ändert, was „Spielzeit" im Smoke heißt.
## Ist-Stand am Code

- `game/tests/smoke_level.gd:_ready` setzt `Engine.time_scale = 5.0`; ohne feste Bildzeit ist `delta` die echte Zeit seit dem letzten Bild ×5.
  Auf einer belasteten Maschine dehnt ein langsames Bild die Spielzeit **eines** Schritts; Prüfungen, die einen kurzen Augenblick je Bild abtasten
  (Rückstoß, Nachladen), verpassen ihn.

## Entscheidungen

1. **`smoke_level` läuft mit `--fixed-fps 60`** (`smoke_screens` und `smoke_writing` nicht: `smoke_screens` wartet auf echte Bilder und wurde mit der Flagge rot, „ein zweites Zurück schließt die Rückfrage wie Nein“, gemessen 1 Abweichung; ohne Flagge 0). Begründung: damit hat jedes Bild dieselbe Spielzeit, egal wie lange es echt dauert – das Abtasten
   wird von der Last unabhängig; Ereignis-Zähler statt Abtastung (Richtung aus B-602) hätten jede Prüfung einzeln umbauen müssen (>20 Stellen).
   *Kosten:* „Spielzeit“ heißt im Smoke jetzt „Bilder × 5/60 s“; auf einer Maschine, die sehr viel schneller ist als 60 Bilder/s, läuft der Smoke nicht
   langsamer, nur auf einer sehr langsamen länger. Ein Fehler, der nur bei **langem** Bildabstand auftritt (der echte Handy-Ruckler), wird vom Smoke damit
   nicht mehr gefunden – dafür sind die Regeltests und die Handy-Runde da.
2. Die Aufrufe stehen dort, wo sie jemand abtippt oder ein Skript sie kennt: Kopf von `smoke_level.gd`, `smoke_export.sh` (nur `smoke_level` gegen das Paket), `docs/turm-spiel-plan.md`.

## Akzeptanzkriterien (final)

1. `smoke_level` unter einer Last, die ihn ohne die Änderung rot macht, ist grün (Zahlen im Verlauf).
2. Ohne Last bleibt er grün.

## Schätzung

XS, `wo: game`, keine Migration.

## Verlauf


- **2026-12-14** (Nachtlauf A) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Auftrag aus der Eltern-Sitzung `local_152e7a32…`, im Dialog des Nutzers am 2026-12-14 erteilt; Spur A Turmspiel). Entscheidungen 1–2; `idee → in-arbeit` in einem Zug (XS).
- **2026-12-14** — Rote Probe mit **erzwungener, wiederholbarer Last**: Godot und drei Rechenprozesse auf denselben einen Kern gebunden (`ProcessorAffinity`, andere Spuren bleiben unbehelligt). Ohne `--fixed-fps`: **2 Abweichungen** („Waffen: die Kanone springt beim Schuss zurück“ Rückstoß 0.00; „Held Stufe 5 lädt in 1,6 s“ gemessen 1.86 s – dieselben beiden, die die Story nannte). Mit `--fixed-fps 60` unter derselben Last: **0 Abweichungen** (erwartet 0). Ein einzelner Lauf je Seite; die beiden Fälle der Story sind genau die, die rot wurden.
- **2026-12-14** — Ohne Last: voller Smoke grün mit den Änderungen aus B-1812/B-1628 (Lauf ohne `--fixed-fps`, 0 Abweichungen); mit `--fixed-fps` siehe Export-Lauf `smoke_export.sh` im Protokoll.
- **2026-12-14** — Eigener Fund beim ersten Export-Lauf (vor dem Commit): mit der Flagge für **alle drei** Smokes wurde `smoke_screens` rot (2 Abweichungen am Paket, 1 im Projektlauf „zweites Zurück“; ohne Flagge 0). Behoben: Flagge nur für `smoke_level` (`smoke_export.sh`). Zählt auf den Fünfer-Zähler (Selbst-Fund, Behebung ändert Code).
- **2026-12-14** — Review: frischer Review-Agent über den Spiel-Diff `b63b7a1d..HEAD` (**beschriftet: kein Spezial-Agent für `game/`**). Befunde 🟡 und ihre Behebung: (1) `smoke_export.sh`: `wait` ohne Kill nach Zeitablauf → Kill vor dem `wait`; (2) „Neuer Rekord!“ wäre hinter einem laufenden Banner nie erschienen → `announce(…, urgent)` leert die Warteschlange und ersetzt das laufende Banner (Smoke-Prüfung ergänzt; die rote Probe des Mutanten fiel nur über „Engine meldet Fehler (8)“, nicht über die Zielprüfung – schwacher Beleg, benannt); (3) Smoke-Prüfungen `_banners.has(…)` direkt nach dem Ereignis → `_banner_seen` wartet bis 9 s. Alle drei zählen (Fünfer-Zähler 6, siehe Protokoll). Regeltests 170/0 rot, Szenarien `_banner_queue`, `_carry_two`, `_upgrade_at_tower`, `_tower_ranks` mit `--fixed-fps 60` 0 Abweichungen; voller Smoke vor den Review-Fixes 0 Abweichungen (Projekt) und Export-Lauf `smoke_export.sh` grün.
- **2026-12-14** — Abnahme (Spur A): Rollengang = Level-Smoke/Export-Smoke headless, **kein Handy** (Grenze des Auftrags); `abgenommen` mit diesem benannten Ersatz. Commits: siehe Protokoll `docs/pm-sitzung-2026-12-14-a.md`.
