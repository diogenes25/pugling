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

Sprint 220 committed als `5e2cf87f`. Halt-Bedingung geprüft (README „Der Backlog-Lauf“ Punkt 2, nachtlauf.md Freigabe 3):
kein neues Tor gelandet, Zähler 1 ≤ 5 → weiter.

## Sprint 221 — Ziel & Umfang

**Sprint-Ziel (Sohn):** Kein Erfolg verschwindet still, weil gleich danach eine kleine Feier kam, und Probeklausur wie
Mischrunde zeigen jeden Fehler weiterhin als fokussierten Kasten – aus einer Quelle statt doppelt.

**Umfang:** B-1773, B-1774 (Aufräum-Teil; der Retry-Knopf ist B-1790, angehalten).

**Entwickler-Brief:**

- *Quelle der Wahrheit:* `useCelebration` (`components/Celebration.tsx`) ist die eine Senke jeder Feier; die Regel
  „ein unterbrochener Meilenstein kommt wieder“ gehört dorthin, nicht in die Aufrufer. Für B-1774 ist `useAction` die
  eine Quelle des Fehlers je Runden-Seite.
- *Nachbarn (Brief-Regel 2026-12-03):* andere **Schreiber** der Feier-Ebene: `celebrate` (Meilensteine `medium`/`big`
  aus Missionen, Abzeichen, Leiter, Zielen, Shop, Interessen, Combo; `small` aus Üben/Bonus/Mischrunde/Test) und
  `encourage` (falsche Antwort) – alle gehen durch `show()`. **Zurückhalter am selben Ausgang:** `prefersReducedMotion`
  (nur Konfetti, ändert nichts an der Reihe). Für B-1774: andere Schreiber von `error` je Seite (`SohnProbe.tsx:54/65/92`,
  `SohnMischrunde.tsx:124/136`) – alle fallen weg; `clearAnswers` im Mischrunden-`catch` bleibt (Seiteneffekt).
- *Guards:* keine API-Änderung, kein Vertrag, kein Fehlercode. **Vorhergesagte Bestandstests (Freigabe 13):** keine –
  B-1773 ändert nur den Fall „Meilenstein läuft + kleine Feier“, den `Celebration.test.tsx` „lässt eine kleine
  Rückmeldung weiter sofort erscheinen“ nur bis zum ersten Bild prüft (bleibt grün); B-1774 ist Aufräumen.
- *Reihenfolge:* B-1774 zuerst Tests für die fehlenden Fehlerpfade (grün vor dem Umbau – sie sind der Beleg „kein
  Verhalten ändert sich“), dann der Umbau; B-1773 rote Probe → Fix.
- *Testweg:* Vitest `Celebration.test.tsx`, `SohnProbe.test.tsx`, `SohnMischrunde.test.tsx`; Rollengang E2E
  `probeklausur.spec.ts` + `mischrunde.spec.ts`; das Gefühl des zweiten Abspielens (B-1773) bleibt beim Menschen.

**Fünfer-Zähler Sprint 221:** 0

## Verlauf Sprint 221

**B-1773 rote Probe:** vier neue Fälle in `Celebration.test.tsx` vor dem Fix → **3 rot / 3 grün** (`vitest run
src/components/Celebration.test.tsx`). Rot AK 1 (nach der kleinen Feier `null` statt „Abzeichen“), AK 2 (nach
`encourage` `null` statt „Mission“), AK 3 (B erschien sofort statt „Richtig“) – je an der vorhergesagten Zeile. Grün:
die zwei Bestandsfälle und AK 4 (Absichtsfall gegen ein Einreihen ohne Meilenstein; trägt erst mit dem Fix, Mutante M6
unten). Fix in `useCelebration`: `show()` reiht einen von einer Nicht-Meilenstein-Feier verdrängten Meilenstein vorn ein;
`celebrate` reiht einen Meilenstein auch hinter einen wartenden. Danach 6/6 grün.

