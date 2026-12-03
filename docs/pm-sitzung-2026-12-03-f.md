---
tags: [typ/protokoll, bereich/pm]
---

# PM-Sitzung: Nachtlauf f – die Antwortfläche des Sohns (B-625, B-638)

**Datum:** 2026-12-03 (Lauf gestartet am Abend des 2026-12-02) · **Moderation:** PM (autonomer Nachtlauf, Spur f)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Der Sohn tippt einen mehrteiligen Wortlisten-Eintrag in je ein Feld (B-625); danach, wenn Sprint 1 ohne Halt
endet, sieht er Formeln im Aufgabentext gesetzt (B-638).

Auftrag: Orchestrierungs-Sitzung, Spur f von vier parallelen Läufen (e, f, g, h). Freigaben 1–13 aus
[nachtlauf.md](nachtlauf.md) gelten. Branch `claude/nachtlauf-2026-12-03-f-f63c80`, Basis `52001d4a`. Neue Story-Ids nur
B-1460 bis B-1469.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Sohn bekommt zu „quel / quelle / quels / quelles“ vier Kästchenreihen (bzw. vier Textfelder), tippt
die Formen in beliebiger Reihenfolge, und drei von vier zählen im Üben halb, im Test falsch.

**Umfang:** B-625 (`geschaetzt`, L, `wo: beides`, keine Migration).

**Vorgänger am Code geprüft:**

- B-624 trägt: `AnswerGrader.IsAccentSlip`, `ReviewEvent.AccentSlip` (Combo überspringt), `PositionPlayService.ApplyAccentSlip`
  (Kasten hält), Ausgang `ReviewOutcome.AccentSlip`, Blatt „halb“ in `Lektion.tsx` (`RueckmeldungsBlatt`, Klasse `halb`).
- B-626 trägt: `WordListPlaceholders` (Contracts), `AnswerVariants.AccessoryMask`/`Of` (Platzhalter dürfen fehlen),
  `StageMechanics.EntryLetterBoxPattern`.

**Entwickler-Brief:**

- *Quelle der Wahrheit:* eine Zerlegung `AnswerVariants.Parts(entry)` (Trenner von B-462: `;`, ` / `, `,` außerhalb von
  Klammern und nicht in einer Wendung; neu der Schrägstrich ohne Leerzeichen zwischen zwei Wörtern, B-625/8; gleiche
  Teile zusammengefasst, B-625/5; ein Teil nur aus Platzhaltern bleibt am Nachbarn, B-625/6). `ContentItem.TypedParts()`
  liefert sie für ein Wortlisten-Atom, sonst den einen Eintrag. Anzeige (Masken) und Bewertung lesen beide **nur** diese
  Funktion (Risiko 3).
- *Senke der Bewertung:* `AnswerGrader.GradeTyped(given, item)` – Teile gegen Felder, bipartite Zuordnung (Risiko 2),
  Ergebnis je Feld und Treffer. Die Antwort reist als `GivenParts` (additiv) **und** als `GivenAnswer` = Teile mit ` / `
  verbunden (gespeichert wird wie bisher ein Text, keine Migration); bewertet wird der verbundene Text, damit Verlauf,
  Test-Ergebnis und Mischrunde aus dem gespeicherten Text dasselbe nachrechnen. Aufrufer: Üben (`PositionPracticeController.Review`),
  Test (`PositionTestsController` Einzel- und Sammelabgabe), Vorschau/Bonus/Mischrunde (alle über
  `ExercisePreviewService.GradeByIndex`).
- *Drei Nachbarn der Senke:* (1) weitere Schreiber des Ergebnisses: `ItemProgressService.RecordAsync` (bleibt hart, B-624/7),
  `ReviewEvent.AccentSlip` als Halb-Kennzeichen der Combo; (2) Regeln, die an derselben Ausgabe schon etwas zurückhalten:
  `IsMisspelled`/`IsAccentSlip` (Etiketten je Karte – für mehrteilige Einträge nicht berechnet, das Blatt zeigt je Feld),
  der Turm (`TowerGameService.Upgrade`, eigenes Spiel, nicht im Umfang) und die Lernkarte (B-598, nicht im Umfang
  von B-625/2); (3) Faltung: `Of` bleibt für Auswahl-Distraktoren und Nicht-Tipp-Stufen unverändert.
- *Halb:* nur im Üben, ≥ Hälfte der Felder getroffen, Ausgang wie B-624 (Kasten hält, keine Münzen, Combo hält).
  Mischrunde und Bonus bleiben binär wie bisher für alles außer dem Akzent.
- *Karte:* `AnswerFields` (Zahl der Felder, nur > 1, auf getippten Stufen ohne Auswahl/Plättchen) und `AnswerPatterns`
  (eine Maske je Teil, nur Kästchenstufe) an `PracticeCard`, `TestItem`, `ExtraCard`, `PreviewCard` über
  `PositionPlayService.CardFacets`. Ergebnis: `FieldResults` an `ReviewOutcome`, `ItemOutcome`, `ExtraItemOutcome`,
  `PreviewItemOutcome`, `MixedReviewOutcome`; `PartlyRight` an `ReviewOutcome`.
- *Wächter-Checkliste:* kein neuer Fehlercode, keine neue Route (Ratsche unverändert), kein neuer Routenparameter, kein
  Datum in einer Meldung, keine Migration. Lösungsfeld-Regel: kein neues Feld heißt `Answer`/`Solution`/`CorrectAnswer`/
  `Translation` (Risiko 1). `docs/openapi/v1.json` und `docs/api-examples` ändern sich durch den Testlauf (additiv).
