---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit, bereich/gamification, rolle/supervisor, rolle/student]
aliases: [Klausurnote wirkt, Auf- und Abstieg durch Klausur]
status: abgenommen
prio: P2
art: Wunsch
groesse: M
wo: backend
migration: ja
vertragsbruch: nein
quelle: B-683
grund: ""
ersetzt_durch: []
wartet_auf: ""
nachgeschaut: "2026-12-02"
---

# B-745 · Die eingetragene Klausurnote hebt oder senkt die Notenstufe

Der Rückkanal von der echten Note zur Stufe: Trägt der Vater eine Note ein oder ändert sie, ergibt sich die Stufe des Fachs als
Funktion aus dem Schnappschuss ([B-744](B-744-klausur-prognose-schnappschuss.md)) und der Note, aufwärts voll, abwärts höchstens eine
Stufe je Klausur. Abgespalten aus [B-683](B-683-notenstufe-an-der-echten-klausur-eichen.md) (Entscheidungen 1, 4, 5 zweiter Teil, 6, 7, 8).
Baut auf [B-741](B-741-notenstufe-berechnen-und-speichern.md) und B-744 auf.

*Entscheidungen stellvertretend im Vorbereitungslauf 2026-11-20 (Sonnet) gefällt, unbestätigt; Herkunft B-683.*

## User Story

Als *Schüler* möchte ich, dass meine Stufe nach einer guten Arbeit steigt und nach einer schlechten höchstens einen Schritt fällt,
damit ich der Stufe vertraue; als *Vater* möchte ich, dass eine Korrektur der Note die Stufe richtigstellt, statt sie doppelt zu
ändern.

## Ist-Stand am Code

Gemessen am 2026-11-20 auf `main`; Pfade relativ zu `backend/Pugling.Api/`.

- Die Note wird nur über die Supervisor-Routen geschrieben: Anlegen `Controllers/Supervisor/KlassenarbeitenController.cs:92` (mit
  optionaler Note), Ändern `:129-164` (`PATCH`, `ClearGrade` bei `:152`), gültig 1,0 bis 6,0 (`:46-47`). Das Schreiben ruft keinen
  weiteren Dienst auf (`:156-164`).
- Das Ziel-Maß `ClassTestGrade` liest die **beste** Note je Fach (`Services/Shared/ObjectiveEvaluationService.cs:105`, `:123-127`);
  es bleibt unverändert, die Stufe ist eine eigene Größe.
- Stufe und Schnappschuss: nicht vorhanden bis B-741 und B-744 gebaut sind.
- Ob zwei Klassenarbeiten desselben Fachs sich in der Reihenfolge ihrer Daten sortieren lassen: ja (`ScheduledDate`, `Id` als
  Tiebreaker), eine „jüngste geschriebene Klausur des Fachs" ist also bestimmbar.
- Wallet: keine Berührung nötig (Entscheidung 8); die Wallet-Invariante gilt für diesen Pfad nicht.

## Entscheidungen

1. **Die Note setzt die Stufe aufwärts voll, abwärts höchstens eine Stufe gegenüber dem Schnappschuss** (B-683 Entscheidung 1).
   Kosten: Ein Kind auf Stufe 2 mit einer 5 steht erst nach zwei Klausuren bei 4. Verworfen: volles Absteigen. Schließt aus: Absturz
   um drei Stufen durch eine Arbeit.
2. **Die Stufe nach der Klausur ist eine reine Funktion aus Schnappschuss und Note; Eintragen oder Ändern ist idempotent je
   Klassenarbeit; eine korrigierte Note ersetzt die Wirkung der alten** (B-683 Entscheidung 5). Die laufende Stufe ändert sich nur,
   wenn es die jüngste geschriebene Klausur des Fachs ist; bei einer älteren zählt nur die Abweichung. Kosten: Klausuren ohne
   Schnappschuss wirken nicht.
3. **`ClassTestGrade` bleibt unverändert** (B-683 Entscheidung 4). Kosten: zwei Größen für „Note im Fach" (beste gegen aktuelle).
4. **Nur Klassenarbeiten mit Fach wirken; die Note trägt der Vater ein, Agent und Foto-Auswertung schlagen nur vor** (B-683
   Entscheidungen 6 und 7).
