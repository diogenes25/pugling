---
tags: [typ/story, status/abgenommen]
aliases: []
status: abgenommen
prio: P2
art: Wunsch
groesse: L
wo: frontend
migration: nein
vertragsbruch: nein
quelle: "Chat mit dem Vater, 2026-11-17 (Mathe in die App; Material raw/Math/lambacher-schweizer-9-sh-pugling/md)"
grund: ""
ersetzt_durch: []
wartet_auf: ""
nachgeschaut: "2026-12-10"
---

# B-638 · Formeln in Aufgabentext und Auswahl anzeigen

Das Mathe-Lehrwerk (Lambacher Schweizer 9, Kapitel IV) liegt durchgehend in LaTeX vor (`$x^2 - 6x + 8 = 0$`), das Frontend
kann Formeln aber nicht setzen – in `frontend/package.json` steht weder KaTeX noch MathJax. Ohne das ist kein
Mathe-Inhalt lesbar, auch nicht mit den vorhandenen Typen Zuordnen und Lückentext (Merkwissen: pq-Formel, Satz von
Vieta, Diskriminanten-Fälle; Karten-Aufgaben Gleichung ↔ p/q ↔ Term ↔ Lösung). Gedacht: `$…$` in Aufgabentext,
Auswahloptionen und Auflösung wird als Formel gesetzt, im Sohn- und im Vater-Web. Erste Stufe des Mathe-Vorhabens;
B-640 bis B-642 hängen daran.

## User Story

Als **Schüler** möchte ich eine Formel in Aufgabe, Auswahl und Auflösung lesbar gesetzt sehen (Hochzahl, Bruch,
Wurzel), damit ich eine Mathe-Aufgabe verstehe, statt `x^2 - 6x + 8 = 0` als Quelltext zu entziffern.

Als **Creator/Vater** möchte ich dieselbe Formel in der Vorschau und im Editor gesetzt sehen, damit ich beim Anlegen
sehe, was das Kind sieht.

## Ist-Stand am Code

Recherchiert am 2026-11-19 gegen `47791819`.

- **Keine Formel-Bibliothek.** `frontend/package.json:19`–`:25` führt `i18next`, `react`, `react-dom`, `react-i18next`,
  `react-router-dom`; KaTeX/MathJax stehen weder dort noch irgendwo unter `frontend/` (Suche ohne Treffer).
  `dangerouslySetInnerHTML` gibt es **am `HEAD`** genau einmal (`frontend/src/components/Mascot.tsx:62`); der
  ungecommittete Arbeitsbaum fasst `Mascot.tsx` an und enthält die Stelle nicht mehr (Suche unter `frontend/src` ohne
  Treffer). Eine gemeinsame Text-Anzeigefunktion für Aufgabentexte ist **nicht gefunden**.
- **Aufgabentext erscheint als reiner Text an vielen Stellen.**
  - Sohn-Karte: `ClozePrompt` als Textknoten (`frontend/src/components/ClozePrompt.tsx:52`, `:57`), eingebunden in
    `frontend/src/sohn/Lektion.tsx:117`; Text-Passage `Lektion.tsx:102` (`components/Passage.tsx:14`), Hinweis `:121`,
    Wortkasten `:123`, Auswahlknöpfe in `Antwortflaeche` (`Lektion.tsx:151`).
  - Auflösung/Ergebnis: `frontend/src/sohn/ErgebnisZeile.tsx:13` und `frontend/src/sohn/SohnTest.tsx:366`–`:391`
    (`expected` in `<b>`).
  - Vater-Vorschau: `frontend/src/vater/ExercisePreviewModal.tsx:153`, `:175`, `:192`, `:227`, `:240` (Optionen).
  - Vater-Editor: Eingabefelder je Zeile, z. B. `frontend/src/vater/exerciseConfig.tsx:673`, `:713`, `:728` – nur Rohtext,
    keine Vorschau der Zeile (gelesen: Platzhalter-Texte; Live-Vorschau **nicht gefunden**).
