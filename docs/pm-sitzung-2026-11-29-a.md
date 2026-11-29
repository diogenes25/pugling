---
tags: [typ/protokoll, bereich/pm, bereich/lehrplan]
---

# PM-Sitzung: Nachtlauf A – der Stichtag schaltet den Planer scharf

**Datum:** 2026-11-29  ·  **Moderation:** PM (unbeaufsichtigter Nachtlauf nach [nachtlauf.md](nachtlauf.md))
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Spur a (Lehrplan/Pflicht): B-737 (Stichtag) und danach B-738 (Eingriffe, Bonus, Begründung) bauen.
**Arbeitsort:** Worktree `.claude/worktrees/2026-11-29-a-d027e9`, Branch `claude/2026-11-29-a-d027e9` von `main` (`d7568d4e`).
Drei Läufe laufen parallel (b Hausaufgaben, c Vokabel-/Übungsinhalt, d Klassenarbeit + KI-Creator). Sprints heißen hier **A1, A2, …**.
Neue Story-Ids nur aus B-1200..B-1209. Kopie-Server auf Port 5201.

## Runde 1 — Findung

Freigegeben sind B-737 und B-738, beide P1 und auf `geschaetzt`. Ihre Vorläufer sind abgenommen: B-733, B-734, B-735, B-1036–B-1040 und
B-1102. Die Vater-Fragen B-1039 und B-1102, die vor B-737 stehen sollten, sind beantwortet.

**Liegen gelassen:** B-1101 und B-1153 (Aufräumer) stehen auf `idee`, nicht auf `geschaetzt`. Nach der Freigabe dieses Laufs sind sie
nicht zulässig. Ebenfalls nicht angefasst: B-621/B-622, B-580, B-618/B-619, B-703, B-31, B-220, B-1158, Turmspiel.

Die Rollen-Runde mit O-Ton entfällt in diesem Lauf: Die Reihenfolge ist durch die Freigabe festgelegt, und beide Stories tragen ihre
Akzeptanzlisten bereits. Gesehen wird am Ende im Rollengang, an einer Kopie der echten DB.

## Sprint A1 — Ziel & Umfang

**Sprint-Ziel (Vatersicht):** Setze ich nach der Schattenwoche für ein Kind den Stichtag, läuft sein Tagesplaner danach scharf. Lernstand
und Pläne des Kindes sind leer, Münzen, Gems, Skins, Käufe und Kassenbuch unverändert, das Geschwisterkind unberührt. Ein Fehler mitten im
Reset lässt alles beim Alten. Widerlegt, wenn nach dem Stichtag eine Zeile Lernstand übrig ist, das Guthaben sich ändert, der Modus ohne
Reset scharf wird oder der Reset ein anderes Kind trifft.
**Umfang:** B-737.
**Entwickler-Brief:**

- *Quelle der Wahrheit:* `Child.PlannerMode`/`PlannerSince` (B-734 hat den Modus **je Kind** gebaut, nicht als globale
  `PlannerSettings`-Zeile wie in Schätz-Annahme 2). Darum gilt der Stichtag je Kind:
  `POST supervisor/children/{childId}/planner/cutoff`. Für beide Kinder ruft der Vater ihn zweimal auf. Die Annahme ist durch den Code
  überholt; eine Produktentscheidung ist das nicht.
- *Senke:* `PlannerCutoffService.RunAsync`. Der Umschalter ist das erste Schreiben der Transaktion (bedingtes `ExecuteUpdate` auf „nicht
  scharf“). Danach folgen die Mengen-Löschungen; Kaskaden der Datenbank nehmen alles mit, was an Plan/Position hängt. `ExerciseFeedback`
  und `Remark` verlieren den Verweis (`SetNull`). Heutiger Plan danach über `SwitchedToEnforcedAsync` (B-1039).
- *Guards:* Supervisor-Rolle und `ChildOwnershipFilter`. Bestätigung ist der Name des Kindes (Groß-/Kleinschreibung egal). Ohne
  Leitplanken `400`, schon scharf `409 planner_already_live`. `PATCH plannerMode=Enforced` verweist jetzt auf den Stichtag.