5. **Keine Münzen für Stufe oder Note** (B-683 Entscheidung 8, Rahmen F).
6. **Die Klausur setzt einen Anker an `ChildSubjectLevel` (Migration), bis der Lernstand ihn überholt.** Nach einer Klausur, die
   die Stufe gesenkt hat, hebt der tägliche Lauf (`SubjectLevelService.Apply`) die Stufe erst wieder, wenn der gemessene Lernstand
   ein besseres Niveau **sieben Tage** in Folge hält (gleicher Takt wie das Senken); das Senken läuft wie bisher. Verworfen: kein
   Anker (die Klausur wirkte nur bis zum nächsten Lauf), Anker fest bis zur nächsten Klausur. Vater, 2026-12-01.
7. **Kommanote → Stufe: abschneiden** wie der Notenschlüssel aus B-740 (4,5 → 4, 2,3 → 2). Verworfen: kaufmännisch runden.
   Vater, 2026-12-01.
8. **`ClearGrade` dreht die Stufe nicht zurück**; der Fall steht in der Dienst-Doku. Verworfen: zurück auf den Schnappschuss.
   Vater, 2026-12-01.

## Akzeptanzkriterien

1. Eine Note besser als die Schnappschuss-Stufe hebt die Stufe voll, eine schlechtere senkt sie um höchstens eine. *Rot, wenn* die
   Stufe unverändert bleibt oder um mehr als eine fällt.
2. Dieselbe Note zweimal gesendet ändert die Stufe nicht ein zweites Mal. *Rot, wenn* der `PATCH` jedes Mal neu bewertet.
3. Eine korrigierte Note ersetzt die Wirkung der alten. *Rot, wenn* zwei Eintragungen zwei Auf- oder Abstiege auslösen.
4. Die Korrektur der Note einer älteren Klausur ändert die laufende Stufe nicht. *Rot, wenn* die Stufe dabei springt.
5. Eine Klassenarbeit ohne Fach oder ohne Schnappschuss verändert keine Stufe. *Rot, wenn* sie ein beliebiges Fach trifft.
6. `BestLevel` sinkt nie, auch nicht, wenn eine Korrektur die ursprüngliche Hebung zurücknimmt. *Rot, wenn* die Korrektur den
   Bestwert überschreibt.
7. Das Eintragen der Note bucht keine Münzen. *Rot, wenn* ein `ChildPointsEntry` entsteht.
8. *Absichtserklärung.* `ClassTestGrade` liefert für dieselben Daten dasselbe wie vorher. *Rot, wenn* die Umsetzung
   `BestGradeTimesTen` ändert.

9. Nach einer Klausur, die die Stufe unter den Schnappschuss gesetzt hat, hebt der tägliche Lauf sie erst, wenn ein besseres
   Maß sieben Tage ohne Unterbrechung gemessen wird; ein nicht besseres Maß beginnt die Zählung neu; das Senken läuft wie
   bisher. *Rot, wenn* die Stufe am ersten besseren Tag springt oder der Anker das Senken aufhält (Entscheidung 6).
10. Eine Kommanote wird abgeschnitten (2,7 gegen Schnappschuss 3 → 2). *Rot, wenn* gerundet wird (Entscheidung 7).
11. Das Löschen der Note (`ClearGrade`) dreht die Stufe nicht zurück. *Rot, wenn* die Stufe auf den Schnappschuss
    zurückfällt (Entscheidung 8).

*AK 9–11 sind beim Bau 2026-12-01 wörtlich aus den Entscheidungen 6–8 abgeleitet (Nachtlauf Spur a), keine neue Festlegung.*

## Schätzung

**Größe: M**, wie der Batch-Pfad im `MediaSelector` (B-03): eine reine Funktion, ein Aufruf im Controller, sieben Randfälle.

- **`wo: backend`**: der Weg der Note ist vorhanden, die Anzeige folgt mit B-746 und B-743.
- **`migration: ja`**: Eine **offene Frage** hängt an dieser Story, die keine der sieben Entscheidungen beantwortet. Der
  tägliche Lauf von B-741 rechnet die Stufe aus dem Lernstand neu; der Anstieg ist dort unbegrenzt. Ein Abstieg durch die Klausur
  (zum Beispiel von 2 auf 3) würde am nächsten Tag zurückgehoben, wenn der Lernstand noch Stufe 2 hergibt, und die Klausur
  wirkte nur bis zum nächsten Zugriff. Soll die Klausur dauern, braucht die Tabelle aus B-741 einen Anker (eine Spalte, also eine
  Migration), bis neuer Lernstand ihn überholt. Soll sie das nicht, reicht die Funktion und die Migration entfällt. **Empfehlung:**
  der Anker, sonst ist die Klausur die einzige Quelle, die wirkungslos bleibt; die Frage geht in die Bestätigungsrunde, vor dem Bau
  ist sie zu klären.
