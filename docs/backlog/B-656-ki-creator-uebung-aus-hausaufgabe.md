---
tags: [typ/story, status/abgenommen, bereich/agent, rolle/creator]
aliases: [KI-Creator aus Hausaufgabe, create --homework]
status: abgenommen
prio: P2
art: Wunsch
groesse: M
wo: backend
migration: nein
vertragsbruch: nein
quelle: B-651
grund: ""
ersetzt_durch: []
nachgeschaut: "2026-12-01"
wartet_auf: "Vater: echter Abruf mit Friedrichs WebUntis-Zugang im Heimnetz (homework --child 2, create --homework … --dry-run)"
---

# B-656 · KI-Creator: Übung aus einer WebUntis-Hausaufgabe erzeugen (`homework`, `create --homework`)

Dies ist der KI-Creator-Teil aus [B-651](B-651-webuntis-hausaufgaben-als-pflicht.md). Die Story hängt an der
API aus [B-654](B-654-webuntis-connector-backend.md). Die Methoden dafür in `Pugling.Client` entstehen hier.

## User Story

Als **Creator** möchte ich mit dem KI-Creator aus einer offenen Hausaufgabe meines Kindes eine Übung im
Katalog erzeugen. Den Übungstyp wähle ich selbst; in den Plan übernehme ich sie wie bisher mit `assign`.

## Ist-Stand am Code