**B-1774 Vorlauf:** fünf fehlende Fehlerpfad-Fälle (Probe: Start-Fokus, Antwort, Abgabe; Mischrunde: Start, Abgabe-Fokus)
**vor** dem Umbau geschrieben – `SohnProbe.test.tsx` + `SohnMischrunde.test.tsx` **28/28 grün**. Sie sind der Beleg für
„kein Verhalten ändert sich“. Umbau: neuer Baustein `frontend/src/sohn/RundenFehler.tsx` (Kasten, Fokus beim Erscheinen,
Zurück) + `rundenFehlerText(action.message)`; Start, Antwort, Abgabe je Seite über eine `useAction`, kein `setError`,
kein `errorBox` mehr; der `no_checkable_content`-Satz der Probe sitzt im Formatierer.

**tsc:** zunächst rot – `SohnMischrunde.tsx(44,9) TS6133 'error' never read`: mein Skript-Ersatz traf auch die zweite
`useAction(errorMessage)`-Zeile derselben Datei (im `MischrundeEinstieg`). Zurückgenommen, danach `tsc -b --noEmit`
exit 0. Nicht vom Brief vorhergesagt → **Fünfer-Zähler Sprint 221: 1** (eigener Werkzeugfehler, vor jedem Test gefangen).

**Review `frontend-reviewer`:** keine Blocker; alle B-1773-Fälle nachgerechnet (doppelte Unterbrechung, `encourage`-Folge,
Zeitgeber-Pfad, „Reihe nicht leer ⇒ etwas läuft“) halten.

- 🟡 Start-Tests nicht unter `<StrictMode>` (frontend/CLAUDE.md, B-650) → je ein Fall „startet unter StrictMode genau
  einmal“ in beiden Seiten, `probeSeite` rendert jetzt unter StrictMode. Gemessen: das Ref-Gate `started` allein zu
  entfernen bleibt grün (M9/M10) – die Sperre von `useAction` verwirft den zweiten Lauf schon. Die Fälle sind darum als
  **Absichtserklärung** beschriftet (rot erst, wenn Gate und Sperre fallen).
- 🟢 `RundenFehler` fokussiert jetzt bei jedem neuen Text (`[text]`), nicht nur beim Erscheinen – robust für B-1790.
- 🟢 Probe-Mocks je Fall zurückgesetzt (`beforeEach … mockReset`).
- 🟢 (offen gelassen, in B-1773 vermerkt) Ein wiederholter Meilenstein spielt auch Ton/Haptik ein zweites Mal – so
  entschieden („läuft danach noch einmal ganz“); das Gefühl prüft der Mensch.

**Mutanten Sprint 221** (`mutant-probe.py`, Vitest der drei Dateien, nach dem letzten Code-Edit):

| Mutante | Stelle | erwartet | gemessen | Anmerkung |
|---|---|---|---|---|
| M1 | frontend/src/components/Celebration.tsx:62 | red | red | kein Wiedereinreihen → AK 1, AK 2 |
| M2 | frontend/src/components/Celebration.tsx:62 | red | red | nur `small` reiht ein → AK 2 |
| M3 | frontend/src/components/Celebration.tsx:89 | red | red | nicht hinter wartenden Meilenstein → AK 3 |
| M4 | frontend/src/components/Celebration.tsx:62 | red | red | reiht auch Nicht-Meilensteine ein → AK 4 |
| M5 | frontend/src/sohn/RundenFehler.tsx:10 | red | red | kein Fokus → 4 Fehlerpfad-Fälle |
| M6 | frontend/src/sohn/RundenFehler.tsx:21 | red | red | Fehler nicht aus `action.message` |
| M7 | frontend/src/sohn/SohnProbe.tsx:33 | red | red | Formatierer ohne `no_checkable_content` |
| M8 | frontend/src/sohn/SohnMischrunde.tsx:135 | red | red | `clearAnswers` bei stale fällt |
| M9 | frontend/src/sohn/SohnProbe.tsx:46 | red | green (abweichend) | Gate redundant zur `useAction`-Sperre, s. o. |
| M10 | frontend/src/sohn/SohnMischrunde.tsx:113 | red | green (abweichend) | dito |

