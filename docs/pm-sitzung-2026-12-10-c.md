# PM-Sitzung: Nachtlauf c – Frontend-Feinschliff

**Datum:** 2026-12-10  ·  **Moderation:** PM (autonomer Backlog-Lauf, Spur c von vier parallelen Spuren)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Sechs liegen gebliebene Frontend-Funde (B-1603, B-1600, B-1611, B-1480, B-1570, B-1420) prüfen, schneiden und bauen.

Branch `claude/nachtlauf-2026-12-10-c-b247fe`. Der Worktree stand bei Lauf-Beginn auf `f7c5b5b9`, 32 Commits hinter der
vereinbarten Basis; per Fast-Forward auf `main` `dea48efb` gehoben (Branch war sauber). Reviere der anderen Spuren: a
(Klassenarbeits-Vorbereitung samt UI), b (Robustheit Lernen/Plan, Backend), d (Arcade-Wächter, Daten-Aufräumer). Neue
Story-Ids dieser Spur: B-1670 bis B-1679. Kopie-Server auf Port 5203.

## Runde 1 — Prüfung am Code

Kein Rollengang vorab: der Auftrag nennt die Arbeit, alle sechs sind Review-Funde mit Fundstelle. Geprüft am Stand `dea48efb`.

- **B-1603** trifft zu: `VaterLernstand.tsx:346` setzt `givenAnswer` als Zeichenkette. Grep nach derselben Satzart (Antwort
  des Kindes im Vater-Web): `VaterRueckmeldungen.tsx:139` zeigt `childAnswer` ebenso roh, dazu dort `cue → solution` (`:134`).
  `PlanPositions.tsx:1172/1215` (Lösung im Positionsbericht) ist Katalog-Inhalt, keine Antwort des Kindes → eigene Story.
- **B-1480** trifft zu: `VaterLernstand.tsx:252`. Dieselbe Satzart in derselben Ansicht: „Verlauf“ je Vorkommen (`:309`),
  „Units“/„Übungen“/„Wörter“ im Katalog-Drilldown (`:380/:415/:446`) – alle ohne Gegenstand im Namen.
- **B-1611** trifft zu: `VaterRueckmeldungen.tsx:166` („Antwort senden“), dazu „Erledigt“, „Berechtigt“, „Abgewiesen“,
  „Wieder öffnen“ (`:179–189`).
- **B-1600** trifft zu, `wartet_auf` erledigt (Spur a vom 2026-12-09 ist in `main`): `SohnPractice.tsx:650` Knopf ohne
  Kostenangabe, `catch` in `holeTipp` (`:557`) setzt keinen Fokus.
- **B-1570** Punkt 2 trifft zu: `setWiederholt(true)` fällt im selben Render wie das Blatt (`SohnPractice.tsx:291`), der Hinweis
  steht also schon **vor** „Weiter“ – `lernkarte-leichter.spec.ts:93` wartet nicht auf den Wechsel; `sprint-82-rollengang.spec.ts:232`
  prüft „noch 1“ vor und nach. Punkt 3 trifft zu (Toast-Region `:755` und Hinweis-Region `:617` füllen sich im selben Render).
  Punkte 1 (`PositionPlayService`) und 4 (Flag vom Server) sind Backend im Revier der Spur b → abgetrennt.
- **B-1420**: Punkte 1–4 treffen zu (`GapDecodingEditor.tsx:107`, `:56`, `:133`; `ClozeTextsController`). Punkt 5 (Sprachen
  springen zurück) ist schon behoben: `GapLangs` liegt einmal je Übung im `ConfigEditor` (`GapDecodingEditor.tsx:46–53`).

## PM-Synthese & Priorisierung

| Sprint | Stories | Rolle | wo |
| --- | --- | --- | --- |
| 1 | B-1603, B-1670 (neu), B-1480, B-1611 | Vater | frontend |
| 2 | B-1600, B-1570 (Punkte 2+3) | Sohn | frontend |
| 3 | B-1420 | Creator | beides |

Roter Faden: was eine Rolle hört oder sieht, nennt seinen Gegenstand – Formel als Formel, Knopf mit Wort.

## Refinement Sprint 1

B-1603 (Defekt), B-1480 und B-1611 (Aufräumen) allein gegrillt und geschätzt (XS je); beim Grep zu B-1603 entstand
**B-1670** (Positionsbericht zeigt Formel roh, Defekt, XS), im selben Sprint gebaut. Entscheidungen in den Story-Dateien.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Vater sieht im Lernstand, in den Rückmeldungen und im Positionsbericht jede Formel gesetzt, und mit
Screenreader trägt dort jeder Knopf seinen Gegenstand im Namen.
**Umfang:** B-1603, B-1670, B-1480, B-1611.
**Entwickler-Brief:**

