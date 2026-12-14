---
tags: [typ/story, status/abgenommen, rolle/student]
aliases: [Turm-Zielwahl, Turmspiel-Grafik]
status: abgenommen
prio: P3
art: Wunsch
groesse: ""
wo: game
migration: nein
vertragsbruch: ""
quelle: "Nutzer im Dialog 2026-11-24; baut auf B-822"
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-953 · Vokabel-Türme: Kanone mit einstellbarer Zielwahl und echte Grafik für Figur und Türme

Die Türme der [Vokabel-Türme](B-822-vokabel-tuerme-natives-spiel.md) sollen eine sichtbare Kanone tragen,
die sich auf ihr Ziel dreht, und je Turm einstellbar sein, worauf sie zielt: das **erste**, **letzte**,
**nächste** oder **stärkste** Monster. Dazu eine laufende, animierte Spielfigur, die einsammelt, und
gezeichnete Türme statt der Platzhalter – in der Anmutung der bekannten Turm-Spiele, ohne deren Figuren,
Namen oder Optik zu übernehmen ([turm-spiel-plan.md](../turm-spiel-plan.md), Abschnitt „Grafik").

Heute zielt jeder Turm fest auf das Monster, das am weitesten gelaufen ist, und trifft ohne Flugzeit
([Level.cs:226](../../game/Scripts/Level.cs:226)); es gibt eine Monsterart mit zwei Leben
([Level.cs:27](../../game/Scripts/Level.cs:27)), „stärkstes" hat also noch keinen Inhalt. Gezeichnet wird
alles im Code einer Datei. Das ist eine reine App-Geschichte ohne Backend-Anteil.

## Ist-Stand am Code (2026-12-14, die Zeilenverweise oben sind veraltet: `game/Scripts/Level.cs` gibt es seit dem GDScript-Port nicht mehr)

- Die **Kanone dreht sich schon zum Ziel** (`combat/tower_weapon.gd`, `Towers.shoot`: `weapon.aim/turn/fire`), die Spielfigur ist ein animierter Ritter (`heroes/knight_look.tscn`), die Türme sind Modelle aus dem Paket mit Rang-Wechsel. Übrig ist die **Zielwahl**.
- Es gibt inzwischen mehrere Gegnerarten (Läufer, Schildträger, Heiler, Krieger, Boss): „stärkster“ hat Inhalt.

## Entscheidungen

Entscheidet wie der Vater (Autonomer Modus), nach Empfehlung des Agenten:

1. **Vier Modi je Turm: Erster (Standard, wie bisher), Letzter, Nächster, Stärkster.** *Kosten:* ein weiterer Knopf am Turm.
2. **Umgestellt wird kostenlos am Turm im Stehen** („Ziel: Erster“ → Druck → nächster Modus, zyklisch), nicht mit Münzen. Begründung: es ist eine Entscheidung, keine Fähigkeit; Münzen (B-1042) bleiben für Ausbauten. *Kosten:* keine.
3. **„Stärkster“ = die meisten Lebenspunkte unter den Skeletten in Reichweite**; Gleichstand geht an den, der am weitesten gelaufen ist (so bleibt jeder Modus entscheidungsfähig). *Kosten:* gegen Heiler lohnt Stärkster nicht – dafür gibt es später „Heiler-Jäger“ (B-1042 Entscheidung 6).
4. **Die Burg bleibt bei „Erster“, ohne Knopf.** *Kosten:* keine.
5. **Die Grafik-Wünsche (animierte Figur, gezeichnete Türme) sind kein Teil dieser Story:** der Stand ist erreicht; was an Optik fehlt, steht in B-1050/B-1035. *Kosten:* keine.

## Akzeptanzkriterien (final)

1. Am Turm steht „Ziel: <Modus>“; ein Druck schaltet zyklisch weiter; jeder Turm hat seinen eigenen Modus.
2. Jeder Modus wählt unter den Skeletten in Reichweite, was seine Regel sagt, und der Turm schießt wirklich darauf.

## Schätzung

S, `wo: game`, keine Migration.

## Verlauf

- 2026-11-24 · `idee` angelegt aus dem Dialog, zusammen mit B-952.
- **2026-12-14** (Nachtlauf 2/A) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Auftrag der Eltern-Sitzung, Dialog des Nutzers 2026-12-14). Am Code nachgeprüft (Text war veraltet), `idee` → `gegrillt` → `geschaetzt` (S) → `in-arbeit` → `abgenommen`.
  - Gebaut: `core/target_mode.gd` (reine Regel), `Enemies.pick`, `Tower.mode`, Knopf `Controls.show_mode`, `Level.cycle_mode`.
  - AK 1 → Smoke `_aim_modes` (Knopf „Ziel: Erster“, Druck → „Letzter“; Mutant `tower.mode = next` → `pass`: rot „Erster“ statt „Letzter“). AK 2 → 7 Regeltests (`test_target_mode.gd`, 6 Proben in `rote_probe.sh`, alle am benannten Fall rot) und Smoke: jeder Modus gegen eine unabhängige Suche über dieselben 5 Skelette; der Turm schießt im Modus Stärkster 26 Schüsse mit dem Boss-Skelett (40 LP) als Ziel, 26 von 26 (Basis). Mutant „`shoot` ignoriert den Modus“: **25 von 26, rot** – schwach (nur ein Schuss weicht ab, weil der Vorderste meist auch in Reichweite zuerst fällt); Mutant in `Enemies.pick` nicht kompilierbar (Warnung als Fehler), deshalb nicht gemessen.
  - Nicht geprüft: Lage des Knopfes am Handy (links, unter der Kaufliste).