Gemessen an `5e2cf87f + Arbeitsbaum`, Grundlinie nach dem Zurückspielen grün. M9/M10 sind kein Beleg und werden nicht als
solcher geführt; danach nur Kommentar-Änderungen in den Tests.

**Verifikation Sprint 221:** `tsc -b --noEmit` exit 0; Vitest der drei Dateien **36/36**; voller Vitest-Lauf
**2076/2078** – die 2 Fehler (`ExerciseItemErklaerung.test.tsx`, `PlanPositionsAdd.test.tsx`, unberührte Vater-Dateien)
sind „Test timed out in 5000ms“ unter der Last der parallelen Spuren, einzeln **12/12 grün**. Kein `.cs` geändert, die
dotnet-Suite aus Sprint 220 (3587/3587) gilt fort. ESLint steht nicht in CI und ist lokal nicht installiert;
Markdown-Lint lokal nicht installiert (npx hätte nachgeladen) – von Hand: je Datei genau ein `#`.

## Runde 2 — Re-Review / Abnahme Sprint 221

- **Sohn (Rolle geändert) – abgenommen.** E2E `probeklausur.spec.ts` + `mischrunde.spec.ts` **2/2 ok** (API 5212, Web
  5182, Release, Server vom Lauf selbst nach dem letzten Code-Edit gestartet): beide Runden laufen bis zum Ergebnis, der
  Umbau auf `RundenFehler` hat keinen Weg verändert. Die Fehlerkästen (Start, Antwort, Abgabe) belegen Komponententests –
  ein abgewiesener Server-Zustand gehört nicht in die E2E. Feier: das Zeitfenster von Sekunden belegt der Hook-Test mit
  Fake-Timern. **Zur menschlichen Prüfung:** stört es, wenn ein Abzeichen nach einer kleinen Feier mit Ton ein zweites
  Mal startet?
- **Vater – Regressionszeuge:** keine Vater-Datei im Diff; volle Vitest-Suite bis auf zwei Last-Timeouts (einzeln grün).
- **Creator – Regressionszeuge:** kein Creator-Pfad im Diff.

## Retrospektive Sprint 221

**Nachschau:** Sprint 220 (B-1771, B-1770, B-1754) gegen Commit `5e2cf87f` nachgesehen; gezielt geprüft, ob die neue
Bereitschaftszeile (`ChildClassTestsController.Readiness`) eine fremde Klassenarbeit anfragen kann – nein, das
Eigentum wird vor `ComputeAsync`/`HasCheckableCardAsync` geprüft (`:52`). Kein Durchschlüpfer.
`nachgeschaut: 2026-12-12` an B-1771, B-1770, B-1754. Index: **Nachgeschaut 685 von 796**.

- **Was die eigenen Tore durchgelassen haben:** ein eigenes Python-`str.replace` traf eine zweite, gleichlautende Zeile
  (`useAction(errorMessage)` im `MischrundeEinstieg`) – `tsc` fing es (TS6133), weil die Variable dort ungelesen blieb.
  Wäre sie gelesen worden, hätte nur das Review es gesehen. Zähler +1.
- **Vorgeschlagener Mechanismus (nur Vorschlag, Freigabe 3):** in `docs/nachtlauf-werkzeug`/den Lehren: „Skript-Edits
  ersetzen nur mit `count == 1`-Zusicherung“ (danach in diesem Sprint so gemacht, `edit()` mit `assert s.count(a)==1`).
  Kein Tor – eine Arbeitsregel für Werkzeugskripte.
- **Zweiter Befund:** die vom Review verlangte StrictMode-Probe ist redundant zur `useAction`-Sperre (M9/M10 grün); der
  Fall ist als Absichtserklärung beschriftet statt als Beleg geführt – die Regel „rote Probe je Fall“ hat das sichtbar
  gemacht, wie sie soll.
