---
tags: [typ/story, status/abgenommen]
aliases: []
status: abgenommen
prio: P2
art: Wunsch
groesse: L
wo: beides
migration: nein
vertragsbruch: ja
quelle: B-646
grund: ""
ersetzt_durch: []
wartet_auf: ""
nachgeschaut: "2026-12-01"
---

# B-647 · Vokabeln vollständig: Definition, Ladeweg und Bestand

Teil (a) aus der Teilung von [B-646](B-646-vokabel-schema-nachfuellen.md). Ist-Stand, echte Lücke und die
Begründung jeder Entscheidung stehen dort.

## User Story

Als **Creator** möchte ich, dass jede Vokabel im Speicher ihre Wortart und, je nach Wortart, Artikel, Genus,
Plural oder Genitiv bzw. die Verbangaben strukturiert trägt, **und dass das auch für jede neu geladene Unit
gilt**. **Damit** können Übungen, die auf Vokabeln aufbauen (Birkenbihl, Artikel, Konjugation, Filter nach
Wortart), auf diese Daten zählen.

## Ist-Stand am Code

Ausführlich in B-646. Das Wichtigste:

- Gemessen am 2026-11-17 auf der DB-Kopie: 1.104 von 1.119 Vokabeln haben die Wortart `Other`, nur 12 Einträge
  tragen `Noun`/`Verb`, Latein hat weder Genitiv noch Genus.
- Alle Übungen legen Vokabeln über denselben Weg an, und der setzt nur Wort und Übersetzung
  (`backend/Pugling.Api/Services/Creator/VocabularyStoreService.cs:37-46`).
- Die TSV kennt nur `abschnitt`, `wort`, `uebersetzung`, `hinweis`, `notiz`, `unsicher`
  (`.claude/skills/lehrwerk-aufbereiten/laden.py:26`).
- `NounInfo` hat kein Feld für den Genitiv (`backend/Pugling.Contracts/Common/VocabBaseTypes.cs:48-56`).
- Der Filter `?incomplete=true` prüft heute Wortart `Other` und Nomen/Verb ohne Angaben, aber keine Grundform
  (`backend/Pugling.Api/Controllers/Creator/VocabularyStoreController.cs:116-119`).
- Der Artikel im `Word` trägt die Wertung von B-421
  (`backend/Pugling.Api/Services/Shared/ExerciseContentResolver.cs:132`, `:146-147`).

## Entscheidungen