- **`vertragsbruch: nein`**: `UpdateClassTestDto` und `KlassenarbeitResponse` bleiben unverändert (die Abweichung als Feld
  liegt in B-746).

### Risiken

- **Der Anker (oben)** ist der Kern der Unsicherheit. Eine gebaute Stufenwirkung, die der Lauf am Folgetag zurücknimmt, besteht alle
  Tests der Funktion und scheitert an der Zusammenarbeit der beiden Stücke.
- **Reihenfolge der Klausuren:** „jüngste geschriebene" nach `ScheduledDate`, nicht nach dem Eintragezeitpunkt; ein nachgetragener
  Altbefund darf die Stufe nicht überschreiben (AK 4).
- **`ClearGrade`:** Wird die Note gelöscht, kehrt die Stufe nicht zurück (der Zustand davor ist nicht gespeichert). Vorschlag: kein
  Zurückdrehen, und den Fall in der Dienst-Doku nennen.
- **Note zu Stufe:** Wie 4,5 in eine ganze Stufe übergeht, ist offen (Vorschlag wie in [B-740](B-740-notenschluessel-percenttograde.md):
  ganze Note, 4,5 gehört zu Stufe 4).
- **Eintragen vor dem Klausurtag** (Note schon eingetragen, Schnappschuss fehlt, weil der Termin nicht erreicht wurde): wirkt nicht
  (AK 5); der Vater sieht keine Fehlermeldung.

### Angriffsplan

1. Frage des Ankers klären (siehe oben); danach entsteht gegebenenfalls eine Migration auf der Tabelle aus B-741.
2. Reine Funktion `LevelAfterExam(predicted, grade)` im Dienst der Stufen; Anwendung nur bei „jüngste geschriebene Klausur".
3. Aufruf in `KlassenarbeitenController.Create` und `Update` nach dem Speichern der Note, im selben Request.
4. `dotnet build Pugling.sln`, `dotnet format Pugling.sln`.

### Testweg

- Neue Testklasse `KlassenarbeitStufeTests` (Integrationstest, `PuglingWebAppFactory`, `TestClock`, Aufbau der Klassenarbeit wie in
  `KlassenarbeitenTests`): AK 1 bis 7, je Kriterium ein Test, der die benannte Änderung als rote Probe überlebt; bei AK 2 und 3 ein
  Test, der **zwei** unterschiedliche Aufrufe sendet (derselbe Wert gegen zwei Werte).
- `ObjectiveTests` (deckt `ClassTestGrade` ab) bleibt unverändert grün (AK 8).
- Vor der Abnahme: Agent `pugling-reviewer`; `/smoke-test` mit zwei Klassenarbeiten im selben Fach.

## Verlauf

- **2026-11-20** — angelegt aus [B-683](B-683-notenstufe-an-der-echten-klausur-eichen.md) (geteilt); `geschaetzt`: M, backend,
  Migration offen (Anker), kein Vertragsbruch (Vorbereitungslauf, Sonnet).
- **2026-11-24** — Nachprüfung vor dem Bau (Nachtlauf L, [Protokoll](../pm-sitzung-2026-11-24-l.md)): **angehalten,
  nicht gebaut (Freigabe 8).** Die Frage des Ankers ist weiter offen und am Code bestätigt: `SubjectLevelService.Apply`
  (B-741) hebt die Stufe am nächsten bewerteten Lerntag sofort und unbegrenzt auf das gemessene Niveau und senkt sie um eine
  Stufe je sieben Tage – eine Klausurwirkung ohne Anker hielte also nur bis zum nächsten Zugriff (Abstieg) bzw. bis zur
  nächsten Senkung (Aufstieg). Gebraucht werden drei Entscheidungen des Nutzers: **(1)** Anker ja/nein (ja = Spalte an
  `ChildSubjectLevel`, also Migration; dann: wann überholt der Lernstand den Anker?); **(2)** Kommanote → Stufe (4,5 → 4
  wie der Vorschlag aus B-740, oder kaufmännisch → 5?); **(3)** `ClearGrade` dreht die Stufe nicht zurück (Vorschlag) –
  bestätigen. Seit B-744 (Nachtlauf L) gilt außerdem: ein Fachwechsel verwirft den Schnappschuss; die Note einer solchen
  Arbeit wirkt dann nicht (AK 5 „ohne Schnappschuss“).
