# PM-Sitzung: Nachtlauf c – Probeklausur vor der Klassenarbeit, Klausurstoff-Abfragen

**Datum:** 2026-12-12  ·  **Moderation:** PM (autonomer Backlog-Lauf, Spur c von vier parallelen Spuren)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** B-249 (Probeklausur mit Notenprognose) am Code prüfen, schneiden und bauen; danach B-1610 (Klausurstoff zuerst:
Abfragen sparen) grillen, messen, umbauen.

Branch `claude/nachtlauf-2026-12-12-c-abdb9b`, Basis `main` `b38015cb` (Worktree sauber beim Start). Auftrag:
`docs/nachtlauf.md` → „Der Auftragstext“, Freigaben 1–13. Story-Ids dieser Spur: B-1750 bis B-1759. Server auf Port 5203,
Vite/E2E auf 5303. Revier: Probeklausur/Notenschlüssel an der Klassenarbeit, `PositionProgressService`/Klausurbündel. Der
Notizordner der Lauf-Familie war beim Start leer.

## Runde 1 — Prüfung am Code

- **B-249 trägt ohne B-248.** B-248 ist `verworfen`, aber als *geteilt*: alle fünf Teile (B-750, B-751, B-752, B-757, B-758)
  sind `abgenommen`. Was B-249 von B-248 brauchte, steht: die Bündel-Auflösung ist geteilt (`Services/Shared/ClassTestBundle.cs:12`,
  der Ist-Stand der Story „privat im Vater-Controller“ ist überholt), der Kind-Lesepfad steht
  (`Controllers/Student/ChildClassTestsController.cs`, `upcoming`/`readiness`), und der Notenschlüssel liegt seit B-740 in
  `Services/Shared/GradeKey.cs` mit `Grading:Thresholds` (`appsettings.json:44-47`, Kommentar nennt die Probeklausur).
- **B-249 ist faktisch XL.** Gebraucht werden: eine neue Lauf-Entität über mehrere Übungen mit Migration (das Test-Modell
  `TestAttempt` hängt an einer Position), drei bis vier Student-Routen mit eingefrorenem Cursor, eine Kind-Oberfläche, eine
  Vater-Anzeige und eine Schlüssel-Überschreibung je Klassenarbeit (zweite Migration). → Geteilt nach Freigabe 3:
  - [B-1750](backlog/B-1750-probeklausur-lauf-im-backend.md) Probeklausur-Lauf im Server – L, Migration, `geschaetzt`.
  - [B-1751](backlog/B-1751-probeklausur-beim-kind.md) Probeklausur beim Kind – M, `geschaetzt`.
  - [B-1752](backlog/B-1752-probe-prognose-neben-der-note.md) Prognose neben der Note beim Vater – **angehalten**, siehe
    Frage 1 unten.
  - [B-1753](backlog/B-1753-notenschluessel-je-klassenarbeit.md) Notenschlüssel je Klassenarbeit – **angehalten**, siehe
    Fragen 2 und 3.
- Die Ausführungs-Entscheidungen von B-1750/B-1751 stehen in den Stories (stellvertretend, unbestätigt). Keine wählt zwischen
  zwei Produktrichtungen; die eine, die das täte (welche Zahl „die Prognose“ ist), ist bewusst offen gelassen: der Server
  liefert je Tag die erste Runde, das Mittel bildet er nicht.

### Offene Fragen an den Vater

1. **B-1752:** Welche Zahl ist „die Prognose“ neben der echten Note – die erste Runde des **letzten** Probetags, das
   **Mittel** der ersten Runden aller Tage, oder alle Tage als Verlauf?
2. **B-1753:** Den Schlüssel je Arbeit als fünf Zahlenfelder (Grenzen für 1 bis 5) eingeben oder aus vorgefertigten
   Schlüsseln wählen?
3. **B-1753:** Gilt ein geänderter Schlüssel auch für schon geschriebene Proben? (Der Server speichert heute nur
   „richtig/gesamt“ und rechnet die Note beim Lesen – rückwirkend wäre damit der billige Weg.)
4. **B-1750/B-1752 (aus dem Review):** Wer die erste Probe des Tages nicht abgibt, hat heute keine Prognose – eine spätere
   Runde ersetzt sie nicht, die offene verfällt am nächsten Tag. Soll eine nicht abgegebene erste Runde stattdessen gewertet
   werden (offene Fragen als falsch)? Gebaut ist „verfällt“; Münzen hängen an keiner der beiden Lesarten.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Sohn kann vor seiner nächsten Klassenarbeit an deren Karte eine Probeklausur schreiben, eine Frage nach