- **Screenreader und Vorlesen lesen den Quelltext.** Die Live-Region sagt den rohen Aufgabentext an
  (`ClozePrompt.tsx:95`–`:105`, `spoken`); `SpeakButton` liest `karte.prompt`, aber nur, wenn `karte.speechLang` gesetzt
  ist (`Lektion.tsx:110`); ob für Mathe je eine Sprache gesetzt wird, ist nicht nachgesehen (`speechLang` kommt vom
  Server; im Backend unter dem Namen `speechLang` nicht gefunden).
- **Das Material trägt LaTeX mit Eigenheiten.** `raw/Math/lambacher-schweizer-9-sh-pugling/md/s074-075.md:25` schreibt
  `$h(x) = 0{,}5x^2$` – das Dezimalkomma als `{,}` (hängt an [B-639](B-639-dezimalkomma-im-zahlenvergleich.md)).
- **Markup-Kollisionen, nur gelesen:**
  1. Der Platzhalter `{{n}}` wird im Frontend mit `/\{\{(\d+)\}\}/` zerlegt (`frontend/src/lib/cloze.ts:11`, `:29`) –
     bevor irgendein Formel-Baustein den Text sieht. Ein Text wie `$2^{{10}}$` enthielte damit eine „Lücke 10“.
  2. Das Lücken-Markup mit eckigen Klammern (`ClozeMarkup.cs`, `Bracket()`; `laden.py:83` `parse_cloze`) kennt `[ ]`
     als Lücke; LaTeX benutzt sie für `\sqrt[3]{x}` und Intervalle. Beides sind Pfade des Agenten und des Laders, nicht
     des Frontends.
- Die PWA lädt automatisch neu (`frontend/vite.config.ts:9`, `registerType: "autoUpdate"`); die Datei setzt keine
  eigenen `workbox`-Muster (Suche in `vite.config.ts`: kein `globPatterns`), es gilt der Plugin-Standard. Ob dieser
  Schriftdateien (`woff2`) in den Precache nimmt, ist nicht nachgesehen und beim Bau zu prüfen.

## Die echte Lücke

Es fehlt **eine Schicht**: ein Baustein, der aus einem Text mit `$…$` Textteile und Formelteile macht, und sein Einsatz an den
gut zehn Stellen oben. Der Server muss nichts ändern (Formel bleibt Text in `Prompt`/`Answer`). Nicht trivial sind drei
Ränder: **Vorlesen/Ansagen** (Quelltext statt Sprache), **Lückentext-Markup** (`[ ]`/`{{ }}` gegen LaTeX) und **das
Vater-Web** (Editor ohne Vorschau).

## Offene Punkte

1. ~~**KaTeX oder MathJax?**~~ → Entscheidung 1.
2. ~~**Welche Trennzeichen?**~~ → Entscheidung 2.
3. ~~**Wo wird gesetzt?**~~ → Entscheidung 3.
4. ~~**Sicherheit.**~~ → Entscheidung 4.
5. ~~**Screenreader/Vorlesen.**~~ → Entscheidung 5.
6. ~~**Lückentext mit Formel.**~~ → Entscheidung 6.
7. ~~**Offline.**~~ → Entscheidung 7.
8. **Lücke innerhalb einer Formel** (Lückentext der pq-Formel mit Lücke mitten im Bruch) – zurückgestellt, siehe
   Entscheidung 6: Grund ist, dass die Zerlegung an `{{n}}` im Frontend und der Parser des Agenten (`[ ]`) beide vor
   der Formel greifen; eine Lösung berührt Frontend, Lader und Agent und wäre eine eigene Story. Frage an den Nutzer:
   Braucht das Mathe-Vorhaben Lücken *in* Formeln, oder genügen Zuordnen und Auswahl für das Merkwissen? Empfehlung:
   erst beantworten, wenn der Rollengang an B-640 zeigt, dass Merkwissen als Zuordnung nicht reicht.

