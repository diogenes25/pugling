# PM-Sitzung: Turm-Upgrade ab vier Wörtern (B-1245)

**Datum:** 2026-11-30  ·  **Moderation:** PM
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Die Schreibrunde des Turmspiels übt jedes Wort bis zum Ende, statt bei einem schwachen Start abzubrechen, und
lässt sich erst nach einem neuen Wort wiederholen.

## Runde 1 — Vorstellung & Feedback

Eingang ist ein **beobachteter** Wunsch des Nutzers (Gespräch 2026-11-30, Nachbesserung zu B-1159), bereits im Dialog
gegrillt: [B-1245](backlog/B-1245-turmspiel-upgrade-ab-vier-woertern-ohne-abbruch.md). Ein eigener Rollengang vor dem
Bau auf der DB-Kopie entfiel: die Schreibrunde ist Server-API plus Godot-Spiel, die Reibung steht in der Story schon
belegt (`TowerGameService.Upgrade.cs`, `UpgradeOutOfReach`).

### Feedback Sohn (aus dem Wunsch)

- Nervt: „Ein Fehler beim ersten Wort und die Runde ist sofort vorbei – dann übe ich die anderen gar nicht."
- Nervt: „Fünf Wörter bis zum ersten Versuch sind lang."
- Top-3: früher versuchen dürfen · bis zum Ende üben · sehen, warum es nicht gereicht hat.

### Feedback Vater (aus dem Wunsch)

- Stört: „Abbrechen und gleich nochmal – das ist Raten, kein Lernen."
- Top-1: ein neuer Versuch erst nach einem neuen Wort.

### Feedback Creator

Kein Bezug (keine Katalog-Oberfläche berührt).

## PM-Synthese & Priorisierung (→ Entwickler)

| Prio | Story | Größe | Wo |
| --- | --- | --- | --- |
| P2 | B-1245 Upgrade ab 4 Wörtern, ohne Abbruch, Sperre bis zum neuen Wort | M | beides |

**Roter Faden:** Die Schreibrunde ist Übung, kein Glücksspiel – jedes Wort wird geübt, und Wiederholen kostet ein
neues Wort.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Sohn kann einen Turm mit vier Wörtern verbessern, übt dabei jedes Wort bis zum letzten, sieht am
Schluss „x von 20 Punkten" und kann nach einem Fehlschlag oder Abbruch erst mit einem neuen Wort wieder ran.
**Umfang:** B-1245.
**Entwickler-Brief:** Quelle der Wahrheit ist `TowerGameService.Upgrade.cs`. Die Sperre wird **nicht** gespeichert,
sondern aus der neuesten Runde des Turms abgeleitet (ihre Wörter = alle Wörter beim Start); Start und Turmzustand lesen
dieselbe Abfrage (`WaitsForNewWordAsync`), damit die Anzeige nie einen Start anbietet, den der Server ablehnt. Eine
offene Runde (App gestorben) zählt mit – sonst wäre Neustart ein Gratis-Versuch. Keine Migration, kein Vertragsbruch
(additiv `waitsForNewWord`, `wordsUsed`, neuer 409-Code). Danach das Spiel: `api.gd`, `fake_api.gd`, `tower_level.gd`,
`writing_mask.gd`, Smokes.

## Iteration 1 — umgesetzt

- **Backend (API-First):** `TowerGameService.Upgrade.cs` – Schwelle 4/20, Runde bis zum letzten Wort, Verbrauch nur der
  frei und richtig geschriebenen Wörter, Sperre `WaitsForNewWordAsync` (neueste Runde, offene eingeschlossen) an Start und
  Turmzustand; Vertrag additiv (`waitsForNewWord`, `wordsUsed`), neuer 409 `tower_upgrade_needs_new_word`.
- **Spiel:** Sperrtext, Turm-Anzeige, Auswertung „x von 20 Punkten" mit Verbrauch, `FakeApi` nach denselben Regeln.
- **Verifikation:** Release-Suite 2959/2959, Godot-Regeltests 119/119, `smoke_writing` und `smoke_level` je 0
  Abweichungen, Mutantenprobe 13/13 rot am erwarteten Test, `pugling-reviewer` ohne Korrektheitsfund. Belege je AK im
  `## Verlauf` von [B-1245](backlog/B-1245-turmspiel-upgrade-ab-vier-woertern-ohne-abbruch.md).

