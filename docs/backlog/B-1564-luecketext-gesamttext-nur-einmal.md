---
tags: [typ/story, status/abgenommen, bereich/training, rolle/student]
aliases: []
status: abgenommen
prio: P2
art: Wunsch
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: "Friedrich-Testdurchlauf 2026-12-08 (Kopie der DB, API-Seite)"
grund: ""
ersetzt_durch: []
nachgeschaut: ""
---

# B-1564 · Lückentext: den Gesamttext pro Gruppe zeigen, nicht bei jeder Lücke neu

Pos. 264 (16 Lücken) zeigt bei jeder Karte den vollen Text mit allen Lücken neu. Für einen schwachen Leser ist das die Hälfte der Arbeit. Vorschlag: Text einmal oben, je Karte nur die Lücke mit ihrer deutschen Vorgabe hervorheben, oder nur den Satz mit der Lücke zeigen.

## User Story

Als *Sohn* möchte ich bei einem langen Lückentext je Karte nur das lesen müssen, was ich für **diese** Lücke brauche, damit ich
nicht sechzehnmal denselben Absatz durchsuche, bis ich das „?“ gefunden habe.

## Ist-Stand am Code

(Nachgesehen am 2026-12-12, main `515597ff`.)

- Jede Karte eines Lückentexts trägt den **ganzen** Text; `ClozePrompt` zeichnet die gefragte Lücke als „?“, alle anderen als „…“
  (`frontend/src/components/ClozePrompt.tsx:36`, `:75`). Der Kommentar dort hält das bewusst fest: „Alle Karten eines Lückentexts
  tragen denselben Text; das ist richtig“ (B-76).
- Gegen das Suchen gibt es bisher nur `fitAsked` (B-489): ein auf `40vh` begrenzter Kasten, der die gefragte Lücke ins Bild rollt
  (`ClozePrompt.tsx:45`, `frontend/src/index.css:344`). Gelesen wird der Text trotzdem jedes Mal neu.
- Das Kind spielt Lückentexte in `Lektion.tsx` (`frontend/src/sohn/Lektion.tsx:128`, mit `fitAsked` und den in der Nacharbeit schon
  gelösten Lücken `solvedGaps`).
- Die deutsche Vorgabe einer Lücke (`Gap.Prompt`) steht schon offen **über** dem Text als `Passage`
  (`backend/Pugling.Api/Exercises/BuiltInExerciseTypes.cs:646`, B-633; `Lektion.tsx:112`).
- Einen Satzausschnitt gibt es schon: `clozeSentence(text, gapIndex)` schneidet den Satz um eine Lücke heraus (Satzende, Zeilenumbruch,
  Aufzählungsnummer), genutzt in Ergebnisliste und Vater-Editor (`frontend/src/lib/cloze.ts:59`,
  `frontend/src/sohn/ErgebnisZeile.tsx:4`, `frontend/src/vater/GapDecodingEditor.tsx:18`).
- Der Vater-Testmodus spielt alle Lücken eines Texts in einer Sitzung und braucht den ganzen Text (`filled`/`onGap`, B-486).

## Die echte Lücke

Die Karte zeigt immer den ganzen Text. Ein Ausschnitt um die gefragte Lücke existiert schon, wird beim Spielen aber nicht genutzt.
Reine Frontend-Arbeit; der Server liefert alles Nötige (`prompt`, `gapIndex`, `passage`).

## Entscheidungen (im Auftrag des Nutzers, 2026-12-12)

Delegation des Nutzers im Dialog am 2026-12-12: „Nimm für alle weiteren aufkommenden Fragen dein Empfehlung. Ich bin erstmal nicht
am Platz und Du sollst daher in eigenregie den Sinn der App so weit wie möglich nach bestem Wissen und Gewissen weiter entwicklen.“
Getroffen von Claude nach der jeweils vorgelegten Empfehlung; zur Nachprüfung durch den Vater gesammelt im Protokoll
`docs/pm-sitzung-2026-12-12-grillen.md`.

1. **Die Karte zeigt nur den Satz um die gefragte Lücke** (`clozeSentence`), darunter ein Knopf „ganzen Text zeigen“, der den Text
   wie heute einblendet (gefragte Lücke hervorgehoben, `fitAsked`). Begründung: getesteter Ausschnitt, eine Karte je Lücke, kein neues
   Layout; Friedrich liest einen Satz statt sechzehn. Kosten: Zusammenhang aus dem Vorsatz kostet einen Tipp; bei schlecht gesetzten
   Satzgrenzen ist der Ausschnitt knapp (Rückfall auf den ganzen Text, wenn die Lücke nicht gefunden wird, bleibt).
2. **Immer, ohne Längengrenze.** Bei einem Ein-Satz-Text ist der Ausschnitt der ganze Text; ohne Satzgrenze ändert sich nichts.
   Begründung: keine zweite Regel. Kosten: keine.