- *Quelle der Wahrheit:* keine neue – reine Darstellung über `MathText` (`components/MathText.tsx`) und `spokenMath`
  (`lib/mathText.ts`). Keine Route, kein Fehlercode, kein Vertrag, keine Migration.
- *Senke:* je Fläche die Zelle; für die Namen ein Helfer je Datei (`gegenstand(f)` in `VaterRueckmeldungen.tsx`).
- *Nachbarn:* Schreiber der Felder – keine (nur Anzeige). Was an derselben Ausgabe schon zurückhält: `VaterRueckmeldungen`
  zeigt `solution` bewusst dem Vater (Lösungsfeld-Regel gilt für den Studenten, nicht hier).
- *Reihenfolge:* B-1603 → B-1670 → B-1480 → B-1611.
- *Vorhergesagte Bestandstests* (Freigabe 13, gewollte Namensänderung): `VaterLernstand.test.tsx:214, 215, 219, 220, 304, 305,
  310` (exakte Namen „Einzelheiten“/„Schließen“/„Units“); `VaterRueckmeldungen.test.tsx:35, 42, 101–105, 118, 119, 132, 140,
  156, 158, 171, 189, 219, 228, 243` (exakte Namen der fünf Knöpfe). E2E suchen per Teilstring und bleiben.
- *Testweg:* Vitest je Fläche, Mutante je Stelle; E2E `rueckmeldung`, `meldung-berechtigt`, `formel` als Regressionszeugen.

**Fund-Zähler Sprint 1:** 0

## Refinement Sprint 2

B-1600 (`wartet_auf` erledigt) und B-1570 allein gegrillt und geschätzt (XS bzw. S). B-1570 Punkte 1 und 4 sind Backend im
Revier der Spur b → abgetrennt als **B-1671** (Klausur-Bündel zwischenspeichern) und **B-1672** (Belohnungspflicht als Flag
vom Server), beide `idee`.

## Sprint 2 — Ziel & Umfang

**Sprint-Ziel:** Der Sohn hört beim Üben jede Ansage genau einmal und rechtzeitig – die Kosten des Tipps vor dem Drücken, den
Grund für eine längere Runde zusammen mit dem Blatt – und landet nach einem gescheiterten Tipp wieder auf dem Knopf.
**Umfang:** B-1600, B-1570 (Punkte 2 und 3).
**Entwickler-Brief:**

- *Quelle der Wahrheit:* keine neue; `practice.hintCost`, `practice.repeatsHint` und die Toast-Region von `SohnPractice.tsx`.
  Keine Route, kein Fehlercode, kein Vertrag, keine Migration.
- *Senke:* die Toast-Ansage des Blatts (`setToast` im Bewertungs-Handler) – dort hängt der erste Wiederholungs-Hinweis an;
  die Hinweis-Region schaltet `aria-live` auf `off`, solange der Toast ihn trägt.
- *Nachbarn:* Schreiber von `wiederholt`: nur `setWiederholt(true)` im Bewertungs-Handler und das Zurücksetzen beim Rundenstart
  (`:257`). Was an derselben Ausgabe schon zurückhält: die Toast-Region ist während des Blatts `sr-only` (B-134) – der Hinweis
  bleibt dort unsichtbar, sichtbar steht er wie bisher in seiner Zeile. Fokus-Nachbarn: `fokusNachTipp` (Erfolg →
  Antwortfeld), `fokusNachLeichter`.
- *Reihenfolge:* B-1600 → B-1570.
- *Vorhergesagte Bestandstests:* `SohnPractice.test.tsx:530` (`queryByText(hintCost)` im ganzen DOM findet die neue
  Beschreibung → auf die sichtbare Zeile `div.sub` einengen).
- *Testweg:* Vitest; E2E `lernkarte-leichter`, `sprint-82-rollengang` (AK 1 von B-1570 ist ihr Wartepunkt), `tipp` als
  Regressionszeuge, falls vorhanden.

**Fund-Zähler Sprint 2:** 0

## Iteration Sprint 1 — umgesetzt