## Runde 2 — Re-Review / Abnahme

- **Sohn — abgenommen, Handy-Runde offen.** Per API an der DB-Kopie (:5201, nach dem letzten Edit gestartet) gegangen:
  vier Wörter reichen, ein Fehler am Anfang beendet nichts mehr, „15 von 20" sagt, warum es nicht gereicht hat, und mit
  Hilfe geschriebene Wörter bleiben zum Üben. Die Maske selbst fuhr `smoke_writing` gegen `FakeApi`. Am Gerät offen:
  die zweizeilige Auswertung lesen und ob der volle Durchlauf sich gut anfühlt (`wartet_auf` in der Story).
- **Vater — Regressionszeuge mit erfüllter Bedingung.** Seine Bedingung „erst nach neuem Wort" ist serverseitig
  erzwungen und im Rollengang belegt (409 nach Fehlschlag, nach Abbruch und nach Erfolg mit genug Restwörtern). Keine
  Supervisor-Route im Diff; Suite grün.
- **Creator — Regressionszeuge.** Kein Pfad im Diff; Suite grün.

## Retrospektive

**Nachschau:** Der vorige Sprint dieses Zweigs ist B-1159, und der steht auf `in-arbeit` (Handy-Runde offen) – keine
abgenommene Story nachzusehen. Der Reviewer las den B-1159-Code der Schreibrunde dabei vollständig mit und fand keinen
Defekt. Index: 608 von 661 nachgeschaut.

- **Was die eigenen Tore durchließen:** nichts am Produkt. Ein Fehlalarm: der Level-Smoke lief parallel zur
  Mutantenprobe und meldete vier Abweichungen bei Armbrust/Steinturm, die ohne Last grün sind. Ohne zweiten Lauf hätte das
  eine Untersuchung an falscher Stelle gekostet oder einen echten Rotfall verdeckt.
