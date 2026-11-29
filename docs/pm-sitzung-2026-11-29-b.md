---
tags: [typ/protokoll, bereich/pm]
---

# PM-Sitzung: Nachtlauf b – Hausaufgaben

**Datum:** 2026-11-29  ·  **Moderation:** PM (unbeaufsichtigter Nachtlauf, Spur b von vier)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Das Hausaufgaben-Revier so weit bauen, wie seine Entscheidungen tragen: zuerst die Foto-Kette B-761 → B-762 → B-763,
danach der WebUntis-Strang B-654 → B-655.
**Arbeitsort:** Worktree `.claude/worktrees/2026-11-29-b-bbd63f`, Branch `claude/2026-11-29-b-bbd63f` von `main` (`d7568d4e`).
Neue Story-Ids nur aus B-1210..B-1219. Kopie-Server auf `:5202`.

## Runde 1 — Findung

- **B-761 (Foto-Ablage) bleibt angehalten.** `wartet_auf` gilt weiter: Der Ablageweg der Fotos ist nicht entschieden. Offen sind
  der Ort der Dateien, die Auslieferung hinter der Anmeldung und die Löschfrist (B-684 steht weiter auf `idee`). Das gehört dem
  Vater (Datenschutz eines Kinderfotos), nicht dem Lauf.
- **B-762 und B-763 bleiben angehalten**, aus dem Grund vom 2026-11-24 (Protokoll `pm-sitzung-2026-11-24-j.md`): Allein gebaut
  erzeugen sie Hausaufgaben, die das Kind nicht abgeben kann (B-762), oder eine Abgabe ohne Foto, die den Malus mit einem Tipp
  abwendet (B-763). Beides ist eine Produktentscheidung.
- **B-654 (WebUntis-Connector, Backend) ist baubar.** Die Entscheidungen 1–8 aus B-651 tragen ihn, Schritt 0 (Probe-Login) ist am
  2026-11-18 gelaufen. Er überschneidet sich **nicht** mit `HomeworkService` (B-760): eigener Controller, eigener Service, eigene
  Tabelle. B-655 hängt an B-654 (API-First) und folgt ihm im selben Sprint.

## Sprint b1 — Ziel & Umfang

**Sprint-Ziel (Vatersicht):** Im Reiter „Schule“ der Kind-Seite richte ich den WebUntis-Zugang meines Kindes ein, sehe danach nur
„eingerichtet“ (nie das Passwort, auch nicht nach dem Neuladen und nicht in der Datenbank), rufe seine Hausaufgaben ab – nur die
dieses Kindes, mit „erledigt“ und „verpasst“ unterscheidbar – und springe von einer Aufgabe mit ihrem Text in die Übungserstellung.
Widerlegt, wenn eine Antwort, das DOM oder die Rohzeile das Passwort enthält, ein fremder Supervisor oder das Kind den Zugang
erreicht, eine Aufgabe eines Geschwisterkinds erscheint, ein Login-Fehler als `500` oder als roher Code endet oder die
Übungserstellung ohne zugeordnetes Fach trotzdem eines setzt.
**Umfang:** B-654 (Backend), B-655 (Vater-Web). Roter Faden: der WebUntis-Strang aus B-651. B-656 (KI-Creator) gehört Spur d.
**Entwickler-Brief:** *Quelle der Wahrheit* ist WebUntis selbst, live bei jedem Abruf (B-651 Entscheidung 4); gespeichert wird nur
der Zugang mit Zeitpunkt und Ergebnis des letzten Abrufs. *Senke* ist `SchoolHomeworkService.FetchAsync`: Filter auf die
Schüler-ID, Fach-Zuordnung, „verpasst“ nach `LearningDay`. *Guards:* Rollen- und Kind-Prüfung über `ChildOwnershipFilter`; das
Passwort nur schreibend, verschlüsselt mit Data Protection (Schlüsselbund neben der DB); der Server nur unter `webuntis.com`
(dorthin geht das Passwort). *Reihenfolge:* API-First – B-654 bis zum grünen Vertrag, dann `gen:contract` und B-655.
*Migration:* `SchulZugang` (neue Tabelle `SchoolAccounts`, 1:1 zum Kind, rein additiv). *Testweg:* `SchoolHomeworkTests` gegen einen
Fake-Connector, `WebUntisConnectorTests` gegen einen Stub-`HttpMessageHandler`, Vitest `SchulZugang.test.tsx`, E2E
`schul-hausaufgaben.spec.ts` (Rollengang Vater).

## Iteration b1 — umgesetzt

