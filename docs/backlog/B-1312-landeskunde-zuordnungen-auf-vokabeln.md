---
tags: [typ/story, status/in-arbeit, bereich/vokabeln, bereich/training, rolle/creator]
aliases: [Landeskunde auf Vokabeln]
status: in-arbeit
prio: P2
art: Aufräumen
groesse: S
wo: daten
migration: nein
vertragsbruch: nein
quelle: B-604
grund: ""
ersetzt_durch: []
wartet_auf: "Vater: Freigabe Datenlauf scripts/landeskunde-vokabeln-2026-12-11.ps1 gegen :5200"
---

# B-1312 · Die sechs Landeskunde-Zuordnungen fragen Vokabeln statt Sachwissen ab

Seit [B-604](B-604-sprachuebungen-fragen-nur-sprache.md) fragen neue Sprachübungen nur Sprache ab. Im Bestand der echten `pugling.db`
stehen sechs Zuordnungsübungen, die Sachwissen abfragen: #17 Tube-Farben, #18 Sehenswürdigkeiten London, #40 Orte in
Frankreich/Belgien/Schweiz, #95 Australien, #104 Neuseeland, #162 Aboriginal-Begriffe (Liste aus dem Nachtlauf vom 2026-12-01).

## User Story

Als *Vater* möchte ich, dass auch die vorhandenen Übungen zur Landeskunde Vokabeln üben, damit meine Söhne in jeder Sprachübung Sprache lernen.

## Ist-Stand am Code

Gemessen am 2026-12-11 an einer Kopie der echten `pugling.db` (Sicherung per SQLite-Backup, Stand 21:44):

- Eine Zuordnung hält ihre Paare als freien Text in der Config: `MatchPair(string Left, string Right)`
  (`backend/Pugling.Contracts/Exercise/ExerciseConfigs.cs:195`). Es gibt **keine** Bindung an den Vokabelspeicher und
  keine `ExerciseItems`-Zeilen (0 Zeilen für alle sechs Übungen).
- Geprüft wird je Paar mit exaktem Textvergleich nach Normalisierung (`AnswerChecking.TextMatch`,
  `backend/Pugling.Api/Exercises/BuiltInExerciseTypes.cs:781`); die Stufe `Direct` ist freier Text, `Distractors` bietet
  die anderen rechten Seiten als Auswahl (`BuiltInExerciseTypes.cs:450-452`).
- Paaranzahl: #17 11, #18 8, #40 6, #95 7, #104 6, #162 5. Alle sechs tragen in `Description` „Landeskunde …“ (außer #162).
- Positionen: #40 in den Plänen 6, 8, 15 (Kind 3) und 18 (Kind 4); #95 in 12, 16 (Kind 3) und 17 (Kind 4, zweimal);
  #162 in Plan 16. #17, #18, #104 stehen in keinem Plan. #95 hängt zusätzlich an Klassenarbeit 4.
- Lernstand: 6 Zeilen `PositionItemProgress` (Position 57, Plan 8 inaktiv, Übung 40, `Box` ≤ 1, `ReviewCount` 0), keine
  `ItemProgress`, keine `TestAttempts`, keine `DailyTasks`; 3 `PracticeSessions` (2× Übung 40, 1× Übung 95).
- Die Wortlisten der Units: Unit 7 (Access 3 Unit 1) Übungen 13–16, Unit 12 (Découvertes Au début) Übung 33, Unit 24
  (Access 5 Unit 1) Übungen 78–80, Unit 27 (Access 5 Unit 4) Übungen 89–92.

## Die echte Lücke

Nur die Daten. Kein Code ändert sich: Die Creator-API kann eine Zuordnung schon heute per `PUT` ersetzen, und das Muster
eines Einmal-Skripts mit Vorprüfung, Sicherung und Nachprüfung steht in `scripts/regelhinweise-franzoesisch-2026-12-08.ps1`.

## Offene Punkte

- ~~Ob ein Paar, das in der Wortliste fehlt, als neue Vokabel in den Store kommt oder entfällt.~~ → Entscheidung 3.
- ~~Ob der Lernstand je Paar (Item) beim Umschreiben verloren geht und ob das hinnehmbar ist.~~ → Entscheidung 4.

## Entscheidungen

