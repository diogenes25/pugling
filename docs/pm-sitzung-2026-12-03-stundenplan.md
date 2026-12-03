# PM-Sitzung: Nachtlauf „Stundenplan steuert die Tagesvorbereitung"

**Datum:** 2026-12-03  ·  **Moderation:** PM (autonomer Nachtlauf, Freigabe des Nutzers vom 2026-12-03)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Die Stories B-1445 bis B-1449 (und B-656) in der vorgegebenen Reihenfolge so weit treiben, wie ihre Entscheidungen
tragen – ohne neue Produktentscheidung, ohne Push, ohne Merge nach `main`.

**Arbeitsbereich:** Worktree `.claude/worktrees/stundenplan`, Branch `nachtlauf/2026-12-03-stundenplan` von `main` b56c8b1d.
Die Stories B-1445–B-1449 und Plan/Fragen lagen nur auf `turmspiel-gdscript` (70489cc5, 645572e5) und wurden auf den Branch
übernommen (Cherry-Pick, `INDEX.md` neu erzeugt). Ids für Review-Funde: Block **B-1500–B-1509** (auf `main` ist bis B-1496
vergeben, der Auftrag nannte „ab 1450").

## Refinement

| Story | Ergebnis | Grund |
| --- | --- | --- |
| B-1445 Stundenplan aus WebUntis | `idee` → `geschaetzt` (M, Migration) | Quelle: Entscheidung 1; Speicherung vom Auftrag an die Ausformulierung delegiert |
| B-1446 Stundenplan aus Datei | `idee` → `ausformuliert`, **angehalten** | Dateiformat im Ist-Stand nicht belegt („nicht raten") |
| B-1447 Tagesvorschau morgen | `idee` → `geschaetzt` (M) | Themenquelle Entscheidung 1, kein Malus Entscheidung 2; „Unit von Hand" = `Textbook.CurrentUnitId` |
| B-656 Übung aus Hausaufgabe | schon `abgenommen` auf `main` (2026-12-01) | Stand gegen den Code geprüft: `AgentCommands.cs:237,379`, `HomeworkAgentTests` (12) |
| B-1448 Hausaufgaben-Check | `idee` → `ausformuliert`, **angehalten** | Zeitpunkt, Herkunft der Übung, Weg in den Tag: drei offene Punkte ohne Entscheidung |
| B-1449 Klassenarbeit-Vorrang | `idee` → `geschaetzt` (S) | Entscheidung 1 deckt Vorrang und Kürzung; „Bündel" = B-752-Fenster |

**Nicht angefasst, wie beauftragt:** B-621/B-622 (Stundenplan-Pflicht mit Malus) – **Widerspruch:** B-1447 Entscheidung 2 sagt
„zunächst nur ein Vorschlag", eine Pflicht mit Malus widerspräche ihr; beide bleiben angehalten, bis der Vater nach zwei
fehlerfreien Wochen der Tagesvorschau neu entscheidet. B-618/B-619, B-1260, B-1034, B-1202, B-580, B-1205, B-703 unverändert.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Vater sieht am Abend, was morgen in der Schule dran ist, ohne den Stundenplan von Hand zu pflegen –
und eine Klassenarbeit verdrängt nie ihre eigene Vorbereitung.
**Umfang:** B-1445, B-1447, B-1449 (alle `geschaetzt`); B-656 nur geprüft; B-1446 und B-1448 angehalten.
**Entwickler-Brief:** Quelle der Wahrheit bleibt `TimetableEntry` (das Wochenmuster, das Planer und Vorschau lesen); der
Import ist ein zweiter Schreiber mit eigener `Source`, Senke `SchoolTimetableService.ImportAsync`, Zugangsschutz geteilt
mit dem Hausaufgaben-Abruf. Die Vorschau ist eine reine Lesesicht (`DayPreviewService`), nichts wird gebucht. Der Vorrang
sitzt in der reinen Funktion `DailyPlanRules.Compose`, das Fenster kommt aus `ClassTestPrepService.InWindow`. Migration nur
für B-1445 (`20261203101929_StundenplanQuelle`), an der Kopie geprobt. Reihenfolge B-1445 → B-1447 → B-1449; kein echter
WebUntis-Abruf, Tests gegen Fixtures und den Fake-Connector.

## Iteration 1 — umgesetzt

| Story | Commits | Was |
| --- | --- | --- |
| B-1445 | 9844f339, 77742eef, 9159c38c | `getTimetable` im Connector, Import-Endpunkt, `Source`/`Topic`, Knopf und Herkunft im Vater-Web |
| B-1447 | 715ad909, 6fa035d6 | `GET student/children/{id}/day-preview`, Sohn-Karte „Morgen in der Schule", Block im Vater-Stundenplan |
| B-1449 | fe8eff10, b2fc8865 | `PrepBundle` im Planer: Bündel im Fenster zuerst, nie am Deckel geschnitten, Warnung darüber |

**Verifikation (nach dem letzten Code-Edit b2fc8865):** `dotnet build Pugling.sln` 0 Fehler; `dotnet format Pugling.sln
--verify-no-changes` sauber; `dotnet test Pugling.sln -c Release` **3277 / 3277 grün** (9 min, aus dem Worktree); Vitest
**157 Dateien / 1758 Tests grün**; `tsc -b` sauber. Mutantenproben je Story im Verlauf der Story, alle rot, Grundlinie
jeweils grün.

**Reviews:** je Story `pugling-reviewer`, bei Frontend-Anteil `frontend-reviewer`. Eingearbeitet: Ferienwoche löschte den
importierten Stundenplan; Wettlauf als 500; Thema nur im Tooltip; Meldung über den Kindwechsel; veraltetes Schulthema als
„morgen"; Vater-Block blendete sich aus und verschluckte Fehler; kalte Bündel-Position kostete die Tagesübung einen Platz.
Nicht blockierend, im Verlauf der Story vermerkt: `-8509` ohne eigenen Text, Sortierung des Freitexts „10. Stunde",
Bücher ohne `SubjectId`, Tages- und Wochenposition einer Übung belegen beide einen Bündel-Platz.

## Runde 1 — Re-Review / Abnahme

Rollengang an der **Kopie der echten DB** (`kopie-server.sh`, Port 5203, nach dem letzten Edit gestartet, danach gestoppt;
Migration beim Start eingespielt). Die echte `pugling.db` (5200) blieb unberührt.

- **Vater (Supervisor) — B-1449 abgenommen; B-1445/B-1447 noch nicht.** Über die API: Stundenplan lesen (neue Felder),
  drei Einträge für Friedrich anlegen, Vorschau für Freitag 04.12. mit den Units seiner echten Bücher (Englisch „Unit 1
  Australia – country and continent"); Planer im Schatten → fünf Bündel-Aufgaben der Arbeiten vom 04.12. und 08.12. vorn,
  Warnung „braucht allein 5 Aufgaben – mehr als der Deckel von 3", zwei kalte Positionen draußen. Der Import antwortet an
  der Kopie `409 school_secret_lost` (Zugangszeile ohne Schlüssel – derselbe Pfad wie beim Hausaufgaben-Abruf).
  **Nicht gegangen:** der Klick durch das Vater-Web – das Vorschau-Werkzeug startet nur das Frontend des Haupt-Checkouts, ein
  Dev-Server per Hand ist hier nicht erlaubt. B-1445 und B-1447 bleiben darum `in-arbeit` mit `wartet_auf`.
- **Sohn (Student) — noch nicht (B-1447).** Über die API: Login, eigene Vorschau gelesen, Theodors Vorschau `404`, Import
  `403`. Die Karte auf der Startseite ist nur durch Vitest belegt; der Klick steht aus.
- **Creator — Regressionszeuge.** Kein Creator-Pfad im Diff; `creator/subjects` lesend im Rollengang; Suite grün.

## Retrospektive

**Nachschau:** B-1301 und B-1242 (Spur g, derselbe Bereich Tagesplaner) gegen den Code nachgesehen, sauber, `nachgeschaut`
gesetzt. Die übrigen zehn Abnahmen der Spuren e–h vom 03.12. (B-955, B-638, B-625, B-596, B-1460, B-1450–1453) bleiben für
die nächste Nachschau – außerhalb dieses Bereichs, beim Merge reviewt. · Index: **Nachgeschaut 624 von 716**.

**Was die eigenen Tore durchgelassen haben:** vier der sieben Review-Funde lagen an Rändern, die meine Tests nie aufgesucht
haben – der leere Abruf (Ferienwoche), die Lücke im Abruf (freier Tag, Ausfall), die gespeicherte Momentaufnahme, die altert
(Schulthema), und eine Position, die nach dem Schnitt noch herausfällt (kalte Bündel-Position). Kein Fund kam von außen; die
Reviewer haben gegriffen, nur spät.

**Der eine Mechanismus:** Prosa im treibenden Skill `pm-loop` (Step 4, in den bestehenden Absatz über Daten des Vaters
gefaltet): ein Schreiber, der Zeilen aus einem abgerufenen Fenster ersetzt, behält, was das Fenster nicht zeigen konnte;
eine als „jetzt" gelesene Momentaufnahme trägt ihr Alter; leerer Abruf, Lücke und veraltete Zeile werden zuerst getestet.
Kein Tor – ein Tor kann nicht erkennen, welcher Schreiber „aus einem Fenster ersetzt". Darum kein Halt.
`context-budget.sh`: `pm-loop/SKILL.md` lag schon vorher über Budget (16 552 B), jetzt 17 014 B (+462 B, durch Einfalten
statt eigenem Absatz klein gehalten); `MEMORY.md` und zwei verschachtelte `CLAUDE.md` über Budget, nicht von diesem Lauf.

**Bewusst ungedeckt:** der Wettlauf zweier Importe (`DbUpdateException`-Zweig) ist im In-Process-Test nicht verlässlich
herzustellen; die Oberfläche ist nur durch Komponententests belegt, bis ein Mensch klickt.

## Abschluss

Branch `nachtlauf/2026-12-03-stundenplan` (Worktree `.claude/worktrees/stundenplan`), **nicht gepusht, nicht nach `main`
gemergt**. Letzter Code-Commit b2fc8865, darauf der Doku-Commit dieses Abschlusses.

| Story | Stufe | Letzter Code-Commit | Tests | Migration | Offen |
| --- | --- | --- | --- | --- | --- |
| B-1445 Stundenplan aus WebUntis | `in-arbeit` | 9159c38c | Suite 3277 grün; Import-, Connector- und Migrationsfälle; Vitest | `20261203101929_StundenplanQuelle`, an der Kopie geprobt | Klick-Rollengang Vater-Web; Probe gegen echtes WebUntis; geschärfte AK 1/3 bestätigen |
| B-1446 Stundenplan aus Datei | `ausformuliert`, **angehalten** | – | – | – | Dateiformat |
| B-1447 Tagesvorschau morgen | `in-arbeit` | 6fa035d6 | Suite grün; 5 Integrationsfälle; 5 Vitest | keine | Klick-Rollengang Vater-Web und Sohn-App |
| B-656 Übung aus Hausaufgabe | `abgenommen` (schon auf `main`) | – | – | – | nichts – am Code geprüft |
| B-1448 Hausaufgaben-Check | `ausformuliert`, **angehalten** | – | – | – | drei offene Punkte |
| B-1449 Klassenarbeit-Vorrang | **`abgenommen`** | b2fc8865 | Suite grün; 7 reine Fälle + Theory (3) | keine | – |

**Offene Fragen an den Vater:**

1. B-1446: Welches Dateiformat kannst du liefern (WebUntis-Export, CSV, iCal)? Bitte eine Beispieldatei.
2. B-1448: Wann läuft der Hausaufgaben-Check (feste Uhrzeit oder beim Öffnen am Vortag)? Woher kommt die Vorab-Übung
   (vorhandene Übung der Unit oder vom KI-Creator)? Kommt sie als Planer-Aufgabe, als Position oder nur als Vorschlag?
3. B-1445: Bleibt eine abgesagte Stunde im Wochenmuster (ohne ihren Text), und lässt eine Ferienwoche den importierten
   Stundenplan stehen? (So nach dem Review gebaut und in AK 1/3 geschärft.)
4. **Widerspruch B-621/B-622 ↔ B-1447 Entscheidung 2:** Pflicht mit Malus gegen „zunächst nur ein Vorschlag". Beide bleiben
   angehalten, bis du nach zwei fehlerfreien Wochen der Vorschau neu entscheidest.

**Für den Merge nach `main`:** `StundenplanQuelle` ist die einzige neue Migration; trägt die Zielseite inzwischen eine
spätere, wird diese hier auf jene neu erzeugt – die Kette bleibt linear, nie neu falten. Der Id-Block B-1500–B-1509 blieb
ungenutzt (alle Funde in der Story behoben oder dort als nicht blockierend vermerkt).