- **2026-11-29** — Nachtlauf Spur d ([Protokoll](../pm-sitzung-2026-11-29-d.md)): **wieder angehalten, nicht gebaut.**
  Die drei Entscheidungen vom 2026-11-24 (Anker, Kommanote → Stufe, `ClearGrade`) sind weiter unbeantwortet; sie gehören
  dem Vater, ein autonomer Lauf fällt sie nicht stellvertretend. `wartet_auf` bleibt.
- **2026-12-01** — die drei offenen Fragen im Dialog mit dem Vater gegrillt (Entscheidungen 6–8): Anker mit Migration, gehoben erst nach sieben Tagen besserem Lernstand; Kommanote abschneiden; `ClearGrade` ohne Zurückdrehen. Entscheidungen 1–5 damit bestätigt; `wartet_auf` aufgehoben, `migration: ja`. Die Größe M ist mit dem Anker neu zu prüfen.
- **2026-12-01** — Nachtlauf Spur a ([Protokoll](../pm-sitzung-2026-12-03-a.md)): `in-arbeit`, gebaut. Senke
  `SubjectLevelService` (einziger Schreiber von `Level`, per `grep`): reine Funktion `LevelAfterExam`, `ApplyExamAsync`
  (aufgerufen aus `KlassenarbeitenController.Create` und `Update`, nur bei geänderter Note oder „gerade geschrieben“, in der
  Transaktion des Speicherns), Anker in `Apply`. Migration **`20261201221258_Anker`** (`ExamAnchored`, `BetterSince` an
  `ChildSubjectLevels`, Bestand `false`/`NULL`), an einer Kopie der echten DB geprobt: eingespielt, sechs Bestandszeilen
  unverändert. Trockenlauf an den echten Klassenarbeiten: keine trägt einen Schnappschuss, die Regel ändert heute keine Stufe.
  „Geschrieben“ heißt `Status == Written`; eine neuere als geschrieben markierte Arbeit ohne Note zählt schon als jüngste.
  Fälle (alle in `backend/Pugling.Api.Tests/KlassenarbeitStufeTests.cs`, Mutanten-Tabelle im Protokoll):
  - AK 1 hebt voll → `Bessere_Note_hebt_voll` (:133), M3 → rot · senkt höchstens eins → `Schlechtere_Note_…` (:146), M2 → rot.
  - AK 2 dieselbe Note zweimal → `Dieselbe_Note_zweimal_wirkt_einmal` (:159), M4 → rot.
  - AK 3 Korrektur ersetzt → `Korrigierte_Note_ersetzt_…` (:176), M9 → rot · AK 6 Bestwert → derselbe Test, M10 → rot.
  - AK 4 ältere Arbeit → `Korrektur_einer_aelteren_Arbeit_…` (:193), M5 und M6 (nach Id statt Datum) → rot; „geschrieben“
    → `Geplante_neuere_Arbeit_…` (:213), M7 → rot.
  - AK 5 ohne Schnappschuss → `Arbeit_ohne_Schnappschuss_wirkt_nicht` (:243), M8 → rot · ohne Fach (:228) und AK 7 (:260):
    **Absichtserklärung**, doppelt gehalten bzw. keine Zeile bucht.
  - AK 8 → `ObjectiveTests` unverändert grün (Absichtserklärung wie formuliert).
  - AK 9 / Entscheidung 6 → `Anker_haelt_…` (:310), M12/M14/M15/M16 → rot; Serie bricht, Senken ignoriert den Anker →
    `Unterbrochene_Serie_…` (:425), M17/M18 → rot; gute Note setzt keinen Anker → `Gute_Note_setzt_keinen_Anker_…` (:331), M11 → rot.
  - AK 10 / Entscheidung 7 → `Kommanote_wird_abgeschnitten` (:279), M1 → rot.
  - AK 11 / Entscheidung 8 → `Geloeschte_Note_…` (:293), **Absichtserklärung** (eine gelöschte Note erreicht den Dienst nie).
  - Eintragetag zählt als bewertet → `Tag_der_Eintragung_…` (:349), M13 → rot.
  - Review-Funde: Note am Klausurtag vor jedem Zugriff → (:366), M19 → rot; nachgetragene Arbeit → (:383), M19/M20 → rot;
    „gerade geschrieben“ → (:410), M21 → rot (erste Zusicherung dort Absichtserklärung, M22 und M7b gemessen grün).
  - Migration → `AnkerMigrationTests.Bestehende_Stufe_bleibt_ohne_Anker` (Rohwerte per SQL).
  Review `pugling-reviewer`: 2 🟡 (eines behoben, eines als Frage B-1400), 3 🟢 (Status-Auslöser behoben, Doku behoben,
  Rennen als B-1401); Re-Review ohne 🔴/🟡. Rollengang per API an der Kopie (Protokoll).