1. **Umschreiben, nicht zurückziehen:** dasselbe Thema, jedes Paar wird Wort ↔ Übersetzung (bzw. Begriff ↔ deutsches Wort) aus der
   Wortliste der Unit. Positionen in den Plänen und der Lernstand bleiben. Verworfen: zurückziehen, lassen. Vater, 2026-12-01.
2. **Über die Creator-API**, nicht per SQL; vorher an einer Kopie der echten DB proben (Kopie-Server), dann gegen `:5200` nur mit
   Freigabe des Vaters zum Zeitpunkt des Laufs.
3. **Jedes neue Paar kommt aus der Wortliste derselben Unit; ein Sachbegriff ohne Eintrag dort entfällt, der Speicher
   bekommt nichts Neues.** Begründung: Eine Zuordnung bindet keine Vokabel (Ist-Stand), ein neuer Speicher-Eintrag bliebe
   also unverknüpft; Entscheidung 1 verlangt ausdrücklich die Wortliste. Kosten: Begriffe wie „Canberra“, „1788“ oder die
   Tube-Farben verschwinden ganz aus der Übung. (Autonom gegrillt, Freigabe 1, Nachtlauf d 2026-12-11.)
4. **Die Paaranzahl bleibt je Übung gleich; der Lernstand je Paar wird hingenommen.** Begründung: `PositionItemProgress`
   hängt am Index (`ItemIndex`), nicht am Text. Bei gleicher Anzahl bleibt jede Zeile gültig, meint danach aber ein anderes
   Paar. Gemessen sind das 6 Zeilen an einer inaktiven Position, alle mit `ReviewCount` 0. Kosten: Diese 6 Zeilen führen
   ihr neues Paar mit Kasten 1 statt neu. Das ist ohne Wirkung, weil Kasten 1 der Anfangskasten ist. (Autonom, Freigabe 1.)
5. **Die rechte Seite ist die erste Bedeutung aus der Wortliste** (Text bis zum ersten Komma oder Semikolon), gewählt werden
   bevorzugt Wörter mit einer einzigen Bedeutung. Begründung: geprüft wird exakt (`TextMatch`), und auf der Stufe `Direct`
   tippt das Kind frei. „Bahnsteig, Gleis“ als Ganzes wäre beim Tippen nicht zu treffen. Kosten: Die Zweitbedeutung wird in
   dieser Übung nicht abgefragt; sie bleibt in der Wortliste. (Autonom, Freigabe 1.)
6. **Titel, Anweisung und Beschreibung ziehen mit.** Das Thema bleibt im Titel erkennbar. Die Beschreibung sagt nicht mehr
   „Landeskunde“, sondern „Wörter zum Thema …“. Begründung: Sonst verspricht die Karte im Vater-Web Sachwissen, das die
   Übung nicht mehr abfragt. Kosten: Ein Vater, der die Übung unter ihrem alten Titel sucht, findet sie unter dem neuen.
   `DailyTasks.ExerciseTitle` ist eine Momentaufnahme (gemessen 0 Zeilen für die sechs Übungen). (Autonom, Freigabe 1.)

## Akzeptanzkriterien

1. Nach dem Lauf besteht jedes Paar der sechs Übungen aus einem Wort der Wortliste derselben Unit (linke Seite = `Word`) und
   der ersten Bedeutung seiner Übersetzung (rechte Seite).
2. Paaranzahl, Übungs-Id, Unit und Positionen bleiben unverändert; keine Position, kein Plan und keine Lernstandszeile wird
   gelöscht.
3. Das Skript prüft vor dem ersten Schreiben jede Übung gegen den erwarteten Altstand (Typ, Unit, Titel, Paaranzahl, erste
   linke Seite) und jedes neue Paar gegen den Speicher. Weicht etwas ab, bricht es ab, ohne zu schreiben.
4. Ein zweiter Lauf schreibt nichts mehr (idempotent) und meldet das.
5. Probe an einer Kopie der echten DB auf eigenem Port, nie gegen `:5200`. Der echte Lauf wartet auf die Freigabe des Vaters.

## Schätzung

