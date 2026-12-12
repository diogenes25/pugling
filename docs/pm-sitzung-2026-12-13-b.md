# PM-Sitzung: Nachtlauf b – Probeklausur, Mischrunde, Feier

**Datum:** 2026-12-12 (Lauf „2026-12-13-b“, abends gestartet)  ·  **Moderation:** PM
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Die Review-Reste des Merges vom 2026-12-12 ([Protokoll](pm-sitzung-2026-12-12-merge.md)) rund um
Probeklausur, Mischrunde und Feier abarbeiten – unbeaufsichtigt nach `pm-loop`, Freigaben 1–13 aus
[nachtlauf.md](nachtlauf.md).

**Branch:** `claude/nachtlauf-2026-12-13-b-56d58b` im eigenen Worktree. Basis: der Worktree stand auf `1c6f01fe`
(origin), nicht auf main `515597ff`; per `git merge --ff-only 515597ff` vorgespult (Vorfahre, sauber).

**Revier:** `ProbeService` + Tests, `KlassenarbeitKarte`, `SohnProbe`, `SohnMischrunde`, `Celebration` + Tests;
Leiter nur als Testziel (B-1770). Nicht: Schreibsperren (Spur a), Vater-Seiten (Spur c), `game/` (Spur d).

## Refinement

Alle fünf Stories gegen den Code belegt (Ist-Stand mit `Datei:Zeile` in der jeweiligen Story):

| Story | art | Ergebnis |
| --- | --- | --- |
| [B-1771](backlog/B-1771-probe-meldet-falschen-code-wenn-uebung-geloescht.md) | Defekt | Lücke **breiter** als notiert: Alltagsfall ist die Karte, die **vor** dem Laden verschwindet (30 s auf dem Schirm) – dann `probe_out_of_order` „schon beantwortet“. Gegrillt, S |
| [B-1770](backlog/B-1770-probe-bucht-nichts-prueft-die-leiter-nicht.md) | Aufräumen | Vorbedingung per Turm-Lauf Welle 27 (ungebuchte Stufen), Kontrollauswertung im Test. Gegrillt, XS |
| [B-1754](backlog/B-1754-probe-knopf-nur-bei-pruefbarem-stoff.md) | Defekt | Feld `hasCheckableCards` an der Kind-Bereitschaft, dieselbe Kandidatensuche mit Abbruch. Gegrillt, S |
| [B-1774](backlog/B-1774-runden-bildschirm-fehlerzustand-von-hand.md) | Aufräumen | **geteilt**: Zusammenführen bleibt (S); „Erneut versuchen“ ist ein Wunsch → [B-1790](backlog/B-1790-runde-erneut-starten-nach-gescheitertem-start.md), angehalten |
| [B-1773](backlog/B-1773-kleine-feier-schneidet-meilenstein-ab.md) | Defekt | zweiter Fall (Reihenfolge) gefunden. Gegrillt, XS |

**Angehalten (Freigabe 1):** B-1790 (Wunsch). Gebrauchte Entscheidung des Vaters: Soll nach einem gescheiterten Start
von Probe/Mischrunde ein „Erneut versuchen“ erscheinen – bei jedem Fehler oder nur bei Netz-/Serverfehlern?

## Sprint 220 — Ziel & Umfang

**Sprint-Ziel (Sohn):** An der Klassenarbeits-Karte führt der Probe-Knopf nie ins Leere, und in der Probe liest das Kind
keinen Satz über einen Zustand, den die Runde nicht hat – auch wenn der Vater gerade eine Übung aus dem Bündel nimmt.

**Umfang:** B-1771, B-1770, B-1754.

**Entwickler-Brief:**

- *Quelle der Wahrheit:* `ProbeService` – die Kandidatensuche (`CandidatesAsync`) ist die einzige Regel, was eine Probe
  fragen kann; die Bereitschaft fragt dieselbe Methode mit Abbruch an der ersten Karte (B-1754). Die Konfliktzweige
  in `AnswerAsync`/`SubmitAsync` antworten nach dem neu geladenen Stand (B-1771).
- *Senke / Nachbarn (Brief-Regel 2026-12-03):* Feld `HasCheckableCards` – **Schreiber:** nur der Kind-Endpunkt
  `ChildClassTestsController.Readiness`; der geteilte `ClassTestReadinessService.ComputeAsync` liefert `false`, sein
  zweiter Leser `ChildrenGlanceService` liest das Feld nicht. **Andere Zurückhalter am selben Ausgang:**
  `KlassenarbeitKarte` zeigt den Knopf nicht in der Ansicht-als-Kind (`!ansicht`) und nicht ohne Bündel – beide bleiben.
  **Faule Vorbedingung:** keine (die Kandidatensuche ist ein reiner Lesezugriff).
  Konfliktzweige – **andere Schreiber der Kartenzeilen:** Cascade beim Löschen von Übung und Klassenarbeit,
  `DiscardIfStaleAsync`, `StateAsync` (überspringt Karten ohne Wort). Je Reihenfolge ein Test: Löschen vor dem Laden,
  Löschen zwischen Laden und Speichern (`DeleteInWriteWindow`).