- *Was bleibt:* Kassenbuch, Skins, Käufe, Inventar, Tagesbox-, Missions-, Auszeichnungs- und Turm-Trophäen-Historie, Bonus-Läufe,
  Klassenarbeiten, Stundenplan, Ziele (`Objective`/`KeyResult` verweisen nur auf Fach/Unit/Übung, nicht auf Plan oder Position) und
  `ChildSubjectLevel`. **Was geht:** Pläne, Positionen (dazu per Kaskade Positions-Lernstand, Ziel-Belohnungs- und Malus-Marken,
  Turm-Läufe), Sitzungen, Tests, `ItemProgress`, `ItemReviewEvent`, offene gemischte Wiederholungen, Tagespläne und `DailyEvaluation`.
  Die Marken `EvaluatedDay` bleiben, damit kein geschlossener Tag aus den geleerten Daten neu ausgewertet wird (nach dem Review
  angeglichen).
- *Migration:* keine. *Testweg:* `StichtagTests` (Integration), Vitest `Tagesplaene.test.tsx`.

## Iteration A1 — umgesetzt

- **Backend (API-First):** `PlannerCutoffService` (Senke, eine Transaktion), `ChildPlannerController`
  (`POST supervisor/children/{childId}/planner/cutoff`), `PlannerCutoffDto`/`PlannerCutoffResponse`, Fehlercode `planner_already_live`.
  `PATCH children/{id}` verweist bei `plannerMode=Enforced` auf den Stichtag und lehnt das Verlassen von „scharf“ mit `409` ab. Vor dem
  Reset bucht der Dienst, was die alten Pläne noch schulden (Malus offener Perioden, unbezahlte Etappen von Zielen).
- **Frontend:** Vater-Web, Kind → Tagesplaner: Schritt „Stichtag: Tagesplaner scharf schalten“ nur im Schattenmodus. Dazu Namens-Bestätigung
  (`<Pflicht />`, Knopf gesperrt bis zum Namen), Rückfrage, Hinweis auf die Datensicherung und Erfolgsmeldung mit den gelöschten Mengen.
  Danach wird das Kind neu geladen (Modus vom Server); die Tagespläne laden am Modus neu. Nach dem Stichtag gibt es keinen Ausschalter mehr.
  Deutscher Text für `planner_already_live`.
- **Keine Migration.**
- **Review `pugling-reviewer`:** 0 🔴. 🟡 behoben: (1) über `PATCH` zurück in den Schatten öffnete einen zweiten Reset → `PATCH` sperrt
  das Verlassen von „scharf“, die Entscheidung dahinter als Frage [B-1202](backlog/B-1202-planer-nach-dem-stichtag-ausschalten.md);
  (2) ungebuchte Malus/Ziel-Belohnungen gingen verloren → vorher abrechnen, Test `Stichtag_bucht_offene_Malus_und_Zielbelohnungen_vorher`.
  🟡 ohne Zählung (nur Doku/Story): (3) Turm-Trophäen gehen mit den Positionen → dokumentiert, Frage
  [B-1201](backlog/B-1201-turm-trophaeen-nach-dem-stichtag.md); (4) `EvaluatedDay` bleibt, Log angeglichen. 🟢 umgesetzt: toter
  `switchedToEnforced`-Zweig entfernt, Wiederholung „scharf“ per PATCH getestet, Schatten-Tagesplan vom Samstag und Turm-Lauf im Testaufbau.
- **Review `frontend-reviewer`:** 0 🔴. 🟡 behoben: (1) nach dem Stichtag standen die gelöschten Tagespläne weiter da → Neu-Laden am
  Modus; (2) das Stehenbleiben der Meldung war ungetestet → Test rendert das scharfe Kind nach. 🟢 umgesetzt: Fehlerpfad-Test,
  `<Pflicht />`. 🟢 belassen: Rumpf `{ confirmation }` von Hand (wie die übrigen kleinen Rümpfe in `api.ts`).