## Entscheidungen

*Stellvertretend entschieden im Vorbereitungslauf 2026-11-19 (Sonnet), unbestätigt.*

1. **KaTeX, dynamisch nachgeladen; bis es da ist, steht der Quelltext.** Begründung: synchron zu rendern und ohne
   Skript-Nachlauf, kleiner als MathJax; der dynamische Import hält die Arcade ohne Mathe unverändert. **Verworfen:**
   MathJax (asynchroner Nachlauf, schwerer) und das Mitliefern im Hauptbündel. **Ausgeschlossen:** LaTeX-Makros, die
   KaTeX nicht kennt – sie fallen auf den Quelltext zurück (Entscheidung 4). **Kosten:** ein kurzes Aufblitzen des
   Quelltexts, bis die Bibliothek geladen ist; die Größe der Bibliothek ist nicht gemessen und wird vor dem Bau
   gemessen (`vite build`, Chunk-Größe).
2. **Nur `$…$` (inline), mit der Pandoc-Regel; `$$…$$` gibt es nicht.** Ein öffnendes `$` darf nicht von einem
   Leerzeichen gefolgt sein, ein schließendes nicht von einem Leerzeichen vorangehen und nicht von einer Ziffer
   folgen; ein unpaariges `$` bleibt Rohtext; ein wörtliches Dollarzeichen geht als `\$`. Begründung: Die Regel macht
   englischen Text wie „it costs $5 and $6“ nicht zur Formel (das schließende `$` hinge hinter einem Leerzeichen).
   Im Seed steht kein Dollarpreis (Suche `\$[0-9]` in `backend/Pugling.Api/Data/Seed*.cs`: kein Treffer) – das ist
   **keine** Gegenprobe für Katalog und echte DB, darum die vorsichtigere Regel. **Verworfen:** jedes `$`-Paar als
   Formel (Preise im Englisch-Stoff würden verschluckt) und `$$…$$`. **Ausgeschlossen:** große, abgesetzte Formeln –
   ein Bruch erscheint inline kleiner; wer ihn groß will, schreibt `\displaystyle` in die Formel. **Kosten:** eine
   Regel mehr, die ein Creator kennen muss (steht in der Editor-Vorschau, Entscheidung 3).
3. **Eine Komponente `MathText` an allen Stellen des Ist-Stands, im Sohn- und im Vater-Web – und eine Vorschauzeile im
   Editor.** Gesetzt wird an den Stellen unter „Ist-Stand“ (Karte, Auswahl, Wortkasten, Hinweis, Auflösung, Vorschau).
   Die Vorschauzeile unter einem Editor-Feld erscheint nur, wenn der Text ein gepaartes `$…$` enthält. Begründung: Die
   zweite User Story verlangt die Formel „in der Vorschau **und im Editor**“ – nur die Vorschau (`ExercisePreviewModal`)
   zu setzen, ließe den Creator beim Anlegen mit Quelltext allein. **Verworfen:** den Editor in eine eigene Story
   auslagern (der ursprüngliche Vorschlag) – gegen die User Story gerechnet bliebe deren zweiter Satz offen.
   **Ausgeschlossen:** ein WYSIWYG-Formeleditor; der Creator tippt LaTeX. **Kosten:** der Editor wird angefasst; an
   wie vielen Feldtypen, ist nicht gezählt und gehört zur Schätzung (mindestens die Aufgaben- und Optionsfelder).