- *Vorhergesagte Bestandstests (Freigabe 13):* B-625/1 kippt „eine Bedeutung genügt“ für zerlegbare Einträge auf
  Tipp-Stufen – jeder Bestandstest, der einen **einzelnen** Teil eines mehrteiligen Wortlisten-Eintrags auf einer
  Tipp-Stufe als richtig erwartet, kippt gewollt. Konkret benenne ich sie nach dem ersten Suite-Lauf mit Datei:Zeile im
  Verlauf, **bevor** ich sie anpasse; was ich dort nicht vorher liste, zählt.
- *Testweg:* Unit-Tests der Zerlegung (je Entscheidung ein Fall) und der Zuordnung; Integrationstests je Pfad (Üben 4/4,
  3/4 halb, 1/4 falsch; Test 3/4 falsch; Vorschau-Check; Bonus); Vitest für die Felder in `Lektion`; E2E
  `mehrere-formen.spec.ts` als Rollengang.

## Verlauf

- Lauf gestartet; Memory-Einträge gelesen, Vorgänger B-624/B-626 am Code geprüft (siehe oben).
- Backend gebaut (Zerlegung `AnswerVariants.Parts`, Senke `AnswerGrader.GradeTyped` mit maximaler Zuordnung,
  Karte `answerFields`/`answerPatterns`, Antwort `givenParts`, Ergebnis `fieldResults`/`partlyRight`).
