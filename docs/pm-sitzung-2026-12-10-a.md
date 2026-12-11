---
tags: [typ/protokoll, bereich/pm, bereich/klassenarbeit]
---

# PM-Sitzung: Nachtlauf a – Klassenarbeits-Vorbereitung robust (B-1571–B-1575, B-1581)

**Datum:** 2026-12-10 (Lauf „2026-12-10-a“)  ·  **Moderation:** PM
**Teilnehmer:** Vater (Supervisor) · Sohn (Student) · Entwickler
**Ziel:** Die Restpunkte aus B-944 (Vorbereitungs-Pflicht vor einer Klassenarbeit) schließen: was der Vater vorab sieht,
ist, was das Kind danach spielt; keine Pflicht überlebt ihre Arbeit; ein Datenfehler kostet keinen Login.

Auftrag: Spur a von vier parallelen Nachtläufen (a–d), Worktree `nachtlauf-2026-12-10-a-38271f`, Branch
`claude/nachtlauf-2026-12-10-a-38271f`. Der Worktree stand beim Start auf `f7c5b5b9` (32 Commits hinter `main`); per
Fast-Forward auf die vereinbarte Basis `dea48efb` gebracht. Kein Push, kein Merge nach `main`. Neue Ids nur ab B-1650.
Kopie-Server auf `:5201`. Freigaben 1–13 aus [nachtlauf.md](nachtlauf.md) gelten.

## Runde 1 — Prüfung am Code

Jede Story gegen `dea48efb` gelesen:

- **B-1571** stimmt: Vorschau `DailyCards(c, WindowOf(k))` (`ClassTestPrepService.cs:161`), Start `days =
  ScheduledDate − today` (`:315`). **Präzisiert:** Das AK-2-Szenario („3 Tage voraus“) ist am Code schon grün, weil das
  Anlegen im Fenster sofort abgleicht und startet – danach liest die Vorschau die Position. Die Lücke zeigt sich nur bei
  einer Arbeit **im Fenster, nicht gestartet, mit aktivem Plan**: der Plan entsteht oder wird aktiv, nachdem die Arbeit
  angelegt wurde. Daran misst die rote Probe.
- **B-1572** stimmt in beiden Hälften (`KlassenarbeitenController.cs:257-274`, `ClassTestPrepService.cs:356`, `:369`).
- **B-1573** stimmt: `ExerciseContentResolver.cs:36-45` deserialisiert ohne Abfangen; Login (`AuthController.cs:89`)
  und Kauf (`MeController.cs:379`) rufen den Abgleich ungeschützt.
- **B-1574** stimmt; dazu ein Befund zum Wettlauf (siehe Entscheidungen der Story): Auf SQLite öffnet
  `BeginTransactionAsync` mit `BEGIN IMMEDIATE`, und `NewCandidatesAsync` schließt Übungen im Plan aus. Zwei Wächter
  liegen also übereinander; eine Mutante, die nur den Anspruch entfernt, bleibt deshalb strukturell grün.
- **B-1575** stimmt. **Präzisiert:** AK 1 darf beendete Positionen nicht pauschal aus der Abfrage nehmen – eine
  geschlossene Position, die eine Arbeit wieder deckt, öffnet `AlignSpansAsync` neu (B-758). Gefiltert wird darum „läuft
  noch **oder** eine gestartete Arbeit könnte sie decken“.
- **B-1581**: Die Fixture ist auf `main` schon umgestellt (`a1f3c5c0`, B-1563-Nacharbeit vom 2026-12-09). Offen bleibt
  der Vorschlag der Story, die Fehlerklasse mit einem Tor zu fangen.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Vater liest in der Klassenarbeits-Liste dieselbe Kartenzahl, die das Kind nach dem Start täglich
spielt; die Pflicht endet mit ihrer Arbeit, auch nach Löschen oder Fachwechsel; eine kaputte Übung im Bündel kostet das
Kind keinen Login.