4. **KaTeX mit `trust: false` und `throwOnError: false`, gerendert über `katex.render(…, Element)` in einer
   Ref-Wirkung – nicht über `dangerouslySetInnerHTML`.** Ein LaTeX-Fehler zeigt den Quelltext (KaTeX setzt ihn dann
   selbst, rot gefärbt), nie eine leere Karte. Begründung: Nutzertext landet so nie als HTML-String im DOM; am `HEAD`
   steht die Stelle `Mascot.tsx:62`, die zeigt, dass das Repo den Weg sonst nur mit einem eigenen SVG gegangen ist,
   und der Arbeitsbaum entfernt ihn gerade. **Verworfen:** `renderToString` + `dangerouslySetInnerHTML` (eine zweite
   Stelle dieser Art ohne Not). **Ausgeschlossen:** `\href`/`\url` und Ähnliches (`trust: false`). **Kosten:** das
   Rendern hängt an einer Wirkung, im Test (jsdom) muss die Bibliothek erreichbar sein.
5. **Ansage und Vorlesen:** Die Live-Region (`TaskAnnouncer`) sagt eine Formel als das Wort „Formel“ an, nie LaTeX; der
   `SpeakButton` erscheint bei einem Text mit Formel nicht. Hilfstechnik liest die Formel aus dem MathML, das KaTeX
   (`output: "htmlAndMathml"`, Vorgabe) neben dem sichtbaren HTML im DOM hält. Begründung: Der Quelltext
   („x hoch 2 minus 6 x …“ aus `\frac`, `^`) ist keine Sprache, und das MathML trägt die Formel für Screenreader besser
   als jede eigene Ansage. **Verworfen:** eine eigene Sprechtext-Erzeugung aus LaTeX (zweiter Parser).
   **Ausgeschlossen:** Vorlesen von Mathe-Aufgaben für Kinder mit Leseschwäche – gegen die User Story gerechnet gibt es
   dafür keinen Satz, es ist aber ein Verlust gegenüber Sprachkarten. **Kosten:** wer die Ansage hört, erfährt den
   Formelinhalt nur über die Karte selbst.
6. **Lückentext mit Formel: Lücken stehen außerhalb von `$…$`; der Fall wird im Test festgeschrieben, kein Parser wird
   umgebaut.** `ClozePrompt` zerlegt zuerst an `{{n}}` (`cloze.ts`), dann setzt `MathText` jedes Textstück einzeln. Eine
   Formel, die eine Lücke enthält, wird dadurch in zwei Stücke mit je einem unpaarigen `$` geschnitten und bleibt
   Rohtext – lesbar, aber ungesetzt. Auch `{{10}}` aus `$2^{{10}}$` wäre eine Lücke. Begründung: Das hält den Parser
   des Agenten und des Laders (`[ ]`) unberührt. **Verworfen:** die Formel vor der Zerlegung herauslösen und Lücken darin
   als `\boxed`/`\ldots` zu setzen (berührt Frontend, Lader und Agent). **Ausgeschlossen – gegen die User Story
   gerechnet:** ein Lückentext der pq-Formel mit einer Lücke im Bruch; Zuordnen und Auswahl tragen das Merkwissen,
   der Lückentext nur mit der Formel *neben* der Lücke („Die Lösung von $x^2 = 9$ ist {{1}}“). Siehe offener Punkt 8.
   **Kosten:** eine Einschränkung, die ein Creator wissen muss und die der Editor nicht meldet.
7. **Schrift und CSS der Formel-Bibliothek gehören in den Precache der PWA.** Der Plugin-Standard nimmt, soweit bekannt,
   `js`, `css` und `html`; `woff2` muss ergänzt werden (`workbox.globPatterns` in `vite.config.ts`). Begründung: Daheim im
   Heimnetz ohne Internet stünde die Formel sonst als Quelltext oder mit Ersatzschrift da. **Verworfen:** Schriften von
   einem CDN laden (kein Netz, kein Precache, Datenschutz). **Kosten:** Der Precache wächst um die Schriftdateien.

## Akzeptanzkriterien

Je Kriterium die Änderung, die es rot macht.

1. Ein Aufgabentext `Löse $x^2 - 6x + 8 = 0$` zeigt auf der Sohn-Karte die gesetzte Formel (DOM trägt das KaTeX-Element),
   den Text daneben unverändert. *Rot, wenn:* `ClozePrompt` weiter den Rohtext rendert.