Steht mit Belegen (`Datei:Zeile`) in [B-651 → Ist-Stand am Code](B-651-webuntis-hausaufgaben-als-pflicht.md#ist-stand-am-code)
(Stand `main` 2adb3744, 2026-11-18). Vor dem Bauen gegen den dann aktuellen Code prüfen. Für diese Story
nachgesehen am 2026-11-19:

- Die Verben des Agenten laufen über einen `switch` in `AgentCommands.RunAsync`
  (`backend/Pugling.Agent.Creator/AgentCommands.cs:199-229`); `homework` fehlt.
- `--topic` landet als `GenerationRequest.Topic` im Briefing
  (`AgentCommands.cs:562`, `backend/Pugling.Agent.Creator/Briefing/BriefingBuilder.cs:118`).
- Die Reihe kommt heute aus Profil oder Buch des Kindes (`BestProfileForChildAsync`, `AgentCommands.cs:666`;
  `SeriesOfChildsBookAsync`, `:620`). Ein Fach als Ausgangspunkt gibt es dort nicht, aber der Client kann Profile
  nach Fach filtern (`CreatorApi.MatchProfilesAsync(childId, subjectId)`, `backend/Pugling.Client/CreatorApi.cs:141`).
- Die Unit wählt der Agent über das aktuelle Lehrbuch des Kindes (`CurrentUnitOfChildAsync`, `AgentCommands.cs:590`).
- Fehler des Servers und Bedienfehler fängt `Program` lesbar ab (`AgentUsageException`, `PuglingApiException`,
  `backend/Pugling.Agent.Creator/Program.cs:48-73`).
- `Pugling.Client` kennt noch keinen Hausaufgaben-Aufruf (nicht gefunden); `SupervisorApi` ist die Stelle
  (`backend/Pugling.Client/SupervisorApi.cs:8`).

## Entscheidungen

Übernommen aus [B-651 → Entscheidungen](B-651-webuntis-hausaufgaben-als-pflicht.md#entscheidungen) (vom Vater im
Dialog bestätigt). Hier tragen vor allem 8 (die Reihe kommt über `subjectId`) und 9 (Hausaufgabe als Eingabe der
bestehenden `create`-Pipeline, C# entscheidet).

_Stellvertretend entschieden im Vorbereitungslauf 2026-11-19 (Sonnet), unbestätigt (gilt für 10 bis 13)._

- Entscheidung 10: **„Offen“ heißt: nicht erledigt, also einschließlich verpasster Aufgaben; verpasste tragen die Marke
    `verpasst`.** Begründung: WebUntis setzt `completed` nicht verlässlich (im November standen alle 14 Aufgaben
    auf `false`), eine Aufgabe, die der Vater als Stoff will, bleibt Stoff. Verworfen: nur noch nicht fällige
    Aufgaben. Kosten: die Liste enthält Altlasten, begrenzt durch den Zeitraum (Nr. 11). Ausgeschlossener Fall:
    eine verpasste Aufgabe, aus der man keine Übung mehr erzeugen kann; die User Story verlangt das nicht.
- Entscheidung 11: **Der Zeitraum ist vorgegeben: 14 Tage zurück bis 30 Tage voraus, mit `--from`/`--to` (`yyyy-MM-dd`)
    überschreibbar.** Begründung: Der Probe-Login hat ±30 Tage geholt (Verlauf von B-654), die Rückschau kürzer,
    weil alte verpasste Aufgaben keinen Stoff mehr liefern. Verworfen: kein Vorgabezeitraum, Pflichtangabe.
    Kosten: eine ältere Aufgabe braucht `--from`. Ausgeschlossener Fall: `create --homework` mit einer Id, die nur
    außerhalb des Vorgabezeitraums liegt, scheitert ohne `--from` mit „nicht gefunden“.
- Entscheidung 12: **`create --homework` holt die Aufgabe live (Entscheidung 4 aus B-651: keine Kopie) und nimmt Text und
    Bemerkung als Thema ins Briefing; Lehrkraft und Kindname bleiben draußen. `--homework` zusammen mit
    `--topic`, `--words` oder ohne `--child` ist ein Bedienfehler.** Begründung: Der Aufgabentext ist die einzige
    Stoffquelle, ein zweites Thema würde ihn überschreiben oder verwässern; Namen gehören nicht in ein Prompt.
    Verworfen: Text und `--topic` verketten. Kosten: Wer beides will, schreibt das Thema selbst. Ausgeschlossener
    Fall: eine Aufgabe mit Wortliste vom Vater; dafür gilt weiter `create --words`.
- Entscheidung 13: **Die Reihe kommt aus dem Fach der Aufgabe, über das bestehende Profil-/Buchverfahren mit `subjectId` als
    Filter. Passt keine oder mehr als eine Reihe, ist das ein Bedienfehler mit dem Hinweis auf `--series`.**
    Begründung: Das ist das Verfahren aus B-473 bis B-519; ein zweiter Weg zur Reihe wäre die geratene Schublade,
    die dort gerade abgestellt wurde. Verworfen: die erste Reihe des Fachs nehmen. Kosten: Kinder mit zwei Büchern
    im Fach müssen `--series` angeben.

## Akzeptanzkriterien

Aus B-651 Nummer 7, ausgearbeitet; je Kriterium die Änderung, die es rot macht.

1. `homework --child <id>` listet die offenen Aufgaben (Entscheidung 10, 11) mit WebUntis-Id, Fach, Fälligkeit,
   `verpasst`-Marke und dem Text. Rot macht es: das Verb entfernen (`Unbekanntes Kommando`) oder die erledigten
   Aufgaben mitlisten.
2. `create --type <Typ> --child <id> --homework <id>` erzeugt die Übung in der Reihe, die zum zugeordneten Fach
   gehört (Entscheidung 13), und der Aufgabentext steht im Briefing, das das Modell bekommt. Rot macht es:
   `--homework` ignorieren (Thema leer) oder die Reihe aus dem ersten Buch des Kindes raten statt aus dem Fach.
3. Eine Aufgabe ohne zugeordnetes Fach bricht mit einer verständlichen Meldung ab; es gibt weder einen Modellaufruf
   noch einen angelegten Eintrag im Katalog. Rot macht es: die Prüfung weglassen (die Übung entstünde in einer
   geratenen Reihe).
4. Eine unbekannte Aufgaben-Id, ein `--homework` zusammen mit `--topic` oder `--words` und `--homework` ohne
   `--child` sind Bedienfehler (`AgentUsageException`) und legen nichts an (Entscheidung 12). Rot macht es: den
   Fehlerzweig weglassen (Exception anderer Art oder eine Übung ohne Thema).
5. Das Briefing enthält weder den Namen der Lehrkraft noch den des Kindes aus der Hausaufgabe. Rot macht es:
   `Lehrkraft` ins Thema schreiben.
6. Ein `school_login_failed` oder `school_unreachable` der API endet als lesbare Meldung ohne Stapelspur. Rot
   macht es: die Ausnahme in `homework` abfangen und verschlucken oder umpacken.

## Schätzung

**Größe: M.** Anker ist der Batch-Pfad im `MediaSelector` (B-03): ein neuer Pfad in einem bestehenden System. Ein
Verb, ein Schalter in `create` samt Reihenwahl über das Fach, eine Client-Methode, keine neue Struktur. Nicht S,
weil die Reihenwahl das heikelste Stück des Agenten berührt (B-473, B-481, B-506, B-510, B-519 sind alle
Korrekturen daran).

- **`migration: nein`.** Der Agent hat keine Datenhaltung, und diese Story berührt kein Schema.
- **`vertragsbruch: nein`.** Die DTOs entstehen in B-654 (Hausaufgabe samt `subjectId?`). Hier kommt nur eine
  Methode in `Pugling.Client` dazu, additiv. `Pugling.Contracts` ändert sich in dieser Story nicht.
- **`wo: backend`.** Die Agent-Projekte liegen unter `backend/`; kein Frontend. (Der Vater-Web-Teil ist
  [B-655](B-655-webuntis-hausaufgaben-vater-web.md).)

**Abhängigkeit:** B-656 braucht **B-654** (Endpunkt `supervisor/children/{childId}/school-homework`, DTO und den
Fake-Connector in der Testfabrik), und zwar mindestens bis zur Abnahme des Endpunkts. **B-655 ist keine
Voraussetzung**: beide hängen unabhängig an B-654, und der Agent ruft den Endpunkt wie das Vater-Web.

### Risiken

1. **B-654 liefert die Felder noch nicht verbindlich.** Die Schätzung nimmt die Liste aus B-654 AK 4 an (Id, Fach,
   `subjectId?`, Lehrkraft, Aufgabedatum, Fälligkeit, Text, erledigt, verpasst). Die **Bemerkung** (`remark`)
   fehlt dort, obwohl B-651 sie in der Lücke nennt; fehlt sie im DTO, nimmt Entscheidung 12 nur den Text.
2. **Die Reihenwahl ist fehleranfällig.** `BestProfileForChildAsync` filtert heute nicht nach Fach
   (`AgentCommands.cs:666`); der Filter über `MatchProfilesAsync(childId, subjectId)` ist neu verdrahtet, und
   dieselbe Stelle hat fünf Fixes hinter sich. Gegenmaßnahme: ein Test je Verzweigung (keine, eine, mehrere Reihen
   im Fach).
3. **Fremder Text im Prompt.** Der Aufgabentext kommt von der Schule und geht ins Briefing. Er ist Daten, keine
   Anweisung; die feste Regelfolge des Briefings (`Persona`/`Didactics` vor dem Regelblock) bleibt davor. Das Modell
   läuft lokal (Ollama), es verlässt also nichts das Haus.
4. **Seitenverweise geben keinen Stoff** („S. 80 Nr. 1+2“), wie B-651 Entscheidung 9 festhält. Das Ergebnis ist
   dann eine Übung zu einem dünnen Thema; die Auflösung über das Buch-Markdown ist eine Folge-Story.
5. **Live-Abruf in `create`.** Ist die Schule nicht erreichbar, scheitert `create --homework` (nicht `create`
   allgemein). Gewollt (Entscheidung 4 aus B-651).

### Angriffsplan

1. **Client:** `SupervisorApi.GetSchoolHomeworkAsync(childId, from, to, ct)` als einzeilige Methode über die DTOs
   aus B-654 (`backend/Pugling.Client/SupervisorApi.cs`).
2. **Verb `homework`:** neuer Zweig in `AgentCommands.RunAsync`; `--child` Pflicht, `--from`/`--to` mit
   Vorgabezeitraum; Ausgabe wie `profiles` als schmale Tabelle. Offen heißt nicht erledigt.
3. **`create --homework`:** in `BuildRequestAsync` die Aufgabe laden, Bedienfehler prüfen (AK 3, 4), Thema aus Text
   (und Bemerkung) setzen, die Reihe über das Fach der Aufgabe wählen (Profile mit `subjectId`, sonst
   `SeriesOfChildsBookAsync`).
4. **Hilfetext und Doku:** `PrintUsage` (`AgentCommands.cs:858`), `backend/Pugling.Agent.Creator/README.md`,
   `backend/Pugling.Agent.Creator/CLAUDE.md` und der Skill `ki-creator` kennen die neuen Optionen.
5. `dotnet build Pugling.sln` und `dotnet format Pugling.sln` vor dem Commit.

### Testweg

- Neue Klasse `HomeworkAgentTests` in `backend/Pugling.Api.Tests` (Nachbar `CreatorAgentTests`; dort liegt der
  Aufbau `BuildAgent` und `Commands` mit dem `FakeChatClient`), gegen den **Fake-Connector aus B-654** in der
  Testfabrik: Liste (AK 1), Übung in der Reihe des Faches mit dem Text im Briefing (AK 2, den Prompt liest man am
  `FakeChatClient`), Aufgabe ohne Fach legt nichts an (AK 3), Bedienfehler (AK 4), kein Lehrkraftname im Prompt
  (AK 5), Fehlercode der API als lesbare Meldung (AK 6).
- Kein E2E im Frontend: die Story berührt keine Oberfläche.
- `/smoke-test` gibt es für den Agenten nicht; stattdessen ein Probelauf `homework --child <id>` und
  `create --dry-run --homework <id>` gegen das Heimnetz, sobald B-654 mit dem echten Zugang läuft.
- Vor der Abnahme: Agent `pugling-reviewer`.

## Verlauf

- **2026-11-18** — angelegt durch Teilen von B-651 beim Schätzen (Vater: Variante A, drei Stories nach
  Schicht); Entscheidungen aus B-651 übernommen, damit auf `gegrillt`.
- **2026-11-19** — geschaetzt (Vorbereitungslauf, Sonnet): M, backend, keine Migration, kein Vertragsbruch;
  hängt an B-654, nicht an B-655. Das eine Akzeptanzkriterium aus B-651 in sechs zerlegt, je mit roter Änderung.
  Entscheidungen 10 bis 13 (offen, Zeitraum, Thema, Reihe) stellvertretend, unbestätigt (`wartet_auf`).
- **2026-11-19** — Entscheidungen 10 bis 13 bestätigt; baubar erst nach B-654. Stellvertretend auf Anweisung des Nutzers („nimm für alle Fragen deine Empfehlung“): die Empfehlung der Sonnet-Entscheidungen wurde übernommen.
- **2026-11-29** — Nachtlauf Spur d ([Protokoll](../pm-sitzung-2026-11-29-d.md)): **angehalten, nicht gebaut.** Auf `main`
  (d7568d4e) gibt es weder den Endpunkt `school-homework` noch sein DTO (`grep SchoolHomework` über `backend/` und
  `frontend/src`: 0 Treffer); B-654 steht auf `geschaetzt` und gehört der parallelen Spur b. Ohne ihn fehlen Vertrag und
  Fake-Connector für den Testweg. Baubar nach dem Merge von B-654.
- **2026-12-01** — Nachtlauf Abend ([Protokoll](../pm-sitzung-2026-12-01-nachtlauf-abend.md)), Sprint A: **gebaut.** B-654 liefert Endpunkt
  und DTO auf `main` (`SchoolAccountController.cs:54`, `SchoolHomeworkResponse` in `SchoolDtos.cs`, Bemerkung `Remark` ist dabei – Risiko 1
  entfällt), `wartet_auf` geleert. Client `SupervisorApi.GetSchoolHomeworkAsync`, Verb `homework`, `create/briefing --homework`,
  `CommandLine.RequiredLong` (WebUntis-Ids sind `long`). Ort und Stoff entscheidet weiter nur `BuildRequestAsync`: die Reihe aus dem Buch
  des Kindes im Fach der Aufgabe (`SeriesOfHomeworkAsync`, gewertet am Fach der Reihe), das Profil wählt das Briefing
  (`ResolveProfileAsync` mit `subjectId`). Keine Migration, kein Vertragsbruch.
  - AK 1, offene + verpasste, erledigte nicht, Vorgabezeitraum → `HomeworkAgentTests.cs:108` (`Homework_Listet_Offene_Mit_Verpasst_Marke_Ohne_Erledigte`);
    Mutanten M1 (Verb weg), M2 (Filter weg), M3 (Marke an `Completed`), M4 (−7 statt −14 Tage) → rot.
  - AK 2, Buch im Fach statt erstes Buch, Text + Bemerkung als Thema → `:140`; das fremde Fach steht im Setup **zuerst**. M7 (Lehrkraft ins
    Thema), M8 (Bemerkung weg), M9 (Fachvergleich weg), M14 (Hausaufgaben-Reihe übergangen), M15 (`Topic` nur aus `--topic`) → rot.
  - Entscheidung 13, mehrere Bücher im Fach → `:169`; M10 (`>= 1` statt `1`) → rot. Keines im Fach → `Create_Homework_Ohne_Buch_Im_Fach_Ist_Bedienfehler`, R3.
  - AK 3, Aufgabe ohne Pugling-Fach, kein Modellaufruf → `Create_Homework_Ohne_Fach_Bricht_Vor_Dem_Modell_Ab`; M6 → rot. Der Ausweg der
    Meldung (Fach gleichen Namens anlegen) wird im selben Test **gegangen**: danach fällt die Fach-Sperre, die nächste ist „kein Lehrbuch“.
  - AK 4, je Fall (unbekannte Id, `--topic`, `--words`, ohne `--child`) → Theorie `Create_Homework_Bedienfehler`; M5, M12, M13, M11 → je der eigene Fall rot.
  - AK 5, kein Lehrkraftname im Prompt → `:140` mit eindeutigem Namen; M7 → rot. (Der Kindname kommt wie immer über `ChildFacts` ins
    Briefing, nicht aus der Hausaufgabe – außerhalb dieser AK, Modell lokal.)
  - AK 6, `school_login_failed`/`school_unreachable` kommen als `PuglingApiException` mit Code aus dem Verb → Theorie `Homework_Schulfehler_Kommt_Als_Api_Fehler_Mit_Code`.
  - Mutanten-Probe (`mutant-probe.py`, Debug, Filter `HomeworkAgentTests`), vor den Review-Fixes: **15 von 15 rot** am benannten Test, Grundlinie
    vorher und nachher grün. Tabelle: M1 `AgentCommands.cs:217`, M2 `:324`, M3 `:334`, M4 `:345`, M5 `:359`, M6 `:363`, M7 `:375`, M8 `:376`,
    M9 `:397`, M10 `:401`, M11 `:619`, M12 `:623`, M13 `:623`, M14 `:651`, M15 `:694` – alle „red | red“.
  - **Review `pugling-reviewer`:** keine Blocker, AK 1–6 erfüllt. Vier 🟡 (alle behoben, Fund-Zähler Sprint A: 4): (1) `--homework --profile <P>`
    überging die Reihe des Profils und ließ das Briefing ein nie getipptes `--series` nennen → `HomeworkSeriesOfProfileAsync`: ein Profil mit Reihe
    im Fach der Aufgabe entscheidet das Buch, sonst Bedienfehler mit „lass --profile weg“ vor dem Briefing; Test
    `Create_Homework_Mit_Profil_Nimmt_Dessen_Reihe_Oder_Nennt_Den_Widerspruch`. (2) `plan`/`exam` nahmen `--homework` still an → beide lehnen es
    ab (`RefuseHomework`), Test `Buendel_Verben_Lehnen_Homework_Ab`; die Story nennt nur `create`, eine Klausur oder ein Plan aus einer
    Hausaufgabe ist unentschieden. (3) Fach-Sperre ohne gangbaren Ausweg → Meldung nennt „Fach mit genau diesem Namen anlegen“, Test geht ihn.
    (4) Zweig „kein Buch im Fach“ ungetestet → Test ergänzt. 🟢 ohne Zählung: Meldung nennt auch `--to`; `homeworkChild` ohne `!`; Test für
    `--from`/`--to` und „from nach to“ (`Homework_Zeitraum_Laesst_Sich_Ueberschreiben`). Zurückgestellt (🟢, ohne Zählung): `--series` mit einem
    Buch eines anderen Fachs bleibt erlaubt (der Nutzer nennt den Ort selbst); die 403/404-Behandlung in `SeriesOfHomeworkAsync` ist praktisch tot.
  - Rollengang Creator: Ersatz, benannt. Der Weg läuft im Test durch den echten In-Process-Server mit Fake-WebUntis; dazu der echte Agenten-Prozess
    gegen die Kopie auf `:5206`: `homework --child 1` → „Die Pugling-API antwortete mit 409 (school_account_missing)“, die Bedienfehler lesbar.
    Einen echten WebUntis-Abruf hat der Lauf nicht: die echte DB trägt keinen Schulzugang. **Vom Vater noch zu klicken:** `homework --child 2`
    und `create --child 2 --type Cloze --homework <id> --dry-run` im Heimnetz, sobald Friedrichs Zugang eingetragen ist.
  - Verifikation: Nachprobe der Review-Fixes R1 (`AgentCommands.cs:683`), R2 (`:434`), R3 (`:404`), R4 (`:347`), R5 (`:345`) – 5 von 5 rot
    am benannten Test, Grundlinie grün. Volle Suite (Release, gemeinsamer Stand mit den Sprints B/C): **3051/3051 bestanden**, aber
    `dotnet test` endet mit Exit 1 durch eine `Test Assembly Cleanup Failure` (`Xunit.Sdk.TestPipelineException`) – dieselbe Meldung stand schon
    in der Grundlinie vor dem ersten Edit, liegt also außerhalb dieses Diffs (eigene Story, siehe Protokoll). `HomeworkAgentTests` 15/15,
    `dotnet format Pugling.sln --verify-no-changes` sauber. **Abgenommen**; der echte WebUntis-Abruf bleibt beim Vater (`wartet_auf`).
- **2026-12-01** — Nachschau (Retro Sprint B): kann `HomeworkTopic` an einem `null`-Text scheitern? Der Text entsteht nur in `WebUntisHomeworkParser.cs:52` (`text.Trim()`) und läuft über `SchoolHomeworkService.cs:151` in den nicht nullbaren Vertrag `SchoolDtos.cs:41`. Kein Fund.
- **2026-12-01** — Vater bestätigt: `--homework` nur bei `create`; `plan` und `exam` lehnen es zu Recht ab. Offen bleibt nur der Probelauf im Heimnetz, sobald Friedrichs WebUntis-Zugang in der echten DB eingetragen ist.