**Umfang:** B-1571, B-1572, B-1573, B-1574, B-1575, B-1581 (sechs, alle `Defekt`/`Aufräumen`, autonom gegrillt nach
Freigabe 1; Entscheidungen in den Stories).

**Entwickler-Brief.**

- **Quelle der Wahrheit:** `ClassTestPrepService` ist die einzige Senke für Start, Nachziehen, Abgleich und die Vorschau
  der Liste. Jede Regel landet dort, nicht im Controller (Ausnahme: das Umhängen vor dem Löschen und das Zurücksetzen des
  Starts beim Fachwechsel stehen im Controller, weil nur er die Änderung sieht – beide rufen danach den Abgleich).
- **Reihenfolge:** B-1581 (Fixture-Tor, unabhängig) → B-1574 (Tests auf dem Ist-Stand, damit die Umbauten danach unter
  Netz laufen) → B-1571 → B-1572 → B-1573 → B-1575 (zuletzt, reines Aufräumen unter allen neuen Tests).
- **Drei Nachbarn je neuer Senke / neu gelesenem Feld:**
  - `SourceKlassenarbeitId` – **Schreiber:** `AddPositionsAsync` (Start, Nachziehen), FK `SetNull` beim Löschen, neu:
    das Umhängen in `Delete` (B-1572). **Leser:** `SummaryAsync` (`:150`), `PullInAsync` (`made`, `:269`),
    `AlignSpansAsync`, `PositionProgressService.cs:614` (Klausur-Kontext der Sitzung). Das Umhängen ändert `made` der
    deckenden Arbeit – nur für deren späteres Nachziehen wirksam, dort richtig (die Position ist jetzt ihre).
  - `PrepStartedOn` – **Schreiber:** Anspruch in `ReconcileAsync`, `StartAsync`; neu: Zurücksetzen beim Fachwechsel
    (B-1572). **Zurückhaltende Regeln an derselben Stelle:** leeres Bündel friert nicht ein (`:230`), nur Ausführbares
    zählt (B-941), Übung schon im Plan wird keine zweite Position (`NewCandidatesAsync`).
  - Vorschau-Tage (B-1571) – einziger weiterer Rechner der Dosis ist `AddPositionsAsync`; beide gehen künftig durch
    eine Funktion.
- **Tore-Checkliste:** keine neue Route, kein neuer Fehlercode, kein neuer Routenparameter-Typ, keine Migration
  (vorhergesagt). Neues Konventions-Tor B-1581 in `ConventionGuardTests` (Story-AK, kein Retro-Tor).
- **Vorhergesagte Bestandstest-Änderungen (Freigabe 13):** keine. B-1571 ändert die Vorschau nur für „im Fenster, nicht
  gestartet“; `Karten_Je_Tag_Zaehlen_Nur_Den_Aktiven_Plan_Des_Fachs` (`VorbereitungsPflichtTests.cs:570`, Arbeit D+20,
  Fenster 7) und `Liste_Nennt_Fenster_Standard_Und_Karten_Je_Tag` (`:634`, D+20) liegen vor dem Fenster und bleiben.
- **Testweg:** Integrationstests in `Pugling.Api.Tests` (neue Datei `VorbereitungsRaenderTests.cs` für B-1571–B-1574,
  Messung B-1575 über `CommandCountingWebAppFactory`), Mutanten mit `.claude/scripts/mutant-probe.py` in Debug,
  Mutantendatei unter `scratchpad/lauf-2026-12-10-a/`. Rollengang: Vater-Liste und Kind-Login auf der Kopie `:5201`.

Test-Tor am Ausgangsstand `dea48efb`: `dotnet test Pugling.sln -c Release` **3479 grün, exit 0** (14 min 57 s unter der Last der vier Spuren).

## Iteration 1 — umgesetzt

- **Rote Proben vor jedem Fix** (`VorbereitungsRaenderTests`): B-1571 erwartet 4 / gemessen 2; B-1572 Löschen erwartet
  D−1 / gemessen D+4, Fachwechsel erwartet D−1 / gemessen D+2; B-1573 Liste erwartet 200 / gemessen 500. Die sieben
  B-1574-Fälle und B-1571 AK 2 waren vorher grün (Testlücken bzw. Halt des Bestehenden), belegt per Mutante.