Aus B-646 übernommen: **1** (Artikel/`to` bleiben im `Word`, zusätzlich strukturiert), **2** (Definition von
„vollständig"), **3** (Opus liest den Bestand aus den Seiten-Markdowns, Vater prüft eine Stichprobe), **6**
(`NounInfo.Genitive`), **7** (Übersetzungssätze bis B-649 als `Phrase`), **9** (`NounInfo` beschreibt das Wort
der Lernsprache, den deutschen Tipp-Artikel liest der Code aus der Übersetzung).

## Akzeptanzkriterien

- `?incomplete=true` folgt Entscheidung 2: Nomen ohne Artikel/Genus (sprachabhängig) bzw. ohne Plural, im
  Latein ohne Genitiv/Genus. Verben ohne festgelegtes `IsBaseForm`, gebeugte Formen ohne `BaseFormId`. Jede
  andere Wortart, solange sie `Other` ist. Tests in `Pugling.Api.Tests` decken je Wortart einen vollständigen
  und einen unvollständigen Fall ab.
- `NounInfo.Genitive` existiert im Vertrag, im Client und im Vokabel-Editor des Frontends (anlegen **und**
  zurücklesen).
- Speichern weist einen Widerspruch ab: Beginnt `Word` mit einem Artikel der Lernsprache, muss `Noun.Article`
  derselbe sein.
- `laden.py` und das TSV-Format kennen Spalten für Wortart, Artikel, Genus, Plural, Genitiv und
  Infinitiv/Grundform. Eine neu geladene Unit hat 0 Treffer in `?incomplete=true`.
- Auf einer Kopie der echten DB: Nach dem Nachfüll-Lauf liefert `?incomplete=true` für en, fr und la **0**
  Treffer. Die 29 Übersetzungssätze tragen `Phrase`. `ItemProgress` und `PositionItemProgress` sind
  zeilengleich vor und nach dem Lauf.
- `NounInfo` beschreibt das Lernwort (Entscheidung 9). Der Vertragstext sagt das, Seed und Editor-Beschriftung
  folgen. Der B-446-Tipp nimmt den deutschen Artikel aus der Übersetzung. `VokabelTippTests` wird
  angepasst; je Fall ist benannt, welche Änderung ihn rot macht.
- Auf der Kopie wird gezählt, bei wie vielen Einträgen sich durch die neue Wortart das Weglassen des Artikels
  (B-421, nur `Noun`/`Other`) oder der Tipp ändert. Jede solche Änderung ist dem Vater vorgelegt, bevor die echte
  DB angefasst wird.
- Der Vater hat eine Stichprobe je Buch geprüft. Erst danach läuft der Nachfüll-Lauf gegen die echte DB.

## Schätzung

**Größe: L.** Der Anker ist die DB-Umbau-Etappe E6 („Löschverhalten explizit + bezahltes Inventar retten"):
Wie dort gibt es einen Eingriff am Code **und** einen Datenlauf gegen die echte DB, deren Lernstände überleben
müssen. Größer als M (B-03, ein neuer Pfad), weil hier fünf Teile zusammenkommen: Vertrag/Backend,
Editor, Ladeweg, Datenerhebung für vier Bücher (rund 1.100 Wörter) und der überwachte Nachfüll-Lauf. Nicht XL:
Alle Teile hängen an einer Definition von „vollständig" und werden zusammen abgenommen. B-648 und B-649
sind schon abgetrennt.

- **`migration: nein`.** `Noun`/`Verb` sind Text-Spalten mit JSON-Konverter
  (`backend/Pugling.Api/Data/PuglingDbContext.cs:307-315`). Ein neues Feld `Genitive` ändert nur das JSON, nicht
  das EF-Modell. `PartOfSpeech.Phrase` gibt es schon (`backend/Pugling.Contracts/Common/VocabBaseTypes.cs:30-31`).
  Die Daten zieht ein Skript über die API nach, keine Migration. `SchemaGuardTests` (kein Modell-Drift) bestätigt
  das beim Bauen.
- **`vertragsbruch: ja`.** In der Form ist die Änderung additiv (`NounInfo.Genitive`), in der **Bedeutung**
  bricht sie (Entscheidung 9): Wer bisher den deutschen Artikel in `Noun.Article` schrieb, schreibt jetzt den
  falschen. Betroffen sind der Seed (`backend/Pugling.Api/Data/Seed.cs:717-728`), der Vokabel-Editor
  (`frontend/src/vater/VaterVocab.tsx:424`, `:539-542`) und der B-446-Tipp. Der KI-Creator setzt `NounInfo` nicht
  (kein Fund in `backend/Pugling.Agent.Creator`).
- **`wo: beides`.** Das Backend kommt zuerst (Vertrag, Prüfung, Filter, Tipp). Das Frontend zieht im Editor das
  Feld Genitiv und die Beschriftung nach. Dazu kommen das Ladeskript im Skill `lehrwerk-aufbereiten` und der
  Datenlauf.

### Risiken

1. **Die Wortart wirkt auf die Wertung.** B-421 lässt den Artikel nur bei `Noun`/`Other` weg
   (`backend/Pugling.Api/Services/Shared/ExerciseContentResolver.cs:146-147`). Wird ein Eintrag von `Other` zu
   `Adjective` oder `Phrase`, muss das Kind womöglich einen führenden Artikel mittippen, den es bisher weglassen
   durfte. Deshalb wird auf der Kopie gezählt und dem Vater vorgelegt (AK).
2. **Der Tipp ändert sich sichtbar.** Liest B-446 den Artikel künftig aus der Übersetzung, kann auf Karten der
   laufenden Pläne ein Tipp erscheinen, der heute fehlt. Grund: Die echte DB trägt bei den französischen Einträgen
   „la", was den Tipp bisher unterdrückt. Beim Bauen wird festgelegt und getestet, dass der sichtbare Tipp in den
   laufenden Plänen gleich bleibt, außer der Vater will es anders.
3. **Der Filter `incomplete` ist nicht direkt in SQL übersetzbar.** Die neuen Bedingungen liegen im JSON
   (`Genus`, `Genitive`), und EF übersetzt Felder hinter einem Konverter nicht. Ausweg wie im
   `VocabularyStoreService`: je Sprachpaar eine schmale Projektion in den Speicher laden und dort prüfen. Dabei
   müssen Seitenaufteilung und `X-Total-Count` stimmen.
4. **Die Datenerhebung ist ungenau.** Opus liest Wortart und Formen aus den Seiten-Markdowns. Einträge ohne
   Buchquelle (Seed, KI-Übungen, Handanlagen) brauchen einen eigenen Durchgang. Die Stichprobe des Vaters ist der
   Beleg, nicht die Ausgabe des Modells.
5. **Der Lauf gegen die echte DB.** Der Nachfüll-Lauf ändert nur `PartOfSpeech`, `Noun`, `Verb` und
   `BaseFormId`, nie `Word`/`Translation`, also bleibt jeder Schlüssel und jeder Lernstand stehen. Er läuft
   erst auf einer Kopie (`scripts/heimnetz.ps1 -Database <kopie> -Port <anderer>`), dann mit Freigabe gegen
   `127.0.0.1:5200`. Das Startskript legt die Sicherung an.

### Angriffsplan

1. **Backend:**
   - Vertragstext von `NounInfo` auf das Lernwort umstellen und `Genitive` ergänzen.
   - Beim Speichern prüfen, dass ein `Word` mit führendem Artikel denselben Artikel in `Noun.Article` trägt, mit
     der Artikelliste aus `StageMechanics` und `validation_error`.
   - Den Filter `incomplete` nach Entscheidung 2 neu fassen.
   - Den B-446-Tipp auf den Artikel der Übersetzung umstellen.
   - Den Seed nachziehen.
   - Tests dazu.
2. **Frontend:** im Vokabel-Editor das Feld Genitiv und die Beschriftung „Artikel/Genus/Plural des Lernworts";
   anlegen und zurücklesen.
3. **Ladeweg:**
   - TSV-Spalten `wortart`, `artikel`, `genus`, `plural`, `genitiv`, `grundform` in `laden.py` und in der
     Skill-Doku.
   - Das Ladeskript legt jede Vokabel zuerst vollständig über `POST creator/vocabulary` an und verweist dann per
     `refs`, statt Inline-Items mit nur `front`/`back` zu schicken.
4. **Datenerhebung:** Opus füllt die neuen Spalten für Access 3, Access 5, VIVA 1 und Découvertes 2 aus den
   Seiten-Markdowns. Die Einträge ohne Buch werden als Liste ausgegeben und in einem eigenen Durchgang gefüllt.
5. **Probe auf der Kopie:**
   - `?incomplete=true` liefert 0.
   - Die Lernstände sind zeilengleich.
   - Die Zählung aus Risiko 1 und 2 liegt vor.
   - Dann folgt die Stichprobe des Vaters.
6. **Lauf gegen die echte DB** mit Freigabe des Vaters.

### Testweg

- `VocabularyStoreTests`: `incomplete` je Wortart vollständig/unvollständig, `Genitive` hin und zurück,
  Artikel-Widerspruch → `400 validation_error`.
- `VokabelTippTests`: Der Tipp kommt aus der Übersetzung, kein Tipp bei Wiederholung der Frage.
- `SchemaGuardTests` (keine Migration nötig) und `ContractDocumentTests` (zieht `docs/openapi/v1.json` nach).
- Frontend: E2E im Vokabel-Editor (Nachbar `frontend/e2e/schnellanlage-ohne-dublette.spec.ts`): Genitiv anlegen,
  neu laden, Feld trägt den Wert.
- `/smoke-test` für den Ladeweg mit einer kleinen Probe-TSV gegen die Wegwerf-DB.
- Datenlauf: Messung auf der Kopie (SQL-Zählung `incomplete`, `ItemProgress`/`PositionItemProgress` vor und
  nach dem Lauf), dann der Rollengang als Sohn an einer Karte mit französischem Nomen.

## Verlauf

- **2026-11-17** — aus B-646 geteilt (Entscheidung 8), Stufe `gegrillt` mit den Entscheidungen 1–3, 6, 7 aus B-646.
- **2026-11-17** — geschätzt: L, beides, keine Migration, Vertragsbruch in der Bedeutung (Entscheidung 9 aus B-646, beim Schätzen mit dem Vater nachgeholt).
- **2026-11-29** — geteilt (Nachtlauf C): der Datenteil (AK 5, die Wortart-Zählung aus AK 7, AK 8; Angriffsplan 4–6) läuft als [B-1220](B-1220-vokabelbestand-nachfuellen.md) weiter, weil er die Stichprobe des Vaters braucht. Hier bleiben AK 1–4 und 6 sowie die Tipp-Zählung aus AK 7.
- **2026-11-29** — in Arbeit (Nachtlauf C, Sprint C1): `VocabularyGrammar` (Vollständigkeit + Widerspruch), `NounInfo.Genitive`, Filter in-memory über eine schmale Projektion (Seite und `X-Total-Count` bleiben in SQL), Tipp aus der Übersetzung, Seed, Editor-Feld Genitiv, `laden.py` mit sechs Grammatik-Spalten und Anlage über `POST creator/vocabulary`. Auslegung von Entscheidung 2: Englisch hat keinen lexikalischen Artikel und kein Genus, ein englisches Nomen braucht nur den Plural; eine unbekannte Sprache ebenso.
- **2026-11-29** — Risiko 2 auf einer Kopie der echten DB gemessen (`tipp_zaehlung.py`, Lauf-C-Scratchpad): 7 Einträge tragen Nomen-Angaben, alle aus dem Seed (`house`, sechs französische); bei allen 7 ändert sich der Tipp (`house`: „das“ → keiner; die französischen: keiner → „die/das/der“). **Keiner davon steckt in einer Position eines aktiven Plans** – der sichtbare Tipp in den laufenden Plänen der Söhne bleibt gleich.
- **2026-11-29** — `pugling-reviewer` (Nachtlauf C): keine 🔴, fünf 🟡, sechs 🟢. Behoben (Code/Tests, je auf den Zähler): Grundform muss Verb/unbestimmt ohne eigene Grundform sein (R1), eine fremd verknüpfte oder andersartige vorhandene Form wird abgewiesen statt umgeschrieben (R2), die Faltung kennt `l’` (R3), `laden.py --pruefen` prüft den Artikel-Widerspruch offline. Rote Proben `mutant-probe.py`: R1 rot, R2 rot, R3 rot (je erwartet rot, gemessen rot; Grundlinie danach grün). 🟡 Tipp-Änderung (Risiko 2) war schon gemessen: 7 Seed-Einträge, keiner in einem aktiven Plan – nur Doku. 🟢: Summaries von `WordOverride`/`SetWord` nachgezogen, die Absichtserklärung zu „goes“ beschriftet; offen (ohne Zählung): Groß-/Kleinschreibung beim Verankern („Dogs“ statt „dogs“), kein `baseFormId` im PATCH-Vergleich von `laden.py`, `BaseFormKey`-Fehler im Batch nach schon geänderter Entität (vorbestehend).
- **2026-11-29** — **angehalten, nicht abgenommen** (Nachtlauf C): Mit den vier 🟡-Behebungen stand der Fund-Zähler des Sprints bei 6 (> 5, Freigabe 3, strenge Lesart nach Freigabe 11) – der Lauf endet. Nicht mehr gelaufen: `frontend-reviewer`, die vorbereitete Mutanten-Probe (32 Backend, 5 Frontend, Datei im Lauf-C-Scratchpad), der Rollengang an der DB-Kopie. Bleibt `in-arbeit`.
- **2026-11-29** — Merge `merge-1129`: Ein PATCH an Altbestand mit deutschem Artikel in `noun.article` lief in 400, auch nur für die Übersetzung oder über das Vater-Formular. Behoben in `c7383dee`/`b06d9f69`: abgewiesen wird nur ein Widerspruch, den der PATCH neu erzeugt (rote Proben: Formular-Payload, Artikel-Wechsel). `frontend-reviewer` über den Merge: keine Funde an B-647. Weiter offen: Mutanten-Probe, Rollengang.
- **2026-12-01** — **abgenommen** (Nachtlauf 2026-12-01, Sprint 2). Code `a57deef9` + Review-Fixes `c7383dee`/`b06d9f69`; Reviews aus
  Nachtlauf C und `merge-1129`; Suite (Release) 3006/3006, Vitest 1611/1611 am Stand `6a8fdf8e`.
  Mutanten-Probe (Nachtlauf 2026-12-01, Sprint 2; Lauf-C-Datei gegen den heutigen Stand neu erzeugt, Filter
  `VokabelVollstaendig|VokabelTipp|Birkenbihl`, Debug): Vollständigkeit M1b–M11, Filter M12, Widerspruch M13–M17, Merge-Fix „nur neu
  entstehender Widerspruch“ M33 (`VocabularyStoreController.cs:345`), Tipp M18b–M20, Seed M21, Genitiv-Feld im Editor F5
  (`vokabel-genitiv.spec.ts`): **alle rot**. M1/M18 kompilierten in der Form `if (false)` nicht (CS0162) und wurden als `== 12345` bzw.
  `== "§§§"` rot nachgemessen. Grundlinie nach beiden Läufen grün.
  **Rollengang Creator** an der DB-Kopie (Sitzungslog, Runde 3): `?incomplete=true` antwortet am echten Bestand (en 861, fr 558,
  la 168); Genitiv anlegen und zurücklesen über die E2E. Die Datenteile (AK 5, AK 8, Wortart-Zählung) sind [B-1220](B-1220-vokabelbestand-nachfuellen.md).
  Dem Vater vorzulegen (AK 7): durch die neue Wortart ändert sich der Tipp bei 7 Seed-Einträgen (`house`, sechs französische), keiner
  davon in einem aktiven Plan.
- **2026-12-01** — Nachschau (Nachtlauf Abend, Retro Sprint A): AK 3 „Speichern weist einen Artikel-Widerspruch ab“ gegen **alle** Schreiber von `Vocabulary.Noun` gehalten – `VocabularyStoreController.cs:253` (POST) und `:343-345` (PATCH, nur neu entstandene Konflikte), `VocabularyStoreService.cs:37` legt eine Vokabel ohne `Noun` an; kein Pfad schreibt `Noun` am Check vorbei. Kein Fund.
