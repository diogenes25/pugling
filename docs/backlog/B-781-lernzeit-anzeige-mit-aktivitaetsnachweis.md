---
tags: [typ/story, status/abgenommen, bereich/gamification, rolle/student, rolle/supervisor]
aliases: [Lernzeit-Timer, aktive Minuten]
status: abgenommen
prio: P2
art: Wunsch
groesse: M
wo: beides
migration: nein
vertragsbruch: nein
quelle: "Wunsch des Vaters, Sitzung 2026-11-21"
grund: ""
ersetzt_durch: []
---

# B-781 · Lernzeit-Anzeige: wie viele Minuten das Kind heute aktiv geübt hat – ohne dass sich Zeit absitzen lässt

Der Vater möchte einen sichtbaren Timer, der zeigt, wie viele Minuten das Kind an den Übungen sitzt. Die
Ursprungsidee war eine Pflicht von einer halben Stunde am Tag; sie scheiterte daran, dass sich Zeit
**absitzen** lässt. Die Anzeige muss darum **aktive** Arbeit zählen – Zeit, in der das Kind erkennbar
antwortet, nicht Zeit, in der die Seite offen ist.

Erster Blick in den Code (beim Ausformulieren nachzuprüfen): Die Messung existiert schon halb. Der Server
summiert `PracticeSession.ActiveSeconds` aus einem Heartbeat und kappt je Meldung auf 120 s
(`PositionPracticeController.cs:269-273`); `MetricsService.cs:42` macht daraus die Metrik
`MinutesPracticed`. **Aber** das Frontend meldet alle 12 s pauschal `active: true`
(`SohnPractice.tsx:155`) – gemessen wird also die Verweildauer auf der Übungsseite, nicht Aktivität.
Angezeigt wird die Zahl dem Kind (soweit gesehen) nicht.

Spannung zur Planung: Der Tagesplaner hat entschieden, Boden und Deckel in **Mengen, nicht Minuten**
festzulegen ([B-644](B-644-tagesplaner-statt-fester-lauf.md), Entscheidung 3). Diese Story ändert daran
nichts, solange die Minuten nur **angezeigt** werden; wird daraus wieder eine Minuten-Pflicht, ist das eine
Revision jener Entscheidung und gehört in die Grill-Runde.

Kandidaten für „aktiv“ (zu entscheiden): Zeit nur zwischen zwei Antworten zählen und je Antwort deckeln
(z. B. höchstens 60 s je Karte), Leerlauf ohne Eingabe/Fokus nicht melden, die Zählung serverseitig aus den
`ReviewEvent`-Zeitstempeln ableiten statt dem Heartbeat zu glauben (Selbstbetrug-Regel der CLAUDE.md).

## Ist-Stand am Code

(Recherchiert am 2026-12-12, main `1cbd4d35`, Kernbelege nachgeprüft; die Zeilen in der Idee oben sind veraltet.)

- **Gemessen wird Verweildauer, nicht Arbeit:** das Sohn-Üben meldet alle 12 s pauschal `heartbeat(…, 12, true)`
  (`frontend/src/sohn/SohnPractice.tsx:176-177`); der Server kappt je Schlag auf 120 s (`backend/Pugling.Api/Controllers/Student/PositionPracticeController.cs:31`,
  `:334`) und summiert in `PracticeSession.ActiveSeconds` (`Models/StudyPlanEntities.cs:154`).
- `ActiveSeconds` steuert schon etwas: eine Übung ohne Inhalte gilt ab 60 s als erfüllt (`Services/Shared/PositionProgressService.cs:241`, `:366`);
  dazu die Metrik `MinutesPracticed` für Belohnungs-Leitern (`Services/Shared/MetricsService.cs:72-74`).
- Der Vater sieht „Übungszeit“ in der Tagesauswertung (`PracticedSeconds`: Sitzungen + fertige Tests, Tests je Frage gekappt;
  `Services/Supervisor/DailyEvaluationService.cs:285-340`, `frontend/src/vater/VaterAuswertung.tsx:387`). Ein Tempo je Minute gibt es nicht.
- Das Kind sieht seine Lernzeit nirgends.
- **Vorarbeit:** Branch `wip/b-1549-lernzeit` (`c7f019d2`, 2026-12-08, 113 Commits hinter main): Leerlauf-Uhr im Client
  (`useLernzeit.ts`, zählt bei sichtbarem Tab und Eingabe < 45 s, auch `pointermove`/`scroll`), Uhr-Pill im Üben, `LearnedSeconds`
  in `TodayResponse`, Karte „Lernzeit heute“ mit 20-min-Balken. Nicht mergebar wie er ist (Zeilenenden in `de.ts`/`en.ts`,
  fremde `SpeakButton`-Änderung, Konflikte in `SohnPractice`/`SohnHome`); als Ideenvorlage nutzbar.