- Volle Suite 1: 9 rot von 3164. Drei davon vorhergesagt (Brief, Entscheidung 1 „eine Bedeutung genügt nicht mehr"),
  angepasst ohne Zählung (Freigabe 13): `PositionTestFlowTests` Test_EineBedeutungDesEintrags („aussitôt que" →
  „aussitôt que, dès que") und Vorschau_EineBedeutungZaehlt (eine Bedeutung 0, beide 1), `SchraegstrichPfadTests`
  Vorschau „towards Mr Bell" 1 → 0. Sechs weitere: `SchraegstrichPfadTests` – der **ganze Eintrag in einer Zeile**
  („turn sth. up / down", „turn up/ down", „towards the station/towards Mr Bell") galt nicht mehr, weil die Zerlegung
  ihn in Teile schnitt und die Gesamtform nicht mehr prüfte. Eigener Fund, Fix `AnswerVariants.WholeForms` + Prüfung
  der Gesamtform in `GradeTyped` → **Zähler 1**.
- Frontend: Vertrag neu erzeugt, `tsc -b` grün. Vitest: 4 rot in `reviewFeedback.test.ts` – die Rückgabeform von
  `reviewFeedback` trägt jetzt `partlyRight`/`fieldResults`; im Brief nicht vorhergesagt, darum gezählt → **Zähler 2**.
  Angepasst und um einen Fall „reicht Teilwertung und Ergebnis je Feld durch" ergänzt.
- E2E-Spec `e2e/mehrere-formen.spec.ts`: im Abschlusstest, weil das Üben eines neuen Worts mit der Lernkarte beginnt
  (deren Weg B-625 nicht berührt) – die halbe Wertung im Üben tragen die Pfad-Tests.
- Volle Suite 2 (nach WholeForms-Fix und den drei vorhergesagten Anpassungen): **3200/3200 grün**, Release, 9 m 48 s.
- E2E `mehrere-formen.spec.ts` (Ports 5222/5192): **1 passed** – gelesen an der Zeile „1 passed (1.5m)“, nicht am
  Exit-Code; der Server-Log zeigt `…/tests/1/answer` 200 und `…/submit` 200.
- Review `pugling-reviewer`: kein 🔴, vier 🟡, drei 🟢. Review `frontend-reviewer`: ein 🔴, drei 🟡, vier 🟢.
  Zählung (Freigaben 3, 10, 11): Fund „Akzent-Toleranz je Feld“ (🟡 Backend 3) ist eine offene Produktfrage, keine
  Behebung im Code → ohne Zählung, als Frage [B-1460](backlog/B-1460-akzent-toleranz-je-feld.md). Gezählt:
  3 erleichterte Lernkarte wertet mit `Matches` (🟡 B1), 4 keine Feld-Obergrenze (🟡 B2), 5 Auswahl-Stufe und „ / “
  im Teil (🟡 B4), 6 erleichterte Lernkarte schickt `\u001f` (🔴 F1), 7 Enter im Kästchen-Modus (🟡 F2),
  8 Tests bewachen die Aufrufer nicht (🟡 F3), 9 ✔/✘ ohne Längenprüfung im Üben (🟡 F4). **Zähler 9 > 5 → Halt des
  gesamten Laufs (Freigabe 3).** Keiner der sieben ist behoben; Fix-Richtung je Fund steht im Verlauf von B-625.
  B-625 bleibt `in-arbeit`, B-638 wird nicht begonnen. Mutantenproben je AK nicht gelaufen (erst nach den Fixes
  sinnvoll).

## Retrospektive

- **Was den Zähler trieb:** fünf der sieben gezählten Review-Funde und der eigene Fund 1 sitzen an **Nähten, die der
  Brief nicht aufgezählt hat** – die erleichterte Lernkarte (sie rendert dieselbe `Antwortflaeche`, schickt aber
  ihre eigene Nutzlast und wertet über einen eigenen Pfad), die Auswahl-Stufe (Wertung und Maske folgen
  verschiedenen Bedingungen) und die alte Ein-Zeilen-Eingabe. Der Brief nannte fünf Kartenbauer und fünf Senken,
  aber nicht „jeder Aufrufer der Fläche“ und nicht „jede Stelle, die `Matches` auf eine getippte Antwort anwendet“.
- **Vorschlag (nur Vorschlag, entscheidet der Vater):** Bei einer Story, die die Form einer Antwort ändert, listet
  der Entwickler-Brief per `grep` **alle** Aufrufer der Antwortfläche (`Antwortflaeche`) und **alle** Wertungsstellen
  (`grader.Matches(`) mit Datei:Zeile und sagt je Zeile „betroffen / nicht betroffen, weil …“. Mechanisch: die
  Nutzlast entsteht in der Fläche selbst, nicht beim Aufrufer – dann gibt es nur eine Stelle zu vergessen.

## Abschlussbericht

- **B-625 – angehalten, `in-arbeit`** (gebaut, grün, sieben offene Review-Funde, Halt am Fünfer-Zähler 9 > 5).
- **B-638 – nicht begonnen** (Lauf endet mit dem Halt).
- **Branch:** `claude/nachtlauf-2026-12-03-f-f63c80` (ungepusht, ungemergt); letzter Bau-Commit `dcb6bca5`.
- **Tests:** Suite 3200/3200 grün (Release); Vitest 1684/1684 (150 Dateien); `dotnet format --verify-no-changes` ohne Abweichung; E2E `mehrere-formen.spec.ts` 1 passed.
- **Migration:** keine. **Neue Abhängigkeiten:** keine (B-638 nicht begonnen, `package.json`/Lockfile unverändert).
- **Neue Story:** B-1460 (Frage, Akzent-Toleranz je Feld).
- **Offene Fragen an den Vater:** (1) B-1460 – zählt ein Akzentfehler in einem von mehreren Feldern halb?
  (2) Gilt im Üben die Teilwertung „halb“ auch auf Positionen ohne `AccentLenient`? Gebaut ist: ja, unabhängig vom
  Schalter (B-625/3 nennt ihn nicht). (3) Mischrunde und Bonus werten Teilantworten binär – so gewollt?
  (4) Soll die nicht erleichterte Lernkarte (Abschreiben/Erinnern) ebenfalls ein Feld je Form bekommen (B-625/2
  „überall, wo getippt wird“)? Gebaut ist: nein, sie behält ein Feld; der Server zerlegt die Zeile.
  (5) Die Retro-Regel oben (Aufrufer- und Wertungsstellen-Liste im Brief) – annehmen?

## Sprint 1b — Fortsetzung (2026-12-03)

Auftrag der Orchestrierung (stellvertretend für den Vater, „Ja, wie zuvor“): die sieben offenen Review-Funde beheben,
B-1460 bauen, Re-Review, Mutanten, E2E, Rollengang, B-625 abnehmen; Fünfer-Zähler neu ab 0. Antworten auf die fünf
Fragen stehen im Verlauf von B-625 und B-1460.

**Entwickler-Brief 1b.** Eine Bedingung für Karte und Wertung: `PositionPlayService.FieldParts` (schreibende Stufe,
keine Auswahl, kein Salat, keine Menge, mehr als ein Teil) speist `CardFacets` **und** jede Wertung –
`AnswerGrader.GradeTyped(given, item, fieldParts, accentLenient)`; ohne Feldteile wertet `Matches` wie vor B-625.
Wertungsstellen, alle betroffen (Retro-Regel schon angewandt): Üben `Review` (`PositionPracticeController`),
erleichterte Lernkarte `LearnCardReviewAsync` (bisher `Matches`), Test `Answer`/Bulk/Auswertung
(`PositionTestsController`), Vorschau `GradeByIndex` (trägt Bonus und Mischrunde). Nicht betroffen: Turmspiel
(`TowerGameService`, zeigt keine Felder), nicht erleichterte Lernkarte (Antwort d). Aufrufer der `Antwortflaeche`:
Üben, Test, Bonus, Mischrunde, Lernkarte (erleichtert) – die Fläche baut die Nutzlast selbst
(`onAbschicken(antwort)`), kein Aufrufer mehr. Vater-Vorschau nutzt `Antwortfelder` direkt mit eigenem
`antwortNutzlast`. Vorhergesagte Bestandstest-Änderungen (Freigabe 13): `EingabefeldJeTeilTests` alle `GradeTyped`-
Aufrufe (neue Signatur, Helfer `Grade`); `Antwortfelder.test.tsx` Fall 1 und „ein Feld wie bisher“ (Nutzlast kommt
jetzt aus der Fläche); `EingabefeldJeTeilPfadTests.SetupAsync` bekommt `accentLenient`. Keine Migration, keine
neue Route, kein neuer Fehlercode; OpenAPI unverändert.

### Verlauf 1b

- Backend: `FieldParts`, neues `GradeTyped` (Feldteile vom Aufrufer; mehr gefüllte Felder als Teile ⇒ weder richtig
  noch halb; Platzhalter-Stück hängt sich beim Trennen wieder an; Akzent-Feld zählt auf nachsichtiger Position zur
  Hälfte), alle vier Wertungsstellen umgestellt.
- **Rote Proben** (Quellcode auf HEAD `cd2650b4`, neue Fälle): `Ueben_Akzent_Im_Feld…(lenient: True)` erwartet
  `partlyRight` True, gemessen False; `Erleichterte_Lernkarte_Wertet_Je_Feld` erwartet `wasCorrect` True, gemessen
  False; `Auswahl_Stufe_Hat_Kein_Ergebnis_Je_Feld` erwartet `fieldResults` Null, gemessen Array. Zwei Proben fielen
  im ersten Anlauf am falschen Ort (Lernkarte: Position schon eingeführt → 409 `cannot_ease`; Auswahl: die Auswahl
  fragt die deutsche Seite, „quel …“ war dort einteilig) – an den richtigen Ort gebracht, bevor sie je grün liefen;
  Arbeitsschritt der Probe, kein Fund im Increment, darum ohne Zählung. Die neuen Unit-Fälle (Obergrenze,
  Platzhalter-Stück, ohne Felder, Akzent je Feld) kompilieren gegen HEAD nicht (Signatur) – ihre Probe läuft als
  Mutante.
- Nach dem Zurückspielen: 148/148 in den betroffenen Klassen grün.
- Frontend: `Antwortflaeche` liefert die Nutzlast (`GetippteAntwort`), Lernkarte reicht sie durch (F1), Enter springt
  zwischen Kästchenreihen (F2), Tests prüfen die Nutzlast der Fläche und die Lernkarte (F3), `feldZeilen` mit
  Längenprüfung für Üben und Ergebniszeile (F4); 🟢 mitgenommen: `zuletzt` begrenzt, Textmodus mit `role="group"`
  und `enterKeyHint`, Kommentar am Feldzweig der Ergebniszeile. Offen gelassen (🟢, ohne Zählung): Vater-Vorschau
  (gleicher Feldname je Item, Arcade-i18n, ✔/✘ je Form), Kommentar zur Asymmetrie `ReviewEvent.AccentSlip`.
- `tsc -b` grün, Vitest 1687/1687.
- **Zähler 1b: 0.**

| Mutante | Stelle | erwartet | gemessen | Anmerkung |
|---|---|---|---|---|
| B1-Lernkarte | backend/Pugling.Api/Controllers/Student/PositionPracticeController.cs:915 | red | red |  |
| B2-Obergrenze | backend/Pugling.Api/Services/Shared/AnswerGrader.cs:52 | red | red |  |
| B2-nie-halb | backend/Pugling.Api/Services/Shared/AnswerGrader.cs:264 | red | red |  |
| B4-Platzhalter | backend/Pugling.Api/Services/Shared/AnswerGrader.cs:79 | red | red |  |
| B4-ohne-Felder | backend/Pugling.Api/Services/Shared/AnswerGrader.cs:40 | red | red |  |
| B4-Auswahl | backend/Pugling.Api/Services/Shared/PositionPlayService.cs:855 | red | red |  |
| B1460-nachsichtig | backend/Pugling.Api/Services/Shared/AnswerGrader.cs:48 | red | red |  |
| B1460-hoechstens-halb | backend/Pugling.Api/Services/Shared/AnswerGrader.cs:56 | red | red |  |
| B1460-Position | backend/Pugling.Api/Controllers/Student/PositionPracticeController.cs:665 | red | red |  |
| F1-Lernkarte | frontend/src/sohn/Lernkarte.tsx:154 | red | red |  |
| F2-Enter | frontend/src/sohn/Antwortfelder.tsx:43 | red | red |  |
| F3-Nutzlast | frontend/src/sohn/Lektion.tsx:182 | red | red |  |
| F4-Laenge | frontend/src/lib/antwortfelder.ts:59 | red | red |  |

  Gemessen an `cd2650b4 + Arbeitsbaum geändert`, Grundlinie nach dem Zurückspielen je grün (Skript `mutant-probe.py`).

- E2E (Ports 5222/5192): `mehrere-formen`, `lektion`, `sonderzeichen`, `mischrunde`, `bonus` – **5 passed** (Zeile
  gelesen, nicht der Exit-Code).
- Re-Review `frontend-reviewer`: alle vier Funde behoben, kein 🔴/🟡; 🟢 offen: `Lektion.test.tsx`-Hülle wirft die
  Nutzlast weg (Einfeld-Nutzlast nur in `Antwortfelder.test.tsx` bewacht), Enter springt ins erste statt ins erste
  leere Kästchen der nächsten Reihe – beide ohne Zählung zurückgestellt.
- Re-Review `pugling-reviewer`: alle vier Funde behoben; 🟢 mitgenommen ohne Zählung (Kommentar von `ShuffledChoices`
  an seinen Platz, erleichterte Lernkarte wertet gegen dieselbe Liste wie ihre Karte, Testauswertung nutzt `staged`),
  danach 100/100 in den betroffenen Klassen. **🟡 offen – Prämisse der Antwort (c) trägt nicht:** die Mischrunde
  schreibt den Leitner-Kasten der Position (`MixedReviewService.cs:235`–`:245`, `ApplyReview`/`ApplyAccentSlip`); eine
  Teilantwort (3 von 4, oder B-1460-Akzentfelder) hält im Üben den Kasten, in der Mischrunde fällt sie auf Kasten 1.
  „Belohnungsrunde ohne Kasten“ stimmt nur für den Bonus. Nicht selbst entschieden – Frage an die Orchestrierung.
- Zähler 1b: 0 (der 🟡-Fund zählt erst, wenn seine Behebung Code ändert).
- **Antwort der Orchestrierung zur Mischrunde:** (c) war falsch begründet; die Mischrunde wertet eine Teilantwort ab
  der Hälfte halb wie im Üben, Akzentfelder nur mit `AccentLenient`, der Bonus bleibt binär. Gebaut:
  `MixedReviewService` ruft `GradeTyped` mit derselben `FieldParts`-Regel und geht bei `AtLeastHalf` über
  `ApplyAccentSlip`; `MixedReviewOutcome.PartlyRight` (additiv) trägt es zur Anzeige, `ErgebnisZeile` zeigt ✏️ und
  „nicht alle Formen – zählt halb“. Rote Probe (vor dem Fix): `Teilantwort_Haelt_Den_Kasten_Wie_Im_Ueben` erwartet
  Kasten 3 / fällig 06.12.2026, gemessen Kasten 1 / 02.12.2026; `Akzentfelder_Zaehlen_Nur_Auf_Milder_Position_Zur_Haelfte`
  erwartet 3, gemessen 1. Danach 84/84 in Mischrunde + EingabefeldJeTeil. Vitest-Fall für die Anzeige in
  `Antwortfelder.test.tsx`.
- **Zähler 1b: 1** (Mischrunde-Fund, Freigabe der Orchestrierung).
- Mutanten zum Mischrunde-Fix (Skript `mutant-probe.py`, gemessen an `bc6a7a1c + Arbeitsbaum geändert`):

  | Mutante | Stelle | erwartet | gemessen |
  |---|---|---|---|
  | MX1 Teilantwort zählt nicht halb | `MixedReviewService.cs:245` | rot | rot (`Teilantwort_Haelt_Den_Kasten_Wie_Im_Ueben`) |
  | MX2 Akzentfelder auch ohne `AccentLenient` | `MixedReviewService.cs:244` | rot | rot (`Akzentfelder_Zaehlen_Nur_Auf_Milder_Position_Zur_Haelfte`) |
  | FX1 Anzeige übergeht `teilweise` | `ErgebnisZeile.tsx:43` | rot | rot (Vitest „Mischrunde eine Teilantwort als halb“) |

  Unbewacht bleibt die eine Zeile `teilweise={o.partlyRight ?? false}` in `SohnMischrunde.tsx` (kein nachgebauter
  Bildschirm in Vitest; die E2E `mischrunde` spielt keine Teilantwort) – siehe Re-Review, dort nachgezogen.
- Re-Review `frontend-reviewer` zum Mischrunde-Fix: 🟡 1 der Hinweis „zählt halb“ stand nur für den Screenreader (Feld-
  Zweig) bzw. fehlte im Zweig ohne Feldurteile; 🟡 2 der Test fand den `sr-only`-Text und blieb so grün; 🟢 3 das
  Durchreichen in `SohnMischrunde` unbewacht (ohne Zählung mitgenommen). Behoben: sichtbare Zeile `.falsch` in beiden
  Zweigen, Tests prüfen `{ selector: ".falsch" }`, neuer Fall über `<Ergebnis>` in `SohnMischrunde.test.tsx`.
  Mutanten FX2 (Feld-Zweig, `ErgebnisZeile.tsx:49`), FX3 (ohne Feldurteile, `:54`), FX4 (Durchreichen,
  `SohnMischrunde.tsx:270`) – je rot am benannten Fall, Grundlinie danach grün.
- Re-Review `pugling-reviewer` zum Mischrunde-Fix: kein 🔴; Wirkung wie im Üben bestätigt (Kasten hält, keine Münzen,
  kein `AccentSlip`-Flag am Item, keine Doppelwertung, nur getippte Stufen). 🟡 Kommentar in
  `ExercisePreviewService.cs:95` nannte die Mischrunde noch binär → berichtigt. 🟢 Test prüft nur den Kasten → schärfer:
  die milde Zeile trägt `partlyRight` und kein `accentSlip` (ohne Zählung). 🟢 doppeltes `GradeTyped` nur zur Kenntnis.
- Suite (Release) 3216/3216 vor den Kommentar-/Test-Nachzügen, danach Mischrunde + EingabefeldJeTeil 70/70 (Debug);
  Vitest 1688/1688 vor dem Frontend-Re-Review-Fix, danach betroffene Dateien 47/47; E2E (5222/5192) `mehrere-formen`,
  `mischrunde`, `lektion`, `bonus`, `sonderzeichen`: **5 passed** (Zeile gelesen).
- **Zähler 1b: 4** (Mischrunde-Fund + zwei 🟡 Frontend + ein 🟡 Backend) – unter der Grenze.
- Rollengang Sohn per API an der Kopie der echten DB (`kopie-server.sh`, :5212, nie :5200): Theodor und Friedrich –
  Mischrunde gesperrt (`duty_open`, Tagesziele offen). Üben aller Positionen: Mehrfeld-Karten nur in Friedrichs Plan 15
  „Unité 5 · Wörter Atelier A“ (Pos. 166/168: „ein Boot, ein Schiff / Boote, Schiffe“, „ein Tier / Tiere“, „normal“
  je 2 Felder). „normal“ + leeres Feld ⇒ `partlyRight`, `fieldResults` [✔, ✘], 0 Münzen, Kasten 5 hält (fällig
  04.12.). Server danach gestoppt.
- **B-625 und B-1460 abgenommen** (Commits `bc6a7a1c`, `c5bd9004`). Sprint 1b endet mit Zähler 4 ≤ 5 – weiter mit
  Sprint 2 (B-638).

## Sprint 2 — Ziel & Umfang (2026-12-03)

**Ziel:** Eine Formel `$…$` steht im Sohn-Web gesetzt – Karte, Lesetext, Hinweis, Wortkasten, Auswahl, Auflösung –,
Ansage und Vorlesen lesen keinen LaTeX-Quelltext, die PWA hält die Schrift offline. Zähler neu ab 0.

**Umfang:** B-638 nach Teilung (AK 1, 2, 5–10); AK 3/4 (Vater-Vorschau, Editor) → neu [B-1461](backlog/B-1461-formeln-im-vater-web.md),
`geschaetzt`, nicht in diesem Sprint. Offener Punkt 8 (Lücke in einer Formel) bleibt zurückgestellt.

**Brief (Baustellen und Aufrufer):**

- Parser `src/lib/mathText.ts` (rein): Text-/Formelstücke nach der Pandoc-Regel, `\$` wörtlich; Ansage-Hilfe ersetzt
  Formelstücke durch das Wort „Formel“.
- Baustein `src/components/MathText.tsx`: Text ohne `$` bleibt ein nackter Textknoten (AK 10); Formel über
  `katex.render(…, Element)` in einer Ref-Wirkung in einem Knoten **ohne** React-Kinder, Quelltext daneben bis zum
  Laden; jeder Wurf fällt auf den Quelltext zurück. KaTeX + CSS dynamisch nachgeladen.
- Einsatzstellen Sohn: `ClozePrompt` (je Textstück und im Rückfall), `Passage`, `CueBox`, Auswahlknöpfe in
  `Antwortflaeche`, Hinweis-Zeilen der Aufrufer (`SohnPractice`, `SohnBonus`, `SohnMischrunde`), Auflösung in
  `Lektion` (`Loesung`), `ErgebnisZeile` („Richtig: …“), `SohnTest` (Mengen-Auflösung). Ansage: `TaskAnnouncer`/`spoken`
  in `ClozePrompt.tsx`; Vorlesen: `SpeakButton` an `Lektion.tsx:116`.
- PWA: `workbox.globPatterns` um `woff2` in `vite.config.ts`, Vitest liest die Datei (AK 9), Wirkung per `dist/sw.js`.
- Testumgebung: `src/test-setup.ts` setzt `document.compatMode` (happy-dom kennt es nicht).
- **Neue Abhängigkeit:** `katex` **0.19.1** exakt (`dependencies`), dazu im Lockfile `node_modules/katex` und
  `node_modules/katex/node_modules/commander@15.1.0` (nur die CLI braucht es). Eingetragen per
  `npm install --package-lock-only`; das Paket selbst (Integrität = Lockfile) liegt im gitignorten **Worktree-Root**
  `node_modules/katex`, damit die Junction `frontend/node_modules` → Haupt-Checkout unberührt bleibt. Nach dem Merge
  braucht der Haupt-Checkout ein `npm install` (bzw. `npm ci`).
- **Geteilte Ratschen/Tore, vorhergesagt:** `steuerzeichen.test.ts` (kein Literal-Steuerzeichen – Marker nur als
  Escape), `liveRegions.test.ts` (Region `TaskAnnouncer` bleibt immer im DOM), i18n-Parität (`play.formula` in de/en),
  `lesefehler`/`leerfall` unberührt. Backend unberührt – Suite nur als Gegenprobe.
- **Nicht angefasst:** Vater-Web (B-1461), Lader/Agent (`[ ]`-Markup), alles aus den Revieren der Spuren e/g/h.

### Verlauf 2

- Teilung: B-638 behält Sohn-Seite und Baustein (AK 1, 2, 5–10), [B-1461](backlog/B-1461-formeln-im-vater-web.md)
  (`geschaetzt`, M) nimmt Vater-Vorschau und Editor. Gemessen vor dem Bau: KaTeX 0.19.1 rendert unter happy-dom erst
  mit `document.compatMode` (dort fehlt die Eigenschaft; KaTeX wirft sonst **trotz** `throwOnError: false`) – darum die
  Ergänzung in `test-setup.ts` und ein `try` im Baustein.
- Gebaut: `lib/mathText.ts` (Pandoc-Regel, `\$`, kein `$$`), `components/MathText.tsx` (`Formel` rendert per
  `katex.render` in einen Knoten ohne React-Kinder, Quelltext bis zum Laden, `SatzMitFormel` für „Richtig: …“), Einsatz
  an 13 Stellen: `ClozePrompt` (Stücke + Rückfall), `Passage`, `CueBox`, Auswahlknöpfe, `Loesung`, `ErgebnisZeile`,
  `SohnTest` (Menge, Aufdecken), `SohnPractice` (Hinweis, Aufdecken), Hinweis in `SohnBonus`/`SohnMischrunde`;
  `TaskAnnouncer` sagt „Formel“ (`play.formula`), `SpeakButton` fehlt bei Formel; `workbox.globPatterns` mit `woff2`.
- `vite build`: KaTeX als eigener Chunk `katex-*.js` 259 kB (78 kB gzip) + `katex-*.css` 30 kB, das Hauptbündel trägt
  es nicht; `dist/sw.js` nennt **19 `woff2`**-Einträge (`KaTeX_Main-Regular-*.woff2` u. a.), Precache 32 Einträge
  (1583 KiB). `woff`/`ttf` bleiben draußen.
- Tests: `mathText.test.ts` (13), `MathText.test.tsx` (5), `Formeln.test.tsx` (9), je ein Fall in `SohnTest`,
  `SohnPractice` (2), `SohnBonus`, `SohnMischrunde`, `viteConfig.test.ts`. Vitest 1721/1721 vor den drei Nachzügen.
  E2E `formel.spec.ts` (Ports 5222/5192): **1 passed** – Karte zeigt `.katex` mit MathML, Ansage „Löse Formel für x > 0“,
  Schrift `KaTeX_Main`, keine Seitenfehler.
- Mutanten (Skript, gemessen an `88b5e4f0 + Arbeitsbaum geändert`): 20 von 20 rot am benannten Fall. Die erste Messung
  ließ drei überleben (M11 Aufdecken im Üben, M19/M20 Hinweis in Bonus und Mischrunde – je ohne Fall); Fälle ergänzt,
  dann rot. Kein Fund (eigene Messung vor dem Review).

  | Mutante | Stelle | gemessen |
  |---|---|---|
  | M1/M2 Textstück/Rückfall roh | `ClozePrompt.tsx:60`/`:54` | rot |
  | M3 Lesetext roh | `Passage.tsx:22` | rot |
  | M4 Wortkasten roh | `CueBox.tsx:20` | rot |
  | M5 Auswahl roh | `Lektion.tsx:198` | rot |
  | M6 Lösung im Blatt roh | `Lektion.tsx:302` | rot |
  | M7 „Richtig: …“ roh | `ErgebnisZeile.tsx:58` | rot |
  | M8/M9 Menge/Aufdecken im Test roh | `SohnTest.tsx:418`/`:273` | rot |
  | M10/M11 Hinweis/Aufdecken im Üben roh | `SohnPractice.tsx:580`/`:587` | rot (M11 erst nach Nachzug) |
  | M12 Vorlesen trotz Formel | `Lektion.tsx:119` | rot |
  | M13/M14 Ansage mit LaTeX | `ClozePrompt.tsx:110`/`:111` | rot |
  | M15 `trust: true` / M16 `throwOnError: true` | `MathText.tsx:39` | rot |
  | M17 Ziffer-Regel weg | `mathText.ts:23` | rot |
  | M18 `woff2` weg | `vite.config.ts:12` | rot |
  | M19/M20 Hinweis Bonus/Mischrunde roh | `SohnBonus.tsx:369`, `SohnMischrunde.tsx:202` | rot (erst nach Nachzug) |

- Werkzeug-Lehre: ein Bash-Heredoc `<<'EOF'` hat `\b` in einem TS-Template zu `\b` gemacht (Muster griff nie, Test rot
  statt grün) – Escapes in Quelltext über Write/Edit schreiben, nicht über die Shell.
- Review `frontend-reviewer` (cb29f05f): kein 🔴, **vier 🟡** – 1 aufgedeckte Lösung in Bonus und Mischrunde roh
  (`SohnBonus.tsx:372`, `SohnMischrunde.tsx:205`); 2 die Meldung nach einer falschen Antwort im Üben (zugleich
  Live-Region) sagte die Lösung als LaTeX an (`SohnPractice.tsx:333`); 3 Lernkarte: Wort roh und Anhören bei Formel
  (`Lernkarte.tsx:112`, `:124`); 4 „auch richtig“ roh (`RevealAlternatives.tsx:20`). **Zähler Sprint 2: 4 ≤ 5.**
  🟢 ohne Zählung: 5 Quelltext blitzte je neue Formel einen Frame auf (behoben: `useLayoutEffect`, setzt sofort, wenn
  KaTeX geladen ist), 6 StrictMode-Zusicherung konnte nie rot werden (ersetzt durch „ersetzt eine geänderte Formel
  sofort“), 7 `WERT` als unsichtbares Literal (jetzt Escape), 8 lange Formel am Handy (gemessen, s. u.), 9 keine
  Schreibfehler-Markierung über LaTeX (behoben).
- Behoben 1–4 und 5, 6, 7, 9. Mutanten zu den Fixes (gemessen an `cb29f05f + Arbeitsbaum geändert`): R1 Bonus-Aufdecken,
  R2 Mischrunde-Aufdecken, R3 Meldung mit LaTeX, R4 Lernkarten-Wort roh, R5 Anhören bei Formel, R6 Alternativen roh,
  R7 Markierung über LaTeX, R8 kein sofortiges Setzen – **8 von 8 rot** am benannten Fall. Erste Messung: R1/R2 als
  ungültige Mutanten (JSX-Syntax, „unklar“) neu formuliert, R7 überlebte, weil der Fall zu grob verschrieb
  („x = 3“ gegen „$x = 2$“ – der Abgleich markiert dann gar nicht); Fall auf „$x = 3$“ geschärft, dann rot.
- 🟢 8 gemessen: Wegwerf-Spec auf 360 × 740 mit der pq-Formel
  `$x_{1,2} = -\frac{p}{2} \pm \sqrt{\left(\frac{p}{2}\right)^2 - q}$` – Karte 252 px, Formel 168 px breit, kein
  Überlauf (`scrollWidth = clientWidth` an Wort, Karte und Dokument); KaTeX bricht am ±. Nebenbefund derselben Messung:
  ein Quelltext mit Steuerzeichen (`\f` als Seitenvorschub) erscheint im echten Browser als `katex-error` mit Quelltext,
  nie als leere Karte (AK 6 im Browser).
- Offen als Produktfrage (nicht entschieden, an B-640): ob eine Formelkarte überhaupt eine Lernkarte mit **Abschreiben**
  bekommen soll – `abgeschrieben` verlangt heute den LaTeX-Quelltext samt `$`. Die Anzeige ist gesetzt, Anhören fehlt.
- Re-Review `frontend-reviewer` über die Fixes (8bb66fdb): alle acht Funde behoben, kein 🔴/🟡; zwei 🟢 mitgenommen
  ohne Zählung – der Ladeweg „Quelltext bis KaTeX geladen ist“ war nach dem ersten Fall einer Datei unerreichbar (neue
  Datei `MathTextLaden.test.tsx` mit frisch importiertem Modul je Fall), totes `lebt` im synchronen Zweig verschoben.
  Mutanten L1–L3: L2 (kein Quelltext vor dem Laden) und L3 (Quelltext bleibt nach dem Setzen) rot, L1 (`lebt`-Sperre
  weg) **wie vorhergesagt grün** – alle Formeln teilen ein Ladeversprechen; der Fall ist als Absichtserklärung beschriftet.
- Schlussstand: Vitest **1734/1734** (155 Dateien), `tsc -b` grün, E2E (5222/5192) `formel`, `mehrere-formen`,
  `mischrunde`, `lektion`, `bonus`, `sonderzeichen` **6 passed** (vor dem letzten, reinen Test-Nachzug; Zeile gelesen).
  Backend seit `c5bd9004` unberührt – Suite 3216/3216 (Release) gilt weiter.
- Rollengang Sohn: die E2E `formel.spec.ts` fährt den Weg (Login, Pfad, Test, Formel gesetzt, Ansage, Antwort), dazu
  die Messung auf 360 px mit der pq-Formel (Bildschirmfoto: Formel bricht am ±, Karte ohne Überlauf). Vater-Seite ist
  B-1461 und nicht Teil dieses Sprints.
- **B-638 abgenommen** (Commits `cb29f05f`, `8bb66fdb`, `81c07ea9`). **Zähler Sprint 2: 4 ≤ 5.**

## Retrospektive Sprint 1b und 2

- **Gut:** die Mutantenprobe fand in beiden Sprints genau die Aufrufer, die der Brief nannte, aber kein Test trug
  (Sprint 2: drei Stellen beim ersten Lauf) – „je Einsatzstelle ein Fall“ trägt erst nach der Messung.
- **Schlecht:** der Brief zu B-638 zählte die Auflösung an fünf Stellen, übersah aber `RevealAlternatives`, die Lernkarte,
  Aufdecken in Bonus/Mischrunde und die Meldung im Üben – vier der vier 🟡. Dieselbe Lehre wie die Retro-Regel aus
  Sprint 1 (Aufrufer-Liste im Brief): **Vorschlag:** für einen Anzeige-Baustein den Brief per Suche nach jedem Feld
  bauen, das er darstellen soll (`reveal`, `expected`, `hint`, `prompt`, `choices` …), nicht nach den Stellen, die die
  Story aufzählt.
- **Werkzeug:** Bash-Heredocs halbieren `\\` – zweimal entstand so ein Steuerzeichen (ein Muster griff nie, im Log ein
  Seitenvorschub und ein Wagenrücklauf aus `\frac`/`\right`). Quelltext und Doku mit Backslashes nur über Write/Edit.

## Abschlussbericht (Stand 2026-12-03, ersetzt den Bericht oben)

- **B-625 – abgenommen** (Sprint 1b; Commits `bc6a7a1c`, `c5bd9004`, Abnahme `88b5e4f0`). Mischrunde zählt eine
  Teilantwort halb wie im Üben (`MixedReviewOutcome.PartlyRight`, additiv), Bonus binär – Antwort (c) berichtigt.
- **B-1460 – abgenommen** (mit B-625).
- **B-638 – abgenommen** nach Teilung (Sohn-Web und Baustein, AK 1, 2, 5–10; Commits `cb29f05f`, `8bb66fdb`, `81c07ea9`).
- **B-1461 – neu, `geschaetzt` (M):** Formeln in Vater-Vorschau und Editor (AK 3/4 von B-638) – nicht begonnen.
- **Branch:** `claude/nachtlauf-2026-12-03-f-f63c80`, ungepusht, ungemergt; letzter Commit siehe Abschluss-Commit.
- **Tests:** Suite 3216/3216 (Release, Backend seit `c5bd9004` unberührt); Vitest 1734/1734; E2E 6 passed
  (`formel`, `mehrere-formen`, `mischrunde`, `lektion`, `bonus`, `sonderzeichen`, Ports 5222/5192); Mutanten Sprint 1b
  Mischrunde 3+3, Sprint 2 20+8+3 – alle wie erwartet.
- **Migration:** keine.
- **Neue Abhängigkeit:** `katex` **0.19.1** exakt in `frontend/package.json` (`dependencies`); im Lockfile dazu
  `node_modules/katex` und `node_modules/katex/node_modules/commander@15.1.0`. Eingetragen mit
  `npm install --package-lock-only`; das Paket liegt im gitignorten Worktree-Root `node_modules/katex` (Integrität =
  Lockfile), die Junction `frontend/node_modules` ist unberührt. **Nach dem Merge braucht der Haupt-Checkout
  `npm install`**, sonst findet Vite `katex` nicht.
- **Offene Fragen an den Vater:** (1) B-640: Soll eine Formelkarte eine Lernkarte mit Abschreiben bekommen? Die Abschrift
  verlangt heute den LaTeX-Quelltext samt `$`. (2) B-638 offener Punkt 8 (Lücke in einer Formel) bleibt zurückgestellt.
  (3) Retro-Vorschlag oben (Brief eines Anzeige-Bausteins nach Feldern statt nach aufgezählten Stellen) – annehmen?