- **Bewusst ungedeckt:** das Gefühl des wiederholten Meilensteins (Mensch).

Halt-Bedingung: kein neues Tor gelandet, Zähler Sprint 221 = 1 ≤ 5. Alle fünf Stories des Auftrags sind abgenommen oder
begründet abgespalten → **Lauf beendet**.

## Abschlussbericht Nachtlauf b

- **Abgenommen:** B-1771 (Probe antwortet nach dem echten Stand, wenn Übung/Klassenarbeit mitten in der Runde gelöscht
  wird), B-1770 (Test: Probe bucht keine Leiterstufe), B-1754 (Probe-Knopf nur bei prüfbarem Stoff, neues Pflichtfeld
  `hasCheckableCards` an der Bereitschaft) – Sprint 220; B-1773 (kleine Feier verdrängt keinen Meilenstein), B-1774
  (Fehlerzustand von Probe und Mischrunde aus einer Quelle, Baustein `RundenFehler`) – Sprint 221.
- **Angehalten / neu:** B-1790 (`Wunsch`, „Erneut versuchen“ nach gescheitertem Start) – wartet auf den Vater;
  B-1791 (`Aufräumen`, `idee`: `HasCheckableCards: false` im geteilten Service heißt „nicht berechnet“).
- **Nicht angefasst (Auftrag):** B-1772, B-1752, B-1753.
- **Branch:** `claude/nachtlauf-2026-12-13-b-56d58b` (eigener Worktree, ungepusht, nicht nach `main` gemergt); letzter
  Commit: der Sprint-221-Commit über `5e2cf87f`.
- **Tests:** dotnet `Pugling.sln -c Release` **3587/3587** (Sprint 220, seither kein `.cs`); Vitest voll **2076/2078**,
  2 Last-Timeouts einzeln grün; E2E Sprint 220 2/2, Sprint 221 2/2.
- **Migrationen:** keine.
- **Merge-Hinweise:** neues Pflicht-Antwortfeld `hasCheckableCards` (`ClassTestReadinessResponse`) – andere Spuren mit
  Fixtures dieses Typs brauchen die Zeile; `docs/backlog/INDEX.md` bewusst nicht committet (nach dem Merge neu erzeugen).
- **Fragen an den Vater:** B-1790 (Retry-Knopf nach gescheitertem Start: ja/nein?); B-1752/B-1753 unverändert offen;
  Gefühlsprobe zu B-1773 (zweites Abspielen eines Abzeichens).

## Nachtrag 2026-12-13 — Fragen an den Vater, nach Empfehlung entschieden

Der Vater hat die offenen Fragen delegiert („nach deinen eigenen Empfehlungen“). Entschieden, Begründungen je Story:

- **B-1790 → gegrillt:** „Erneut versuchen“ nur am Start und nur, wo ein neuer Versuch etwas ändern kann (keine
  Server-Antwort, 5xx/408/429); bei fachlicher Absage bleibt der Kasten mit „Zurück“. Der Knopf sitzt in `RundenFehler`.
- **B-1752 → gegrillt:** Prognose = jüngster Probetag (mit „aus N Proben“); sie ersetzt in der Zelle die Stufen-Prognose,
  wenn es eine gewertete Probe gibt; eine nicht abgegebene erste Runde zählt nicht (wie gebaut).
- **B-1753 → gegrillt:** fünf Zahlenfelder mit Default und „Standard wiederherstellen“; der Schlüssel gilt beim Lesen
  rückwirkend (die Runde speichert nur Zählwerte).
- **B-1773 Gefühlsprobe:** das zweite Abspielen bleibt mit Ton; kein Umbau.

Nächste Stufe für alle drei: `/backlog` schätzen, dann bauen.

## Sprint 222 — Ziel & Umfang

