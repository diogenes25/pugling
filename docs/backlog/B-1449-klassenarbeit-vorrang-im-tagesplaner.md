---
tags: [typ/story, status/abgenommen, bereich/lehrplan, rolle/supervisor]
aliases: [Klassenarbeit-Vorrang im Tagesplaner]
status: abgenommen
prio: P1
art: Wunsch
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/plan-stundenplan-tagesvorbereitung.md (Chat 2026-12-03, Schritt 3 N5)
grund: ""
ersetzt_durch: []
---

# B-1449 · Klassenarbeit-Vorrang im Tagesplaner

Als **Vater** möchte ich, dass die Vorbereitungs-Übungen einer Klassenarbeit immer vor der Tagesvorbereitung stehen und
nie durch sie verdrängt werden, damit das Kind den gesamten Stoff der Arbeit parat hat und der Plan nicht unterbrochen wird.

## Ist-Stand am Code

Geprüft am 2026-12-03 auf `main` b56c8b1d.

- Das **Bündel** einer Arbeit (B-752/B-758): im Fenster vor einer geplanten Arbeit wird jede Übung ihres Bündels eine
  tägliche Pflicht im aktiven Plan des Fachs. „Im Fenster" entscheidet `ClassTestPrepService.InWindow`
  (`backend/Pugling.Api/Services/Shared/ClassTestPrepService.cs:67-69`: geplant, Fenster > 0, vor dem Termin, Fenster begonnen).
- Der Planer liest alle geplanten Arbeiten ab dem Tag samt Bündel (`backend/Pugling.Api/Services/Supervisor/DailyPlanner.cs:312-330`,
  `Exam(On, SubjectId, Exercises)`), **ohne** das Fenster, und gibt jeder Position das nächste Datum (`:259-260`).
- Die Regeln (`backend/Pugling.Api/Services/Supervisor/DailyPlanRules.cs`): die Rangfolge stellt **fällige Wiederholungen
  zuerst** (`:99-106`), eine Arbeit ordnet nur innerhalb jeder Gruppe. Eine Bündel-Position ist „needed" nur mit eigenem
  Wort-Tempo, Wiederholung oder Fehler (`:114-115`). Über dem Deckel `TasksMax` wird nach Rang abgeschnitten
  (`:132-135`) – **eine Bündel-Position ohne fällige Wiederholung fällt dort vor einer Tagesübung mit Wiederholungen heraus.**
- B-1034 ist verworfen („Kein Druck ohne Stoff"): eine Arbeit ohne Übungen ordnet nur, drückt nicht (`ExamPresses`).

## Die echte Lücke

Eine Regel, die das Bündel einer Arbeit im Fenster **vollständig** in den Tagesplan stellt, vor allen anderen Aufgaben, und
die übrigen Aufgaben auf den Rest des Deckels kürzt.

## Akzeptanzkriterien

1. Jede Position, deren Übung im Bündel einer Arbeit liegt, deren Fenster den geplanten Tag deckt, steht im Plan – auch ohne
   fällige Wiederholung und ohne neues Wort-Tempo. Rot: die Bündel-Markierung ignorieren.
2. **Voller Deckel:** Sind mehr Aufgaben nötig als `TasksMax`, bleiben alle Bündel-Positionen; gekürzt werden nur die
   übrigen. Rot (Pflicht-Test): ohne die Regel fällt eine Bündel-Position heraus.
3. Bündel-Positionen stehen in der Reihenfolge vor allen anderen Aufgaben.
4. Füllt das Bündel allein mehr als den Deckel, steht es trotzdem vollständig im Plan, und der Plan trägt eine Warnung.
5. Eine Arbeit **außerhalb** des Fensters und eine Arbeit ohne Übungen (B-1034) geben keinen Vorrang. Rot: Fenster nicht lesen.
6. Eine Bündel-Position ohne spielbaren Stoff (kalt, keine neuen Wörter) bleibt wie bisher draußen – eine Aufgabe ohne Stoff
   wäre Malus ohne Chance.

## Schätzung

**S** (eine Regel in einer reinen Funktion plus ein Eingabefeld), `wo: backend`, keine Migration, kein Vertragsbruch.

### Risiken

1. Die Regel ist **abnahmekritisch** (Planer): der Vorrang-Test muss rot werden, wenn die Regel fehlt – Mutante am Deckel.
2. Der Wort-Deckel `WordsMax` bleibt: die Entscheidung kürzt die Tagesübung, sie hebt den Deckel des Vaters nicht an
   (bisher schon: das Tempo der Arbeit bekommt zuerst Wörter, der Rest geht an die übrigen Aufgaben).

### Angriffsplan

`PlannerCandidate.PrepBundle` (neu, Vorgabe `false`), gesetzt im `DailyPlanner` aus `InWindow`; `Compose`: Bündel zuerst
im Rang, immer gewählt, beim Deckel nie geschnitten; Warnung, wenn das Bündel den Deckel allein überschreitet.

### Testweg

`DailyPlanRulesTests` (reine Funktion: AK 1–4, 6) und ein Integrationsfall im Planer für das Fenster (AK 5); Mutanten.

## Entscheidungen

1. **Klassenarbeit gewinnt immer gegen die Tagesübung.** Die Tagesübung wird gekürzt, nicht die Arbeit. Folge: Das Bündel
   der Arbeit steht vollständig im Plan, auch wenn das Tageskontingent voll ist. Kosten: an schweren Tagen fällt die
   Tagesübung kürzer aus.

Aus dem Ist-Stand, keine neue Entscheidung: „Bündel" ist das der Arbeit im Vorbereitungsfenster (B-752,
`ClassTestPrepService.InWindow`). Die Sperre von B-621 (wartet auf B-644) ist hier **nicht** geklärt: B-621 widerspricht
B-1447 Entscheidung 2 und bleibt angehalten (siehe Protokoll).