- **Backend:** `ClassTestPrepService` – `DoseDays` (B-1571), Deckung nur im Fach des Plans + `HandOverAsync` (B-1572),
  `JsonException` je Übung (B-1573), DB-Filter im Abgleich + `SummariesAsync`/`SummaryLookup` + Klassenkommentar (B-1575).
  `KlassenarbeitenController` – Fachwechsel setzt den Start zurück, `Delete` hängt um, `MapAllAsync` teilt die Lookups.
- **Tests:** `VorbereitungsRaenderTests.cs` (11 Fälle, 13 mit Theorie-Zeilen), `VorbereitungsAbfragenTests.cs` (4, über
  `CommandCountingWebAppFactory`), `ConventionGuardTests.Test_Hosts_Nehmen_Die_Wegwerf_Datenbank` (B-1581).
- **Nebenbefund Werkzeug:** Die Ausgangs-Suite hinterließ in `docs/api-examples/`, `docs/openapi/v1.json` und
  `openapi-examples.generated.json` reine Zeilenend-Änderungen (kein Inhalt); zurückgesetzt.

## Review

`pugling-reviewer` auf den ungebauten Diff: keine Blocker. **Ein 🟡** – `PullInAsync` zählte nach einem Fachwechsel die
geschlossene Position im alten Plan als „gemacht“, die erste Position im neuen Fach bekam darum 2 statt 5 Münzen Malus.
Behoben mit roter Probe (erwartet 5 / gemessen 2) und Mutante. Fünf 🟢: Sortierung in `PreparationFirstAsync` ohne
Fachprüfung → [B-1650](backlog/B-1650-vorbereitung-oben-nach-fachwechsel-ohne-fachpruefung.md) (Revier Spur b);
Bündel-Abfrage je Paar in `HandOverAsync` behoben; SQL-Prüfung in `Abgleich_Laedt_Beendete_Positionen_Nicht` verschärft;
Log-Zeile von B-1573 ungeprüft (bewusst); das Fixture-Tor sieht kein `new WebApplicationFactory<Program>()` im Testkörper
(bewusst, AK erfüllt). Alle 🟢 ohne Zählung.

**Zähler (Freigabe 3/10/11): 1** (der 🟡). Kein Halt.

## Mutanten (Debug, nach der letzten Änderung)

| Mutante | Stelle | erwartet | gemessen | Anmerkung |
|---|---|---|---|---|
| B-1571-a | backend/Pugling.Api/Services/Shared/ClassTestPrepService.cs:222 | red | red |  |
| B-1571-b | backend/Pugling.Api/Services/Shared/ClassTestPrepService.cs:147 | red | red |  |
| B-1572-loeschen | backend/Pugling.Api/Controllers/Supervisor/KlassenarbeitenController.cs:278 | red | red |  |
| B-1572-fach-deckt | backend/Pugling.Api/Services/Shared/ClassTestPrepService.cs:467 | red | red |  |
| B-1572-neustart | backend/Pugling.Api/Controllers/Supervisor/KlassenarbeitenController.cs:206 | red | red |  |
| B-1573 | backend/Pugling.Api/Services/Shared/ClassTestPrepService.cs:131 | red | ungemessen → neu gefasst: red | `InvalidCastException` kompilierte nicht; zweiter Lauf mit `when (e.Path == "kein-pfad")` rot |
| B-1574-grenze-hoch | backend/Pugling.Api/Controllers/Supervisor/KlassenarbeitenController.cs:64 | red | red |  |
| B-1574-grenze-tief | backend/Pugling.Api/Controllers/Supervisor/KlassenarbeitenController.cs:64 | red | red |  |
| B-1574-patch | backend/Pugling.Api/Controllers/Supervisor/KlassenarbeitenController.cs:225 | red | red |  |
| B-1574-rolle | backend/Pugling.Api/Controllers/Supervisor/KlassenarbeitenController.cs:176 | red | red |  |
| B-1574-nur-anspruch | backend/Pugling.Api/Services/Shared/ClassTestPrepService.cs:299 | green | green |  |
| B-1574-nur-transaktion | backend/Pugling.Api/Services/Shared/ClassTestPrepService.cs:294 | green | green |  |
| B-1572-review-made | backend/Pugling.Api/Services/Shared/ClassTestPrepService.cs:359 | red | red |  |
| B-1575-cache | backend/Pugling.Api/Services/Shared/ClassTestPrepService.cs:105 | red | red |  |
| B-1575-filter | backend/Pugling.Api/Services/Shared/ClassTestPrepService.cs:455 | red | red |  |
| B-1575-buendel | backend/Pugling.Api/Services/Shared/ClassTestPrepService.cs:456 | red | red |  |
| B-1575-quelle | backend/Pugling.Api/Services/Shared/ClassTestPrepService.cs:456 | red | red |  |
| B-1581 | backend/Pugling.Api.Tests/VorbereitungObenTests.cs:14 | red | red |  |
| B-1574-beide | backend/Pugling.Api/Services/Shared/ClassTestPrepService.cs:294+299 | red | red | Transaktion als Grundlinie entfernt, Anspruch als Mutante; danach byteweise zurück |