- **Von außen kam:** nichts.
- **Der eine Mechanismus:** `pm-loop` Step 5 – Mutanten nicht, während ein Godot-Smoke läuft (wie schon „nicht, während
  ein Reviewer baut"). Prosa, weil die Kollision zwischen zwei Hintergrundläufen in einer Sitzung entsteht, die kein Tor
  sieht; der Satz steht dort, wo die Probe gestartet wird.
- **Bewusst ungedeckt:** die Godot-Smokes laufen nicht in CI; ob die Auswertung am Gerät lesbar ist, prüft nur die
  Handy-Runde.

## Offene Roadmap (priorisiert)  ·  Konkreter Änderungsstand (für Review)

- Neu: [B-1246](backlog/B-1246-turmspiel-offene-schreibrunde-fortsetzen.md) (entschieden: ein App-Absturz zählt
  wie Abbrechen, verworfen). Handy-Runde für B-1159 und B-1245 zusammen fahren. Sonst `docs/backlog/`.
- Änderungsstand: Branch `turmspiel-gdscript`, ein Commit „B-1245".

## Runde 3 — Rollengang an der DB-Kopie (ohne vorgegebenes Ziel)

Neuer Durchlauf am selben Tag, `/pm-loop` ohne Ziel. Kein neuer Befund unter `docs/anmerkungen/` (Export vom
2026-08-14, beide Einträge erledigt). Gegangen per API an der Kopie (`kopie-server.sh`, :5201) und mit SQL an der
Kopie; die Oberflächen-Texte aus dem Quellcode der Vater-Seiten.

### Feedback Sohn (gegangen: Friedrich, Kind 3; Theodor, Kind 1)

- **Beobachtet:** Friedrichs Heute-Liste hat 57 Positionen aus drei Plänen, davon 8 offene Pflichten. Er lernt
  Französisch (bis zu 315 Antworten am Tag), lässt Englisch seit dem 22.11. fast täglich aus (je −20 für Pos. 133
  und 134) und hat den **Mathe-Plan 19 nie geöffnet** – keine Runde, kein Test seit dem Start am 19.11.
- **Beobachtet:** Am 27.11. spielte er 33 Englisch-Wörter im Turmspiel und zahlte für denselben Tag trotzdem den
  Englisch-Malus (Quelle `Game` zählt nicht zur Pflicht – das ist B-852, `idee`).
- Theodor: beide Pläne gespielt, Malus landet wie entworfen. Keine neue Reibung.
- Top-3 (aus seinem Verhalten, nicht erfunden): Englisch-Pflicht fühlt sich zu groß an (41 fällig) · Turmspiel
  zählt nicht · zu viele Zeilen in der Heute-Liste.

### Feedback Vater (gegangen: Auswertung und Tagesübersicht für Friedrich)

- **Stört:** In der Auswertung steht für Mathe jeden Tag „❌ verpasst 1" (`VaterAuswertung.tsx:170`). Gebucht wird
  dafür nichts: der Malus beginnt erst mit dem ersten Spielen im Plan (B-535 Entscheidung 3, Fenster in
  `PositionProgressService.SettleClosedPeriodsAsync` über `FirstPlayDaysAsync`). Seit B-539 ist ein Plan ein ganzes
  Fach – nie öffnen heißt also: das **ganze Fach** kostet nichts. Der Vater kann das nirgends sehen; er glaubt, Friedrich
  zahlt 20 Münzen am Tag.
- Die Regel selbst ist entschieden (B-535 E3, bestätigt in B-1024 am 26.11.: die Drohung bleibt) und wird hier
  **nicht** angefasst. Die Kosten-Zeile von E3 sagt „das sieht der Vater nur an der Auswertung" – die Auswertung
  sagt es aber nicht.
- Top-1: „Zeig mir, wenn ein Plan nie geöffnet wurde und der Malus darum ruht."

### Feedback Creator

Nicht gegangen in dieser Runde (keine Reibung aus den Daten der Kinder, die auf den Katalog zeigt); Regressionszeuge.

## PM-Synthese & Priorisierung (Runde 3)

| Prio | Punkt | Größe | Wo |
| --- | --- | --- | --- |
| P1 | Vater sieht „Plan nie geöffnet – Malus ruht" an Plan und Auswertung | S–M | beides |
| P2 | Turmspiel zählt nicht zur Pflicht | — | B-852 (`idee`) |
| P2 | Vater-Morgenübersicht | — | B-748 (`idee`) |

**Roter Faden:** Was der Vater liest, muss stimmen – eine verpasste Pflicht, die nichts kostet, darf nicht wie eine
aussehen, die kostet.

## Sprint 2 — Ziel & Umfang

**Sprint-Ziel:** Der Vater erkennt in Friedrichs Auswertung an jedem verpassten Mathe-Tag, dass dieser Tag keinen Malus
gekostet hat, weil der Plan nie geöffnet wurde – und an Englisch-Tagen, dass der Malus lief.
**Umfang:** [B-1247](backlog/B-1247-auswertung-zeigt-ruhenden-malus.md) (im Dialog entschieden: zeigen statt Regel ändern;
nur Auswertung).
**Entwickler-Brief:** Quelle der Wahrheit ist der erste Spieltag aus `PositionProgressService.FirstPlayDaysAsync` – dieselbe
Abfrage, die die Abrechnung nimmt. `DailyEvaluationService` wählt die Pläne eines Tages an **einer** Stelle für Zählung und
Anzeige. Feld `penaltyDormant` additiv, zur Lesezeit; keine Migration. Danach `VaterAuswertung.tsx`.

## Iteration 2 — umgesetzt

- **Backend (API-First):** `DailyEvaluationResponse.PenaltyDormant` additiv; gesetzt zur Lesezeit in
  `DailyEvaluationService.MarkDormantPenaltiesAsync` aus `PositionProgressService.FirstPlayDaysAsync` (jetzt öffentlich,
  dieselbe Abfrage wie die Abrechnung). Zählung und Markierung teilen `ActivePlansAsync`/`RunsOn`. Keine Migration.
- **Frontend:** `pflichtText` in `VaterAuswertung.tsx` („❌ verpasst 1 · Malus ruht"), Hinweis-Absatz unter dem Verlauf.
- **Verifikation:** siehe `## Verlauf` von [B-1247](backlog/B-1247-auswertung-zeigt-ruhenden-malus.md).
- **Review:** `pugling-reviewer` und `frontend-reviewer` fanden übereinstimmend einen Korrektheitsfund (Planer-Tag: Zeile
  „ruht", obwohl der Aufgaben-Malus ohne Erstspiel-Schranke bucht) und drei Angleichungen (Planregel mit `ActivatedAt`, nur
  Pläne mit Malus-Pflicht, Wortlaut „geübt" statt „geöffnet"). Alle eingearbeitet, je mit Test.
- **Zahlen:** Release-Suite 2991/2991, Vitest 1600/1600, Mutantenprobe 12/12 rot am genannten Test (nach dem letzten Edit).

## Runde 4 — Re-Review / Abnahme

- **Vater — abgenommen.** An der Kopie (Server nach dem letzten Edit gestartet) in der echten Oberfläche: „Bei Friedrich steht
  bei Mathe jetzt ‚verpasst · Malus ruht' – ich sehe, dass er da nichts zahlt, bei Englisch schon." Gegen das Ledger geprüft
  (Mathe ohne Malus-Zeile, Englisch zwei je Tag; Theodors Latein ruht genau bis zu seinem ersten Üben am 21.11.). Offen
  bleibt nur, was er daraus macht – den Plan öffnen lassen ist seine Sache, die Regel bleibt (B-535, B-1024).
- **Sohn — Regressionszeuge.** Keine Student-Route im Diff; Suite grün. Er sieht nichts Neues.
- **Creator — Regressionszeuge.** Kein Pfad im Diff; Suite grün.

## Retrospektive

**Nachschau:** B-1245 (voriger Sprint) – die vier Folge-Commits gelesen; ihre Fixes liegen in B-1159-Code, kein Entkommener.
`nachgeschaut: 2026-11-30` gesetzt. Index: 609 von 663.

- **Was die eigenen Tore durchließen:** Meine ersten Tests deckten die Planer-Tage nicht ab; beide Reviewer fanden den Widerspruch
  zum Ledger. Die Mutantenprobe fing danach, dass ein Test nach dem Review-Fix seinen Fachfilter nicht mehr trug (M5 grün) –
  genau ihr Zweck.
- **Von außen kam:** nichts. Störung im Ablauf: eine zweite Sitzung arbeitete im selben Checkout (Turmspiel), ihr Testlauf
  sperrte die Debug-Ausgabe mitten in der Mutantenprobe (eine ungültige Tabelle, verworfen und neu gemessen).
- **Der eine Mechanismus:** `kopie-server.sh` baut die API in eine eigene Ausgabe neben der Kopie statt nach `bin/Release`.
  Anlass: unter Git Bash beendet TaskStop nur den `dotnet run`-Wrapper; die verwaiste API hielt zweimal die Release-DLLs, und
  der Build des Test-Tors scheiterte. Belegt ist der Build-Schritt in eine eigene Ausgabe; der Start der API aus ihr ist
  **ungeprüft** (ein Probestart hätte eine weitere Waise hinterlassen, und das Beenden fremd laufender Prozesse ist dieser Sitzung
  nicht erlaubt) – der nächste Rollengang ist die Probe.
- **Bewusst ungedeckt:** die Waise am Port selbst (räumt weiterhin der Mensch); zwei Sitzungen im selben Checkout (Memory
  „Parallele Sitzungen stören sich").

## Offene Roadmap (priorisiert)  ·  Konkreter Änderungsstand (für Review)

- Kein neuer Übertrag aus Runde 3; beobachtet, aber schon als Story da: Turmspiel zählt nicht zur Pflicht (B-852), Vater-
  Morgenübersicht (B-748). Sonst `docs/backlog/`.
- Änderungsstand: Branch `turmspiel-gdscript`, Commit „B-1247".