- *Guards:* kein neuer Fehlercode, keine neue Route, kein neuer Routen-Parametertyp → keine Pflichtzeile vorhergesagt.
  Additives Response-Feld → Vertrag (`frontend`-Typen) im Worktree neu erzeugen. **Vorhergesagte Bestandstests
  (Freigabe 13):** `KlassenarbeitKarte.test.tsx` – die Fälle, die den Knopf an `exerciseCount` hängen, kippen mit der
  gewollten Änderung (Zeilen beim Bau benannt).
- *Migration:* keine.
- *Reihenfolge:* B-1770 (nur Test) → B-1771 → B-1754 Backend → Vertrag → B-1754 Frontend.
- *Testweg:* `ProbeKlausurTests` (Integration), Messtest Bereitschaft (`CommandCountingWebAppFactory`), Vitest
  `KlassenarbeitKarte.test.tsx`; Rollengang: Probe-E2E + Live-Probe gegen den Kopie-Server `:5202`.

**Fünfer-Zähler Sprint 220:** 0

## Verlauf Sprint 220

**Rote Proben vor dem Fix (Freigabe 5):**

- B-1771: `ProbeKlausurTests` mit den vier neuen Fällen – erwartet 4 rot, gemessen **4 rot / 21 grün** (Failed: 4,
  Passed: 21, Total: 25), je mit dem vorhergesagten falschen Code: AK 1 `409 probe_out_of_order` („answer the card it
  shows now“), AK 2 `409 probe_out_of_order` („already answered“), AK 3 `409 probe_out_of_order` statt 404, AK 4
  `409 probe_completed`. Der Doppel-Tipp-Wächter (AK 5) war vorher grün – er ist kein Fehlerbeleg, sondern hält, dass
  der Fix das echte Doppel-Tippen nicht schluckt (seine Mutante M3).
- B-1770: `Probe_Bucht_Keine_Leiterstufe` vorher grün – Aufräumen, kein Fehler; getragen wird der Fall von seiner
  Mutante M5 und der Kontrollauswertung im Test selbst.
- B-1754 Backend: `Bereitschaft_Sagt_Ob_Die_Probe_Etwas_Fragen_Kann` – erwartet 1 rot, gemessen **1 rot**
  (`KeyNotFoundException`, das Feld fehlt). Messung Bereitschaft vor dem Bau: **7 Befehle** bei 1 wie bei 10 Übungen.
- B-1754 Frontend: `KlassenarbeitKarte.test.tsx` – erwartet 1 rot, gemessen **1 rot / 13 grün** („zeigt keinen
  Probe-Knopf, wenn das Bündel nichts Prüfbares hat“).

**Nach dem Fix:** `ProbeKlausurTests` 26/26 + Messtest grün; betroffene Klassenarbeits-/Blick-Tests 112/112;
`KlassenarbeitKarte.test.tsx` 14/14; Bereitschaft nach dem Bau **12 Befehle** bei 1 wie bei 10 Übungen (+5, konstant).

**Fünfer-Zähler Sprint 220:**

1. `tsc` rot: `VaterAuswertung.test.tsx:135` – die Fixture `stand()` kannte das neue Pflichtfeld `hasCheckableCards`
   nicht. Der Brief hatte nur `KlassenarbeitKarte.test.tsx` vorhergesagt → zählt (Freigabe 11). Behoben durch das Feld in
   der Fixture. (Die Datei liegt nicht auf der Sperrliste von Spur c; nur eine Fixture-Zeile.)

Stand: **1**.

**Mutanten Sprint 220** (`mutant-probe.py`, Backend in Debug, Filter `ProbeKlausurTests|ProbeBereitschaftMessungTests`; Frontend Vitest `KlassenarbeitKarte.test.tsx`; jede mit `fails`-Namen, d. h. am richtigen Ort gefallen):

Gemessen an `29694e9f + Arbeitsbaum geändert`, 2026-12-12 17:13.

