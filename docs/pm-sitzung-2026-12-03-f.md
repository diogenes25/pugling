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
- **Branch:** `claude/nachtlauf-2026-12-03-f-f63c80` (ungepusht, ungemergt); letzter Commit siehe `git log`.
- **Tests:** Suite 3200/3200 grün (Release); Vitest 1684/1684 (150 Dateien); `dotnet format --verify-no-changes` ohne Abweichung; E2E `mehrere-formen.spec.ts` 1 passed.
- **Migration:** keine. **Neue Abhängigkeiten:** keine (B-638 nicht begonnen, `package.json`/Lockfile unverändert).
- **Neue Story:** B-1460 (Frage, Akzent-Toleranz je Feld).
- **Offene Fragen an den Vater:** (1) B-1460 – zählt ein Akzentfehler in einem von mehreren Feldern halb?
  (2) Gilt im Üben die Teilwertung „halb“ auch auf Positionen ohne `AccentLenient`? Gebaut ist: ja, unabhängig vom
  Schalter (B-625/3 nennt ihn nicht). (3) Mischrunde und Bonus werten Teilantworten binär – so gewollt?
  (4) Soll die nicht erleichterte Lernkarte (Abschreiben/Erinnern) ebenfalls ein Feld je Form bekommen (B-625/2
  „überall, wo getippt wird“)? Gebaut ist: nein, sie behält ein Feld; der Server zerlegt die Zeile.
  (5) Die Retro-Regel oben (Aufrufer- und Wertungsstellen-Liste im Brief) – annehmen?