3. **Überall, wo das Kind eine Lücke beantwortet** – die Stelle ist die eine gemeinsame Karte `Lektion.tsx` (Üben, Test, Mischrunde,
   Probe, Bonus). Vater-Testmodus (B-486) und Ergebnislisten bleiben unverändert. Begründung: weniger Text verrät nie mehr, und eine
   Ausnahme je Bildschirm wäre Drift. Kosten: Bestandstests, die den ganzen Text auf der Karte erwarten, ziehen nach.
4. **Der Knopf gilt je Karte**; die nächste Karte startet wieder mit dem Satz. Begründung: der Satz ist der Normalfall, das Aufklappen
   die Ausnahme – ein „klebender“ Zustand brächte die alte Last durch die Hintertür zurück. Kosten: wer den Zusammenhang dauernd
   braucht, tippt je Karte einmal; zeigt der Rollengang, dass das häufig ist, wird es eine eigene Story.

## Offene Punkte (erledigt)

1. ~~**Was zeigt die Karte?** (a) nur den Satz um die Lücke (`clozeSentence`), mit einem Knopf „ganzen Text zeigen“; (b) den Text
   einmal oben fest und je Karte nur die Lücke darunter; (c) den ganzen Text wie bisher, andere Sätze blass. *Empfehlung (a)*~~ → Entscheidung 1.
2. ~~**Für welche Texte?** Immer, oder erst ab einer Länge? *Empfehlung:* immer – bei einem Ein-Satz-Text ist der Ausschnitt der ganze
   Text, es ändert sich nichts.~~ → Entscheidung 2.
3. ~~**Auch im Test, in der Probeklausur und in der Mischrunde?** *Empfehlung:* ja, überall wo das Kind eine Lücke beantwortet – weniger
   Text verrät nie mehr. Vater-Testmodus (B-486) und Ergebnislisten bleiben wie sie sind.~~ → Entscheidung 3.
4. ~~**Braucht das Kind Zusammenhang über den Satz hinaus** (Pronomen, Zeitform aus dem Vorsatz)? *Empfehlung:* dafür ist der Knopf aus
   Punkt 1 da; ob er sichtbar bleibt, wenn er einmal geöffnet war, entscheidet der Vater.~~ → Entscheidung 4.

## Akzeptanzkriterien

1. Eine Lückentext-Karte (`Lektion.tsx`) zeigt den Satz um die gefragte Lücke, die gefragte Lücke als „?“, schon gelöste Lücken des
   Satzes gefüllt (`solvedGaps`).
2. Ein Knopf „ganzen Text zeigen“ blendet den ganzen Text ein wie heute (`fitAsked`, gefragte Lücke ins Bild gerollt); die nächste
   Karte startet wieder mit dem Satz. Beschriftung über `chromeText` (Lernsprache-Regel B-305), de/en.
3. Kommt die Lücke im Text nicht vor oder hat der Text keine Satzgrenze, bleibt es beim ganzen Text (ohne Knopf).
4. Vater-Testmodus (B-486) und Ergebnislisten (`ErgebnisZeile`) unverändert; je ein Regressionstest.
5. `TaskAnnouncer` sagt den angezeigten Ausschnitt an, nicht den ganzen Text.
6. Vitest je Fall (Ein-Satz, Mehr-Satz, Lücke fehlt, Knopf auf/zu, nächste Karte zu); E2E bzw. Rollengang an einem Text mit ≥ 10 Lücken
   am Handy-Viewport.

## Schätzung

- **Größe S** (Anker B-01): ein Bauteil, ein vorhandener Helfer, eine Beschriftung; kein Server.
- **wo** `frontend`; **migration** nein; **vertragsbruch** nein (der Server liefert `prompt`, `gapIndex`, `passage` schon).
- **Risiken:** `clozeSentence` schneidet bei Abkürzungen („z. B.“, „M.“) zu früh – für französische Texte am echten Bestand prüfen
  (Pos. 264); Bestandstests in `Lektion`/Practice/Test, die den ganzen Text erwarten, im Brief vorher benennen (Freigabe 13).
- **Angriffsplan:** `ClozePrompt` bekommt einen Ausschnitt-Modus (Text + Satzgrenzen aus `clozeSentence`, gelöste Lücken gefüllt) →
  `Lektion.tsx` schaltet ihn ein und trägt den Knopf → `TaskAnnouncer` auf den Ausschnitt → Tests → Rollengang.
- **Testweg:** Vitest `ClozePrompt.test.tsx`, `Lektion.test.tsx`, `cloze.test.ts`; E2E im Sohn-Üben mit einem langen Lückentext;
  Reviewer `frontend-reviewer`.

## Verlauf

- **2026-12-08** — angelegt (Quelle: Friedrich-Testdurchlauf auf einer Kopie der DB, Französisch, siehe Sitzung vom 2026-12-08).
- **2026-12-12** — ausformuliert gegen den Code (Ist-Stand oben), vier offene Punkte mit Empfehlung; `unverifiziert` entfernt.
- **2026-12-12** — gegrillt **im Auftrag des Nutzers** (Delegation oben, wörtlich): Entscheidungen 1–4 nach der vorgelegten Empfehlung,
  Akzeptanzkriterien final.