2. Dasselbe in Auswahloption, Wortkasten, Hinweis und Auflösung (`ErgebnisZeile`). *Rot, wenn:* eine der Stellen
   (`Lektion.tsx:123`, `Antwortflaeche`, `ErgebnisZeile.tsx:13`, `SohnTest.tsx:366`) nicht auf `MathText` umgestellt ist –
   ein Test je Stelle.
3. Dieselbe Formel erscheint in der Vater-Vorschau (`ExercisePreviewModal`). *Rot, wenn:* die Vorschau Rohtext zeigt.
4. Ein Editor-Feld mit gepaartem `$…$` zeigt eine gesetzte Vorschauzeile, eines ohne `$` keine. *Rot, wenn:* die
   Vorschauzeile fehlt oder bei Text ohne `$` erscheint.
5. Ein Text ohne `$` bleibt unverändert, ein unpaariges `$` bleibt Rohtext, `\$` zeigt ein Dollarzeichen,
   „it costs $5 and $6“ bleibt Rohtext. *Rot, wenn:* der Baustein bei ungerader `$`-Zahl wirft, Text verschluckt oder die
   Preise zur Formel macht.
6. Ein LaTeX-Fehler (`$\frac{1$`) zeigt den Quelltext, keine leere Karte und keinen Fehlerbildschirm. *Rot, wenn:*
   `throwOnError` an ist.
7. `TaskAnnouncer` sagt für eine Aufgabe mit Formel das Wort „Formel“ statt des Quelltexts an, und der `SpeakButton`
   fehlt dort. *Rot, wenn:* die Ansage `\frac` oder `^` enthält oder der Knopf bei einer Formel erscheint.
8. Ein Lückentext mit einer Lücke **innerhalb** von `$…$` zeigt Rohtext und wirft nicht; eine Lücke neben der Formel
   zeigt Formel und Lücke. *Rot, wenn:* der Zerlege-Pfad eine halbe Formel setzt oder eine Karte leer bleibt.
9. `vite.config.ts` nimmt `woff2` in den Precache. *Rot, wenn:* `workbox.globPatterns` kein `woff2` enthält – ein Vitest
   liest den Text der Konfiguration. **Das beweist nur, dass die Konfiguration es sagt, nicht dass der Service Worker die
   Schrift enthält** (Absichtserklärung für die Wirkung); der Beleg der Wirkung ist `vite build` und ein Treffer für `woff2`
   in `dist/sw.js`, festgehalten in der Verlaufszeile der Abnahme.
10. Eine Vokabelkarte mit Text ohne `$` bleibt für alle bestehenden Frontend-Tests unverändert grün – **Absichtserklärung**
    (der Ausgangszustand erfüllt sie), rot nur bei einem unbeabsichtigten Eingriff in den Rendering-Pfad.

## Schätzung

**Größe: L** — Obergrenze der Skala, nicht darüber: ein einziger Mechanismus (ein Baustein, eine Bibliothek), aber mit
neuer Abhängigkeit, Parser-Regeln, gut zwölf Einsatzstellen in zwei Oberflächen, einer Editor-Vorschau, der
Hilfstechnik-Seite (Ansage, Vorlesen) und PWA-Cache – das ist mehr als ein Eingriff an einer Stelle (M), aber kein
Umbau mit Datenrettung wie E6. Nicht XL, weil das Backend unberührt bleibt und sich alles am Baustein `MathText` bündelt.

- **`migration: nein`** — nachgesehen: die Formel bleibt Text in `Prompt`/`Answer`; kein Schema, keine Spalte.
- **`vertragsbruch: nein`** — `Pugling.Contracts` bleibt unberührt; `gen:contract` (`frontend/package.json`) erzeugt aus
  dem Vertrag, hier ändert sich nichts daran. Das neue Paket (`katex`) steht in `frontend/package.json`, nicht im Vertrag.