| Mutante | Stelle | erwartet | gemessen | Anmerkung |
|---|---|---|---|---|
| M1 B-1771 AK1 Karte weg vor dem Laden | backend/Pugling.Api/Services/Student/ProbeService.cs:145 | red | red |  |
| M2 B-1771 AK2/3 Antwort-Konflikt ohne Neuladen | backend/Pugling.Api/Services/Student/ProbeService.cs:163 | red | red |  |
| M3 B-1771 AK5 Doppel-Tippen als 200 | backend/Pugling.Api/Services/Student/ProbeService.cs:144 | red | red |  |
| M4 B-1771 AK4 Abgabe-Konflikt ohne Neuladen | backend/Pugling.Api/Services/Student/ProbeService.cs:218 | red | red |  |
| M5 B-1770 Abgabe bucht eine Leiterstufe | backend/Pugling.Api/Services/Student/ProbeService.cs:207 | red | red |  |
| M6 B-1754 AK1/3 Bereitschaft ohne Kandidatensuche | backend/Pugling.Api/Services/Student/ProbeService.cs:281 | red | red |  |
| M7 B-1754 AK2 Abbruch an der ersten Uebung statt Karte | backend/Pugling.Api/Services/Student/ProbeService.cs:296 | red | red |  |
| M8 B-1754 AK4 volle Suche statt Abbruch | backend/Pugling.Api/Services/Student/ProbeService.cs:307 | red | red |  |
| M9 B-1754 Karte haengt am Buendel statt an hasCheckableCards | frontend/src/sohn/KlassenarbeitKarte.tsx:32 | red | red |  |

Grundlinie nach dem Zurückspielen: green.

**Review Backend (`pugling-reviewer`), Sprint 220:** keine Blocker; 27/27 Probe-Tests vom Reviewer selbst gefahren.

- 🟡 1: Swagger-Summary `ChildProbesController.Answer` und `ProbeService.AnswerAsync` versprachen weiter „409 bei anderer
  Karte“ – seit B-1771 gilt das nur für Karten **dieser** Runde. Behoben (nur Doku-Kommentar → **zählt nicht**,
  Freigabe 3: Kommentar/Doku).
- 🟢 2: ein zweiter Konflikt innerhalb des einen Neu-Laufs wäre ein 500 statt des alten 409. Behoben mit je einem
  zweiten `catch` (alter Code) – **ohne Zählung** (Freigabe 10).
- 🟢 3: `HasCheckableCards: false` im geteilten Dienst heißt „nicht berechnet“ → als
  [B-1791](backlog/B-1791-bereitschaft-pruefbar-als-nicht-berechnet.md) zurückgestellt, **ohne Zählung**.
- 🟢 4: `firstOnly` lädt weiter alle Bündel-Übungen in einer Abfrage (Befehlszahl konstant) – bewusst so gelassen.
- Nachgeschaut vom Reviewer (benannt): fremde/Unsinns-`cardId` schreibt nichts und bewegt keinen Cursor
  (`ProbeService.cs:144–145`, `RunOfAsync` prüft Kind und Arbeit); Doppel-Tippen sequentiell und parallel bleibt 409;
  keine Doppel-Wertung (Rollback + `ChangeTracker.Clear()`); Rolle/Eigentum der Bereitschaft (`ChildOwnershipFilter`);
  Feld ohne Vorgabewert ist im Vertrag Pflicht (Konvention `gen-contract.mjs`).

Stand Fünfer-Zähler: **1**.

**Review Frontend (`frontend-reviewer`), Sprint 220:** keine Blocker. Nachgeschaut (benannt): Ladezustand und fremde
Bereitschaft (`KlassenarbeitKarte.tsx:29`), `!ansicht`, kein anderer Probe-Einstieg (`SohnHome.tsx:64/102/177`,
`startProbe` nur in `SohnProbe.tsx:47`), `no_checkable_content` bleibt in `SohnProbe.tsx:54` abgefangen
(`SohnProbe.test.tsx:67–74`), Vertragsfeld aus dem erzeugten Typ.

- 🟢 1: Kommentar des Falls „ohne Übungen kein Knopf“ beschrieb noch `exerciseCount` → umformuliert, **ohne Zählung**.
- 🟢 2: der `classTestId`-Abgleich am Knopf hatte keinen eigenen Fall (Lücke von vorher) → Fall „zeigt keinen
  Probe-Knopf aus der Bereitschaft einer anderen Arbeit“ ergänzt, **ohne Zählung** (Freigabe 10).

**Verifikation Sprint 220:**