- **2026-12-12** — geschätzt: S, frontend, keine Migration, kein Vertragsbruch; Angriffsplan und Testweg oben.
- **2026-12-13** — in-arbeit, Nachtlauf f, Sprint 260 (Branch `claude/nachtlauf-2026-12-13-f-2d86d8`, Protokoll
  [pm-sitzung-2026-12-13-f](../pm-sitzung-2026-12-13-f.md)). Gebaut nach dem Angriffsplan: `ClozePrompt` mit `sentenceOnly`,
  `hasClozeExcerpt` in `lib/cloze.ts`, `Lueckentext` in `Lektion.tsx` mit Knopf `play.wholeText`/`play.sentenceOnly` (de/en,
  `useChromeT`), `TaskAnnouncer` sagt den Satz an (Signatur unverändert; `SohnProbe`/`SohnMischrunde` nicht angefasst).
  Bestandstests nach Freigabe 13 vorher benannt und nachgezogen: `e2e/lueckentext-am-handy.spec.ts:63` (klappt jetzt erst
  auf), `ClozePrompt.test.tsx:168` (Ansage-Erwartung; der alte Zwei-Satz-Fall steht als eigener Fall für AK 5).
- **2026-12-13** — Rote Probe am Ausgangsbestand (`ClozePrompt.tsx`/`Lektion.tsx` auf `d9839bae`, neue Tests): erwartet 10 rot
  (alle Fälle neuen Verhaltens), gemessen **10 rot / 26 grün von 36**; die grünen sind Wächter (Rückfall, Vater-Testmodus,
  Ergebnisliste), belegt durch Mutanten. Mutanten-Probe (`mutant-probe.py`): **7 von 7 rot am benannten Fall** (M1 Ausschnitt
  aus, M2 kein Zurücksetzen, M3 Schlüssel, M4 Knopf immer, M5 Ansage ganz, M6 Ausschnitt immer, M7 Knopf fest deutsch).
- **2026-12-13** — Review `frontend-reviewer`: keine Blocker, Funde **1** Phantom-Knopf bei Leerraum am Ende
  (`hasClozeExcerpt` verglich ungetrimmt), **2** „Mach's mir leichter“ klappte den Text zu (Schlüssel war das Kartenobjekt,
  `SohnPractice` ersetzt die Karte beim Leichterschalten), **3** Knopf voll breit, **4** 📖 im Vorlesenamen – alle behoben
  (Zähler Freigabe 3: **4**), dazu Kommentar an `clozeSentence` (zählt nicht). Fund „Abkürzungen“ am echten Bestand geprüft,
  siehe nächste Zeile. Rote Probe der Behebungen: R1 (Trim), R3 (Schlüssel), R4 (aria-hidden) **3 von 3 rot**; R2
  (`gapIndex`-Wache) blieb grün – äquivalent zum Trim, die Wache wurde gestrichen statt ungeprüft zu bleiben. Nachprüfung
  `frontend-reviewer`: keine Funde (dazu geprüft: kein Bildschirm zeigt zwei verschiedene Karten mit gleichem Schlüssel
  hintereinander; `MixedReviewService.cs:398` dedupliziert).
- **2026-12-13** — Risiko „Abkürzungen“ lesend an einer Kopie der echten DB (`kopie-server.sh`, eigener Ordner, Port 5207):
  43 Lückentexte, 345 Lücken, davon 341 mit kürzerem Ausschnitt; **0** Abkürzungen (`M.`, `Mme.`, `z. B.`, `etc.` …), **0**
  Texte mit `$`. 25 heuristische Verdachtsstellen (kurzes Wort vor dem Punkt) einzeln gelesen: alle echte Satzenden („day.“,
  „pas.“, „BD.“). Pos. 264 = Übung 185 (617 Zeichen, 16 Lücken) zerfällt in 15 Sätze à 27–53 Zeichen.
- **2026-12-13** — Verifikation: Vitest **2085 von 2085** grün (179 Dateien), `tsc -b` und `npm run build` grün (ein
  Frontend-Lint-Skript gibt es nicht). Rollengang als E2E (Freigabe 6, Ersatz: Lauf unbeaufsichtigt) am Handy-Viewport
  375 × 812: `e2e/lueckentext-satz.spec.ts` – zwölf Lücken, sechs französische Sätze im Üben, jede Karte nur ihr Satz, Ansage
  derselbe Satz, Knopf auf/zu, nächste Karte zugeklappt, nichts scrollt seitlich – plus `lueckentext-am-handy.spec.ts`:
  **4 von 4** grün (Zeilen `ok 1`–`ok 4` gelesen, nicht der Exit-Code), nach den Review-Fixes erneut **4 von 4**. Commit
  `8c8fdefc`. Danach in der Spec die Reihen-Sprache auf den echten Bestand gestellt (`fr`/`de`); dabei 60-s-Testfrist unter
  Last überschritten (1,8 min, Runde fertig) → `test.setTimeout(180_000)`, Zähler Freigabe 3: **5 von 5**; erneut **ok 1**
  (exit=1 nur vom Worker-Stopp nach dem Test, B-605). AK 1–6 belegt (Zuordnung im Protokoll). → **abgenommen**.