- **`wo: frontend`** — der Server bleibt ahnungslos (Entscheidungen 1 bis 7 berühren nur `frontend/`). Das Gegenstück der
  Lücken-Klammern in Agent und Lader ist ausdrücklich ausgeklammert (offener Punkt 8).

### Risiken

- **Zählung der Einsatzstellen ist eine Schätzung.** Gelesen sind rund zwölf (Sohn: `ClozePrompt`, `Passage`, Hinweis,
  Wortkasten, Auswahlknöpfe, `ErgebnisZeile`, `SohnTest`-Auflösung; Vater: fünf Stellen in `ExercisePreviewModal`) plus
  die Editor-Feldtypen – **nicht gezählt**, ob der Editor an drei oder zehn Eingabefeldern eine Vorschauzeile braucht.
  Das ist die größte Unsicherheit der Größe (L kann zur Obergrenze werden).
- **Bündelgröße ungemessen.** `katex` und seine CSS/Schriftdateien werden dynamisch geladen; wie groß der Chunk wird und ob
  `vite build` die Schriften (woff2/woff/ttf) alle in `dist/` legt, ist vor dem Bau zu messen. Im Precache reicht `woff2`
  (moderne Browser), die Vite-Ausgabe enthält aber auch die anderen Formate.
- **Testumgebung ist `happy-dom`**, nicht jsdom (`frontend/vitest.config.ts:15`; die Story nannte jsdom). Ob `katex.render`
  dort ein Element mit `.katex` und MathML liefert, ist **nicht ausprobiert** – scheitert es, braucht der Test eine
  Atrappe der Bibliothek, und AK 1 verliert an Beweiskraft; das ist beim Bau zuerst zu klären.
- **Dynamischer Import im Test.** `await import("katex")` ist asynchron – Tests müssen auf das gerenderte Element warten
  (`findBy…`), sonst sind sie flackernd oder prüfen den Quelltext-Zustand.
- **Wortkasten-Kacheln und `ClozePrompt` zerlegen den Text vorher** (`cloze.ts:11`, `:29`); der Baustein muss je Textstück
  laufen (Entscheidung 6). Ein Verlust der Wortgrenzen beim Setzen (Leerzeichen am Stückende) wäre unsichtbar im Test, solange
  nur auf das Formel-Element geprüft wird – ein Fall prüft darum den umgebenden Text mit.
- **Ansage:** `TaskAnnouncer` (`ClozePrompt.tsx:94`) und `spoken()` kennen heute nur Lücken; die Regel „Formel“ gehört an
  dieselbe Funktion, sonst entstehen zwei Zerleger.
- **`package.json` ist im Arbeitsbaum geändert** (fremde Arbeit: `gen:dad-assets`); der Bau fasst dieselbe Datei an. Erst
  prüfen, ob sie committet ist, sonst landet fremde Arbeit im Commit.

### Angriffsplan

1. **Messen zuerst:** `katex` hinzufügen (festgenagelt), prüfen, dass `katex.render` unter `happy-dom` ein `.katex`-Element
   liefert, und Chunk-Größe (`vite build`) lesen. Hält eines davon nicht, wird die Entscheidung 1 neu bewertet.
2. **Parser** (`frontend/src/lib/mathText.ts`, rein, ohne DOM): zerlegt Text in Text- und Formelstücke nach der Pandoc-Regel
   (Entscheidung 2), `\$` als wörtliches Dollarzeichen; Unit-Test mit der Tabelle aus AK 5.
3. **Baustein** `MathText` (`frontend/src/components/MathText.tsx`): setzt Textstücke als Text, Formelstücke per
   `katex.render(…, Element)` in einer Ref-Wirkung, `trust: false`, `throwOnError: false` (Entscheidung 4); bis die
   Bibliothek geladen ist, steht der Quelltext.