der anderen, und sieht am Ende eine Prognose-Note und seine Fehler – ohne dass dabei eine Münze, eine Pflicht oder sein
Lernstand berührt wird.
**Umfang:** B-1750, B-1751.

**Entwickler-Brief:**

- *Quelle der Wahrheit:* `ProbeService` (neu, `Services/Student/`). Bündel nur über `ClassTestBundle.ExerciseIdsAsync`,
  „anstehend“ nur über `ClassTestReadinessService.Upcoming`, Note nur über `GradeKey.ShareToGrade` (genauer Anteil statt gerundeter Prozente) mit `GradingOptions`.
  Kartenbild über `PositionPlayService.CardFacets` (wie Mischrunde/Bonus), Hinweis bleibt weg; Wertung über
  `ExercisePreviewService.CheckAsync`. Die geprüfte Stufe einer Übung ohne Position: dieselbe Regel wie das Bonus-Training
  (`ExtraTrainingService.FormFor`, `:410-431`) – als gemeinsamer statischer Helfer herausgezogen, keine Kopie.
- *Drei Nachbarn:* Schreiber von `Klassenarbeit.Status`/`ScheduledDate` (Vater-PATCH, Löschen) – die Probe prüft „anstehend“
  beim Start, nicht beim Abgeben; Regeln, die an derselben Ausgabe schon etwas zurückhalten: Lösungsfeld-Regel
  (`ConventionGuardTests`), `Reveal` nur auf Anzeige-Stufen (`CardFacets`); der Lernstand (`ItemProgressService.RecordAsync`)
  wird **nicht** gerufen.
- *Guards:* neue Fehlercodes `class_test_not_upcoming`, `probe_completed`, `probe_out_of_order`, `probe_incomplete`,
  `probe_stale` (nachgetragen) →
  `GERMAN_PROBLEM_TEXT` (`frontend/src/lib/api.ts:181`); vier neue Routen → Ratsche `EndpointCoverageGuard.FullRunTouchedActions`
  +4 (vorhergesagt); neue Beziehungen (ProbeRun→Child, →Klassenarbeit, ProbeCard→Run, →Exercise) → Zeilen in den
  `SchemaGuardTests`-Listen, falls ein Tor sie verlangt (vorhergesagt); keine neuen Routenparameter-Typen (`int`).
- *Migration:* `ProbeRuns`/`ProbeCards`, an die Kette gehängt; an einer Kopie der echten DB proben.
- *Testweg:* `ProbeKlausurTests` je AK; Kind-UI mit Vitest, Rollengang als E2E-Spec gegen den Kopie-Server.

## Iteration 1 — umgesetzt

**Backend (API-First, B-1750).** Entitäten `ProbeRun`/`ProbeCard` (`Models/KlassenarbeitEntities.cs`), Migration
`20261212085752_ProbeKlausur` (rein additiv: zwei Tabellen, gefilterter Unique-Index „eine offene Runde je Arbeit“,
Concurrency-Token auf `Cursor`/`CompletedAt`). `Services/Student/ProbeService.cs` als einzige Senke: Bündel über
`ClassTestBundle`, „anstehend“ über `ClassTestReadinessService.Upcoming`, Kartenbild über `PositionPlayService.CardFacets`
(getippt, ohne Hinweis), Wertung über `ExercisePreviewService.CheckAsync` mit `ContentHash`-Prüfung, Note über
`GradeKey.ShareToGrade`. Die geprüfte Stufe einer Übung ohne Position kommt aus dem Bonus-Training – als geteilter Helfer
`ExtraTrainingService.FixedCheckedStage` herausgezogen, keine Kopie. Vier Routen unter
`student/children/{childId}/class-tests/{id}/probes` (`ChildProbesController`, Schreibwege nur `IsStudent`), fünf neue
Fehlercodes, `Probe:MaxQuestions` = 20, Client-Methoden.

**Frontend (B-1751).** Knopf „Probeklausur schreiben“ an `KlassenarbeitKarte` (nur mit Bündel, nicht in der Ansicht als
Kind), Seite `SohnProbe` (`/sohn/probe/:classTestId`, Muster `SohnMischrunde`: Ref-Gate, `useAction`, Fehlerkasten mit
Fokus), Ergebnis „Prognose: Note n“ mit Prozent, Tages-Satz und jeder Frage samt Lösung; deutsch/englisch.

