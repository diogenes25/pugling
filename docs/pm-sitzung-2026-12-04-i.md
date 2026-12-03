---
tags: [typ/protokoll, bereich/pm, bereich/hausaufgaben]
---

# PM-Sitzung: Nachtlauf i – WebUntis-Fachkürzel auf Pugling-Fächer

**Datum:** 2026-12-03 (Lauf „2026-12-04-i“)  ·  **Moderation:** PM
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Eine aus WebUntis übernommene Hausaufgabe hängt am richtigen Pugling-Fach, auch wenn die Schule nur ein Kürzel
führt (B-1444); danach, falls Platz, B-1320 (Doku-Defekt).

Auftrag: Spur i der vier parallelen Nachtläufe (i, j, k, l) in eigenem Worktree, Branch `claude/nachtlauf-2026-12-04-i-74c2c8`.
Freigaben 1–13 aus [nachtlauf.md](nachtlauf.md) gelten. Kein Push, kein Merge nach `main`. Neue Ids nur B-1500 bis B-1509.

## Runde 1 — Prüfung am Code (Refinement)

| Story | Art / Stufe | Befund am Code | Ausgang |
| --- | --- | --- | --- |
| B-1444 | Wunsch / `geschaetzt` | Ist-Stand stimmt: `SchoolHomeworkService.cs:125` schlägt `h.Subject.Trim()` im Namenswörterbuch nach (`SubjectIdsByNameAsync`, `:224`); `WebUntisConnector.FetchHomeworkAsync` (`:119-134`) ruft nur `api/homeworks/lessons`. Der Import (`SchoolHomeworkImportService.cs:28`) liest dieselbe Live-Liste – die Zuordnung hat damit **eine** Senke, die Abbildung in `SchoolHomeworkService.FetchAsync`. | baubar (Freigabe 8); AK 3 braucht den Datenschritt an der echten DB → nicht in diesem Lauf |
| B-1320 | Defekt / `idee` | Stimmt: `backend/Pugling.Api/CLAUDE.md` nennt beim Einziehen keine Grenze (siehe Sprint 2). | autonom grillbar (Freigabe 1) |

**Berührung fremder Themen:** `WebUntisConnector.cs` trägt auch den Stundenplan-Abruf (B-1445). Der Diff bleibt in
`FetchHomeworkAsync` und einer neuen privaten Methode; `FetchTimetableAsync`, `WebUntisTimetableParser` und
`SchoolTimetableService` (eigene Abgleichregel „Langname zuerst“) bleiben unberührt. `SubjectIdsByNameAsync` wird vom
Stundenplan mitgenutzt und bleibt unverändert.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Vater sieht in der Hausaufgaben-Kontrolle eine Aufgabe, die WebUntis unter dem Kürzel „L“ führt, am Fach
Latein – und eine Kunst-Aufgabe ohne Pugling-Fach mit „Kunst:“ statt „Ku:“ im Text.

**Umfang:** B-1444.

**Entwickler-Brief:**

- **Ziel:** `getSubjects` in derselben WebUntis-Sitzung nach dem Hausaufgaben-Abruf; jede `WebUntisHomework` trägt die
  Langnamen ihres Kürzels (`LongNames`, leer ohne `getSubjects`). Die Abgleichregel sitzt an der einen Senke
  `SchoolHomeworkService.FetchAsync`: erst Rohname, sonst die Langnamen; treffen diese verschiedene Fächer → kein Fach.
  `Subject` der Antwort = einziger Langname, sonst Rohname. Der Import gruppiert und präfixiert schon nach `Subject` der
  Antwort und zieht ohne eigene Regel mit.
- **Quelle der Wahrheit:** `getSubjects` der Schule, bei jedem Abruf neu (Entscheidung 5, kein Zwischenspeicher).
- **Robustheit (AK 4):** `getSubjects` nach dem Hausaufgaben-Abruf; HTTP-Fehler, RPC-`error`, fremde Form und eigene
  Zeitüberschreitung → leere Langnamen, Abruf läuft. Nur der Abbruch des Aufrufers bleibt ein Abbruch.