- **Eigene Funde:** roter Wächter `ProblemTextGuardTests` (409-Code ohne deutschen Text) → Text in `api.ts`.
- **Fünfer-Zähler Sprint A1: 5** (Wächter 1, Backend-Review 2, Frontend-Review 2). Die Grenze ist erreicht, aber nicht überschritten.
- **Verifikation:** volle Suite (Release) **2822/2822 grün** nach dem letzten Code-Stand, davon `StichtagTests` 6/6. Vitest komplett
  **1553/1553**, `tsc -b` grün. E2E `stichtag.spec.ts` grün (1 passed; `tagesplan-schatten` am Sonntag übersprungen, Ausweichports 5241/5191).
  Mutanten-Probe nach der letzten Code-Änderung: **29 von 29 rot** in zwei Läufen. Im ersten Lauf kompilierten 7 Mutanten nicht, M9 fiel am
  falschen Ort; danach wurden die Mutanten umformuliert und der AK-7-Test geschärft. Tabelle im `## Verlauf` von B-737.

## Runde 2 — Abnahme Sprint A1

- **Vater — abgenommen.** An der Kopie der echten DB (:5201) hat der Vater für Theodor, Friedrich und den Testjungen den Stichtag gesetzt.
  Pläne, Positionen, Antworten, Tests und Lernstände sind leer. Kassenbuch, Saldo, Skins, Käufe, Inventar, Truhen, Klassenarbeiten und
  Rückmeldungen sind gleich. Zweiter Aufruf und Ausschalten antworten `409`. In der Maske (E2E): der Knopf ist gesperrt bis zum Namen, die
  Rückfrage kommt, die Meldung zeigt die Mengen, danach steht „Status: wirksam“ vom Server, ohne Stichtag-Schritt und ohne Ausschalter.
  *Offen und als Frage abgelegt:* B-1200 (Stichtag-Tag ohne Pflicht), B-1201 (Turm-Trophäen), B-1202 (zurückschalten).
  *Wichtig vor dem echten Stichtag:* Auf der echten DB läuft der Planer bei keinem Kind, die Schattenwoche (Entscheidung 3) hat also
  noch nicht begonnen. Der Reset nimmt die laufenden Klausurpläne bis 20.12. mit.
- **Sohn — Regressionszeuge.** Kein Pfad der Sohn-App im Diff, Student-Endpunkte unverändert, Suite und Vitest grün. Was der Sohn vom
  Stichtag merkt (Guthaben und Skins bleiben, Serie 0), belegen `StichtagTests` und die Kopie-Messung.
- **Creator — Regressionszeuge.** Kein Creator-Pfad im Diff, Katalog und Übungen bleiben beim Reset (nur Positionen gehen), Suite grün.

## Retrospektive Sprint A1

**Nachschau:** Der Vorsprint dieser Spur ist B-1039 (`b2d4046a`) und B-1102 (`58d70753`). Gelesen gegen den jetzt erreichbaren scharfen
Modus, beide `nachgeschaut: 2026-11-29`, je mit benanntem Prüfpunkt. Kein Befund. B-1039 Entscheidung 2 („Zurückschalten“) setzt aber
voraus, was B-737 jetzt sperrt; das steht in B-1202. Index: Nachgeschaut 607 von 657 abgenommenen (vor der Abnahme von B-737).

- **Was die eigenen Tore durchgelassen haben:** zwei Löcher, beide vom Reviewer gefunden.
  - (1) Ein zweiter Reset über den Umweg `PATCH` zurück, dann erneut Stichtag. Der Test prüfte „zweiter Aufruf 409“, aber nicht den Weg um
    die Sperre herum.
  - (2) Malus und Ziel-Etappen ohne Scheduler werden erst beim Login abgerechnet. Der Reset hätte sie mit den Positionen verschluckt.