Grundlinie nach dem Zurückspielen in allen drei Läufen grün; `git diff` danach nur die eigenen Änderungen.

## Rollengang an der Kopie (`:5201`)

Kopie der echten DB per `kopie-server.sh`, Stand 2026-12-11 00:30. Skript `rollengang.py` (Scratchpad des Laufs) gegen die
API, Daten-Ansicht per SQLite auf der Kopie.

- **Vater, Liste (B-1571/B-1575):** Friedrich hat eine echte Mathe-Arbeit am 16.12., im Fenster, noch nicht gestartet.
  Liste „4 Karten/Tag“; Login Friedrich 200 → `PrepStartedOn` 11.12., keine neue Position (Bündel steht ganz im Plan 19),
  Liste weiter 4. Der Fall „Kandidat ohne Position, Plan nach der Arbeit“ kam auf der Kopie nicht vor – belegt im Test.
- **Vater, Löschen/Absagen (B-1572):** Testjunge, Übung 190 in zwei Arbeiten (+3/+5). Position 270 Quelle 8, Ende 15.12.;
  DELETE 8 → Quelle 9, Ende 15.12.; Arbeit 9 abgesagt → Ende 10.12.
- **Vater, Fachwechsel (B-1572):** Arbeit +3 Englisch → PATCH Französisch: Englisch-Plan 17 Ende 10.12., Französisch-Plan
  18 neu ab 11.12. bis 13.12., Malus 5.
- **Kind, Login (B-1573):** Übung 188 im Bündel auf `{kaputt` gesetzt: Liste 200, PATCH ins Fenster 200, Login 200, keine
  Position für die kaputte Übung. Danach zurückgeschrieben.

**Abnahme je Rolle:**

- **Vater — abgenommen:** „Die Zahl in der Liste ist die, die beim Start herauskommt; was ich lösche, absage oder in ein
  anderes Fach lege, lässt keine Pflicht stehen.“
- **Sohn — abgenommen:** „Eine kaputte Übung hält mich nicht vom Login ab; für eine verlegte Arbeit lerne ich im richtigen
  Fach, ab heute, ohne Rückwirkung.“
- **Creator — Regressionszeuge:** kein Pfad im Diff; Suite grün (siehe unten).

## Verifikation