- **2026-12-02** — **abgenommen** (Nachtlauf Spur a). Suite `dotnet test Pugling.sln -c Release`: 3070 von 3070 grün,
  exit 0. Rollengang als API-Gang an einer Kopie der echten DB (Port 5211), kein Browser-Gang: die Eingabe der Note im
  Vater-UI ist derselbe unveränderte `PATCH`, eine Anzeige der Wirkung bringt erst B-746/B-743. Vater (Testjunge, Englisch,
  Schnappschuss 6): Note 2,0 → Stufe 2; dieselbe Note erneut → 2; Korrektur 4,7 → 4, Bestwert 2; Note gelöscht → bleibt 4;
  kein Ledger-Eintrag. Sohn liest unter `me/subject-levels` dieselben Werte. Creator: Regressionszeuge (kein Pfad im Diff).
  Offen beim Vater: [B-1400](B-1400-gute-klausurnote-sinkt-am-naechsten-tag.md) (gute Note sinkt am nächsten Tag).
- **2026-12-02** — Rückfrage zum Anker-Takt beantwortet, **stellvertretend auf Anweisung des Nutzers (Orchestrierung,
  2026-12-02)**: so gemeint – gehoben wird, wenn zwischen erstem und aktuellem besseren Tag sieben Tage liegen (Tag 1 →
  Tag 8, Takt des Senkens); Tage ohne Zugriff unterbrechen die Serie nicht. Der Retro-Vorschlag des Sprints wird von der
  Orchestrierung nach dem Merge gelandet. Die gute Note gegen das Senken: [B-1400](B-1400-gute-klausurnote-sinkt-am-naechsten-tag.md).
- **2026-12-02** — nachgeschaut (Retro Sprint 2, Nachtlauf Spur a): `ApplyExamAsync` und der Auslöser im Controller beim
  Bau von B-1400/B-1401 erneut gelesen und zweimal reviewt – kein neuer Defekt an B-745 selbst; das Lost Update (B-1401)
  ist behoben, der Senk-Takt nach der Klausur (B-1400) entschieden und gebaut.
- **2026-12-02** — Merge-Review Fund A (🟡, API-First) behoben: nach einer senkenden Klausur zeigte `wordsToNextLevel = 0`
  „zählt ab morgen“, obwohl der Anker die Hebung bis zu sieben Tage zurückhält. `SubjectLevelResponse` trägt additiv
  `riseCountsFrom` (ohne Anker morgen, mit Anker `BetterSince + 7`, ohne laufende Serie morgen + 7; `null`, solange die
  nächste Stufe nicht erreicht ist); Vater-Hub und Arcade nennen den Tag statt „morgen“, der Hub erklärt den Anker in
  einem Satz. Belege: `KlassenarbeitStufeTests.Verankerte_Stufe_nennt_den_Tag_an_dem_die_Hebung_zaehlt` (Anker
  ignoriert → rot; Serie ab heute statt morgen → rot), `Ohne_Anker_zaehlt_die_erreichte_Stufe_ab_morgen` (Datum ohne
  erreichte Stufe → rot), `notenstufe.test.ts` (Datum übergangen → rot; Datum auch bei morgen → rot).
- **2026-12-02** — Merge-Review Fund B (🟡) behoben: korrigierte der Vater bei einer benoteten Arbeit nur das Fach, blieb
  das alte Fach gesenkt und verankert, das neue bekam nichts. Jetzt fällt am alten Fach der Anker (`ExamAnchored`,
  `BetterSince`), wenn die Arbeit dort die maßgebliche war (benotet, mit Schnappschuss, jüngste geschriebene); Stufe und
  `LastLoweredOn` bleiben (Entscheidung 8 sinngemäß). Die Note wirkt auf das neue Fach wie neu eingetragen (Schnappschuss
  nach den bestehenden Regeln, also nur am Klausurtag). Das Lösen des Ankers setzt `EvaluatedOn` mindestens auf heute,
  damit ein Tageslauf, der die verankerte Zeile vorher gelesen hat, am Token verliert (B-1401). Belege:
  `KlassenarbeitStufeTests.Fachwechsel_nimmt_den_Anker_mit` (ohne Lösen → rot; ohne Anwenden aufs neue Fach → rot),
  `Fachwechsel_einer_aelteren_Arbeit_laesst_den_Anker_der_neueren` (ohne Prüfung „jüngste“ → rot). Keine Migration.