- **Nachbarn der Senke:** weitere Schreiber von `Homework.SubjectId` aus WebUntis: nur der Import (`:45`), der die Antwort
  liest. Weitere Leser von `SubjectIdsByNameAsync`: `SchoolTimetableService.cs:40` (unverändert). Regel am selben Ausgang,
  die etwas zurückhält: der Präfix nur ohne Fach (`SchoolHomeworkImportService.cs:94`), leerer Fachname ohne Präfix.
  Lazy-Vorbedingung: keine.
- **Wächter-Checkliste:** keine neue Route, kein neuer Fehlercode, kein neuer Routenparameter-Typ, kein Datum in einer
  Meldung, keine neue Beziehung, **keine Migration**. Vertrag: nur die `///`-Doku an `SchoolHomeworkResponse.Subject`/
  `SubjectId` ändert ihren Text (kein Feld).
- **Vorhergesagte Bestandstests (Freigabe 13):** `WebUntisConnectorTests.cs:111` erwartet genau 3 Anfragen
  (authenticate, homeworks, logout) – mit `getSubjects` sind es 4; die Zeile wird auf 4 und den RPC-Namen nachgezogen.
- **Testweg:** wie Story (`WebUntisConnectorTests`, `SchoolHomeworkTests`, `SchoolHomeworkImportTests`); Rollengang an einer
  Kopie (`kopie-server.sh`, `:5201`) mit dem Fake geht nicht – WebUntis ist dort echt erreichbar nur mit den echten
  Zugängen; Ersatz siehe „Runde 1 — Re-Review / Abnahme“.

## Iteration 1 — umgesetzt

- **Backend:** `WebUntisConnector.FetchHomeworkAsync` fragt nach den Hausaufgaben in derselben Sitzung `getSubjects`
  (`FetchSubjectLongNamesAsync`; ohne Hausaufgaben kein Zusatzaufruf). `WebUntisHomeworkParser.ParseSubjects` wirft nie.
  `WebUntisHomework.LongNames` trägt die Langnamen des Kürzels. Die Regel sitzt an der einen Senke
  `SchoolHomeworkService.MatchSubject`; der Import zieht über die Antwort mit, ohne eigene Änderung.
- **Vertrag:** kein Feld neu, nur die `///`-Doku an `SchoolHomeworkResponse.Subject`/`SubjectId` (und damit
  `docs/openapi/v1.json`). Keine Migration.
- **Tests:** 4 neue Connector-Fälle (davon eine Theorie mit 6 Fehlerformen), 1 Live-Listen-Fall mit 6 Teilfällen, 1
  Import-Fall; `WebUntisConnectorTests.cs:111` wie im Brief vorhergesagt von 3 auf 4 Anfragen nachgezogen (Freigabe 13,
  ohne Zählung). Gezielt: `WebUntisConnectorTests|SchoolHomework|SchoolTimetable` 82 grün vor den 🟢-Nachträgen.
- **Mutanten:** 14 von 14 rot nach dem letzten Edit (Tabelle in B-1444), Grundlinie grün.
- **Volle Suite** (Worktree, `dotnet test Pugling.sln -c Release`): **3336 bestanden, 0 fehlgeschlagen**, `exit=1` allein
  durch `EndpointCoverageGuard`: 360 Actions berührt, Ratsche 357. Das ist schon auf `HEAD` (`f3c4c208`) so – die Ratsche
  stammt aus `84cf9253`, danach brachten `2331ee92` und `418e8115` drei Routen. Dieser Diff berührt keinen Controller;
  außerhalb des Diffs, nicht nachgezogen (sonst kollidiert es beim Merge mit den Nachbarspuren), an die Orchestrierung
  gemeldet.

**Review (`pugling-reviewer`), Zähler Sprint 1: 0.**