**Sprint-Ziel (Vater):** Der Vater sieht nach der echten Arbeit die gemessene Prognose der Probeklausuren neben der Note,
nach dem Notenschlüssel der Lehrerin gerechnet – und das Kind kommt nach einem Netzaussetzer ohne Umweg wieder in seine
Runde.

**Umfang:** B-1753 (Notenschlüssel, Migration), B-1752 (Probe-Prognose in der Vater-Liste), B-1790 (Erneut versuchen).
Auftrag: Nutzer „Ja, bauen“ am 2026-12-13, eigener Worktree `sprint-222`, Branch `sprint/222-probe-prognose` (nicht
gepusht).

**Entwickler-Brief:**

- *Quelle der Wahrheit / Senke:* jede Probe-Note entsteht in `ProbeService.GradeOf` – sie bekommt den Schlüssel der Arbeit
  (`Klassenarbeit.GradeThresholds ?? Grading:Thresholds`). Die Tagesregel („erste Runde des Tages, abgegeben und
  gewertet“) zieht aus `OverviewAsync` in eine statische Funktion, die auch die Vater-Liste nutzt – nicht nachbauen.
- *Nachbarn:* weitere **Schreiber** von `GradeThresholds`: nur `PATCH supervisor/class-tests/{id}` (Anlegen bekommt keinen
  Schlüssel – Default). **Leser der Note unter anderem Namen:** `ProbeResult.ForecastGrade` (Abgabe), `ProbeDayForecast`
  (Übersicht), neu `KlassenarbeitResponse.ProbeForecastGrade`; `SubjectLevelService` bleibt bewusst beim Default (B-682).
  **Zurückhalter an derselben Ausgabe:** `PrognoseZelle` zeigt heute die Stufe (B-746) – sie weicht der Probe, wenn eine da ist.
- *Guards:* kein neuer Fehlercode (`ValidationError`), keine neue Route; neue JSON-Spalte → `JsonValueComparer` (G7) und
  Eintrag in der Längen-Ausnahmeliste neben `PrepLeftOutExerciseIds`; Migration nur verlängern, an Kopie der echten DB proben.
- *Vorhergesagte Bestandszeilen (Freigabe 13):* neue Pflichtfelder an `KlassenarbeitResponse` → jede TS-Fixture dieses Typs
  (grep `predictedLevel` in Tests) und `DocsCapture`/`docs/openapi/v1.json` ändern sich; `ContractDocumentTests` schreibt
  das Dokument neu.
- *Reihenfolge:* B-1753 → B-1752 (liest die Note über dieselbe Stelle) → B-1790 (nur Frontend).
- *Testweg:* Integrationstests in `ProbeKlausurTests` bzw. eigener Datei, Zähltest für die Liste, Vitest für Zelle,
  Formular und `RundenFehler`; Rollengang E2E Probe/Mischrunde/Klassenarbeiten auf eigenen Ports; Migration an der Kopie.

**Fünfer-Zähler Sprint 222:** 3 – (1) `PatchSemanticsTests` ohne Fall für `clearGradeThresholds` (`pugling-reviewer` 🔴,
behoben); (2) Komma im Zahlenfeld des Schlüssels kam je nach Browser nicht an (`frontend-reviewer` 🟡, behoben);
(3) zwei Speichern auf der Detailkarte (🟡, Formfrage → B-1793). Vorhergesagt und nicht gezählt: TS-Fixtures von
`KlassenarbeitResponse` (zwei in `VaterClassTests.test.tsx`), `docs/openapi/v1.json`, `docs/api-examples/class-tests.md`.

## Iteration 222 — umgesetzt

- **Backend (API-First):** Spalte `Klassenarbeit.GradeThresholds` + Migration `NotenschluesselJeArbeit` (nullable, nur
  verlängert); `PATCH supervisor/class-tests/{id}` nimmt `gradeThresholds` (Prüfung `GradeKey.IsValid`, 400
  `validation_error`) und `clearGradeThresholds`; `KlassenarbeitResponse` + `probeForecastGrade`, `probeDays`,
  `gradeThresholds`, `gradeThresholdsDefault`. `ProbeService`: Tagesregel `ForecastRuns` geteilt von Übersicht und
  Vater-Liste, `LatestForecastsAsync` in einer Abfrage, `GradeOf` mit dem Schlüssel der Arbeit (auch an der Abgabe).