**Backend (B-654, API-First):** `SchoolAccountController` unter `supervisor/children/{childId}` mit `school-account`
(GET/PUT/DELETE) und `school-homework` (GET `from`/`to`), `SchoolHomeworkService`, `IWebUntisConnector` mit `WebUntisConnector`
(JSON-RPC-Login, `api/homeworks/lessons`, Logout, Cookies je Abruf von Hand) und `WebUntisHomeworkParser`. Vier neue Codes
(`school_account_missing`, `school_login_failed`, `school_unreachable` mit 502, `school_secret_lost`). Data Protection
persistiert jetzt in `pugling-keys` neben der DB (`DataProtection:KeysPath`, `DataProtectionKeys.ResolvePath`); `heimnetz.ps1`
sichert den Ring nach `pugling.db.keys-sicherung`; beides gitignored. Der Server muss unter `webuntis.com` liegen.

**Frontend (B-655):** `SchulZugangSection` im Reiter „Schule“ (Zugang in einem `AddPanel`, Abruf nur mit Zugang und auf
Knopfdruck, erledigt/verpasst/offen, Fehler in Klartext an der Liste, „Übung daraus erstellen“ mit dem Text als Beschreibung und
dem Fach nur bei Zuordnung); `VaterExerciseCreate` liest `description` aus der Query; fünf Feldhilfen; deutsche Texte der Codes.

**Migration:** `20261129190952_SchulZugang` (Tabelle `SchoolAccounts`, 1:1 zum Kind, additiv). Beim Merge mit anderen Spuren, die
ebenfalls migrieren, ist sie nach der Regel „Kette nur verlängern“ einzuordnen; an einer Kopie der echten DB lief sie zweimal ein.

**Vertrag für Spur d (B-656):** steht fest wie in B-654 `## Verlauf` beschrieben; `Pugling.Client` hat bewusst noch keine
Methoden – die legt B-656 an. Notiz dazu im geteilten Ordner der Läufe (`spur-b-hausaufgaben.md`).

**Verifikation:** .NET 2860/2860 (Release, voller Lauf nach dem letzten Backend-Commit), Vitest 1564/1564, `tsc` sauber,
`dotnet format` sauber, E2E `schul-hausaufgaben.spec.ts` 1/1. Mutanten (Ordner `lauf-2026-11-29-b` im Scratchpad): 38 + 13 + 3 = 54
Stellen, alle rot am richtigen Ort (Tabellen in B-654/B-655 `## Verlauf`); vier Mutanten mussten in kompilierbarer Form wiederholt
werden, F5 war zuerst grün (Test wertlos, behoben).

**Reviews:** `pugling-reviewer` – kein Blocker, 5 Korrektheitsfunde behoben (zwei Wege zu `500`, wiederholter Fehl-Login, geerbtes
Urteil, Zeitraum nur mit `from`, Host-Regel nur beim Speichern), dazu Logging, Testlücken und `ToString`; der Schlüsselbund im
Klartext wurde die Frage B-1210. `frontend-reviewer` – kein Blocker, 3 Funde behoben (veraltete Liste, englische Meldung bei
Von > Bis, Zugang des vorigen Kindes nach einem Wechsel). **Fehlerzähler Sprint b1: 8** – über der Schwelle von fünf aus Freigabe 3;
der Lauf endet nach diesem Sprint.

## Runde 2 — Re-Review / Abnahme

- **Vater — abgenommen, ruht auf einem Mensch-Check.** Im Browser (E2E) eingerichtet, nach dem Neuladen nur „eingerichtet“ mit
  leerem Passwortfeld, Liste mit „verpasst“/„erledigt“, Sprung in die Übungserstellung mit dem Text. An der API einer Kopie der
  echten DB (`:5202`, am letzten Stand wiederholt): Einrichten, falscher Host 400, Abruf ohne Schule `502 school_unreachable` und
  am Zugang vermerkt, Ursache im Log, Kind 403, Rohzeile ohne Passwort, Löschen 204. **Offen für den Vater:** der echte Abruf mit
  Friedrichs Zugang im Heimnetz (B-654 AK 6) – kein Lauf darf dessen Passwort eingeben.
- **Creator — Regressionszeuge.** Das Übungsformular liest nur zusätzlich `description`; Vitest und Übungs-Specs grün.
- **Sohn — Regressionszeuge.** Keine Arcade-Datei, keine Student-Route im Diff; Suiten grün.

## Retrospektive