- Volle Suite nach der letzten Änderung (`dotnet test Pugling.sln -c Release`, 43 min unter der Last der vier Spuren):
  **3495 von 3496 grün, exit 1.** Rot: `DayPreviewTests.Morgen_Zeigt_Faecher_Mit_Thema_Aus_Der_Schule_Sonst_Aus_Der_Unit`
  (erwartet 3 / gemessen 1). Der Test bildet „morgen“ aus `DateTime.UtcNow`, der Server aus dem deutschen Lerntag; der Lauf
  lag 23:35–00:18 UTC. Allein wiederholt: 5 von 5 grün. Nicht im Diff → [B-1651](backlog/B-1651-tagesvorschau-test-kippt-um-utc-mitternacht.md),
  ohne Zählung. Ein voller Lauf mit exit 0 folgt am Laufende.
- Wie bei der Ausgangs-Suite hinterließ der Lauf reine Zeilenend-Änderungen in `docs/api-examples/`, `docs/openapi/v1.json`
  und `openapi-examples.generated.json`; zurückgesetzt.
- `dotnet format --verify-no-changes` auf den fünf geänderten C#-Dateien: sauber.

**Commits:** `296cffcc` (B-1581), `9fc932be` (B-1571–B-1575, ein Commit, weil die Stories dieselben Methoden in
`ClassTestPrepService` überlappend ändern). **Abgenommen:** B-1571, B-1572, B-1573, B-1574, B-1575, B-1581.

## Retrospektive

**Nachschau:** Vorsprint dieses Themas = Nachtlauf a vom 2026-12-09 (B-1562, B-1563, B-1567, B-1568).
- B-1563 nachgeschaut: `PreparationFirstAsync` (`PositionProgressService.cs:608-637`) gegen `ClassTestBundlesInWindowAsync`
  (`PositionPlayService.cs:809-822`, Fensterregel identisch mit `ClassTestPrepService.InWindow`). **Zwei Entgleitungen:**
  die Test-Fixture in die Standard-DB (B-1581, in diesem Sprint abgenommen) und die `made`-Hälfte, die jede Position einer
  geplanten, kommenden Arbeit anhebt – ohne Fach, Fenster oder offene Pflicht ([B-1650](backlog/B-1650-vorbereitung-oben-nach-fachwechsel-ohne-fachpruefung.md),
  `entgangen_bei: B-1563`).
- B-1568 nachgeschaut: Prüfpunkt `git log --stat` – kein Code, Beleg ist der Befund. Kein Befund.
- B-1562, B-1567 **nicht** nachgeschaut (Truhe bzw. Frontend-Zähler, außerhalb des Themas dieser Spur); bleiben unbeobachtet.
- Index: Nachgeschaut 642 von 746 vor diesem Lauf; jetzt +2.

**Was die eigenen Tore durchgelassen haben:** Der 🟡 des Reviewers. Der Entwickler-Brief nannte `PullInAsync`/`made` als Leser
von `SourceKlassenarbeitId` und schätzte die Wirkung für den **einen** neuen Schreiber ab, an den ich dabei dachte (das
Umhängen beim Löschen) – nicht für den zweiten (das Zurücksetzen von `PrepStartedOn` beim Fachwechsel, das die alten
Positionen mit ihrer Quelle stehen lässt). Die Liste „drei Nachbarn“ war vollständig; die Kreuzung „jeder neue Schreiber ×
jeder genannte Leser“ fehlte.

**Vorschlag (nur vorgeschlagen, Freigabe 3):** In `pm-loop` Step 4 („The brief names three neighbours…“) einen Satz ergänzen:
*„Ändert der Sprint mehr als einen Schreiber eines Felds, steht im Brief eine Zeile je Paar (Schreiber × genannter Leser) mit
dem Test, der es hält, oder dem Grund, warum keiner nötig ist.“* Kein Tor – eine Prosa-Regel für den Brief. Kosten: ein bis
zwei Zeilen Brief je Feld. Ungedeckt bleibt ein Leser, den der Brief gar nicht nennt.

**Werkzeug:** Die Mutante `catch (InvalidCastException e)` kompilierte nicht (`ungemessen`); `catch … when (e.Path == "…")`
ist die tragfähige Form, um einen `catch` abzuschalten. Kein Mechanismus nötig – das Skript wies die Zeile korrekt als
„ohne Beleg“ aus.
