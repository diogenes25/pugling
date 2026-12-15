---
tags: [typ/protokoll, bereich/pm]
---

# Nachtlauf r4 / Spur E 2026-12-15 – Turmspiel

Branch `claude/nl-1215-e-turm-8a3dc8`. Freigabe: Autonomer Modus (Nutzer, 2026-12-14), Runde 4 am 2026-12-15 freigegeben; Entscheidungen nach Empfehlung des Agenten.

## B-852 Pflicht-Anrechnung – gebaut, abgenommen bis auf Handy

Entscheidungen 4–8 stehen in der Story (löst die Vertagung vom 2026-12-14 ab). Gebaut:

- `PlanPosition.TowerLevelsPerTest` (0–5), `TowerGameRun.Assignments`/`Hits`; Migration `TowerLevelsPerTest` (nur angehängt, Defaults 0).
- Planer-Berührpunkt: ein `||` im Prüf-Zweig von `IsGoalMetInAsync`; Regel in `Services/Shared/TowerLevelCredit.cs`.
- Vater-Web: Feld „Level je Test“ im Positionsformular mit Vorabprüfung; Server verweigert Paarung mit `requireTypedTest` (400).
- Befund beim Bau: eine Position auf freier Anzeigestufe (Stufe 1) hat keinen Test-Zweig – dort zählt die Anrechnung nicht (gewollt, Anzeige-Tage messen die gespielte Runde). Die Tests laufen darum auf Stufe 3.

**Nicht gebaut:** Anzeige des Pflichtstands für das Kind → B-4701 (`idee`).

### Proben

- Mutant `run.Assignments++` entfernt: `EinBestandenesLevel…` rot (Fassung mit nicht gezähltem Lauf). Wiederhergestellt.
- `TowerLevelDutyTests` 7/7, `TowerGameTests` grün; Wächter/Migrations-/Vertragsauswahl 121 Tests grün nach einem Fix (`AnsichtAlsKindMigrationTests` legt die neue Spalte wie `SourceBoundBySupervisor` kurz an).
- Vitest gesamt 2186 grün (vor den drei neuen Fällen), neue 3 Fälle grün, `tsc -b` sauber.
- Godot headless (`run_tests.gd` nach `--import`): 222 Tests, 0 Fehler. Der Lauf braucht im frischen Worktree zuerst `--import` (sonst fehlt der Klassen-Cache).

### Zähler (vorhergesagt)

Keine neue Route → `FullRunTouchedActions` unverändert. `SchemaGuardTests`: drei neue Spalten (alle mit Default, keine JSON-Spalte); die Wächter liefen grün. Eine Migration, **an einer DB-Kopie nicht geprobt** (nur Migrationstests grün; Probe beim Merge).

## B-1740 Rollengang Sohn

Spec `e2e/b1740-arcade-lesefehler.spec.ts` (Plan-Abruf scheitert → übersetzter Kasten → „Nochmal versuchen“ lädt neu): grün auf eigenen Ports 55400/55401 (1/1). Eintritt per Klick, `goto` verliert die Anmeldung. Rote Probe nicht gefahren.

## Offen / nicht gebaut

- B-851 Handy-Abnahme (kein Gerät). Migrationsprobe an Kopie. Mutantenprobe für `Hits` und die Positionsspalte nicht einzeln gefahren (Tests binden beide: Hit-Quote-Fall).
- Retro-Vorschlag: der Vater-Web-Hinweis sollte nennen, dass freie Anzeigestufen die Anrechnung nicht kennen.

## Migrationsprobe (nachgeholt)

Frische Wegwerf-DB bis `HomeworkStoff` angelegt, je eine Zeile in `PlanPositions` (RequireTypedTest=1) und `TowerGameRuns` (Won=1, CoinsAwarded=3) eingefuegt, dann `TowerLevelsPerTest` angewendet: `integrity_check` ok, Zeilen unveraendert, neue Spalten 0. Keine echte DB beruehrt; die Probe-DB ist geloescht.

## Mutantenproben (nachgeholt)

- `if (correct) run.Hits++` entfernt: 4 von 7 Faellen in `TowerLevelDutyTests` rot. Wiederhergestellt.
- PATCH uebernimmt `TowerLevelsPerTest` nicht (Controller Zeile 566): `Einstellung_LaeuftHinUndZurueck_MitGrenzen` rot. Wiederhergestellt.

## Handy (B-851)

APK aus dem Branch gebaut (`game/build/pugling-tower.apk`, 35 MB, gitignored), Wegwerf-API auf :55400 laeuft. Das Aufspielen aufs Handy (`adb push` + `pm install`) wurde vom Berechtigungspruefer abgelehnt; die Freigabe kam nur als Nachricht der Koordinator-Sitzung. Abnahme B-851 und der Turm-Stories offen.

## Handy-Runde 2026-12-15 (B-851) - Befund

APK installiert (`pm install -r`, Success), `adb reverse tcp:5280 tcp:55400` gesetzt. Der Nutzer spielte einen Lauf
(`TURM … start Lauf 54 Karte Lichtung`, 9 Zuweisungen, 8 richtig, `ende GaveUp`, 141 s). **Die Wegwerf-API sah keine
einzige Anfrage** (Run-Id 54, Wegwerf-DB leer): die App behielt ihre gespeicherte Serveradresse und hat gegen den
Heimnetz-Server (echte Daten) gespielt, weil das Update mit `-r` die Einstellungsdatei erhaelt. Damit ist ein Lauf mit
Zuweisungen in der echten DB gelandet - das war nicht beabsichtigt, ist nicht rueckholbar von hier und gehoert dem
Vater gemeldet. B-851 bleibt `in-arbeit`; die Abnahme gegen die Wegwerf-API steht aus (vorher in der App die
Serveradresse auf :5280 stellen, "Emulator"-Knopf, oder `pm clear` - letzteres loescht auch die PIN).
Rueckmeldung: Ergebnisbildschirm optisch unpassend -> B-4702.