- B-644 Entscheidung 3: Pflichten sind **Mengen, nicht Minuten** – eine Minuten-Pflicht nähme sie zurück.

## Die echte Lücke

Es fehlt eine serverseitig belegte Definition aktiver Lernzeit, die Kind und Vater gleich sehen, mit dem Tempo als Gegenprobe gegen
Absitzen. Heute misst der Server die Zeit auf der Seite, und das Kind sieht sie nicht.

## Entscheidungen (im Auftrag des Nutzers, 2026-12-12)

Delegation des Nutzers im Dialog am 2026-12-12 (wörtlich in [B-1564](B-1564-luecketext-gesamttext-nur-einmal.md) und im Protokoll
`docs/pm-sitzung-2026-12-12-grillen.md`): Entscheidungen nach der vorgelegten Empfehlung, zur Nachprüfung durch den Vater gesammelt.

1. **Zusammengelegt:** [B-1549](B-1549-aktive-lernzeit-timer-mit-mindestzeit.md) geht in dieser Story auf (Tempo, Vater-Sicht, ein Wert
   für beide kommen von dort). Begründung: derselbe Bedarf; B-781 ist älter und nennt den B-644-Konflikt. Kosten: keine.
2. **Aktiv ist, was eine Antwort trägt:** die Lernzeit eines Tages = Summe der Abstände zwischen aufeinanderfolgenden Antworten einer
   Sitzung (bzw. Sitzungsstart → erste Antwort), je Abstand auf 60 s gedeckelt; ohne Antwort keine Zeit. Server-seitig aus den
   Antwort-Zeitstempeln (`ReviewEvent`, Testantworten), nicht aus dem Heartbeat. Begründung: Mausbewegen oder Tab offen lassen erzeugt
   keine Zeit mehr; nur Antworten tun es, und die zählt das Tempo gegen. Kosten: eine neue Ableitung; der Heartbeat bleibt für die
   60-s-Regel der Übungen ohne Inhalte unverändert (eigene Regel, nicht angefasst).
3. **Nur Anzeige, keine Pflicht und kein Ziel.** Keine Mindestzeit als Pflicht – das nähme B-644 E3 zurück und gehört dem Vater im
   Dialog. Kein Balken bis zu einer Zielzeit (also kein Feld am Kind, keine Migration). Begründung: die Lernzeit soll Fleiß sichtbar
   machen, nicht eine zweite Pflicht neben der Menge werden. Kosten: wer eine Minuten-Vorgabe will, braucht eine neue Story.
4. **Tempo daneben:** richtige Antworten je aktiver Minute, als Info, keine Schwelle. Begründung: die Gegenprobe gegen Absitzen, die
   B-1549 wollte. Kosten: S, wenn die Zeit aus E2 kommt.
5. **Ein Wert für Kind und Vater:** die Tagesauswertung (`PracticedSeconds`) rechnet nach derselben Definition (E2); das Kind sieht
   denselben Wert auf der Startseite und während des Übens, der Vater in der Auswertung und im Kind-Hub. Begründung: zwei
   verschiedene Minutenzahlen wären ein Streit am Küchentisch. Kosten: die „Übungszeit“ des Vaters ändert ihre Bedeutung (Hinweis in
   der Auswertung; alte gespeicherte Auswertungen bleiben, wie sie berechnet wurden).
6. **Die Uhr im Üben läuft im Client, gerechnet wird auf dem Server:** die Pill im Üben zählt zwischen den Antworten sichtbar mit
   (Vorlage `useLernzeit.ts` aus dem WIP-Branch, aber ohne `pointermove`/`scroll`), springt nach jeder Antwort auf den Server-Wert.
   Der WIP-Branch wird nicht gemergt, sondern als Vorlage neu auf main aufgesetzt, ohne den `SpeakButton`-Teil.

## Akzeptanzkriterien

1. Ein Server-Dienst liefert je Kind und Tag die aktive Lernzeit nach E2 und das Tempo (richtig je aktiver Minute); Tests: Pause > 60 s
   zählt 60 s, Sitzung ohne Antwort zählt 0, Test und Üben zählen beide.
2. `TodayResponse` (Kind) und die Tagesauswertung (Vater) liefern denselben Wert; ein Test hält Gleichheit fest.
3. Sohn-Startseite: „Lernzeit heute: N min · M richtig/min“; Üben: mitlaufende Uhr, nach jeder Antwort auf Server-Wert korrigiert.
4. Vater: Auswertung zeigt Lernzeit und Tempo; Kind-Hub die Lernzeit von heute.
5. Keine Pflicht, kein Malus, keine Münzen hängen an der Lernzeit (Regressionstest: Buchungen unverändert).
6. Rollengang Sohn übt 5 Minuten mit einer langen Pause → Uhr zählt die Pause gedeckelt; Vater sieht denselben Wert (E2E).

