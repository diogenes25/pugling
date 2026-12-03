---
tags: [typ/protokoll, bereich/pm, bereich/ki-agent, bereich/hausaufgaben]
---

# PM-Sitzung: Nachtlauf h 2026-12-03 (Rand-Flächen: Client, Agent, Sohn-Texte)

**Datum:** 2026-12-02 (Uhr des Rechners; Lauf „2026-12-03-h“)  ·  **Moderation:** PM (Nachtlauf, unbeaufsichtigt, Spur h von vier)
**Teilnehmer:** Creator (KI-Creator) · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Auftrag:** [nachtlauf.md](nachtlauf.md#der-auftragstext), Freigaben 1–12 (13 steht inzwischen auch in der Datei). Spur h: Sprint 1 =
B-1241 + B-1434, Sprint 2 = B-1244 + B-955 (nur ohne Halt nach Sprint 1). Worktree `.claude/worktrees/nachtlauf-2026-12-03-h-a5e0d2`,
Branch `claude/nachtlauf-2026-12-03-h-a5e0d2`, Basis `main` `52001d4a`. Nichts gepusht, nichts nach `main`. Neue Ids nur B-1480…B-1489.

## Runde 1 — Refinement (gegen den Code)

Notizordner der Schwester-Sitzungen gelesen: leer.

- **B-1434 (Defekt) – gegenstandslos.** Die Lücke ist auf `main` schon geschlossen: `b5c79e18` („Merge-Review Fund 3“, Vorfahr von HEAD,
  `git merge-base --is-ancestor` geprüft) lässt `DaySummaryWriter.StaleDaysAsync` (`backend/Pugling.Agent.Creator/DaySummaryWriter.cs:84-96`)
  über `SupervisorApi.ListEvaluationsPageAsync` (`backend/Pugling.Client/SupervisorApi.cs:52-59`) bis `X-Total-Count` blättern; Test
  `ZusammenfassungTests.Veraltete_Tage_werden_auch_hinter_der_ersten_Seite_gefunden` (5 Fächer × 27 Tage = 135 Zeilen). Die Story wurde im
  Nachtlauf d als 🟢 angelegt, der Fix kam erst in der Merge-Orchestrierung. → `verworfen`, Beleg mit eigener Mutante (siehe Verlauf).
- **B-1241 (Aufräumen) – halb erledigt.** `GetSchoolHomeworkAsync`/`ImportSchoolHomeworkAsync` stehen seit B-656/B-1260
  (`SupervisorApi.cs:360-368`). Es fehlen genau die drei Zugangs-Methoden für `GET/PUT/DELETE …/children/{childId}/school-account`
  (`SchoolAccountController.cs:22-48`). Die Tests legen den Zugang roh per `PutAsJsonAsync` an (`HomeworkAgentTests.cs:73`). Autonom gegrillt
  (Freigabe 1), Entscheidungen in der Story.
- **B-1244 (Aufräumen) – bestätigt.** `frontend/src/sohn/WortZeile.tsx:27-29`: der Knopf trägt nur `t("words.reveal")`/`t("words.hide")`. Die Zeile
  liegt **nicht** in `Lektion.tsx` (Revier von Spur f), sondern in `WortZeile.tsx`, gerendert aus `SohnWoerter.tsx` → baubar. Wichtig fürs Grillen:
  sichtbar ist die Vorgabe `word.translation`, versteckt die Lösung `word.word` – das Label darf nur die Vorgabe nennen.
- **B-955 (Aufräumen) – Produktfrage, Halt.** Siehe Story; Fundorte haben sich seit dem Anlegen verschoben (Kind-Hub „Münzen heute“ steht jetzt
  im Türme-Abschnitt `VaterKind.tsx:459`, der Bonus-Abschnitt sagt „Heute verdient“ `VaterKind.tsx:399`; 🏆 in `SohnProgress.tsx:125`). Jede
  Behebung wählt neue sichtbare Wörter für Vater und Sohn (welche Zahl heißt „Münzen heute“, wie heißt die 🏆-Zahl). Nach dem Auftrag halte ich hier
  an und notiere die Fragen, statt sie zu entscheiden.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Ein Agent kann den Schulzugang eines Kindes über `Pugling.Client` lesen, setzen und entfernen, ohne selbst HTTP zu schreiben –
belegt durch einen Test, der nur den Client benutzt.
**Umfang:** B-1241 (B-1434 fällt als gegenstandslos heraus).
**Entwickler-Brief (vor dem ersten Edit):**

- Quelle der Wahrheit: `SchoolAccountController` (Routen, Rückgaben), `SchoolDtos.cs` (Verträge, unverändert). Kein neuer Vertrag, keine Migration.
- Senke: die drei Methoden in `SupervisorApi.cs`, Abschnitt „Homework“, neben den vorhandenen Schul-Methoden.
- Drei Nachbarn: andere **Schreiber** des Zugangs = nur der Controller (Vater-Web schreibt über dieselbe Route, `frontend/src/lib/api.ts`);
  **zurückhaltende Regel** an derselben Ausgabe = das Passwort steht in keiner Antwort (`SchoolHomeworkTests.Das_Passwort_Steht_In_Keiner_Antwort`) –
  der Client gibt nur `SchoolAccountResponse` zurück, das kein Passwort trägt; **lazy** Vorbedingung: keine.
- Tor-Prüfliste: neuer Fehlercode – keiner; neue Route – keine (Ratsche `FullRunTouchedActions` bleibt); neuer Routen-Parametertyp – keiner;
  Datum in Meldung – keins. `ClientRouteGuardTests` zählt Aufrufstellen nur nach unten (`MinimumCallSites` 130) → +3 Aufrufstellen, kein Pflichtzeilen-
  Nachzug. Vorhergesagte Bestandstest-Änderung: `HomeworkAgentTests.cs:73` wechselt von rohem PUT auf den Client (gewollt, Freigabe 13).
- Testweg: neuer Fall in `HomeworkAgentTests` (hat `SchoolWebAppFactory` + Client), Rundlauf Get→Set→Get→Change→Delete→Get→Delete(404). Mutanten
  je Methode (Route, Verb). Kein Rollengang im Browser möglich (Fläche ohne UI): Ersatz ist der Client-Test gegen den In-Process-Server.

## Verlauf

- B-1434 → `verworfen` (gegenstandslos, Beleg-Mutante M4 unten). B-1241 → `geschaetzt` (XS), B-1244 → `geschaetzt` (XS), B-955 → `ausformuliert`
  mit Halt (Fragen in der Story).
- **B-1241 gebaut:** `SupervisorApi.GetSchoolAccountAsync`/`SetSchoolAccountAsync`/`DeleteSchoolAccountAsync`; Test
  `HomeworkAgentTests.Client_Liest_Setzt_Aendert_Und_Loescht_Den_Schulzugang`; Helfer `SchoolChildAsync` auf den Client (vorhergesagt).
  Gezielt 59/59 grün (Release, `HomeworkAgentTests|ClientRouteGuard|ZusammenfassungTests|SchoolHomework`).
- `pugling-reviewer` (ohne Build, parallel zur Suite): kein 🔴. **🟡 1** zweiter roher PUT in `SchoolHomeworkImportTests.cs:39` → auf den Client
  umgestellt (ändert Tests, **Zähler 1**). 🟢 Abschnittsüberschrift im Client → „School access & homework“ (nur Kommentar, ohne Zählung). 🟢
  Verweis in Entscheidung 2 → `SetDailySummaryAsync` (nur Doku, ohne Zählung).
- **Zähler Sprint 1: 1** (von höchstens 5).
- Volle Suite nach dem Fix (Release): **3165/3165 grün, exit 0** (12 min 30 s, vier Spuren parallel). Ein erster Lauf vor dem Fix wurde abgebrochen
  (er hätte den alten Stand gemessen). Generatoren schrieben nur Zeilenenden in `docs/api-examples`/`docs/openapi` – zurückgesetzt, Inhalt unverändert.
- Mutanten (`mutant-probe.py`, Debug). M4 aus dem ersten Lauf (22:54), M1–M3 nach der letzten Code-Änderung wiederholt (23:17):

| Mutante | Stelle | erwartet | gemessen |
|---|---|---|---|
| M1 Get-Route `school-accounts` | `backend/Pugling.Client/SupervisorApi.cs:362` | rot | rot |
| M2 Set-Verb POST | `backend/Pugling.Client/SupervisorApi.cs:366` | rot | rot |
| M3 Delete-Verb GET | `backend/Pugling.Client/SupervisorApi.cs:370` | rot | rot |
| M4 B-1434 nur erste Seite | `backend/Pugling.Agent.Creator/DaySummaryWriter.cs:93` | rot | rot |

  Grundlinie nach dem Zurückspielen jeweils grün.

- Commit `c3f5d8c4` (B-1241 abgenommen, B-1434 verworfen).

## Runde 2 — Re-Review / Abnahme Sprint 1

- **Creator (KI-Agent):** abgenommen – „Ich kann den Zugang mit `Get/Set/DeleteSchoolAccountAsync` pflegen, ohne HTTP zu schreiben; ein falscher
  Pfad oder ein falsches Verb fällt im Test.“ Kein Browser-Rollengang: die Fläche hat keine Oberfläche; Ersatz ist der Client-Test gegen den
  In-Process-Server mit dem Vater-Konto (benannt in B-1241).
- **Vater, Sohn:** Regressionszeugen – Suite grün, kein Pfad von ihnen im Diff (nur Client und Tests).
- **Sprint-Ziel erreicht.** Kein Halt: Zähler 1, kein neues Tor.

## Retrospektive Sprint 1

**Nachschau:** Erster Sprint dieser Spur, kein eigener Vorsprint. Teil-Blick auf `b5c79e18` (Merge-Fix zu B-739): Schleife in
`DaySummaryWriter.cs:84-96` gegen die Seitenlogik des Servers gelesen (`skip` = bisher gelesene Zeilen, Abbruch bei leerer Seite oder Summe erreicht)
und per Mutante M4 bestätigt, dass der Test sie trägt. Kein `nachgeschaut`-Stempel an B-739 – geprüft ist nur dieser eine Fix, nicht die Story.
Index: **Nachgeschaut 620 von 702** abgenommenen (`backlog-index.sh`, INDEX.md danach zurückgesetzt, um Merge-Konflikte mit den anderen Spuren zu
meiden).

- **Was durchrutschte:** (a) B-1434 stand als `idee` im Backlog, obwohl die Merge-Orchestrierung die Lücke schon geschlossen hatte – der Fix-Commit
  nannte B-739, nicht die bereits angelegte Story. Ein Nachtlauf hätte sie fast ein zweites Mal gebaut; nur „erst am Code reproduzieren“ fing es.
  (b) Mein Brief nannte als andere Schreiber nur Controller und Vater-Web; den zweiten rohen Test-Schreiber in `SchoolHomeworkImportTests.cs:39` hatte
  mein `grep` schon gezeigt, ich habe ihn übersehen. Der Reviewer fand ihn.
- **Vorschlag (H1, nicht gelandet, Freigabe 3):** Die Merge-Orchestrierung prüft je Review-Fix per `grep` im Backlog, ob der Fund schon eine Story hat
  (Datei/Methode des Funds), und schließt sie im selben Commit (`verworfen` mit `grund: behoben durch <commit>`). Ort wäre der Merge-Abschnitt in
  `pm-loop` Step 4. Ob das gilt, entscheidet der Vater.
- Zu (b) kein Mechanismus: der `grep` lag vor, die Lücke war Lesen, nicht Suchen.

## Sprint 2 — Ziel & Umfang

**Sprint-Ziel:** Der Sohn hört in „Meine Wörter“ mit dem Screenreader, zu welchem Wort ein „Lösung zeigen“-Knopf gehört – ohne dass der Knopf die
Lösung verrät.
**Umfang:** B-1244. B-955 bleibt draußen (Halt vor dem Grillen, Begriffe sind Produktentscheidung, Fragen in der Story).
**Entwickler-Brief (vor dem ersten Edit):**

- Quelle der Wahrheit: `WordMastery.translation` (Vorgabe, sichtbar) und `word.word` (Lösung, versteckt) in `frontend/src/sohn/WortZeile.tsx`.
- Senke: das `aria-label` des Knopfs in `WortZeile.tsx`; Texte als `words.revealFor`/`words.hideFor` mit Platzhalter `{{prompt}}` in `de.ts`/`en.ts`.
- Drei Nachbarn: anderer **Schreiber** des Knopfnamens – keiner (nur `WortZeile`); **zurückhaltende Regel** an derselben Ausgabe – B-1158
  Entscheidung 7 (Lösung erst auf Antippen) → der Name darf `word.word` nicht tragen; **lazy** – keine.
- Tor-Prüfliste: kein Backend, keine Route, kein Fehlercode; `i18n.test.ts` (Parität de/en) muss die zwei neuen Schlüssel in beiden Sprachen sehen.
- **Vorhergesagte Bestandstests (Freigabe 13):** gewollter neuer Name kippt `src/sohn/Wissensgrad.test.tsx:57` und `:66`,
  `src/sohn/SohnWoerter.test.tsx:55`, `e2e/wissensgrad.spec.ts:93` (suchen „Lösung zeigen“/„Lösung verbergen“ als genauen Namen).
- Testweg: Vitest `Wissensgrad.test.tsx` (neuer Fall), `tsc -b`, volle Vitest-Suite, E2E `wissensgrad.spec.ts` als Rollengang (Ports 5224/5194),
  Mutanten.

### Verlauf Sprint 2

- **B-1244 gebaut:** `aria-label` in `WortZeile.tsx:30`, Schlüssel `words.revealFor`/`words.hideFor` (de/en). Bestandstests `Wissensgrad.test.tsx:57,65`,
  `SohnWoerter.test.tsx:55,57` auf den vollen Namen – **vorhergesagt, ohne Zählung** (Freigabe 13). `e2e/wissensgrad.spec.ts:93` fiel nicht (Playwright
  vergleicht Teilstrings), wurde aber auf `exact: true` mit vollem Namen geschärft, damit der Rollengang den neuen Namen beweist.
- `tsc -b` sauber; Vitest voll **1678/1678** (149 Dateien, exit 0); `old-phrases.py` leer; E2E `wissensgrad.spec.ts` **1 passed, 1 gelaufen**
  (Ports 5224/5194, Server vom Spec-Lauf frisch gestartet).
- `frontend-reviewer`: kein 🔴/🟡. 🟢 Sonderzeichen-Fall (`escapeValue`) → Test ergänzt, **ohne Zählung** (Freigabe 10); 🟢 gleiches Muster im
  Vater-Lernstand → **B-1480** (`idee`).
- Mutanten (`mutant-probe.py`, Vitest; V1–V4 23:28, V1–V3 + V5 nach der letzten Änderung):

| Mutante | Stelle | erwartet | gemessen |
|---|---|---|---|
| V1 Name trägt `word.word` | `frontend/src/sohn/WortZeile.tsx:30` | rot | rot |
| V2 kein `aria-label` | `frontend/src/sohn/WortZeile.tsx:30` | rot | rot |
| V3 offen und zu gleich benannt | `frontend/src/sohn/WortZeile.tsx:30` | rot | rot |
| V4 Text ohne Platzhalter | `frontend/src/i18n/de.ts:335` | rot | rot |
| V5 Platzhalter maskiert | `frontend/src/lib/i18n.ts:44` | rot | rot |

- Commit `841d38c9` (B-1244 abgenommen, B-1480 angelegt). **Zähler Sprint 2: 0.**

## Runde 3 — Re-Review / Abnahme Sprint 2

- **Sohn:** abgenommen (Maschinen-Gang) – die E2E öffnet als Sohn „Meine Wörter“, findet „Lösung zeigen: die Straße“ mit genauem Namen und deckt nur
  diese Zeile auf; die Lösung steht vorher nirgends. **Offen für einen Menschen:** wie TalkBack auf dem Handy den Namen tatsächlich vorliest (kein
  Blocker; Label-in-Name ist gemessen, das Vorlesen nicht).
- **Vater, Creator:** Regressionszeugen – Vitest voll grün, kein Pfad von ihnen im Diff.
- **Sprint-Ziel erreicht.**

## Retrospektive Sprint 2

**Nachschau:** Sprint 1 (B-1241, `c3f5d8c4`): `grep -rl "school-account" backend --include=*.cs` – außer Controller, Service-Meldung und Client nur
`SchoolHomeworkTests.cs` (prüft den Endpunkt selbst, gewollt roh). Kein Defekt entgangen; `nachgeschaut: 2026-12-02` an B-1241 gesetzt. B-1434 ist
`verworfen`, nichts nachzusehen. Index vor dem Sprint: 620 von 702 (unverändert bis zur Neuerzeugung durch die Orchestrierung).

- **Was die eigenen Tore durchließen:** nichts gemessen. Ein Punkt fiel beim Bauen auf: der Entwickler-Brief sagte vier Bestandstests voraus, nur drei
  fielen – Playwright `getByRole({ name })` vergleicht als Teilstring, Testing Library genau. Die Vorhersage war damit zu weit, nicht zu eng; hätte ich
  den E2E nicht geschärft, hätte er den neuen Namen gar nicht bewiesen und trotzdem grün gestanden.
- **Vorschlag (H2, nicht gelandet, Freigabe 3):** In `frontend/CLAUDE.md` neben der `getByLabel`-Regel einen Satz: „Ein E2E, der einen Knopf über
  einen *geänderten* Namen findet, nimmt `exact: true` – sonst bleibt er grün, auch wenn der neue Name fehlt.“ Ob das gilt, entscheidet der Vater.

## Abschlussbericht

**Branch** `claude/nachtlauf-2026-12-03-h-a5e0d2`, **letzter Code-Commit** `841d38c9` (dieses Protokoll im Commit danach). Nichts gepusht, nichts
nach `main`. **Keine Migration.**

| Story | Ergebnis | Commit |
|---|---|---|
| B-1241 Client-Methoden Schulzugang | **abgenommen** (XS; Get/Set/DeleteSchoolAccountAsync, Test-Helfer auf den Client) | `c3f5d8c4` |
| B-1434 veraltete Tage über eine Seite | **verworfen** – gegenstandslos, seit `b5c79e18` auf `main` behoben; Mutante belegt den Test | `c3f5d8c4` |
| B-1244 Wortliste „Lösung zeigen“ | **abgenommen** (XS; `aria-label` mit der Vorgabe, nie der Lösung) | `841d38c9` |
| B-955 Münzen-Begriffe | **angehalten** auf `ausformuliert` (Fundorte korrigiert, drei Fragen an den Vater) | `3aca03a6` |
| B-1480 Vater-Lernstand „Einzelheiten“ | **neu** (`idee`, aus Review) | `841d38c9` |

**Testzahlen (echt):** Backend-Suite `dotnet test Pugling.sln -c Release` **3165/3165**, exit 0 (nach dem letzten Backend-Edit; Sprint 2 änderte kein
`.cs`). Vitest **1678/1678** (149 Dateien), exit 0. E2E `wissensgrad.spec.ts` **1/1** (1 gelaufen); die volle E2E-Suite lief nicht (Sprint 2 fügt keinen
Block hinzu, nur einen Knopfnamen; die alte Wendung findet `grep` in keiner Spec mehr). Mutanten: 4 Backend + 5 Frontend, alle rot.
**Zähler:** Sprint 1 = 1 (🟡 roher Test-PUT), Sprint 2 = 0.

**Offene Fragen an den Vater:**

1. **B-955 (1):** Kind-Hub – heißen die Abschnitts-Zahlen „Bonus-Münzen heute“ und „Spiel-Münzen heute“, und bleibt „Münzen heute“ der Startseite für
   alle Münzen? Oder zeigt der Kind-Hub auch die Gesamtzahl?
2. **B-955 (2):** Wie heißt die 🏆-Zahl der Sohn-App (Punkte der Positionen über die Planlaufzeit) – „Zielpunkte“, „Punkte im Plan“, oder entfällt der Chip?
3. **B-955 (3):** Nachtrag in der Zeitleiste – Hinweis „Bonus am Nachtragstag gebucht“ genügt, oder soll der Bonus dem nachgetragenen Tag zugeordnet
   werden (B-954 Entscheidung 6 neu)?
4. **Retro-Vorschläge (nur vorgeschlagen):** H1 Merge-Orchestrierung schließt eine vorhandene Story im selben Fix-Commit; H2 `exact: true` für E2E,
   die einen geänderten Namen prüfen.
5. **Menschlicher Check B-1244:** einmal mit TalkBack „Meine Wörter“ durchwischen – hört man „Lösung zeigen: <Wort>“?

## Runde 4 — B-955 nach den Antworten

Die Orchestrierungs-Sitzung („4 Nachtläufe starten“) hat am 2026-12-03 die drei B-955-Fragen stellvertretend beantwortet – auf Anweisung des Nutzers
(„Ja, wie zuvor“ = nach Empfehlung der Orchestrierung) – und Sprint 3 beauftragt, Zähler neu ab 0. Die Retro-Vorschläge H1/H2 nimmt sie beim Merge mit
(nicht landen); der TalkBack-Check zu B-1244 bleibt beim Vater. Eingetragen in B-955 `## Entscheidungen`, gegrillt (Begründung/Kosten), geschätzt **S**.
Beim Grillen gefunden: die Vater-Plan-Seite nennt dieselbe Zahl „Zielbonus gesamt“ → **B-1481** (`idee`, `art: Frage`), nicht entschieden.

## Sprint 3 — Ziel & Umfang

**Sprint-Ziel:** Der Vater liest auf Startseite und Kind-Hub „Münzen heute“ nur noch für die Summe aller Münzen des Tages, und der Sohn liest an der
🏆-Zahl, dass sie „Punkte im Plan“ sind, nicht Münzen.
**Umfang:** B-955.
**Entwickler-Brief (vor dem ersten Edit):**

- Quelle der Wahrheit: `ChildDay.CoinsToday` (`GET supervisor/children/daily-overview`, `api.childrenDaily`) für die Kopfzahl – dieselbe Quelle wie
  `VaterDashboard.tsx:151`, kein neuer Endpunkt. `ExtraTrainingOverview.coinsToday` (Bonus) und `TowerGameOverview.coinsToday` (Spiel) bleiben die
  Zahlen der Abschnitte. `ProgressView.totalPoints` für den Chip.
- Senken: die Kopfzeile des Kind-Hubs (`VaterKind.tsx`, neben 🪙/💎), die Zeilen in `BonusSection` (`:399`) und `TowerGameSection` (`:459`), der Chip
  in `SohnProgress.tsx:125` über `t("progress.planPoints")`, eine Erklärzeile in `ChildrenTimeline.tsx`.
- Drei Nachbarn: andere **Schreiber** derselben Worte – `VaterDashboard.tsx:151` („Münzen heute“, bleibt), Sohn-Texte `bonus.coinsToday`
  („Heute verdient: N / Deckel“, bleibt; B-533-Spiegel bricht im Wortlaut, Kosten in Entscheidung 1), `VaterPlanDetail.tsx:93` („Zielbonus gesamt“, →
  B-1481); **zurückhaltende Regel** – keine (keine Lösung im Spiel); **lazy** – der Tagesüberblick rechnet „heute“ im Lerntag, der Kind-Hub fragt
  ihn ohne Datum, also denselben Tag wie die Startseite.
- Tor-Prüfliste: kein Backend, keine Route, kein Fehlercode. `i18n.test.ts` sieht den neuen Schlüssel in de/en. `lesefehler.test.ts`: der neue Abruf
  meldet sein Scheitern über `ListenAusfall`.
- **Vorhergesagte Bestandstests (Freigabe 13):** `e2e/bonus-deckel.spec.ts:22,35,43` (suchen „Heute verdient: … von …“ im Kind-Hub). Sohn-Specs
  `bonus.spec.ts:87`, `bonus-deckel-voll.spec.ts:94`, `mischrunde.spec.ts:106`, `SohnMischrunde.test.tsx:130,138` lesen die Sohn-Zeile und bleiben.
- Testweg: Vitest (Kind-Hub-Bausteine, Chip, Zeitleiste), volle Vitest-Suite, E2E `bonus-deckel.spec.ts` + `wissensgrad.spec.ts` (Erfolge-Seite) als
  Rollengang (Ports 5224/5194), Mutanten; `frontend-reviewer`, `web-design-guidelines` erlaubt.

### Verlauf Sprint 3

- **B-955 gebaut:** Kopfzahl „Münzen heute“ im Kind-Hub (Hook `useMuenzenHeute`, Quelle `daily-overview`), „Bonus-Münzen heute“/„Spiel-Münzen heute“
  in den Abschnitten, Chip „🏆 Punkte im Plan“ in der Sohn-App, Nachtrags-Hinweis über der Zeitleiste. Kein Backend.
- Bestandstests: `e2e/bonus-deckel.spec.ts:22,35,43` – **vorhergesagt, ohne Zählung**. Neue Spec `e2e/muenzen-heute.spec.ts`; `wissensgrad.spec.ts` und
  `vater-zeitachse.spec.ts` um je eine Zusicherung ergänzt.
- `frontend-reviewer`: kein 🔴; 🟡1 Fehlerkasten riss die Kopfzeile → behoben (**Zähler 1**); 🟡2/🟡3 verwaiste Kommentare (ohne Zählung); 🟡4 Wortkollision
  „Bonus“ → Frage **B-1482** (entschiedener Wortlaut bleibt); 🟢5 Stale-Wache entfernt (ohne Zählung). Re-Review über die Fixes: kein 🔴/🟡.
- Nach den Fixes: `tsc -b` sauber, Vitest voll **1685/1685** (exit 0), E2E **4/4** (4 gelaufen: `muenzen-heute`, `bonus-deckel`, `wissensgrad`,
  `vater-zeitachse`), Mutanten (Vitest):

| Mutante | Stelle | erwartet | gemessen |
|---|---|---|---|
| W1 Kopfzahl des ersten Kindes | `frontend/src/vater/VaterKind.tsx:653` | rot | rot |
| W2 Lesefehler verschluckt | `frontend/src/vater/VaterKind.tsx:656` | rot | rot |
| W3 Bonus wieder „Heute verdient“ | `frontend/src/vater/VaterKind.tsx:402` | rot | rot |
| W4 Spiel wieder „Münzen heute“ | `frontend/src/vater/VaterKind.tsx:462` | rot | rot |
| W5 Emoji vorgelesen | `frontend/src/sohn/SohnProgress.tsx:127` | rot | rot |
| W6 Chip ohne Wort | `frontend/src/sohn/SohnProgress.tsx:127` | rot | rot |
| W7 kein Nachtrags-Hinweis | `frontend/src/vater/ChildrenTimeline.tsx:70` | rot | rot |

- **Zähler Sprint 3: 1.**

## Runde 5 — Re-Review / Abnahme Sprint 3

- **Vater:** abgenommen (Maschinen-Gang) – „Auf der Startseite steht bei meinem Kind ‚Münzen heute‘, im Kind-Hub oben dieselbe Zahl mit demselben Wort;
  Bonus und Spiel sagen, was sie zählen. Über der Zeitleiste steht, warum ein Nachtrag am Nachtragstag bucht.“ (E2E `muenzen-heute`, `bonus-deckel`,
  `vater-zeitachse`). Offen: B-1481 (Zielbonus gesamt ↔ Punkte im Plan), B-1482 (Wort „Bonus“ im Hinweis).
- **Sohn:** abgenommen (Maschinen-Gang) – der Chip auf „Erfolge“ heißt „Punkte im Plan“ (E2E `wissensgrad`). Wie die breitere Zeile auf dem Handy wirkt,
  sieht ein Mensch.
- **Creator:** Regressionszeuge – kein Pfad im Diff, Vitest grün.
- **Sprint-Ziel erreicht.**

## Retrospektive Sprint 3

**Nachschau:** Sprint 2 (B-1244, `841d38c9`): `grep` auf „Lösung zeigen“/„Lösung verbergen“ außerhalb `src/i18n/` – nur die nachgezogenen Tests, die E2E
mit `exact: true`; der Knopfname in `WortZeile.tsx:30` liest weiter `word.translation`. Kein Defekt entgangen; `nachgeschaut: 2026-12-03` an B-1244.

- **Was die eigenen Tore durchließen:** der Platz des Fehlerkastens. Mein Test prüfte, *dass* der Kasten erscheint, nicht *wo*; die Komponente gab Pille und
  Kasten als ein Stück zurück, also konnte er nur in der Zeile landen. Gefunden hat es der Reviewer beim Lesen, nicht ein Test.
- **Vorschlag (H3, nicht gelandet, Freigabe 3):** In `frontend/CLAUDE.md` zur Regel „Gescheitertes Lesen → `ListenAusfall`“ ein Halbsatz: „…und nie in
  einer Flex-Zeile neben Pillen oder Knöpfen – dort reißt er die Zeile; Kasten unter die Zeile.“ Ob das gilt, entscheidet der Vater.
- Commit `5d19707e` (B-955 abgenommen, B-1481/B-1482 angelegt).

## Abschlussbericht nach Sprint 3

**Branch** `claude/nachtlauf-2026-12-03-h-a5e0d2`, **letzter Code-Commit** `5d19707e` (dieses Protokoll im Commit danach). Nichts gepusht, nichts nach
`main`. **Keine Migration**, kein Vertragsbruch, keine neue Route.

| Story | Ergebnis | Commit |
|---|---|---|
| B-1241 Client-Methoden Schulzugang | **abgenommen** (Sprint 1) | `c3f5d8c4` |
| B-1434 veraltete Tage über eine Seite | **verworfen** – gegenstandslos seit `b5c79e18` | `c3f5d8c4` |
| B-1244 Wortliste „Lösung zeigen“ | **abgenommen** (Sprint 2), `nachgeschaut` 2026-12-03 | `841d38c9` |
| B-955 Münzen-Begriffe | **abgenommen** (Sprint 3, nach stellvertretenden Entscheidungen der Orchestrierung) | `5d19707e` |
| B-1480 Vater-Lernstand „Einzelheiten“ | neu, `idee` (Aufräumen) | `841d38c9` |
| B-1481 „Zielbonus gesamt“ ↔ „Punkte im Plan“ | neu, `idee` (Frage) | `5d19707e` |
| B-1482 Wort „Bonus“ im Nachtrags-Hinweis | neu, `idee` (Frage) | `5d19707e` |

**Testzahlen (echt):** Backend-Suite (Release) **3165/3165**, exit 0 – nach dem letzten `.cs`-Edit (Sprint 1; Sprint 2 und 3 änderten kein `.cs`).
Vitest **1685/1685** (149 Dateien), exit 0, nach dem letzten Frontend-Edit. E2E (Ports 5224/5194): `muenzen-heute`, `bonus-deckel`, `wissensgrad`,
`vater-zeitachse` **4/4** (4 gelaufen) nach dem letzten Edit; die volle E2E-Suite lief nicht. Mutanten: 4 Backend, 5 + 7 Frontend, alle rot.
**Zähler:** Sprint 1 = 1, Sprint 2 = 0, Sprint 3 = 1.

**Offene Fragen an den Vater:** B-1481 (welches Wort für `totalPoints` auf beiden Seiten?), B-1482 („Bonus am Nachtragstag gebucht“ behalten oder
„Münzen am Nachtragstag gebucht“?). Retro-Vorschläge H1/H2 nimmt die Orchestrierung beim Merge mit; neu **H3** (`ListenAusfall` nie in einer
Flex-Zeile). Menschliche Checks: TalkBack in „Meine Wörter“ (B-1244), breitere Chip-Zeile auf dem Handy (B-955).