**Tore** (vom Brief vorhergesagt, zählen nicht auf den Fünfer-Zähler): Ratsche `EndpointCoverageGuard` 364 → 368 (vier
Routen), drei Zeilen in `SchemaGuardTests` (Löschverhalten der neuen Fremdschlüssel), `GERMAN_PROBLEM_TEXT` für die neuen
Codes. Nicht vorhergesagt und behoben: `ConventionGuardTests.Sammlungs_Segment_Traegt_Hoechstens_Einen_Platzhalternamen`
(Routenparameter `{classTestId}` neben dem bestehenden `{id}` desselben Segments → in `{id}` umbenannt) – ein Wächterfund,
zählt nach Freigabe 11 auf den Zähler: **1**.

**Migrationsprobe** an einer Kopie der echten DB (`kopie-server.sh`, Port 5203): `20261212085752_ProbeKlausur` eingespielt,
Tabellen `ProbeRuns`/`ProbeCards` stehen. **Trockenlauf an den echten Zeilen:** die einzige anstehende Arbeit der Kopie
(Kind 3, „Mathe: Klassenarbeit“ am 16.12., vier Übungen, keine Tags) startet eine Probe mit **20** Fragen (Kappe greift),
erste Karte eine getippte Funktionsgleichung – keine Arbeit ohne Fach oder Bündel im Weg.

**Review** (`pugling-reviewer` + `frontend-reviewer`, lesend). Zählbare Funde: Backend 3 × mittel (als 🟡 gelesen),
Frontend 2 × 🟡. Mit dem Wächterfund (Freigabe 11, gilt als 🟡) steht Sprint 1 bei **6 – mehr als fünf: die Abbruchbedingung
der Nacht ist erreicht** (`docs/nachtlauf.md`, „Wann der Lauf endet“). B-1610 war zu diesem Zeitpunkt schon gebaut und
gemessen; es wird nur noch zu Ende geprüft und committet, keine weitere Story begonnen. Alle Funde behoben:

1. Eine Runde blieb stehen, wenn eine Übung (Kaskade löscht ihre Karten) oder ein Wort mitten in der Runde verschwand – die
   aktuelle Karte ist jetzt „die erste unbeantwortete nach Reihenfolge“, verschwundener Inhalt wird ohne Antwort übergangen.
2. Eine Runde, deren Übungen alle seit dem Start geändert wurden, ergab Note 6 als Tagesprognose – jetzt `null` ohne
   Prognose, die nächste gewertete Runde des Tages zählt (Entscheidung 9 in B-1750, Vertrag: `percent`/`forecastGrade`
   nullable, UI-Satz „ließ sich nicht werten“).
3. Doppelter Start mit offener Runde von gestern → 500 – der Start nutzt jetzt das wettlaufsichere `DiscardIfStaleAsync`.
4. 🟡 `no_checkable_content` sprach beim Kind von „dieser Übung“ – eigener Satz über die Klassenarbeit; dass der Knopf
   gar nicht erst erscheinen sollte, ist **B-1754** (bewusst draußen: das Sprint-Ziel gilt ohne ihn, die saubere Lösung ist
   ein Serverfeld und braucht eine Messung).
5. 🟡 Der Zweig „Ansicht als Kind“ war ungetestet – Fall ergänzt.
Kleinfunde mitgenommen: 404 statt „403 oder 404“ fest zugesichert, Leerzeile, Abschnitt in `api.ts`, Kommentar, Wortlaut
des Tages-Satzes. Bewusst gelassen und in B-1750 benannt: Absage mitten in der Runde; nicht abgegebene erste Runde (Frage 4).

**B-1610.** `PositionPlayService` merkt sich je Anfrage Plan-Fach und Klausurbündel je (Kind, Tag). Gemessen mit
`KlausurstoffAbfragenMessungTests` (eingecheckt): vorher 7 → 13 Klassenarbeits-Befehle bei 1 → 3 Positionen (gesamt 37 → 59),
nachher 4 → 4 (34 → 48); Zahlen und Befehl im Verlauf der Story. Review (`pugling-reviewer`): kein Weg zu veralteten Daten
innerhalb einer Anfrage (alle Schreiber gegrept); 🟡 Formatierung `=(` behoben; Messlücke beim Plan-Fach geschlossen (der
Test zählt jetzt auch `StudyPlans`, 3 → 3), benanntes Tupel, `IReadOnlySet` statt geteilter `HashSet`, Kommentar präzisiert.

**Mutanten** (`mutant-probe.py`, `Debug`, nach dem letzten Edit; je Mutante ein namentlich erwarteter Test). Erste Fassung:
25 von 31 rot, sechs nachgebessert (M2a Stichtag zu nah, M12 traf dieselbe Stufe; M2b, M6, M16, F1 strichen die einzige
Lesestelle eines Parameters bzw. einer Variablen, F5 und M19 kompilierten nicht). Endstand:

| Mutante | Stelle | gemessen |
|---|---|---|
| M1–M23 (B-1750) | `ProbeService.cs`, `ChildProbesController.cs:44` | alle rot |
| P1, P2 (B-1610) | `PositionPlayService.cs:808`, `:827` | rot |
| F1–F6 (B-1751) | `KlassenarbeitKarte.tsx:31`, `SohnProbe.tsx:54/159/174` | alle rot |

Die Zuordnung je AK steht im Verlauf der drei Stories. Ohne Mutante: B-1750 AK 5 („bucht nichts“ – kein Codepfad bucht)
und B-1751 AK 2 (Frage für Frage – nur E2E).

## Runde 2 — Re-Review / Abnahme

**Kind (Student) — abgenommen.** Rollengang als Maschine: `e2e/probeklausur.spec.ts` gegen einen nach dem letzten Edit
frisch gestarteten Server (5203/5303): das Kind öffnet an der Klassenarbeits-Karte die Probe, beantwortet vier Wörter (drei
richtig), sieht „Prognose: Note 3“, „3 von 4 richtig (75 %)“ und den Tages-Satz; die zweite Runde zeigt „Prognose: Note 1“
und den Übungs-Satz. Dazu `klassenarbeit-countdown.spec.ts`: **2 passed**. Gefühl (macht die Probe Lust?) bleibt ungeprüft.

**Vater (Supervisor) — Regressionszeuge.** Sein einziger Pfad im Diff ist das Mitlesen der Proben (`GET …/probes` → 200,
Start → 403, getestet); in „Ansicht als Kind“ sieht er keinen Probe-Knopf (Vitest). Die Prognose-Anzeige für ihn ist B-1752.

**Creator — Regressionszeuge.** Kein Pfad seiner Ebene im Diff.

**Tore:** volle Release-Suite **3554/3554** grün (13 min, drei Spuren parallel); Vitest **176 Dateien / 2026 Tests** grün;
`tsc -b` grün. Abgenommen: **B-1750**, **B-1751**, **B-1610**.

## Retrospektive

**Nachschau:** `backlog-index.sh` meldet *Nachgeschaut: 673 von 780 abgenommenen*. Die zuletzt abgenommenen Stories (Merge
2026-12-11) hat die Merge-Review in `b38015cb` gesehen; in dieser Spur bewusst kein `nachgeschaut` an fremden Stories
gesetzt – drei Spuren laufen parallel auf denselben Backlog-Dateien, jede fremde Zeile wäre ein Merge-Konflikt.

**Was die eigenen Tore durchgelassen haben:** Das Review fand drei echte Laufzeitfehler (stehende Runde, Note 6 aus null
gewerteten Karten, 500 beim Doppelstart), die keiner meiner AK-Tests traf – alle drei liegen an **Inhalt, der sich unter
einer laufenden Runde ändert**. Der Brief nannte die Schreiber des Bündels nicht als Nachbarn (pm-loop „drei Nachbarn je
neuer Senke“): hier wäre „wer ändert eine Übung, während eine Runde sie hält?“ die Frage gewesen. Die Regel steht schon im
Skill – sie wurde nicht angewandt, ein neuer Satz änderte daran nichts.

**Der eine Mechanismus:** `mutant-probe.py` nennt jetzt auch **CS9113/TS6133** in der Tabelle (die Mutante strich die
einzige Lesestelle eines Konstruktor-Parameters oder einer Variablen) samt Rat – vier von 31 Mutanten fielen so als
„kompiliert nicht“ aus, und die Ursache stand nur im Build-Log. Kein neues Tor, nur ein Hinweis.

**Bewusst ungedeckt:** dass die Probe nichts bucht (B-1750 AK 5), hält nur eine Absichtserklärung.

## Abschlussbericht

- **Ende des Laufs:** Zähler Sprint 1 bei **6** (> 5) – Abbruchbedingung der Nacht erreicht; B-1610 war vorher gebaut und
  wurde nur noch geprüft und committet.
- **Abgenommen:** B-1750 (Server), B-1751 (Kind-UI), B-1610 (Aufräumen). **Geteilt/verworfen:** B-249 → B-1750–B-1753.
  **Wartet auf den Vater:** B-1752, B-1753. **Neu (idee):** B-1754.
- **Migration:** `20261212085752_ProbeKlausur` (Tabellen `ProbeRuns`, `ProbeCards`), an einer Kopie der echten DB geprobt.
- **Tests:** dotnet 3554/3554 (Release), Vitest 2026/2026, E2E 2 passed.
- **Offene Fragen an den Vater:** 1–4 oben unter „Offene Fragen an den Vater“.