## Schätzung

- **Größe M** (Anker B-03); **wo** `beides`, Backend zuerst; **migration** nein; **vertragsbruch** nein (additive Felder; die
  Bedeutung von `PracticedSeconds` ändert sich – im Vertragskommentar benennen).
- **Risiken:** Performance der Ableitung über Antworten je Tag (Index auf Zeitstempel prüfen); die geänderte Bedeutung der
  „Übungszeit“; Revier: `SohnPractice`/`SohnHome` können mit B-1154 kollidieren – nicht im selben Lauf bauen.
- **Angriffsplan:** Ableitung + Tests → `TodayResponse` und Tagesauswertung auf dieselbe Quelle → Client → Sohn-Startseite und Uhr im
  Üben → Vater-Auswertung/Kind-Hub → Rollengang.
- **Testweg:** neue Klasse `LernzeitTests` (Deckel, ohne Antwort, Test+Üben, Gleichheit Kind/Vater), bestehende
  `DailyEvaluation`-Tests anpassen (im Brief benennen), Vitest für Uhr und Karte, E2E. Reviewer `pugling-reviewer`, `frontend-reviewer`.

## Verlauf

- **2026-11-21** — angelegt (Quelle: Wunsch des Vaters in der Sitzung).
- **2026-12-12** — ausformuliert gegen den Code (Recherche-Agent, Kernbelege `SohnPractice.tsx:176-177`, `PositionPracticeController.cs:31`
  nachgeprüft), B-1549 hierher zusammengelegt; gegrillt **im Auftrag des Nutzers** (Delegation vom 2026-12-12): Entscheidungen 1–6,
  AK final.
- **2026-12-12** — geschätzt: M, beides, keine Migration, kein Vertragsbruch.
- **2026-12-14** — Nachtlauf 3/B ([Protokoll](../pm-sitzung-2026-12-14-b3.md)): Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Entscheidungen 1–6 stehen). Server gebaut: Lernzeit je Runde aus den `ReviewEvent`-Zeitstempeln (Lücke Start→erste Antwort und Antwort→Antwort, je 60 s gedeckelt; Quelle ist `ReviewEvent`, nicht `ItemReviewEvent`: es trägt die Runde und gilt für jeden Übungstyp, die Tests bleiben bei `TestSeconds`, weil eine Abgabe alle Antworten mit einem Zeitstempel schreibt). `DailyEvaluationService.LearnTimeAsync` liefert Kind und Vater dieselbe Zahl (`TodayResponse.learnedSeconds/learnedCorrect`, `practicedSeconds`). Oberfläche: Karte „Lernzeit heute“ in `SohnHome`, Lernzeit + Tempo in der Vater-Auswertung. Rote Probe (Deckel entfernt): erwartet 90, gemessen 630 und 230. **Nicht gebaut:** die mitlaufende Uhr im Üben (`SohnPractice.tsx`, Revier der Üben-Spur dieser Nacht), die Lernzeit im Kind-Hub und der Rollengang (E2E-Fall „Pause gedeckelt“). Kosten, die in Kauf genommen sind: ältere gespeicherte Tage behalten ihre Heartbeat-Zahl (Hinweis im Vertrag); eine Übung ohne Inhalte zählt Lernzeit nur über ihre Antworten; `MinutesPracticed` der Missionen bleibt am Heartbeat (andere Fläche, nicht angefasst).

- 2026-12-15 Rollengang: Nicht abgenommen: Start-Seite zeigt den Bereich ‚Lernzeit heute‘ (‚noch keine Antwort‘). AK 6 (Pausen-Kappung, gleicher Wert bei Vater und Kind) nicht reproduziert – die Kopiersperre verlangt Einzelzeichen-Eingabe, der Browser-Treiber kam nicht über die Karte hinaus. Bleibt in-arbeit, braucht einen echten Durchlauf.
- 2026-12-15 Rollengang abgeschlossen (Wegwerf-DB, API-Durchlauf statt Arcade-Tippen, wegen der Kopiersperre): Runde mit 3 s Anlauf, 70 s Pause, 2 s → Server zählt 65 s (Pause auf 60 gedeckelt). Kind-Startseite „Lernzeit heute: 1 min“, Vater-Auswertung `practicedSeconds` 65: derselbe Wert. Nicht im Browser gefahren: die mitlaufende Uhr im Üben (Vitest-gedeckt). Abgenommen.