**Größe: S** – ein Einmal-Skript nach bekanntem Muster plus Datendatei, kein Code. Risiken: ein falsch abgeschriebenes
Wort (fängt die Vorprüfung gegen den Speicher, AK 3); der Heimnetz-Server läuft während des echten Laufs (das Skript sichert
vorher, `Backup-RealDatabase`). Angriffsplan: 1. Datendatei `scripts/landeskunde-vokabeln-2026-12-11.json` mit Altstand und
neuen Paaren, 2. Skript `scripts/landeskunde-vokabeln-2026-12-11.ps1` (Vorprüfung, Sicherung, PUT, Nachprüfung), 3. Probe
gegen einen Kopie-Server auf `:5204`, zweimal (AK 4), 4. Rückprobe an der Kopie per SQL. Testweg: die Probe selbst, dazu die
Lese-Gegenprobe über den Sohn-Pfad (Übung im Testmodus).

## Verlauf

- **2026-12-01** — angelegt aus der Bestandsliste von B-604 nach der Entscheidung des Vaters (umschreiben); `ausformuliert`; die zwei offenen Punkte sind vor dem Grillen zu klären.
- **2026-12-11** — Nachtlauf d: an einer Kopie der echten DB gemessen (Ist-Stand). Autonom gegrillt (Freigabe 1, `art: Aufräumen`), Entscheidungen 3–6. Geschätzt S, `in-arbeit`.
- **2026-12-11** — gebaut: `scripts/landeskunde-vokabeln-2026-12-11.json` (aus der Kopie erzeugt: jedes Wort genau einmal in den Wortlisten der Unit, Sprache geprüft, rechte Seiten je Übung verschieden, Paaranzahl = Altstand) und `scripts/landeskunde-vokabeln-2026-12-11.ps1`. Kein Produktcode.
- **2026-12-11** — AK 1/2 → Probe an einer frischen Kopie auf `:5204`: „6 Übungen, 43 Paare“ geschrieben; Positionen an den sechs Übungen 9 → 9, `PositionItemProgress` 6 → 6, `ItemProgress` gesamt 325 → 325. `matching/95/check` mit den neuen rechten Seiten: 7/7.
- **2026-12-11** — AK 3 → rote Probe: Datendatei mit Tippfehler `platfrom` (Übung 17, Paar 4) → erwartet Abbruch vor dem Schreiben, gemessen „steht so nicht im Vokabelspeicher – nichts geändert“, Paar 4 blieb `platform`. AK 4 → zweiter Lauf: „schon umgeschrieben“ ×6.
- **2026-12-11** — `pugling-reviewer`: zwei 🟢 behoben ohne Zählung (Vorprüfung vergleicht `seriesId` und prüft das Schreibrecht `isOwn`). Rollengang-Ersatz: Creator = Skriptlauf + Check-Endpunkt an der Kopie; Vater sieht nur neue Titel/Paare (kein UI-Code berührt); Sohn = Regressionszeuge über die volle Suite. Kein Browser-Rollengang (unbeaufsichtigter Lauf). Details: [Protokoll](../pm-sitzung-2026-12-11-d.md).
- **2026-12-11** — `wartet_auf` Vater: der echte Lauf schreibt in die echte `pugling.db` (sechs Übungen per `PUT`, Sicherung vorher automatisch). Aufruf: `pwsh scripts/landeskunde-vokabeln-2026-12-11.ps1` (fragt die PIN), kein Neustart nötig. Danach `abgenommen`.
- **2026-12-16** — Vater gibt den Datenlauf frei; er läuft über `scripts/datenlauf-2026-12-16.ps1` (Sicherung, Vorprüfung, PIN einmal), vom Vater am Heimnetz-Server auszuführen. `wartet_auf` bleibt, bis der Lauf bestätigt ist.
- **2026-12-16** — Nachtlauf 2026-12-16b/d (Sonnet), Freigabe des Nutzers (Autonomer Modus) 2026-12-16: keine neue Probe nötig und keine möglich – die Probe vom 2026-12-11 an der Kopie (AK 1–4) steht; eine Kopie der echten DB fasst diese Spur nicht an, und auf einer Wegwerf-DB bricht die Vorprüfung (AK 3) erwartungsgemäß am Altstand ab. Der Lauf steht seit heute im Runbook `scripts/datenlauf-2026-12-16.ps1` (Schritt `landeskunde`); `wartet_auf` bleibt beim Vater.