4. **Einsatz Sohn:** `ClozePrompt` (je Textstück nach `clozeParts`), `Passage`, Hinweis, Wortkasten, Auswahlknöpfe,
   `ErgebnisZeile`, `SohnTest`-Auflösung; Ansage und `SpeakButton` (Entscheidung 5).
5. **Einsatz Vater:** `ExercisePreviewModal` (fünf Stellen), Editor-Vorschauzeile unter den Text-Feldern (`RowField` und
   Verwandte in `exerciseConfig.tsx`), nur bei gepaartem `$…$`.
6. **PWA:** `workbox.globPatterns` in `vite.config.ts` um `woff2` ergänzen (AK 9).
7. `tsc -b`, `./node_modules/.bin/vitest run`, E2E (`./node_modules/.bin/playwright test formel.spec.ts`); nur „N passed“
   zählt, nie der Exit-Code allein.

### Testweg

- `frontend/src/lib/mathText.test.ts` (neu) – die `$`-Regeln als Tabelle (AK 5). Rote Probe je Zeile: ein Parser, der jedes
  `$`-Paar nimmt, fällt an „it costs $5 and $6“; einer ohne `\$` an dem Escape.
- `frontend/src/components/MathText.test.tsx` (neu) – gesetzte Formel, Quelltext-Rückfall bei `$\frac{1$` (AK 6), Text
  daneben unverändert.
- `frontend/src/components/ClozePrompt.test.tsx` – Formel neben der Lücke, Lücke innerhalb der Formel (AK 1, 8) und die
  Ansage („Formel“, kein `\frac`; AK 7).
- `frontend/src/sohn/Lektion.test.tsx`, `SohnTest.test.tsx` und je ein Fall für `ErgebnisZeile` – je Einsatzstelle ein Test
  (AK 2), und der `SpeakButton` fehlt bei Formel (AK 7).
- `frontend/src/vater/ExercisePreviewModal.test.tsx` (AK 3) und ein Editor-Fall in einer neuen
  `frontend/src/vater/FormelVorschau.test.tsx` (AK 4).
- `frontend/src/vite-config.test.ts` (neu, liest den Text von `vite.config.ts`) für AK 9; Wirkung per `dist/sw.js`-Belegzeile.
- E2E `frontend/e2e/formel.spec.ts` (neu): Vater legt per Editor einen Lückentext mit `$x^2 - 6x + 8 = 0$` an, sieht die
  Vorschauzeile und das gesetzte `.katex` in der Vorschau; Sohn spielt die Position und sieht die Formel auf der Karte. Der
  Test trägt Entscheidung 3 gegen die zweite User Story.
- Vor der Abnahme: `frontend-reviewer`; Rollengang als Vater (Editor) und als Sohn (Karte, Tablet-Breite, `prefers-reduced-motion`
  ohne Folge).

## Verlauf