- **B-1603:** `VaterLernstand.tsx` setzt die Antwort im Verlauf mit `MathText` (Satz jetzt „…“ statt „…" – 🟢 des Reviews,
  ohne Zählung); `VaterRueckmeldungen.tsx` setzt Stichwort, Lösung und Antwort des Kindes.
- **B-1670:** `PlanPositions.tsx` setzt Inhalt, Lösung und Schreibweise-Zeile des Positionsberichts und Vorgabe/Lösung der
  Nacharbeit; `PositionReportPanel` exportiert.
- **B-1480:** fünf Aufklapp-Knöpfe über `knopfName` („Einzelheiten: house“, „Verlauf: Übung #12“, „Units: Englisch“, …).
- **B-1611:** fünf Knöpfe je Meldung über `gegenstand(f)` („Antwort senden: Theo zu „voyage““); das Antwortfeld nutzt denselben
  Helfer.
- **Rote Proben** (vor dem Fix): `VaterLernstand.namen.test.tsx` erwartet 4 rot, gemessen 4 rot; `PlanPositions.bericht.test.tsx`
  erwartet 2, gemessen 2; `VaterRueckmeldungen.namen.test.tsx` erwartet 4, gemessen 4.
- **Vorhergesagte Bestandstests** (Freigabe 13, ohne Zählung): `VaterLernstand.test.tsx:214/215/219/220/304/305/310` und
  `VaterRueckmeldungen.test.tsx` an genau den 18 im Brief genannten Zeilen – nichts darüber hinaus.
- **Review `frontend-reviewer`:** 🟡 „Knopf sagt ‚Formel‘, die Wortzellen daneben zeigen LaTeX roh“
  (`VaterLernstand.tsx:245-246/492-493`) → behoben, rote Probe erwartet 2, gemessen 2 → **zählt (Sprint 1: 1)**. 🟡-Nebenfund
  außerhalb des Diffs (`VaterAuswertung.tsx:444-445`) → **B-1673** (`idee`, ohne Zählung). 🟢 Anführungszeichen behoben (ohne
  Zählung); 🟢 Titel roh nicht verfolgt (enthalten praktisch nie `$`).
- **Verifikation:** Vitest 1929/1929 (vor dem Review-Fix; Nachlauf unten), `tsc -b` sauber (ESLint ist im Projekt nicht eingerichtet; die frühere Fassung dieser Zeile nannte es fälschlich), E2E `rueckmeldung`,
  `meldung-berechtigt`, `formel`, `nacharbeit-bis-erledigt`, `schwache-woerter-zuweisen`, `responsive-vater` 8/8 (Ports 5233/5183).

**Fund-Zähler Sprint 1:** 1

## Sprint 3 — Ziel & Umfang

**Sprint-Ziel:** Wer eine Satzkarte Wort für Wort pflegt, verliert keine Karte durch eine Schreibweise, hört, wenn das Ermitteln
nichts aus dem Speicher fand, überschreibt Handarbeit nicht ungefragt – und der Lückentext-Speicher nimmt keine Karten-Id an,
die es nicht gibt.
**Umfang:** B-1420 (Punkte 1–4; Punkt 5 schon behoben).
**Entwickler-Brief:**

- *Quelle der Wahrheit:* `ExerciseControllerBase.VocabularyIdsProblemAsync` (`Controllers/Creator/ExerciseControllerBase.cs:54`)
  ist die eine Regel für gesetzte Karten-Ids; sie zieht als statischer Helfer heraus, damit `ClozeTextsController` sie ohne
  Vererbung ruft. Fehlercodes bleiben `validation_error`/`invalid_reference` (`RequestProblem`). Kein Vertrag, keine Migration.
- *Senke:* `ClozeTextsController` `Create` und `Update` (`PATCH`) vor dem Speichern; Frontend `GapDecodingEditor` (`setGloss`,
  Ermitteln, „Neu ermitteln“).
- *Nachbarn:* weitere Rufer der Regel: `ExerciseControllers.cs:59, 396, 490, 540` (Vokabel, Lückentext-Übung, Übersetzung,
  Satzkarte) – bleiben verhaltensgleich. Im Editor: Entfernen-Knopf eines Worts (räumt Herkunft und Hinweis), Sprachwahl.
- *Reihenfolge:* rote Proben (Vitest, Integrationstest) → Frontend → Backend.
- *Vorhergesagte Bestandstests:* keine.
- *Testweg:* Vitest `GapDecodingEditor.test.tsx` (AK 1–4), Integrationstest `ClozeTextDecodingIdsTests.cs` (AK 5); Mutanten je AK
  (Backend in Debug).

**Rote Probe Frontend** (vor dem Fix, im vollen Vitest-Lauf): erwartet 4 rot (AK 1, 2, 3 Hinweis, 4 Rückfrage) und 2 grün
(Gegenfälle „mit Treffer kein Hinweis“, „alles aus der Karte → keine Rückfrage“ – sie tragen erst gegen eine Über-Reparatur);
gemessen 4 rot, 2 grün. Übrige Suite 1940 grün.

**Fund-Zähler Sprint 3:** 0

## Iteration Sprint 1 — Abschluss

- **Mutanten-Probe** (nach dem Review-Fix, 26 Mutanten, Vitest): 26/26 rot, Grundlinie nach dem Zurückspielen grün. Tabelle je
  Story im Verlauf.
- **Vitest** voll: 1940 grün, 4 rot – genau die vier roten Proben von Sprint 3 (B-1420, Fix noch nicht drin); `tsc -b` sauber.
- **Rollengang maschinell** (Server von Playwright nach der letzten Änderung gestartet, Ports 5233/5183): `formel` (2),
  `meldung-berechtigt`, `nacharbeit-bis-erledigt`, `responsive-vater` (2), `rueckmeldung`, `schwache-woerter-zuweisen` passed –
  zusammen mit den Sprint-2-Specs 15 passed, namentlich gelesen.
- **Abgenommen:** B-1670 (`c8468cd1`), B-1603 + B-1480 + B-1611 (`b8da1243`, ein Commit: dieselben Zeilen).

**Fund-Zähler Sprint 1 (Ende):** 1

## Iteration Sprint 2 — umgesetzt

- **B-1600:** Kosten als Beschreibung (`aria-describedby` auf ein `hidden`-Element), Fokus nach einem Fehlschlag zurück auf
  „Tipp“. **B-1570** (Punkte 2, 3): erster Wiederholungs-Hinweis reist mit der Toast-Ansage, die Hinweis-Region schweigt
  solange; E2E warten nach „Weiter“ auf das Verschwinden des Blatts.
- **Rote Probe:** erwartet 4 rot + 1 grün (Gegenfall „ohne Blatt“), gemessen 4 rot + 1 grün.
- **Funde mit Zählung:** (1) der Fokus-Test war vor dem Fix grün (happy-dom nimmt dem gesperrten Knopf den Fokus nicht) →
  umgeschrieben; (2) unvorhergesagter Bestandstest „räumt den Tipp beim Wechsel“ fand die neue Beschreibung → auf `div.sub`
  eingeengt. `SohnPractice.test.tsx:530` war vorhergesagt (ohne Zählung).
- **Review `frontend-reviewer`:** keine 🔴/🟡. 🟢 „Rückgabe zieht den Fokus auch von einem anderen Feld weg“ → behoben, nur bei
  Fokus auf `<body>`, plus Gegenfall-Test (ohne Zählung); 🟢 Story-Text `sr-only` → `hidden` korrigiert; 🟢 StrictMode in den
  neuen Fällen nicht übernommen (der Effekt startet mit `false`, ein doppelter Lauf ist ein No-op – nachgeprüft im Review).
- **Mutanten-Probe** (9 Mutanten): 9/9 rot. T4 kam zuerst als „unklar“ (die Mutante ließ ein leeres `if` stehen, Syntaxfehler)
  → als `void 0;` neu gemessen: rot. Grundlinie grün.
- **Verifikation:** `SohnPractice.test.tsx` 81/81, `tsc -b` sauber; E2E `tipp-kostet`, `lernkarte-leichter` nach dem 🟢-Fix
  passed, `sprint-82-rollengang` (5) davor passed (der Fix berührt nur den Fehlschlag-Pfad, den die Spec nicht fährt).

**Fund-Zähler Sprint 2 (Ende):** 2

## Iteration Sprint 3 — umgesetzt

- **Frontend** (`GapDecodingEditor.tsx`): je Wortplatz merkt sich der Editor die Bedeutung, mit der eine Karte kam (geladener
  Stand und jedes Ermitteln); `setGloss` behält die `vocabularyId` bei gleicher Bedeutung (Groß-/Kleinschreibung, Rand), holt
  sie zurückgetippt wieder. Ein Ermitteln ohne Speicher-Treffer sagt es mit der Lernsprache, unter der es lief. „Neu
  ermitteln“ fragt (`confirmAction` vor `run`), wenn eine Bedeutung ohne Karte da ist.
- **Backend:** die Regel für gesetzte Karten-Ids zieht als `Services/Creator/VocabularyIdCheck.cs` heraus;
  `ExerciseControllerBase.VocabularyIdsProblemAsync` delegiert (vier Rufer verhaltensgleich), `ClozeTextsController` prüft
  bei `POST` und `PATCH` (mit Lücken). `PATCH` dokumentiert jetzt `400` → `docs/openapi/v1.json` +10 Zeilen.
- **Rote Probe Backend:** erwartet 2 rot (`Anlegen_…`, `Aendern_…`, 201/200 statt 400), gemessen 2 rot aus genau diesem Grund.
- **Review `pugling-reviewer`:** keine 🔴/🟡; 🟢 zwei optionale Testfälle (PATCH ohne Lücken lässt eine alte, hängende Id stehen;
  abgewiesener PATCH speichert nichts) – nicht umgesetzt, der Code kehrt vor jeder Änderung zurück.
- **Review `frontend-reviewer`:** 🟡 „die Herkunft aus dem Ermitteln ist ungetestet“ (Zeile `herkunft.current =
  herkunftAus(next)` löschbar ohne Rot) → Test „behält auch eine eben ermittelte Karte“ → **zählt (Sprint 3: 1)**. 🟡 „`some`
  statt `every` überlebt“ → Gegenfall mit zwei Wörtern, eins mit Karte → **zählt (Sprint 3: 2)**. 🟢 Sprachbindung des Hinweises
  ungetestet → Test ergänzt (ohne Zählung). 🟢 Rückfall auf die Karte der aktuellen Zeile, wenn die Herkunft fehlt; 🟢 totes
  Zurücksetzen beim Entfernen; 🟢 leere Bedeutung ohne Karte → nicht umgesetzt (im Dialog sind die Zeilen beim Aufbau geladen;
  sicher, nur grob).
- **Mutanten-Probe Frontend** (10, nach dem Review-Fix): 10/10 rot, Grundlinie grün. Beide 🟡-Lücken stehen als G5 und G6 in der
  Tabelle – vor dem Review gemessen, hätten sie überlebt.
- **Volle Suite** (`dotnet test Pugling.sln -c Release`): erster Lauf hing nach 2396 grünen Fällen (ein xUnit-Kindprozess lief
  nach dem Abbruch weiter und sperrte die DLLs, Lauf 2 scheiterte am Kopieren); Lauf 3 mit `--blame-hang-timeout 4m`: 3478 grün,
  3 rot nach 3–4 Minuten je Fall (`SchreibwegMessungTests.Messung_Verlauf`, `ContractDocumentTests.Vertragsdokument_…`,
  `PositionPlayModesTests.KlausurModus_VerlassenerVersuch_…`, Abbruch bzw. Zeitfenster) – einzeln nachgemessen 3/3 grün. Die
  Maschine lief zu der Zeit unter der Last der parallelen Spuren (43 min statt ~1 min). Gesamt: **3481 grün**.
- Vitest `GapDecodingEditor.test.tsx` 20/20, `tsc -b` sauber.

**Fund-Zähler Sprint 3:** 2

## Retrospektive (alle drei Sprints)

**Nachschau** der zuletzt abgenommenen Stories der Spur c (Nachtlauf 2026-12-09): B-761 (Foto-Ablage mit Anmeldung, Abruf nur
über den Supervisor-Endpunkt), B-1321 (`HomeworkUploadLimitAttribute` aus `Media:MaxUploadBytes`, Test
`Parallele_Abgabe_Verliert_Und_Raeumt_Auf`) und B-1323 (`AbgabeFoto` mit Schlüssel und „Nochmal laden“, Test in
`VaterHausaufgaben.test.tsx:257`) stehen auf `dea48efb` unverändert im Code und in der grünen Suite → `nachgeschaut:
"2026-12-11"`.

**Was trug:** Die Vorhersage der Bestandstests mit Datei:Zeile (Freigabe 13) traf in Sprint 1 genau (25 Zeilen, keine
darüber hinaus); in Sprint 2 traf sie eine von zwei – die zweite fand die neue, versteckte Beschreibung über eine
Textsuche im ganzen DOM. Die Mutanten fanden nichts Neues, aber jede Zeile mit Beleg.

**Was nicht trug:**

1. *Die beiden 🟡 in Sprint 3 waren Testlücken, die die Mutanten-Probe selbst gefunden hätte* – G5 (Herkunft aus dem
   Ermitteln) und G6 (`every` → `some`) wären vor dem Review grün geblieben. Die Probe lief nach dem Review, weil die
   Reihenfolge im Lauf „Review → Mutanten“ war.
2. *Eine Mutante, die eine ganze Anweisung hinter einem `if` löscht, kompiliert nicht* (T4, „unklar“). Abhilfe im Lauf:
   `void 0;` statt leer.
3. *Ein Fokus-Test war vor dem Fix grün*, weil happy-dom einem gesperrten Knopf den Fokus nicht nimmt. Abhilfe: ein
   fokussiertes Hilfsfeld entfernen – dann steht der Fokus auf `<body>` wie im Browser; `blur()` am gesperrten Knopf reicht
   in happy-dom nicht.
4. *Die volle Suite brauchte unter der Last der parallelen Spuren 22–43 Minuten*, ein Lauf hing, und sein xUnit-Kindprozess
   (`Pugling.Api.Tests.exe @@ …`) überlebte das Beenden des testhost und sperrte die Release-DLLs für den nächsten Lauf.
5. *Eine Logzeile nannte „ESLint sauber“* – im Projekt gibt es kein ESLint. Korrigiert.

**Vorschläge (nur vorgeschlagen, nicht scharf gestellt):**

- (c-1) Im pm-loop die Mutanten-Probe **vor** das Review ziehen (oder beides): eine überlebende Mutante ist ein Fund, den der
  Entwickler selbst schließt, statt dass er als 🟡 zählt.
- (c-2) `mutant-probe.py` könnte eine Mutante, deren `new` mit `)` endet oder nur aus einer Bedingung besteht, vorab als
  „verdächtig, kompiliert vielleicht nicht“ markieren – oder `unklar` mit dem Build-Fehler ausgeben, damit man ihn nicht suchen
  muss.
- (c-3) Ein Tor oder Hinweis im Test-Tor/Leitfaden: `dotnet test` in Nachtläufen mit `--blame-hang-timeout` fahren, und beim
  Beenden eines hängenden Laufs die Kindprozesse `Pugling.Api.Tests.exe` des eigenen Worktrees mit beenden.
- (c-4) Im Sitzungslog nur Prüfungen nennen, deren Ausgabe man gesehen hat – als Verfahrenszeile im pm-loop („Verifikation:
  Befehl → Ergebnis“).

## Abschlussbericht

- **Branch:** `claude/nachtlauf-2026-12-10-c-b247fe` (Basis `dea48efb`), **nicht gepusht, nicht gemergt**.
- **Abgenommen (8 Stories):** B-1670 (`c8468cd1`); B-1603, B-1480, B-1611 (`b8da1243`); B-1600, B-1570 Punkte 2+3
  (`316bd488`); B-1420 Punkte 1–4 (`8356225a`). Letzter Commit: dieser Abschluss (Retro, Nachschau, Bericht).
- **Angehalten:** keine.
- **Neu angelegt** (alle `idee`): B-1671 (Klausur-Bündel je Kind und Tag zwischenspeichern, Backend, Revier Spur b), B-1672
  (Belohnungspflicht als Flag vom Server), B-1673 (Auswertung „schwache Wörter“ zeigt Formel roh, `VaterAuswertung.tsx`).
- **Fund-Zähler:** Sprint 1: 1, Sprint 2: 2, Sprint 3: 2 – nie über 5.
- **Tests:** Vitest 1944 Fälle vor Sprint 3 (1940 grün + 4 erwartete rote Proben), danach `GapDecodingEditor` 20/20 und
  `SohnPractice` 81/81; `tsc -b` sauber. Backend `dotnet test Pugling.sln -c Release`: 3481 grün (3478 im Lauf, 3 Lastfälle
  einzeln nachgemessen). E2E (eigene Ports 5233/5183): 15 + 2 + 2 passed, namentlich gelesen. Mutanten: 26 + 9 + 10 + 4, alle
  rot.
- **Migrationen:** keine. **Vertrag:** `PATCH creator/cloze-texts` dokumentiert jetzt `400` (bisher stille Fehleingaben
  werden abgewiesen); kein Vertragsbruch für gültige Aufrufe.
- **Fremde Spuren:** nichts berührt; Klassenarbeit (Spur a) und Arcade-Wächter (Spur d) nicht angefasst. B-1671 gehört ins
  Revier der Spur b.
- **Offene Fragen an den Vater:** keine, die eine Story blockieren. Zu entscheiden: die Retro-Vorschläge (c-1) bis (c-4).
