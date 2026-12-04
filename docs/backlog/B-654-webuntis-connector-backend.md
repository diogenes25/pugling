---
tags: [typ/story, status/abgenommen, bereich/backend, bereich/auth, rolle/supervisor]
aliases: [WebUntis-Connector Backend, Schulzugang am Kind]
status: abgenommen
prio: P2
art: Wunsch
groesse: L
wo: backend
migration: ja
vertragsbruch: nein
quelle: B-651
grund: ""
ersetzt_durch: []
nachgeschaut: 2026-12-03
wartet_auf: "Vater: AK 6 – echter Abruf mit Friedrichs WebUntis-Zugang im Heimnetz (:5200), Liste gegen die Seite student-homework"
---

# B-654 · WebUntis-Connector im Backend: Schulzugang am Kind, Hausaufgaben je Kind abrufen

Dies ist der Backend-Teil aus [B-651](B-651-webuntis-hausaufgaben-als-pflicht.md); geteilt wurde B-651 beim
Schätzen, weil die Story zu groß war. Hier entstehen der verschlüsselte WebUntis-Zugang je Kind, die
Connector-Klasse und die Supervisor-Endpunkte. Die Oberfläche folgt in
[B-655](B-655-webuntis-hausaufgaben-vater-web.md), der KI-Creator-Weg in
[B-656](B-656-ki-creator-uebung-aus-hausaufgabe.md). Ist-Stand am Code, die Lücke und die neun Entscheidungen
mit Begründung und Kosten stehen in B-651 und gelten hier unverändert. Hier betroffen sind vor allem die
Entscheidungen 1–8.

## User Story

Als **Supervisor** möchte ich je Kind einen WebUntis-Zugang hinterlegen und über die API die Hausaufgaben des
Kindes abrufen. So können Oberfläche und KI-Creator darauf aufbauen.

## Ist-Stand am Code

