---
tags: [typ/protokoll, bereich/pm, bereich/ki-agent]
---

# Nachtlauf 2026-12-16b, Spur d (Creator / KI-Agent)

Freigabe des Nutzers (Autonomer Modus) 2026-12-16, Entscheidung nach Empfehlung des Agenten. Eigene Stories: B-1433, B-1220, B-1312.
Grenzen: kein Push, keine Echtdaten, Port-Bereich 5440–5449.

## Entscheidungen

1. **B-1433: Skript prüfen, nicht umbauen.** Das Skript aus dem Lauf vom 2026-12-14 war nie gelaufen; ein Probelauf gegen eine Wegwerf-API
   ist billiger als ein Umbau auf Verdacht. Kosten: Die Probe deckt nur den Weg ohne Modell ab (Seed-Kind ohne Auswertung und ohne Buch).
2. **B-1220: nur das Werkzeug reparieren, die Daten nicht anfassen.** Die Grammatik-Spalten liegen in `raw/` des Haupt-Checkouts
   (gitignored, Copyright) und gehören der Opus-Lesearbeit mit Stichprobe des Vaters. Kosten: Der Bestand bleibt unvollständig.
3. **B-1312: nichts tun.** Probe und Runbook stehen; eine zweite Probe an einer Kopie der echten DB verbietet der Auftrag.

## Verlauf

- B-1433: Wegwerf-API `:5440`, `nachtlauf-agent.ps1 -Children 1 -DryRun` → `summary` Exit 3, `create --mode weakness` Exit 2 (Seed-Kind kennt
  kein Profil zu seinem Buch), zwei Logzeilen, Skript-Exit 1. Das Verhalten stimmt mit der Story überein.
- B-1220: `laden.py --pruefen` an vier Büchern: alle TSVs ohne Grammatik-Spalten; Absturz an Access 5 (cp1252-Konsole, Makron) gefunden und
  behoben, rote Probe 1 von 27 rot → 27 grün. Der Absturz zählt als Selbst-Fund mit Code-Änderung: **Zähler 1**.
- B-1312: unverändert.

## Nachgeschaut

- Behauptung „alle vier Bücher ohne Grammatik-Spalten“ gegen die TSV-Kopfzeile (`head -1`: sechs Spalten) und die Hinweiszeile je Datei gelesen.
- Die 409-/Route-Frage entfällt: weder neue Route noch neue Spalte noch Migration.

## Abnahme

Kein Reviewer-Agent gelaufen (C#-Reviewer ohne C#-Änderung gegenstandslos): **Selbst-Check**. Keine der drei Stories wird `abgenommen`;
alle bleiben bei `wartet_auf` den Vater. Betroffene Bestandstests: nur `test_laden.py` (27 grün). Migrationen: keine.

## Offen

- B-1433: Aufgabe einrichten und je Kind einmal von Hand fahren (Bücher/Profile); Vater.
- B-1220: Grammatik-Spalten füllen (4 Bücher), Stichprobe, Nachzieh-Skript; Vater/Opus.
- B-1312: Datenlauf über `datenlauf-2026-12-16.ps1`; Vater.
- Ideen (Fremdes, nicht gebaut): keine neuen.