## Verlauf

- **2026-12-03** — angelegt aus dem Plan `docs/plan-stundenplan-tagesvorbereitung.md`, Schritt 3 (N5). `unverifiziert` bleibt bis zum Ausformulieren.
- **2026-12-03** — Entscheidungen übernommen: alle fünf Empfehlungen aus `docs/fragen-vater-stundenplan-2026-12-03.md`, bestätigt durch den Nutzer (Quelle: Chat 2026-12-03). Stufe bleibt `idee`, bis ausformuliert.
- **2026-12-03** — Nachtlauf Stundenplan ([Protokoll](../pm-sitzung-2026-12-03-stundenplan.md)): **ausformuliert**,
  **gegrillt** (Entscheidung 1 deckt Vorrang und Kürzung; „Bündel" aus B-752 belegt), **geschaetzt** S.
- **2026-12-03** — gebaut auf `nachtlauf/2026-12-03-stundenplan` (fe8eff10), Review-Fix b2fc8865. Keine Migration.
  `PlannerCandidate.PrepBundle` (Vorgabe `false`), im `DailyPlanner` gesetzt aus `ClassTestPrepService.InWindow` je
  geplanter Arbeit, deren Bündel die Übung nennt; `DailyPlanRules.Compose`: Bündel zuerst im Rang, immer gewählt, beim Deckel
  nie geschnitten, die übrigen teilen sich den Rest; Begründungsteil „Vorbereitung auf die Klassenarbeit – geht vor".
- **2026-12-03** — Probelauf an den echten Zeilen der Kopie (pm-loop: neue Regel über Vater-Daten): der Planer steht bei
  allen vier Kindern auf `Off` – die Regel wirkt in der echten DB heute nicht. Friedrichs Arbeiten am 04.12. und 08.12.
  (je 6 Übungen im Bündel, Fenster leer = Vorgabe 7 Tage) lägen heute im Fenster; mit eingeschaltetem Planer und einem
  Deckel unter 12 stünde die Bündel-Warnung im Plan – genau, was Entscheidung 1 verlangt. Überfällige `Planned`-Arbeiten
  (23.11., 24.11.) geben keinen Vorrang (`InWindow` verlangt den Tag vor dem Termin).
- **2026-12-03** — Review `pugling-reviewer`: eine kalte Bündel-Position (frisch von B-752 angelegt, noch kein Wort) belegte
  einen Platz unter dem Deckel und fiel danach als unspielbar heraus – die Tagesübung verlor eine Aufgabe für nichts, und die
  Warnungen behaupteten einen Schnitt bzw. ein vollständiges Bündel, das nicht im Plan stand → nach dem Wegfall füllen die
  abgeschnittenen Aufgaben in Rangfolge nach, die Warnungen zählen den fertigen Plan. Nicht blockierend: Tages- und
  Wochenposition einer Übung (B-1040) sind beide Bündel und belegen beide einen Platz; `ExamsAsync` lädt ganze Zeilen.
- **2026-12-03** — Belege je AK (Mutantenprobe nach dem letzten Edit, Debug):
  AK 1 → `PlanerBuendelVorrangTests.Buendel_Position_ohne_Wiederholung_…` (V1 → rot);
  AK 2 **Pflicht-Test** → `Voller_Deckel_kuerzt_die_Tagesuebung_nicht_das_Buendel` und `Buendel_ueber_dem_Deckel_…`
  (V2 Kürzung falsch → rot; V7 Bündel nicht vorn → rot); AK 3 Reihenfolge und Begründung (V5, V7 → rot);
  AK 4 Warnung → `Buendel_ueber_dem_Deckel_steht_ganz_im_Plan_mit_Warnung` (V3 → rot), keine Warnung im Deckel →
  `Buendel_im_Deckel_meldet_keine_Buendel_Warnung` (V4 → rot); AK 5 Fenster über echte Daten →
  `TagesplanerTests.Buendel_im_Vorbereitungsfenster_geht_vor_die_Tagesuebung` (3,true)/(1,false)/(0,false) (V8 Fenster nicht
  lesen → rot, V9 Fenster nie offen → rot, V12 Fenster 0 als „nicht gesetzt" → rot); AK 6 → `Kalte_Buendel_Position_ohne_…`
  (V6 → rot); Review-Fall → `Kalte_Buendel_Position_gibt_ihren_Platz_…` (V10 kein Nachfüllen → rot, V11 Warnung trotz
  Nachfüllen → rot); Risiko 2 Wortdeckel → `Buendel_hebt_den_Wortdeckel_nicht` (hält das alte Verhalten fest).

  | Mutante | Stelle | erwartet | gemessen |
  |---|---|---|---|
  | V1 | DailyPlanRules.cs:120 | red | red |
  | V2 | DailyPlanRules.cs:145 | red | red |
  | V3 | DailyPlanRules.cs:195 | red | red |
  | V4 | DailyPlanRules.cs:195 | red | red |
  | V5 | DailyPlanRules.cs:216 | red | red |
  | V6 | DailyPlanRules.cs:170 | red | red |
  | V7 | DailyPlanRules.cs:106 | red | red |
  | V8 | DailyPlanner.cs:268 | red | red |
  | V9 | DailyPlanner.cs:333 | red | red |
  | V10 | DailyPlanRules.cs:184 | red | red |
  | V11 | DailyPlanRules.cs:198 | red | red |
  | V12 | ClassTestPrepService.cs:58 | red | red |

  Gemessen an `fe8eff10 + Arbeitsbaum` (= b2fc8865), 2026-12-03 12:41, Grundlinie danach grün.
- **2026-12-03** — Rollengang an der Kopie der echten DB (Port 5203, nach dem letzten Edit gestartet): Friedrich mit
  Leitplanken 1–3 Aufgaben / 2–6 Wörter im Schatten-Modus → der Tagesplan vom 03.12. stellt die fünf Bündel-Positionen der
  Arbeiten vom 04.12. (Englisch Unit 1 Part A/B) und 08.12. (Französisch Unité 5) vor alles andere, jede mit „Vorbereitung
  auf die Klassenarbeit – geht vor", trägt die Warnung „braucht allein 5 Aufgaben – mehr als der Deckel von 3; sie steht
  trotzdem vollständig im Plan" und lässt zwei kalte Positionen ohne Wörter draußen. Vater-Sicht verifiziert über die API
  (`GET …/daily-plans`); Sohn als Regressionszeuge: Login und Tagesvorschau unverändert, keine Pfade des Sohns im Diff.
- **2026-12-03** — **abgenommen**: volle Suite **3277 / 3277 grün**, `dotnet build Pugling.sln` 0 Fehler,
  `dotnet format --verify-no-changes` sauber; Commits fe8eff10, b2fc8865; Reviewer `pugling-reviewer` (Fund eingearbeitet);
  Mutantenprobe V1–V12 rot; Rollengang an der Kopie wie oben. Die Abnahmeliste des Vaters (AK 1–6) ist an Tests und am
  Plan der Kopie gegangen; eine Aussage des echten Vaters dazu gibt es nicht.