Steht mit Belegen (`Datei:Zeile`) in [B-651 → Ist-Stand am Code](B-651-webuntis-hausaufgaben-als-pflicht.md#ist-stand-am-code)
(Stand `main` 2adb3744, 2026-11-18). Vor dem Bauen gegen den dann aktuellen Code prüfen.

## Entscheidungen

Übernommen aus [B-651 → Entscheidungen](B-651-webuntis-hausaufgaben-als-pflicht.md#entscheidungen), 1–8.
Entscheidung 9 betrifft nur B-656.

## Akzeptanzkriterien

Übernommen aus B-651, Nummern 1–5 und 8.

1. Ein Supervisor kann für ein betreutes Kind einen WebUntis-Zugang setzen, ändern und löschen. Für ein fremdes
   Kind gibt es `404`/`403` wie bei den übrigen Kind-Unterressourcen. Ein Student erreicht die Endpunkte nicht.
2. Keine Antwort der API enthält das Geheimnis, auch kein GET des Zugangs. Prüfbar über einen Test, der jede
   Antwort nach dem gesetzten Wert durchsucht.
3. In der DB liegt das Geheimnis nicht im Klartext. Ein Test liest die Zeile roh und findet den Wert nicht.
4. `GET …/school-homework?from=&to=` liefert die Aufgaben des Kindes mit WebUntis-Id, Fach (Text und
   `subjectId?` nach Entscheidung 8), Lehrkraft, Aufgabedatum, Fälligkeit, Text, erledigt und verpasst.
   Aufgaben anderer `elementIds` werden herausgefiltert. Getestet gegen einen Fake-Connector mit
   aufgezeichneter, namenfreier Antwort.
5. Schlägt der Login fehl oder ist WebUntis nicht erreichbar, kommt ein `ProblemDetails` mit eigenem `code`
   (z. B. `school_login_failed`, `school_unreachable`), kein `500`.
6. Ein echter Abruf gegen die Schule mit Friedrichs Zugang zeigt im Heimnetz dieselben Aufgaben wie die Seite
   `student-homework`.

## Schätzung

**Größe: L.** Das entspricht dem Anker E6. Dazu gehören:

- eine neue Tabelle mit Migration an der Kette,
- das erste Geheimnis, das der Server wieder lesen muss (Data Protection mit Schlüsselbund),
- der erste Aufruf der API an einen fremden Dienst (typisierter `HttpClient`),
- zwei Endpunktgruppen mit Ownership-Prüfung samt Integrationstests.

Jeder Punkt für sich wäre M; zusammen und mit Betriebsfolgen sind sie L.

- **`migration: ja`**: Neue Tabelle 1:1 zum Kind. Bestandszeilen gibt es keine, die Migration ist rein additiv.
- **`vertragsbruch: nein`**: Es kommen nur neue DTOs und Endpunkte dazu. Kein bestehendes Feld ändert sich.

### Risiken

1. ~~**SSO sperrt die Anmeldung** mit Benutzername und Passwort (Entscheidung 6). Dann kommt der Weg mit dem
   QR-Code-Schlüssel dazu (TOTP), und die Story wird neu geschätzt. Deshalb ist Schritt 0 die Probe.~~
   **Ausgeräumt am 2026-11-18** (siehe Verlauf): Die Anmeldeseite bietet SSO **oder** Passwort, und der Login
   per JSON-RPC ohne Browser klappt.
2. **Die Schnittstelle ist inoffiziell** und kann sich ändern. Gegenmaßnahme: Das Parsen steckt hinter
   `IWebUntisConnector`, unbekannte Felder werden ignoriert. Eine Formabweichung meldet `school_unreachable`
   bzw. einen eigenen Code statt `500`.
3. **Schlüsselbund geht verloren.** `scripts/heimnetz.ps1` sichert heute nur `pugling.db` (Zeilen 83–85). Der
   Schlüsselordner muss in dieselbe Sicherung. Ohne ihn ist der Zugang nicht mehr lesbar; die Lerndaten
   bleiben unberührt.
4. **Produktionsstart:** `ProductionWebAppFactory` startet die App in Production. Fehlt der Schlüsselpfad dort,
   darf der Start nicht scheitern. Vorgabe ist ein Ordner neben der DB.
5. **Endpunkt-Abdeckung:** `EndpointCoverageGuard` verlangt, dass jede neue Action erfolgreich aufgerufen wird.
   Steht sie nicht in den Tests, wird das Tor rot.

### Angriffsplan (Backend, Reihenfolge)

0. **Probe-Login.** Ein Wegwerfskript im Scratchpad, nicht im Repo, meldet sich mit Friedrichs Zugang per
   JSON-RPC an und ruft `homeworks/lessons` ab. Den Zugang trägt der Vater selbst als Umgebungsvariable oder
   User-Secret ein. Ergebnis: Ist Entscheidung 6 haltbar? Wenn nicht: Halt und neu schätzen.
1. **Modell und Migration:** Eine Entität für den Zugang mit `ChildId` (PK/FK), Server-URL, Schule, Benutzer,
   geschütztem Geheimnis, WebUntis-Schüler-ID, letztem Abruf und dessen Ergebnis. Danach
   `dotnet dotnet-ef migrations add` an die Kette und `SchemaGuardTests` grün.
2. **Data Protection:** `AddDataProtection().SetApplicationName(…).PersistKeysToFileSystem(…)`. Der Pfad kommt
   aus der Konfiguration, Vorgabe ein Ordner neben der DB. `heimnetz.ps1` kopiert ihn in die Sicherung.
3. **Connector:** `IWebUntisConnector` mit `FetchHomeworkAsync(zugang, von, bis, ct)`. Die Implementierung ist
   ein typisierter `HttpClient` mit Timeout. Er meldet sich an, ruft ab, mappt auf ein internes Modell und meldet
   sich ab. Fehler werden zu Ausnahmen mit Code.
4. **Vertrag:** DTO zum Setzen (mit Geheimnis); eine Antwort ohne Geheimnis („eingerichtet“, Benutzer,
   Schüler-ID, letzter Abruf); eine Hausaufgaben-Antwort mit `subjectId?`.
5. **Controller** unter `supervisor/children/{childId}/…` nach dem Muster von `TimetableController`:
   `school-account` (GET/PUT/DELETE) und `school-homework` (GET `from`/`to`). Geprüft über
   `SupervisorOwnsChildAsync`, Fehler als `ProblemDetails` mit `code`. Die Fach-Zuordnung (Entscheidung 8) und
   „verpasst“ (Fälligkeit vor heute nach `TimeProvider`, nicht erledigt) entstehen im Service.
6. **Heimnetz-Probe:** nach dem Neustart über `heimnetz.ps1` per `curl` gegen `:5200` mit Friedrichs Zugang
   (AC 6).

### Testweg

- **Integrationstests** in einer neuen Klasse `SchoolHomeworkTests` (`Pugling.Api.Tests`). Der Fake-Connector
  wird in der Testfabrik registriert, so wie `PuglingWebAppFactory` schon `TimeProvider` ersetzt.
  - Ownership: fremdes Kind, Student → AC 1.
  - Das Geheimnis in keiner Antwort → AC 2.
  - Rohe DB-Zeile ohne Klartext → AC 3.
  - Filtern nach `elementIds`, `subjectId` und verpasst mit fester Uhr → AC 4.
  - Fake wirft → `school_login_failed` / `school_unreachable` → AC 5.
- **Unit-Test des Parsers** gegen eine aufgezeichnete, von Namen bereinigte WebUntis-Antwort als Fixture. Echte
  Namen von Lehrkräften und Kindern kommen nicht ins Repo.
- **`ProductionStartupTests`** grün mit dem neuen Data-Protection-Setup.
- **`/smoke-test`** für den Durchstich, **Heimnetz-Probe** für AC 6.
- Vor der Abnahme: Agent `pugling-reviewer`.

## Verlauf

- **2026-11-18** — angelegt durch Teilen von B-651 beim Schätzen (Vater: Variante A, drei Stories nach
  Schicht); Entscheidungen 1–8 aus B-651 übernommen, damit auf `gegrillt`.
- **2026-11-18** — geschätzt: L, backend, Migration ja, Vertragsbruch nein; Probe-Login als Schritt 0.
- **2026-11-18** — Schritt 0, Probe-Login: Wegwerfskript im Scratchpad, den Zugang hat der Vater im eigenen
  Terminal eingegeben. JSON-RPC `authenticate` gegen die Schule `altesgymnasium-flensburg` klappt mit dem
  Elternzugang (`personType` 12, Sitzung erhalten). `homeworks/lessons` liefert danach allein mit dem
  Sitzungs-Cookie 15 Aufgaben (±30 Tage), mit den gesichteten Feldern und einer einzigen `elementId`.
  `token/new` gibt ein JWT, `logout` klappt. Entscheidung 6 hält, die Schätzung bleibt L.
- **2026-11-29** — gebaut im Nachtlauf b (Sprint b1), Commit `e207bfcd`. Vertrag (fest, für B-655 und B-656):
  `GET|PUT|DELETE supervisor/children/{childId}/school-account` (`SetSchoolAccountDto` → `SchoolAccountResponse` ohne Passwort,
  `configured: false` ohne Zugang), `GET …/school-homework?from=&to=` → `SchoolHomeworkResponse[]` (Vorgabe heute−7 … heute+30,
  höchstens 366 Tage); Codes `school_account_missing` (409), `school_login_failed` (409), `school_unreachable` (502),
  `school_secret_lost` (409). Naht für Tests: `IWebUntisConnector`. Migration `SchulZugang` (Tabelle `SchoolAccounts`, 1:1 zum Kind,
  additiv). Der Schlüsselbund von Data Protection liegt jetzt neben der DB (`pugling-keys`, `DataProtection:KeysPath`), gitignored,
  `heimnetz.ps1` sichert ihn nach `pugling.db.keys-sicherung`. Eigene Entscheidung im Rahmen der Story: der Server muss unter
  `webuntis.com` liegen (`WebUntis:AllowedHostSuffix`), weil das Passwort dorthin geht.
- **2026-11-29** — AK-Fälle → Test → Mutante (`mutant-probe.py`, Debug, Ordner `lauf-2026-11-29-b`; alle rot am richtigen Ort):
  - AK 1 setzen/ändern/löschen, Passwort beim Ändern behalten → `SchoolHomeworkTests.cs:58` (M5); Pflicht beim Einrichten (M6);
    fremder Supervisor 404, Kind 403 → `:86` (M27 `[Authorize]` ohne Rolle).
  - AK 2 Passwort in keiner Antwort (PUT, GET, Abruf ok/Fehler, Kind-GET) → `:104`; verworfen als Mutante: es gibt kein Feld, in
    das das Passwort gelangen könnte – gemessen ist die Form „Antwortkörper enthält den Wert“.
  - AK 3 Rohzeile ohne Klartext → `:126` (M7 Klartext statt `Protect`).
  - AK 4 Filter auf Schüler-ID → `:146` (M1); Fach ohne Groß/klein → (M4); verpasst nur unerledigt (M2) und erst nach dem
    Fälligkeitstag (M3); Vorgabezeitraum (M16); Zeitraum durchgereicht und geprüft → `:183` (M14 Grenze, M15 to<from).
  - AK 5 Login abgelehnt/Schule weg als eigene Codes, am Zugang vermerkt, beim Korrigieren geräumt → `:202` (M10, M11, M12);
    unlesbares Passwort nennt den Ausweg und der Ausweg wirkt → `:222` (M13).
  - Host-Prüfung → `:249` (M8 Suffix ohne Punkt, M9 ohne `CheckHostName`), Kleinschreibung `:258` (M18), Schüler-ID `:266` (M17).
  - Connector: Cookie am Abruf, Logout → `WebUntisConnectorTests.cs:101` (M19, M22); JSON-RPC-Fehler = LoginFailed `:123` (M20);
    Abbruch des Aufrufers bleibt Abbruch `:160` (M21); Parser: `data`-Hülle `:38` (M23), `elementIds` (M24), Tag als Text (M25),
    Aufgabe ohne Text unlesbar `:79` (M26).
  - AK 6 (echter Abruf mit Friedrichs Zugang im Heimnetz) **nicht gelaufen**: braucht den Zugang des Vaters; bleibt Mensch-Check.
- **2026-11-29** — Verifikation: .NET 2843/2843 (Release, voller Lauf), Format sauber. Rollengang an der Kopie der echten DB
  (`:5202`, Migration `SchulZugang` lief dort ein; `WebUntis__AllowedHostSuffix=invalid`, damit kein Aufruf eine echte Schule
  trifft): Zugang einrichten → nur „eingerichtet“, echter Host in der Probe 400, Abruf ohne Schule → `502 school_unreachable` und
  am Zugang vermerkt, Kind 403, Rohzeile ohne Passwort, Schlüsselbund `pugling-keys` neben der Kopie, Löschen 204.
- **2026-11-29** — Review `pugling-reviewer`: kein Blocker; Passwort verlässt die API auf keinem geprüften Weg. Behoben (Freigabe 3):
  🟡 Parser und Login warfen bei Werten fremder Art (`"records":[null]`, `{"result":null}`, `sessionId` als Zahl, Antwort als
  Array) `InvalidOperationException` → `500` statt `school_unreachable` (AK 5); 🟡 Ursachen eines gescheiterten Abrufs wurden nicht
  geloggt (jetzt `LogWarning`, Texte ohne Passwort); 🟡 nach `school_login_failed` versuchte jeder Abruf denselben abgelehnten
  Login erneut – Sperrgefahr für den echten Elternzugang; jetzt erst wieder nach dem Speichern des Zugangs (die Meldung nennt
  das); 🟡 der Standardpfad des Schlüsselbunds war ungetestet (jetzt `DataProtectionKeys.ResolvePath` mit Tests und ein Test, dass
  der Ring im konfigurierten Ordner liegt); 🟢 `WebUntisLogin.ToString()` druckte das Passwort; 🟢 ein während des Abrufs
  gespeicherter Zugang erbte das alte Urteil (jetzt `ExecuteUpdate` nur auf den geladenen Stand); 🟢 nur `from` ohne `to` endete
  vor `from`; 🟢 die Host-Regel galt nur beim Speichern (jetzt auch beim Abruf); 🟢 eine `sessionId` mit Zeilenumbruch ließ den
  Cookie-Header werfen (jetzt Muster `[A-Za-z0-9._-]+`); 🟢 Testlücken im Connector (eigene Zeitüberschreitung, Abmeldung nach
  gescheitertem Abruf, zwei Abrufe mit eigener Sitzung); 🟢 `/smoke-test` schrieb in den echten Schlüsselbund (eigener
  `DataProtection__KeysPath`). Fehlerzähler Sprint b1 (Backend): 5 Korrektheitsfunde – `500` aus fremden Formen (Parser, Login und `sessionId` als einer), wiederholter Fehl-Login, geerbtes Urteil, Zeitraum nur mit `from`, Host-Regel nur beim Speichern.
  Als Frage abgelegt: 🟡 Schlüsselbund unverschlüsselt neben der DB → [B-1210](B-1210-schluesselbund-im-klartext-neben-der-db.md)
  (Entscheidung des Vaters). Nur vermerkt: 🟢 der erste Neustart mit dem neuen Ring macht eine gerade laufende Turm-Runde ungültig
  (einmalig, `AssignAsync` 404 für diese Runde); 🟢 `Pugling.Client` hat noch keine Methoden – die legt B-656 an (Spur d).
- **2026-11-29** — Reparaturen per Mutante gemessen (`mutanten-3.jsonl`, 13/13 rot am richtigen Ort): R1 Login-Sperre,
  R2 Urteil nur auf den geladenen Stand, R3 nur `from`, R4 Host-Regel beim Abruf, R5–R8 Login-Formen, R9 `ToString`,
  R10 Listen nur aus Objekten, R11/R12 Schlüsselpfad, R13 `PersistKeysToFileSystem` in `Program.cs`.
- **2026-11-29** — **abgenommen** (Sprint b1, Nachtlauf b), Commits `e207bfcd`, `befa0c04` auf Branch `claude/2026-11-29-b-bbd63f`
  (ungemergt). Vater: AK 1–5 an der Kopie und in den Tests erfüllt; **AK 6 ruht auf einem Mensch-Check** (`wartet_auf`): der
  echte Abruf braucht Friedrichs Zugang, den nur der Vater eingibt. Creator und Sohn: Regressionszeugen – .NET 2860/2860, Vitest
  1564/1564, keine ihrer Routen im Diff. Migration `SchulZugang` beim ersten Heimnetz-Start nach dem Merge; der neue Schlüsselbund
  macht dabei eine gerade laufende Turm-Runde einmalig ungültig.
- **2026-12-03** — Nachschau (Nachtlauf i, Retro Sprint 1), am Stand `2ead30b5`, kein Befund an diesen Prüfpunkten:
  AK 1 – `SchoolAccountController.cs:18-19` trägt `[Authorize(Roles = Roles.Supervisor)]` und `ChildOwnershipFilter` auf
  allen sieben Actions; AK 2 – `SchoolHomeworkService.Map` gibt kein Passwortfeld aus, `WebUntisLogin.ToString`
  (`WebUntisConnector.cs:43`) lässt es weg, die Connector-Meldungen nennen nur Status/Code; AK 3 – gelesen wird nur über
  `protector.Unprotect(account.ProtectedPassword)`; AK 4 – Geschwister-Filter `h.ElementIds.Contains(account.StudentId)` und
  „verpasst“ = `!Completed && kein Haken && DueOn < heute` in `FetchAsync`; AK 5 – `SchoolConnectorException` wird in
  `WithSchoolLoginAsync` auf `school_login_failed` (409) bzw. `school_unreachable` (502) abgebildet, der Parser verwandelt
  `JsonException`/`InvalidOperationException`/`FormatException` in „unreachable“. AK 6 (echter Abruf) ist ein Heimnetz-Schritt
  und nicht nachgeprüft.
