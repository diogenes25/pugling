---
tags: [typ/story, status/abgenommen, bereich/motivation, rolle/student]
aliases: [Beute-Bildschirm]
status: abgenommen
prio: P1
art: Wunsch
groesse: L
wo: beides
migration: ja
vertragsbruch: nein
quelle: docs/blox-fruits-motivationsplan.md#a-hoher-hebel-überschaubarer-aufwand-zuerst
grund: ""
ersetzt_durch: []
---

# B-1154 · Beute-Bildschirm: jede Sitzung endet mit sichtbarer Belohnung

Friedrich verlässt eine Lernsitzung heute ohne gebündelte Rückmeldung, was sie ihm gebracht hat (B-535: Belohnungen
kamen bei ihm nicht an). Nach dem Vorbild der Beute-Anzeige in Blox Fruits soll das Ende jeder Sitzung einen
Bildschirm zeigen: verdiente XP, Münzen, Gems, ggf. Kiste, Serien-Stand – nie leer. Die Zahlen kommen
serverseitig aus dem Ledger der Sitzung. Ohne Recherche aufgenommen: Ist-Stand am Code (Abschluss-Ansicht der
Übung, Ledger je Sitzung) steht aus.

## User Story

Als *Sohn* möchte ich am Ende jeder Runde auf einen Blick sehen, was sie mir gebracht hat – Münzen, Gems, Zielbonus, Truhe, Serie –,
damit ich merke, dass sich das Lernen gelohnt hat, und Lust auf die nächste Runde bekomme.

## Ist-Stand am Code

(Recherchiert am 2026-12-12, main `d9839bae`, Kernbelege nachgeprüft.)

- **Übungsrunde:** `frontend/src/sohn/SohnPractice.tsx:534-561` zeigt „Runde geschafft“, `🪙 +{earned}` und die Trefferquote; `earned`
  addiert das **Frontend** aus den `ReviewOutcome`-Feldern (`:306`). Reine Kennenlern-Runde: keine Kachel, der Bildschirm ist leer (`:543`).
- **Positionstest:** `SohnTest.tsx:358-454` zeigt Ergebnis und Zeilen, **keine Beträge**; `SubmitResponse` trägt keine
  (`backend/Pugling.Contracts/Student/TestDtos.cs:143`). Mischrunde und Bonus zeigen die Server-Summe `coinsAwarded`
  (`SohnMischrunde.tsx:259-266`, `SohnBonus.tsx:316-345`); die Probeklausur zahlt nichts.
- **Die größten Belohnungen kommen zu spät:** Zielbelohnung, Missionen und Tagestruhe wertet der Server bei
  `POST …/practice/{sessionId}/end` aus (`backend/Pugling.Api/Controllers/Student/PositionPracticeController.cs:1217`), dessen Antwort keine
  Beträge trägt; das Frontend ruft `end` erst im Aufräumen des Heartbeat-Effekts (`SohnPractice.tsx:179-193`) – der Abschlussbildschirm
  ist dann schon verlassen. Beim Test laufen dieselben Auswertungen synchron (`PositionTestsController.cs:566-576`), ohne Rückmeldung.
- **Der Ledger kennt keine Sitzung:** `ChildPointsEntry` hat nur `ChildId, Amount, Kind, Reason, CreatedAt`
  (`backend/Pugling.Api/Models/AdminEntities.cs:271-281`). Sitzungen gibt es (`PracticeSession`, `TestAttempt`, `RunId` bei Mischrunde/Bonus).
- Feier-Bausteine (`Celebration`, Truhe auf der Startseite `SohnHome.tsx:489`, Missionen/Leiter in `GamificationPanels.tsx`, Serie als
  Chip) erscheinen **nie** am Rundenende. XP/Level gibt es nicht.

## Die echte Lücke

Nur die Übungsrunde zeigt am Ende Münzen, aus einer Frontend-Rechnung; der Test zeigt keine; Zielbonus, Missionen und Truhe entstehen
erst nach dem Abschlussbild, und keine Buchung lässt sich einer Sitzung zuordnen. Ein Beute-Bild braucht einen Datenweg **und** den
richtigen Zeitpunkt.

## Entscheidungen (im Auftrag des Nutzers, 2026-12-12)

Delegation des Nutzers im Dialog am 2026-12-12 (wörtlich in [B-1564](B-1564-luecketext-gesamttext-nur-einmal.md) und im Protokoll
`docs/pm-sitzung-2026-12-12-grillen.md`): Entscheidungen nach der vorgelegten Empfehlung, zur Nachprüfung durch den Vater gesammelt.

1. **Übungsrunde und Positionstest zuerst**; Mischrunde und Bonus bekommen dasselbe Bild mit ihrer schon vorhandenen Server-Summe; die
   Probeklausur zeigt keine Münzen (sie zahlt nichts), nur Serie und Truhen-Fortschritt. Begründung: dort lernt Friedrich täglich, dort
   fehlt die Rückmeldung. Kosten: zwei Rundentypen mit neuem Datenweg, zwei mit reinem Bild.