- **2026-11-17** — angelegt (Quelle: Konzept „Mathe in die App" aus dem Chat, Lambacher Schweizer 9, Kapitel IV).
- **2026-11-19** — ausformuliert (Vorbereitungslauf, Sonnet): keine Formel-Bibliothek, kein gemeinsamer Anzeigebaustein, gut
  zehn Textstellen im Sohn- und Vater-Web; Server unberührt; Ränder: Ansage/Vorlesen, Lückentext-Markup, Offline-Cache.
- **2026-11-19** — gegrillt (Vorbereitungslauf, Sonnet, stellvertretend, unbestätigt): KaTeX dynamisch, `$…$` mit
  Pandoc-Regel, Vorschauzeile auch im Editor (gegen die zweite User Story), Rendern ohne `dangerouslySetInnerHTML`,
  Lücken nur außerhalb von Formeln (offener Punkt 8 zurückgestellt). Abgestimmt mit [B-639](B-639-dezimalkomma-im-zahlenvergleich.md)
  und [B-640](B-640-uebungstyp-gleichung-loesen.md).
- **2026-11-19** — geschaetzt (Vorbereitungslauf, Sonnet): L, frontend, keine Migration, kein Vertragsbruch;
  Testumgebung ist `happy-dom` (nicht jsdom wie in der Story), Zahl der Editor-Felder und Chunk-Größe ungemessen;
  AK 9 beweist nur die Konfiguration, die Wirkung belegt `dist/sw.js`. `wartet_auf` bleibt.
- **2026-11-19** — Entscheidungen 1 bis 7 bestätigt; offener Punkt 8 (Lücke in einer Formel) bleibt zurückgestellt. Stellvertretend auf Anweisung des Nutzers („nimm für alle Fragen deine Empfehlung“): die Empfehlung der Sonnet-Entscheidungen wurde übernommen.
- **2026-12-03** — **geteilt und in-arbeit** (Nachtlauf f, Sprint 2): faktisch XL (Sohn- und Vater-Web, Editor-Felder
  ungezählt). Dieser Story bleiben die Sohn-Seite und der Baustein: AK 1, 2, 5–10. AK 3 und 4 (Vater-Vorschau, Editor)
  und die E2E über den Editor gehen an [B-1461](B-1461-formeln-im-vater-web.md). Offener Punkt 8 bleibt zurückgestellt.
  Gemessen vor dem Bau: `katex@0.19.1` (veröffentlicht 23.10.2026) rendert unter `happy-dom` `.katex` mit MathML, wenn
  `document.compatMode` gesetzt ist – happy-dom kennt die Eigenschaft nicht, KaTeX wirft dann **trotz**
  `throwOnError: false` („doesn't work in quirks mode“); der Baustein fängt darum jeden Wurf ab. `trust: false` setzt
  `\href` ohne Link, ein LaTeX-Fehler erscheint als `katex-error` mit Quelltext.
- **2026-12-03** — Review `frontend-reviewer`: vier 🟡 (Aufdecken in Bonus/Mischrunde, Meldung im Üben mit LaTeX,
  Lernkarte, „auch richtig“) behoben, dazu vier 🟢. **Offene Frage für [B-640](B-640-uebungstyp-gleichung-loesen.md),
  nicht entschieden:** soll eine Formelkarte eine Lernkarte mit Abschreiben bekommen? Die Abschrift verlangt heute den
  LaTeX-Quelltext samt `$` (`Lernkarte.abgeschrieben`); gesetzt wird das Wort, Anhören fehlt bei Formel.
- **2026-12-03** — **abgenommen** (Nachtlauf f, Sprint 2; Commits `cb29f05f`, `8bb66fdb`, `81c07ea9`) für AK 1, 2, 5–10;
  AK 3/4 liegen bei [B-1461](B-1461-formeln-im-vater-web.md). Belege: Vitest 1734/1734, E2E `formel.spec.ts` (Rollengang
  Sohn: Formel gesetzt mit MathML, Ansage „Formel“, Schrift `KaTeX_Main`) und fünf Nachbar-Specs 6 passed, 31 Mutanten wie
  erwartet, Review + Re-Review `frontend-reviewer` ohne offenes 🔴/🟡. AK 9 Wirkung: `vite build` → `dist/sw.js` nennt
  19 `woff2` (u. a. `KaTeX_Main-Regular-*.woff2`), KaTeX als eigener Chunk 259 kB (78 kB gzip). Handy-Breite 360 px mit
  der pq-Formel ohne Überlauf. Neue Abhängigkeit `katex@0.19.1`; keine Migration, Backend unberührt.
- **2026-12-10** — nachgeschaut (Retro Nachtlauf Spur d, [Protokoll](../pm-sitzung-2026-12-09-d.md)): die gefüllte Lücke (`ClozePrompt`, Form aus B-486) blieb roh → B-1510; der Antwort-Verlauf im Lernstand des Vaters bleibt roh → B-1603 (beide `entgangen_bei: [B-638]`).
