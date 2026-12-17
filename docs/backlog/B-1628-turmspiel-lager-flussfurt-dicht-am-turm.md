---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student]
aliases: []
status: abgenommen
prio: P3
art: Frage
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: Sprint 203, Emulator-Rollengang bzw. Review am 2026-12-10 (docs/pm-sitzung-2026-12-10-turmspiel.md)
unverifiziert: false
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1628 · Turmspiel: Auf der Flussfurt steht das Lager dicht am Turm „Fuchs“

Nach der Regel aus B-1621 steht das Lager auf dem freien Platz, der der Kartenmitte am nächsten liegt. Auf der
Flussfurt ist das (16, 20,5), 9,7 von der Mitte, links vom Fluss und direkt neben einem Turm: im Emulator überlappen
Lagerkreis und Turmkreis, der Ritter steht oft an beiden zugleich. Die Regel ist erfüllt, aber „in der Mitte“ wirkt
es dort nicht. **Frage an den Vater:** So lassen, einen Abstand zu Türmen verlangen oder den Platz von Hand setzen?

## Ist-Stand am Code

- `game/world/store_place.gd:12` (vorher): `TOWER_CLEARANCE = 2.0` über dem Lagerradius – Lagerkreis und Turmplatz berühren sich nicht,
  aber die Reichweite des Helden am Turm (`Balance.TOWER_REACH` 3,6, `game/data/balance.gd:16`) schneidet den Lagerkreis (2,5).
- Flussfurt: Lager (16; 20,5), Turm (20; 23): Abstand 4,7 < 2,5 + 3,6 = 6,1 – der Ritter steht am Zelt **und** in Reichweite des Turms.
  Die drei anderen Karten halten 6,1 schon (nach der Änderung findet die Regel dort dieselben Plätze, gemessen: 169 → 170 Tests, nur Flussfurt rot).

## Entscheidungen

1. **Abstand zu Türmen verlangen** (nicht „so lassen“, nicht „von Hand setzen“): `TOWER_CLEARANCE := Balance.TOWER_REACH`, also kann
   der Ritter nie am Zelt stehen und zugleich einem Turm geben. Begründung: die Regel „freier Platz nächst der Mitte“ (B-1621, Entscheidung 1 des Vaters)
   bleibt eine Regel – nur ihre Freiheits-Bedingung wird ehrlicher; von Hand setzen würde den Rechtstest `test_every_map_has_its_store_on_the_free_spot…` aushöhlen.
   *Kosten:* das Lager der Flussfurt wandert von (16; 20,5) nach (14; 20,5), also 2 weiter von der Kartenmitte (Abstand 9,7 → 11,2 lt. Regel); der Weg zum Lager wird für den Sohn minimal länger.

## Akzeptanzkriterien (final)

1. Auf keiner Karte liegt ein Turmplatz in Reichweite des Lagerkreises (`test_no_store_lies_within_a_towers_reach`).
2. Das Lager ist weiter der freie Platz nächst der Mitte unter der neuen Bedingung (`test_every_map_has_its_store_on_the_free_spot_nearest_to_its_middle`).

## Schätzung

XS, `wo: game`, keine Migration, kein Vertragsbruch (die Karten sind `.tres` im Spiel, nicht der Server).

## Verlauf

- **2026-12-10** — angelegt aus Sprint 203; bewusst nicht im Sprint, weil das Sprint-Ziel ohne sie erreicht ist.
- **2026-12-14** (Nachtlauf A) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Auftrag aus der Eltern-Sitzung `local_152e7a32…`, im Dialog des Nutzers am 2026-12-14 erteilt; Spur A Turmspiel). `idee → in-arbeit` in einem Zug (XS).
- **2026-12-14** — Rote Proben (Regeltests 170, Basis 0 rot): altes Lager (16; 20,5) zurück → 2 rot (`…within_a_towers_reach`: erwartet ≥ 6,1, gemessen 4,7 an Turm (20; 23); Regel findet (14; 20,5)); Abstand zurück auf 2,0 → 1 rot (Regel findet (16; 20,5), Karte sagt (14; 20,5)).
- **2026-12-14** — Rollengang: Level-Smoke (`_check_store`: Lager im Gelände, Plätze erreichbar, Ritter kommt von allen Seiten hinein) – siehe Sprintlauf im Protokoll. Handy nicht benutzt; wie es am Gerät aussieht, bleibt Beobachtung der nächsten Handy-Runde.
- **2026-12-14** — Review: frischer Review-Agent über den Spiel-Diff `b63b7a1d..HEAD` (**beschriftet: kein Spezial-Agent für `game/`**). Befunde 🟡 und ihre Behebung: (1) `smoke_export.sh`: `wait` ohne Kill nach Zeitablauf → Kill vor dem `wait`; (2) „Neuer Rekord!“ wäre hinter einem laufenden Banner nie erschienen → `announce(…, urgent)` leert die Warteschlange und ersetzt das laufende Banner (Smoke-Prüfung ergänzt; die rote Probe des Mutanten fiel nur über „Engine meldet Fehler (8)“, nicht über die Zielprüfung – schwacher Beleg, benannt); (3) Smoke-Prüfungen `_banners.has(…)` direkt nach dem Ereignis → `_banner_seen` wartet bis 9 s. Alle drei zählen (Fünfer-Zähler 6, siehe Protokoll). Regeltests 170/0 rot, Szenarien `_banner_queue`, `_carry_two`, `_upgrade_at_tower`, `_tower_ranks` mit `--fixed-fps 60` 0 Abweichungen; voller Smoke vor den Review-Fixes 0 Abweichungen (Projekt) und Export-Lauf `smoke_export.sh` grün.
- **2026-12-14** — Abnahme (Spur A): Rollengang = Level-Smoke/Export-Smoke headless, **kein Handy** (Grenze des Auftrags); `abgenommen` mit diesem benannten Ersatz. Commits: siehe Protokoll `docs/pm-sitzung-2026-12-14-a.md`.