2. **Die Summe kommt vom Server.** `end` (Übung) und das Test-Submit liefern eine Beute-Zusammenfassung: Münzen und Gems nach Art
   (Basis/Combo/Tempo/Abschluss, Zielbonus, Mission, Abzeichen/Leiterstufe), Truhe verdient ja/nein, Serie vorher/nachher. Zugeordnet
   wird über eine nullable Sitzungs-Referenz an der Buchung (`PracticeSessionId`/`TestAttemptId` an `ChildPointsEntry`, Migration),
   nicht über ein Zeitfenster. Begründung: ein Zeitfenster vermischt parallele Buchungen (zweites Gerät, Turm, Truhe); die Frontend-Rechnung
   kennt den Zielbonus nie. Kosten: Migration (Altzeilen `NULL`), jeder Buchungspfad der Runde setzt die Referenz.
3. **Der Abschlussbildschirm ruft `end` aktiv auf** und zeigt erst danach die Beute; das Aufräumen bleibt Rückfallebene. `end` muss dafür
   nachweislich idempotent sein (zweiter Aufruf bucht nichts, liefert dieselbe Beute). Begründung: sonst kommt der Zielbonus nie im
   Bild an. Kosten: Ref-Gate gegen Doppel-POST (vgl. Memory „Effekt-Doppellauf“), Test für den zweiten Aufruf.
4. **Nie leer, nie erfunden:** ohne Münzen zeigt das Bild Serie, „N Wörter neu kennengelernt“ und „noch N Ziele bis zur Truhe“
   (`rewardGoalsNeeded`). Begründung: die leere Kennenlern-Runde ist genau der Moment, in dem Friedrich nichts merkt. Kosten: S.
5. **Die Truhe wird angekündigt, nicht geöffnet** („Truhe verdient!“ mit Knopf zur Startseite); der eigene Öffnen-Moment (B-527) bleibt.
6. **Keine Abzüge im Beute-Bild.** Malus wird beim Öffnen der App verrechnet und gehört keiner Sitzung (B-1692 zeigt ihn); eine Kürzung
   durch den Tagesdeckel erscheint als Hinweis wie in der Mischrunde.
7. **Kein XP/Level hier** – das ist [B-1156](B-1156-lern-level-mit-xp-balken.md).
8. **Planweite Zielboni gehören der Runde, die sie auslöst** (Nachtlauf i, im Auftrag des Nutzers 2026-12-13): ein Bonus, der erst
   beim Schließen einer späteren Runde fällig wird, steht in deren Beute. Begründung: das Bild zeigt, was *dieses* Schließen
   gebracht hat; der Moment der Freude ist der, in dem der Bonus fällt. Kosten: keine (Ist-Stand).
9. **Fortsetzung in zwei Sprints** (ebenso): zuerst die fünf Frontend-Review-Funde und der rote Wächter
   `SchreibwegMessungTests` (Abfrage nach vergebener Truhe sparen), danach Mutantenprobe, Kopie-Probe, E2E und Rollengang.
   Begründung: die Teilung, die die Schätzung schon erlaubt; jeder Sprint bleibt unter dem Zähler.

## Akzeptanzkriterien

1. `POST …/practice/{sessionId}/end` liefert die Beute der Sitzung; ein zweiter Aufruf bucht nichts und liefert dieselbe Beute.
2. Das Test-Submit liefert die Beute des Versuchs (Zielbonus, Mission, Truhe verdient, Serie).
3. Jede Buchung einer Übungssitzung/eines Testversuchs trägt ihre Sitzungs-Referenz; Altbuchungen `NULL`; Migrationstest per Roh-SQL;
   die Summe der Beute = Summe der zugeordneten Buchungen (Test).
4. Übungsrunde und Test zeigen das Beute-Bild nach `end` bzw. Submit; Mischrunde und Bonus dasselbe Bild aus ihrer Summe; Probe ohne
   Münzen. Kennenlern-Runde: nie leer.
5. Truhe nur angekündigt, mit Knopf zur Startseite; keine Abzüge im Bild.
6. Rollengang Sohn: Runde mit erfülltem Tagesziel → Bild zeigt Zielbonus und „Truhe verdient!“ (E2E), Handy-Viewport.

## Schätzung

- **Größe L** (Anker E6): Migration an der Ledger-Tabelle, mehrere Buchungspfade, zwei Endpunkte mit neuer Antwort, vier
  Rundenbildschirme. Ein Nachtlauf darf teilen (Server-Beute für Übung+Test / Beute-Bild im Frontend).
- **wo** `beides`, Backend zuerst; **migration** ja; **vertragsbruch** nein (additive Antwortfelder; `SessionResponse` bekommt ein
  optionales Feld).