**Nachschau:** B-760 (Hausaufgaben-Kern, abgenommen 2026-11-24 in Lauf J, im Revier dieser Spur) gegen `d7568d4e` gelesen –
Zustandswechsel, Malus-Fenster mit Pause, Eindeutigkeit, Wallet-Stamp halten; kein Fund, `nachgeschaut: 2026-11-29` gesetzt.
Index: 605 von 657 nachgeschaut (vor dieser Nachschau). `INDEX.md` bewusst nicht neu erzeugt, um Merge-Konflikte zwischen den
vier Spuren zu vermeiden – die Orchestrierung erzeugt ihn nach dem Merge.

**Was die eigenen Tore durchgelassen haben:** (1) ein Vitest-Fall, dessen Testdaten das zugesicherte Wort selbst trugen – gefangen
von der Mutantenprobe (F5), also vom bestehenden Tor; (2) ein Wettlauf zwischen geladenem Zugang und Eingabe, der sich zuerst als
flackernder Test zeigte und dahinter ein echtes Überschreiben einer Eingabe war – selbst gefunden; (3) acht Funde der Reviewer,
überwiegend Robustheit gegen eine fremde, inoffizielle Schnittstelle (der erste ausgehende Aufruf der API überhaupt).

**Der eine Mechanismus:** keiner neu. Begründung: (1) hat das vorhandene Tor gefangen; (3) ist eine Fehlerklasse, die es im Code
bisher nicht gab – sie ist jetzt durch Tests in `WebUntisConnectorTests` (fremde Formen, Zeitüberschreitung, Sitzungen) für genau
diese Naht gehalten; ein allgemeines Tor für jede künftige externe Schnittstelle hätte heute keinen zweiten Anwendungsfall.
Bewusst ungedeckt: die Form der echten Schul-Antwort (nur eine erfundene Fixture im Repo, keine echten Namen) bis zum Mensch-Check.

**Beobachtung Werkzeug:** der erste volle Testlauf wirkte unter der Last von vier parallelen Läufen hängend (Testhost fast ohne
CPU); er war nur langsam – der zweite Lauf mit `--blame-hang-timeout` lief in 15 min durch. Das Abbrechen kostete einen Lauf.

## Abschlussbericht

- **Abgenommen:** B-654 (WebUntis-Connector, Backend), B-655 (Vater-Web) – beide mit `wartet_auf` für den Mensch-Check im Heimnetz.
- **Angehalten:** B-761, B-762, B-763 (Entscheidung fehlt, siehe unten).
- **Neu:** B-1210 (`Frage`, Schlüsselbund im Klartext neben der DB).
- **Nachgeschaut:** B-760 (kein Fund).
- **Branch:** `claude/2026-11-29-b-bbd63f` (Worktree `.claude/worktrees/2026-11-29-b-bbd63f`), von `main` `d7568d4e`, ungepusht und
  nicht nach `main` gemergt. Code-Commits `e207bfcd`, `c3b3f6a9`, `9f8275d4`, `5c355f2e`, `6b29c687`, `befa0c04`; danach ein
  Doku-Commit mit diesem Protokoll.
- **Tests:** .NET 2860/2860, Vitest 1564/1564, E2E 1/1, 54 Mutanten rot.
- **Migrationen:** `20261129190952_SchulZugang` (additiv). Merge-Hinweis: `PuglingDbContextModelSnapshot.cs`, die Zähler
  `EndpointCoverageGuard.FullRunTouchedActions` (335 → 339) und `ConventionGuardTests.UnpaginatedArrayGetCount` (37 → 38) sowie die
  FK-Liste in `SchemaGuardTests` kollidieren voraussichtlich mit anderen Spuren; die Werte addieren sich.
- **Halt:** Fehlerzähler 8 > 5 (Freigabe 3) und kein weiterer baubarer Kandidat im Revier.

### Offene Fragen an den Vater

1. **Ablageweg der Hausaufgaben-Fotos** (B-761 mit B-684): Ort der Dateien, Auslieferung hinter der Anmeldung, Mechanik und Länge
   der Löschfrist – ohne sie bleiben B-761/B-762/B-763 stehen.
2. **Abgabe vorerst ohne Foto?** (B-762/B-763 vor B-761): dann wendet das Kind den Malus mit einem Tipp ab; die Prüfung läge ganz
   bei dir.
3. **Schlüsselbund** (B-1210): portabel wie jetzt (wer den Datenordner hat, liest die Schul-Passwörter) oder an Rechner und Benutzer
   gebunden (DPAPI; nach einem Rechnerwechsel sind die Passwörter neu einzugeben)?
4. **Heimnetz-Probe** (B-654 AK 6): nach dem Merge Friedrichs WebUntis-Zugang im Reiter „Schule“ eintragen und abrufen und die
   Liste mit der WebUntis-Seite der Hausaufgaben vergleichen. Die Schüler-ID ist die `elementId` aus dem Probe-Login vom 2026-11-18.