- `dotnet test Pugling.sln -c Release` aus dem Worktree: **3587/3587, exit=0** (32 min). Davor zwei ungültige Läufe unter
  der Last der vier Spuren: (1) Testprozess-Absturz `exit code -1073741819` nach 2066 Tests, dazu
  `ContractDocumentTests` mit HTTP-Abbruch nach 4 min; (2) mein `timeout 3300` gerissen, `OpenApiExampleTests` und
  `SchreibwegMessungTests` mit HTTP-Abbruch, MSBuild-Knoten vorzeitig beendet. Keiner der Fehler liegt in einer Datei
  dieses Diffs; der dritte Lauf (Build `-m:1`, ohne enges Limit) war vollständig grün.
- Vitest Volllauf: **2061/2067**; die 6 roten in 4 nicht angefassten Dateien (`SohnTest`, `ExerciseFilterBar`,
  `PlanPositionsAdd`, `PlanPositionsStufe`), alle an der 5-s-Grenze – allein wiederholt **63/63 grün**. `tsc -b` grün.
- `dotnet format` über die geänderten Dateien: keine Änderung.

## Runde 1 — Re-Review / Abnahme Sprint 220

- **Sohn (Rolle geändert) – abgenommen.** E2E `probeklausur.spec.ts` + `klassenarbeit-countdown.spec.ts` **2/2 ok**
  (API 5212, Web 5182, Release, Server vom Lauf selbst gestartet nach dem letzten Edit): Knopf an der Karte erscheint bei
  prüfbarem Bündel, Probe läuft bis zur Prognose-Note. Live-Probe am Kopie-Server :5202 (nach dem letzten
  Backend-Edit gebaut): alle 7 echten Klassenarbeiten liefern `hasCheckableCards: true`, auch Friedrichs Mathe-Arbeit
  ohne Vokabeln; ihr Start gibt 200 mit 20 Fragen – Karte und Start sagen dasselbe. Eine echte Arbeit ohne prüfbaren
  Stoff gibt es nicht; der Nein-Fall steht nur im Test. Die Löschen-mitten-in-der-Runde-Pfade (B-1771) sind im Browser
  nicht stabil zu treffen und durch `DeleteInWriteWindow`-Integrationstests belegt.
- **Vater – Regressionszeuge:** Suite grün; seine einzige berührte Datei ist die Fixture `VaterAuswertung.test.tsx`
  (Typ-Zeile, kein Verhalten); seine Bereitschafts-Leser (`VaterClassTests`, `VaterAuswertung`) lesen das neue Feld nicht.
- **Creator – Regressionszeuge:** Suite grün; kein Creator-Pfad im Diff.

## Retrospektive Sprint 220

**Nachschau:** die Herkünfte dieser Spur nachgesehen – B-1750 und B-1751 (Probeklausur, Spur c 2026-12-12) und B-221
(Leiter/Feier, Spur d). Prüfpunkte: `ProbeService` Konfliktzweige gegen Cascade-Löschen (`PuglingDbContext.cs:1210`) →
Durchschlüpfer **B-1771** (`entgangen_bei: [B-1750]`); Karte gegen die Kandidatenregel → B-1754 war bewusst
ausgelassen, kein Durchschlüpfer; `useCelebration` gegen kleine Feiern → **B-1773** (`entgangen_bei: [B-221]`).
`nachgeschaut: 2026-12-12` an B-1750, B-1751, B-221. Index: **Nachgeschaut 682 von 794**.

- **Was die eigenen Tore durchgelassen haben:** der Brief sagte nur `KlassenarbeitKarte.test.tsx` als kippenden
  Bestandstest voraus; ein neues **Pflichtfeld** einer Antwort bricht aber jede `Partial<Typ>`-Fixture des Typs im
  ganzen Frontend (`VaterAuswertung.test.tsx`, gefunden erst von `tsc`). Zähler +1.
- **Vorgeschlagener Mechanismus (nur Vorschlag, Freigabe 3):** in pm-loop Step 4, Guard-Checkliste des Briefs: „neues
  Pflichtfeld in einem Response-DTO → `grep -rn '<TS-Typ>' frontend/src --include=*.test.tsx` und jede Fixture-Fabrik
  als vorhergesagte Zeile nennen“. Kein Tor – die Zeile macht den Fund vorhersagbar statt zählbar.
- **Zweiter Befund (Werkzeug, nicht Produkt):** ein voller Lauf unter vier parallelen Spuren ist zweimal an Last
  gescheitert (Absturz, Zeitlimit). Vorschlag: im Nachtlauf-Auftrag „volle Suite seriell über die Spuren“ (etwa eine
  Sperrdatei im geteilten Notizordner) – bewusst nicht gelandet.
- **Bewusst ungedeckt:** der Nein-Fall von B-1754 an echten Daten (keine solche Arbeit in der DB).
