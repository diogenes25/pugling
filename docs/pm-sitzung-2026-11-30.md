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