| Fund | Stufe | Ausgang |
| --- | --- | --- |
| `SchoolHomeworkService.cs:238` liest `>= 1` | 🔴 | **kein Fund**: der Reviewer las die Datei, während Mutante M2 lag; nach der Probe steht `== 1` (gelesen). |
| Anzeige und Fach können auseinanderlaufen (Rohname trifft Fach A, einziger Langname heißt B) | 🟡 | nicht geändert: Entscheidung 6 sagt wörtlich „Langname, wo es einen gibt“. Frage 2 an den Vater. Keine Code-Änderung → keine Zählung. |
| Stundenplan prüft Langname vor Kurzname (Gegenrichtung zu Entscheidung 1) | 🟢 | gemeldet; gehört zu B-1445 (fremde Spur), nicht angefasst. |
| Leerer Rohname ohne Test; Rückfall nimmt den ungetrimmten Namen | 🟢 | ohne Zählung behoben (Fall 25 als Absichtserklärung, Rückfall = getrimmter Rohname). |
| Klassen-Doku-Zeile 170 Zeichen | 🟢 | ohne Zählung umbrochen. |

## Runde 1 — Re-Review / Abnahme

- **Vater (Supervisor) – Ersatz-Rollengang:** der Kopie-Server (`kopie-server.sh`) könnte WebUntis nur mit den echten
  Zugangsdaten der Söhne erreichen; ein Login an der Schule aus einem unbeaufsichtigten Lauf ist nicht gefahren worden.
  Belegt stattdessen durch die Integrationstests gegen den echten Server-Stack mit Fake-Connector: die Live-Liste
  `GET …/school-homework` zeigt „L“ als Latein mit `subjectId` (AK 5) und Mehrdeutiges ohne Fach (AK 6); der Import
  `POST …/school-homework/import` hängt „L“ ohne Präfix ans Fach (AK 1) und schreibt „Kunst:“ statt „Ku:“ (AK 2).
  **Ausgang: geliefert, wartet auf einen Menschen** – Import am echten Bestand nach dem Heimnetz-Start und der Datenschritt
  „Mathe“ → „Mathematik“ (AK 3). B-1444 bleibt darum `in-arbeit` mit `wartet_auf`.
- **Sohn:** Regressionszeuge – kein Pfad des Sohns im Diff (nur Supervisor-Services, Tests, Doku); seine Bestätigung
  „Ja, erledigt“ läuft über dieselbe Import-Zeile, `SchoolHomeworkImportTests` grün in der vollen Suite.
- **Creator:** Regressionszeuge – kein Creator-Pfad im Diff; `Subject` bleibt global, nichts wird angelegt (Entscheidung 3).

## Sprint 2 — Ziel & Umfang

**Sprint-Ziel:** Ein Entwickler liest in `backend/Pugling.Api/CLAUDE.md`, dass das Einziehen je Buchung −1000…1000 (nie 0)
begrenzt ist und einen Grund braucht, ohne in den Controller zu sehen.

**Umfang:** B-1320 (Defekt, autonom gegrillt nach Freigabe 1; Entscheidungen in der Story).

**Entwickler-Brief:** reine Doku, ein Satz; die Datei liegt schon vor der Story 3831 B über Budget – sie darf nicht wachsen
(Entscheidung 2). Keine Wächterzeile, kein Test, keine Migration.

**Ergebnis:** Satz umgeschrieben, `wc -c` 16831 → 16809 B, AK 1 gegen `ChildrenController.cs:44-45, :390-394` gelesen,
Reviewer bestätigt. Rollengang entfällt als Gang (kein Verhalten, keine Oberfläche), in der Story benannt. **abgenommen**
(`93c559f7`, Story `6de0cf63`). Zähler Sprint 2: 0.

## Retrospektive

**Nachschau:** B-654 (WebUntis-Connector, die Naht, die B-1444 erweitert) nachgesehen am Stand `2ead30b5` – AK 1–5 je mit
Prüfpunkt in ihrem Verlauf, kein Befund; AK 6 (echter Abruf) nicht nachprüfbar. `nachgeschaut: 2026-12-03` gesetzt.
Index: Nachgeschaut 630 von 721.

- **Was die eigenen Tore durchgelassen hätten:** der Reviewer bekam einen Arbeitsbaum mit liegender Mutante und meldete sie
  als 🔴. Hier aufgefangen, weil ich die Probe kannte – ein Lauf, der dem Fund geglaubt hätte, hätte eine korrekte Zeile
  „repariert“ und einen Fund gezählt. Ursache ist mein Ablauf: Review und Probe parallel gestartet, um Zeit zu sparen.