- **Vorgeschlagener Mechanismus (nur Vorschlag, Freigabe 3):** In `backend/Pugling.Api/CLAUDE.md` unter „Services“ ein Satz: „Ein Pfad,
  der Positionen oder Lernstand löscht, rechnet vorher die trägen Abrechnungen ab (`SettleClosedPeriodsAsync`,
  `ObjectiveRewardService.SettleAsync`).“
  - *Warum Prosa statt Tor:* Ein Reflexions-Tor müsste löschende Pfade erkennen; heute gibt es genau einen (`plan_has_data` sperrt das
    Löschen benutzter Pläne).
  - *Bewusst ungedeckt:* Die Umweg-Klasse (1) fängt kein Tor; sie bleibt Sache des Reviews.
- **Halt-Prüfung:** Kein neues Tor gelandet. Die Review-Funde lagen im Increment und sind behoben; Zähler 5, nicht überschritten. Der Lauf
  darf weiter (Freigabe 3).

## Refinement vor Sprint A2 — B-738 geteilt

B-738 (L) ist am Code gemessen faktisch XL. `DailyTask` hat weder Herkunft noch Streichzeit; die Annahme, beides käme aus B-734, stimmt
nicht. Dazu kommen Bonus-Anbindung, eine Sohn-Kurve, die Sohn-App und das Vater-Web. Nach Freigabe 3 wird geteilt:

- [B-1203](backlog/B-1203-vater-streicht-eine-tagesaufgabe.md) **Streichen** – `geschaetzt`, wird gebaut.
- [B-1204](backlog/B-1204-vater-legt-eine-tagesaufgabe-dazu.md) **Hinzufügen** – `ausformuliert`. Die Entscheidungen sagen nicht, woraus
  eine Vater-Aufgabe besteht: Position mit Planer-Dosis, eine vom Vater gesetzte Wortzahl (gegen Entscheidung 22) oder eine beliebige Übung
  (gegen B-734 Entscheidung 7). Nicht entschieden (Freigabe 8).
- [B-1205](backlog/B-1205-bonusaufgabe-im-scharfen-planer.md) **Bonusaufgabe** – `geschaetzt`, offen für einen späteren Sprint.
- [B-1206](backlog/B-1206-sohn-sieht-begruendung-und-eigene-kurve.md) **Sohn: Begründung und Kurve** – `geschaetzt`, offen.

## Sprint A2 — Ziel & Umfang

**Sprint-Ziel (Vatersicht):** Sehe ich am Morgen eine Aufgabe im scharfen Plan, die heute nicht passt, und hat mein Kind sie noch nicht
angefangen, streiche ich sie. Danach hält sie den Tag nicht mehr offen und kostet keinen Malus. Ich sehe am Plan und in der Auswertung,
dass ich gestrichen habe. Widerlegt, wenn eine begonnene Aufgabe streichbar ist, eine gestrichene Aufgabe noch Pflicht ist oder Malus kostet,
oder der Eingriff nirgends vermerkt ist.
**Umfang:** B-1203.
**Entwickler-Brief:**

- *Quelle der Wahrheit:* `DailyTask.StruckAt`. *Senke:* `DutyCalendar` (Aufgaben eines Tages) – dort fällt die gestrichene Aufgabe heraus.
  Die übrigen Leser der Aufgaben-Zeilen werden je einzeln angefasst: Dosis, `DoneAt`-Stempel, Malus-Abrechnung, „gestern offen“ im Planer
  und die Vater-Liste.
- *Guards:* Supervisor, `ChildOwnershipFilter`, Aufgabe gehört dem Kind (`404`), nur heute (`409 task_not_today`), nicht begonnen
  (`409 task_started`), nicht schon gestrichen (`409 task_struck`). Prüfung und Schreiben in einer Transaktion, der Stempel zuerst.
- *Migration:* `DailyTask.StruckAt`, `DailyEvaluation.TasksPlanned`/`TasksStruck` (nullable) – an die Kette gehängt. Läuft parallel ein
  anderer Lauf mit Migration, ordnet der Merge.
- *Testweg:* `TagesplanEingriffeTests`, Migrationstest per Roh-SQL, Vitest.