- **Risiken:** Buchungspfade, die die Referenz vergessen (Tor oder Test über alle `PointKind` einer Runde); Idempotenz von `end`;
  Wallet-Invariante bleibt unberührt (nur Lesen); `SohnMischrunde`/`SohnBonus`/`SohnProbe` lagen am 2026-12-12 im Revier von
  Nachtlauf b – Frontend erst nach dessen Merge.
- **Angriffsplan:** Migration + Referenz in den Buchungspfaden → Beute-Rechnung + `end`/Submit-Antwort → Client → Beute-Bild als ein
  Bauteil → Übung, Test, dann Mischrunde/Bonus/Probe → Rollengang.
- **Testweg:** neue Integrationsklasse `BeuteTests` (Summe = Buchungen, zweites `end`, Test-Submit, Kennenlern-Runde), Migrationstest,
  Vitest für das Bauteil und je Bildschirm, E2E Sohn. Reviewer `pugling-reviewer`, `frontend-reviewer`.

## Verlauf

- **2026-11-29** — angelegt aus `docs/blox-fruits-motivationsplan.md` (Maßnahme A5).
- **2026-12-12** — ausformuliert gegen den Code (Recherche-Agent; Kernbelege `AdminEntities.cs:271-281`, `PositionPracticeController.cs:1217`,
  `SohnPractice.tsx:179-193` nachgeprüft); `unverifiziert` entfernt.
- **2026-12-12** — gegrillt **im Auftrag des Nutzers** (Delegation vom 2026-12-12): Entscheidungen 1–7 nach Empfehlung, AK final.
- **2026-12-12** — geschätzt: L, beides, Migration ja, kein Vertragsbruch; Frontend erst nach dem Merge von Nachtlauf b.
- **2026-12-13** — in Arbeit (Nachtlauf i, Sprint 290), **angehalten am Fünfer-Zähler** (8 > 5, Freigabe 3). Gebaut und auf
  dem Branch `claude/nachtlauf-2026-12-13-i-f373eb`: Stempel `LedgerRunStamp` (jede positive Buchung der angemeldeten
  Runde trägt `PracticeSessionId`/`TestAttemptId`), `LootService`, `loot` in `end`/Submit, Migration `BeuteSitzungsReferenz`
  (nicht an der Kopie geprobt), `BeuteBild` an allen fünf Rundenenden. Die drei Backend-Review-Funde sind eingebaut, die
  fünf Frontend-Review-Funde und ein roter Wächter (`SchreibwegMessungTests`, 2 statt 1 Abfrage nach vergebener Truhe)
  **nicht**; Liste in `docs/pm-sitzung-2026-12-13-i.md`. Ungemessen: Mutantenprobe, E2E `beute.spec.ts`, Kopie-Probe.
  Bekannt: planweite Zielboni können unter der nächsten schließenden Runde landen (Review-Hinweis, bewusst so gelassen).
- **2026-12-13** — Entscheidungen 8 und 9 im Auftrag des Nutzers („nach deinen eigenen Empfehlungen“) getroffen; Retro-Vorschlag
  übernommen (`docs/nachtlauf.md`, Teilung L × beides).
- **2026-12-14** — abgenommen (Nachtlauf 2/F, Freigabe des Nutzers, Autonomer Modus). Mutantenprobe gegen `BeuteTests`: die
  Spalten `LootStreakBefore/After` (beide Tabellen) und `TestAttempts.LootChestEarned` wurden nur geschrieben, nie aus der DB
  gelesen (die Antwort nutzte die Werte im Speicher; Streak wird bei jedem Schließen neu berechnet) – Mutanten „Test schreibt
  After statt Before“, „Test schreibt Truhe false“ überlebten 7/7 grün. Entscheidung nach Empfehlung des Agenten: **Spalten
  streichen statt lesen** (ein Lesepfad für einmalig beantwortete Versuche wäre toter Code; die Serie darf nicht eingefroren
  werden, siehe Review-Fund 🟡1). Migration `BeuteSerieSpaltenGestrichen` (fünf Spalten weg, `PracticeSessions.LootChestEarned`
  bleibt – dort liest das zweite Schließen sie), Migrationstest `BeuteSerieSpaltenGestrichenMigrationTests` (Altzeilen mit
  Werten in den gestrichenen Spalten überleben). Mutant „Abzüge mitzählen“ (Positiv-Filter im `LootService`) überlebte: neuer
  Test `Beute_Zaehlt_Keine_Abzuege_Auch_Wenn_Sie_Die_Runde_Tragen` (rot 1/8 mit Mutant, grün ohne); `streakBefore` jetzt auch
  im Test-Submit gepinnt; Mutant „Before = Tag statt Vortag“ rot. Gezielt 110/110 grün (Beute, Schreibweg, SchemaGuard,
  ConventionGuard, Migration, DocsCapture); E2E `beute.spec.ts` (Rollengang Sohn, Handy-Viewport, eigene Ports 5461/5462)
  grün. Keine Kopie-Probe der neuen Migration an der echten DB (nur Roh-SQL-Test auf Wegwerf-Datei).