- **Von außen:** nichts – kein Befund aus `anmerkungen` oder vom Nutzer in diesem Lauf.
- **Prämisse geprüft:** `mutant-probe.py` hinterlässt während einer Mutante keine Markierung im Arbeitsbaum
  (Modul-Docstring, Ablauf Schritt 2: ersetzen, bauen, testen, zurückschreiben); `pm-loop` Step 5 verbietet Mutanten nur
  „while a reviewer builds“, nicht „while a reviewer reads“.
- **Vorschlag (nicht gelandet, Freigabe 3):** `mutant-probe.py` legt für die Dauer einer Mutante eine Datei
  `.mutant-probe-active` (Datei:Zeile der Mutante) in den Arbeitsbaum, und der Brief an `pugling-reviewer`/`frontend-reviewer`
  bekommt den Satz „liegt `.mutant-probe-active`, ist die genannte Zeile nicht zu bewerten“. Billiger, aber nur Prosa:
  in `pm-loop` Step 5 „never while a reviewer builds“ zu „never while a reviewer runs“ schärfen.
- **Bewusst ungedeckt:** die rote Endpunkt-Ratsche auf `main` – ein Merge, der Routen bringt, ohne die Ratsche
  nachzuziehen, fällt erst im nächsten vollen Lauf auf (zweites Mal nach dem 2026-12-01). Kein eigener Vorschlag hier; die
  Orchestrierung hat die Messung.

## Abschlussbericht

- **Branch:** `claude/nachtlauf-2026-12-04-i-74c2c8`, ungepusht, nicht nach `main` gemergt.
- **Abgenommen:** B-1320 (`93c559f7`, `6de0cf63`).
- **Gebaut, wartet auf den Vater:** B-1444 (`2ead30b5`), `in-arbeit` mit `wartet_auf` – alles Code-seitige belegt (14/14
  Mutanten rot, Reviewer ohne zählenden Fund); offen sind nur die Handgriffe am echten Bestand.
- **Testzahlen (gemessen):** volle Suite 3336 bestanden / 0 fehlgeschlagen, `exit=1` durch die schon auf `HEAD` rote
  Endpunkt-Ratsche (360 statt 357).
- **Migrationen:** keine.
- **Zähler:** Sprint 1: 0, Sprint 2: 0. Neue Story-Ids: keine vergeben.
- **Berührung fremder Themen:** `WebUntisConnector.cs` (trägt auch den Stundenplan-Abruf B-1445) – nur `FetchHomeworkAsync`
  und eine neue private Methode; Stundenplan-Code unverändert.

**Offene Fragen an den Vater:**

1. **B-1444, AK 3 / Entscheidung 2:** Freigabe für den Datenschritt in der echten DB – Sicherung, dann
   `PATCH creator/subjects/2` von „Mathe“ auf „Mathematik“? Danach nach dem Heimnetz-Start den Import je Kind auslösen und
   prüfen, dass Theodors „L“ an Latein (Fach 5) und Friedrichs Mathematik an Fach 2 hängt.
2. **B-1444, Anzeige (Review-🟡):** Trifft der Rohname ein Fach („Latein“), nennt die Schule für dieses Kürzel aber genau
   einen *anderen* Langnamen, zeigt die Liste heute den Langnamen neben dem Fach des Rohnamens (Entscheidung 6 wörtlich).
   Soll bei einem Treffer über den Rohnamen der Rohname angezeigt werden? An beiden echten Schulen kommt der Fall nach den
   Abrufen vom 2026-11-29 nicht vor.
3. **B-1444, Lesart Entscheidung 5:** Gebaut ist „kein Fach nur, wenn die Langnamen *zwei verschiedene* Fächer treffen“;
   trifft von zwei Langnamen nur einer ein Pugling-Fach, gilt dieser (am Alten Gymnasium etwa `d8` → „Deutsch“ /
   „Darstellendes Spiel“, solange es nur „Deutsch“ gibt). Passt das, oder soll jedes Kürzel mit mehreren Langnamen ohne Fach
   bleiben?