- **Frontend:** `PrognoseZelle` mit Probe-Note statt Stufe; `SchluesselEditor` (fünf Textfelder `inputMode=decimal`,
  Feldhilfe `gradeKey`); `RundenFehler` mit `nochmal` und `istVoruebergehend`, eingebaut in Probe und Mischrunde.
- **Verifikation:** `dotnet test Pugling.sln -c Release` 3620/3620; Vitest 2139/2139 (180 Dateien); E2E probeklausur,
  mischrunde, fünf Klassenarbeits-Specs 8/8 auf :5212/:5182 (gezählt, nicht am Exit-Code); Mutanten nach dem letzten
  Edit B1–B16 und F1–F22 alle rot, Grundlinie grün; `pugling-reviewer` (1 🔴 behoben, 2 🟢 davon 1 behoben),
  `frontend-reviewer` (0 🔴, 2 🟡: eins behoben, eins → B-1793; 🟢 Komma-Anzeige und Feldhilfe behoben).
- **Neu im Backlog:** B-1792 (Liste liest das Bündel je Zeile, gemessen 7 vs. 21 Befehle), B-1793 (zwei Speichern).

## Runde 222 — Re-Review / Abnahme

Rollengang an der Kopie der echten DB (`kopie-server.sh`, :5202, Migration dabei eingespielt – 7 Arbeiten, Schlüssel
`null`), per API, weil die Kopie noch keine echte Probe trägt (ProbeKlausur wartet auf den Heimnetz-Start):

- **Sohn (Friedrich):** schreibt die Mathe-Probe zur Arbeit am 16.12. – 12 von 20, 60 %, Prognose Note 4, zählt für
  heute. *Abgenommen* für B-1790 nur an Komponente und E2E: der Knopf „Nochmal versuchen“ braucht für den echten Fall
  ein Handy ohne Netz – **geliefert, Geräteprobe offen**.
- **Vater:** die Liste zeigt bei der Mathe-Arbeit Note 4 aus 1 Probetag, bei den übrigen keine Probe; Schlüssel
  95/90/80/70/60 → Note 5 in Liste und Detail, steigender Schlüssel → 400, Zurücksetzen → Note 4. *Abgenommen* (B-1752,
  B-1753); das Formular und die Zelle hat niemand im Browser geklickt – Vitest trägt sie.
- **Creator:** Regressionszeuge – kein Pfad seiner Ebene im Diff, volle Suite grün.

## Retrospektive

**Nachschau:** die Stories von Sprint 220/221 (B-1770, B-1771, B-1754, B-1774, B-1773) tragen `nachgeschaut` schon ·
Index: Nachgeschaut 697 von 805 abgenommenen.

- **Was die eigenen Tore durchließen:** nichts bis in den Commit. Der fehlende `PatchSemanticsTests`-Fall fiel dem
  Reviewer auf, bevor die volle Suite lief – das reflexive Tor hätte ihn dort ebenso rot gemeldet. Der zwischendurch
  gestrichene `!run`-Schutz fiel beim Schreiben des Mutanten auf (der Fall „Start scheitert, neuer Versuch glückt,
  Antwort scheitert“ fehlte) und steht jetzt als Test.
- **Der eine Mechanismus:** keiner. Begründung: das Tor für Clear-Schalter ist schon reflexiv und hätte gegriffen; ein
  Zusatz im Brief-Prüfstein würde nur früher sagen, was die Suite ohnehin sagt.
- **Bewusst ungedeckt:** Zelle und Formular im echten Browser; „Nochmal versuchen“ mit echtem Netzausfall am Gerät.
