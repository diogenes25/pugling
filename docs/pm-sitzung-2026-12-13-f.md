# PM-Sitzung: Nachtlauf f – ein Satz statt sechzehn Absätze

**Datum:** 2026-12-13 (gestartet am Abend des 2026-12-12)  ·  **Moderation:** PM (autonomer Lauf, Spur f neben a–e)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (Friedrich, Student) · Entwickler
**Ziel:** genau eine Story, B-1564 „Lückentext: nur der Satz um die Lücke“ (`geschaetzt`, S, `frontend`, keine
Migration, kein Vertragsbruch).

Branch `claude/nachtlauf-2026-12-13-f-2d86d8`. Der Worktree stand beim Start auf `1c6f01fe` (wie a–d, Hinweis von Spur c im
Notizordner); per `git merge --ff-only main` auf `d9839bae` vorgespult – erst dort liegt die geschätzte Story. Auftrag:
`docs/nachtlauf.md` → „Wörtlich einsetzbar“, Freigaben 1–13; B-1564 ist `geschaetzt` + `Wunsch` → nach Freigabe 8 baubar,
Entscheidungen 1–4 in der Story. Revier: `ClozePrompt.tsx`, `lib/cloze.ts`, `sohn/Lektion.tsx`, Übersetzungen (nur neue
Schlüssel), deren Tests. Neue Story-Ids: B-1830–B-1839. Sprint-Nummer 260. Kopie-Server-Port 5207.
`frontend/node_modules` als Junction auf den Haupt-Checkout, Vertrag per `npm run gen:contract` erzeugt.

## Runde 1 — Prüfung am Code

Ist-Stand der Story am Stand `d9839bae` nachgesehen:

- `ClozePrompt` zeichnet den ganzen Text (`frontend/src/components/ClozePrompt.tsx:50-90`), `Lektion.tsx:128` ruft es mit
  `fitAsked` und `solvedGaps` – trifft zu.
- `clozeSentence` (`frontend/src/lib/cloze.ts:70-84`) schneidet an `.`/`!`/`?` vor Leerraum, an Zeilenumbrüchen und
  Aufzählungsnummern; ohne gefundene Lücke kommt der ganze Text zurück – trifft zu.
- `TaskAnnouncer` wird von fünf Bildschirmen mit `card.prompt` + `gapIndex` gerufen (`SohnPractice.tsx:493`,
  `SohnTest.tsx:212`, `SohnBonus.tsx:300`, `SohnMischrunde.tsx:174`, `SohnProbe.tsx:107`). Die beiden letzten gehören Spur b.
  Folge für AK 5: der Ausschnitt muss **im** `TaskAnnouncer` entstehen (Signatur unverändert), nicht beim Aufrufer.
- `Aufgabe` (`Lektion.tsx:93`) ist die eine Karte aller fünf Bildschirme; die Karte kommt dort jeweils als Zustandsobjekt
  (`cards[idx]`, `item`, `run.cards[cursor]`, `view.card`) – ein Kartenwechsel ist ein neues Objekt.

## Sprint 260 — Ziel & Umfang

**Sprint-Ziel (Sohn-Sicht):** Friedrich liest bei einem langen französischen Lückentext je Karte **einen Satz** – den mit
dem „?“ – und muss das „?“ nicht mehr in einem Absatz von sechzehn Lücken suchen. Braucht er den Zusammenhang, holt ihn ein
Tipp auf „ganzen Text zeigen“; die nächste Karte beginnt wieder mit dem Satz.

Umfang: B-1564 allein (S). Kein Server, keine Migration.

### Entwickler-Brief

1. `ClozePrompt` bekommt einen Ausschnitt-Modus (`sentenceOnly`): Text = `clozeSentence(text, gapIndex)`, gelöste Lücken
   über `filled` wie bisher. Ohne den Schalter bleibt alles beim Alten (Vater-Testmodus, `ErgebnisZeile`, die schon selbst
   schneidet).
2. `Lektion.tsx` (`Aufgabe`) schaltet ihn ein und trägt darunter den Knopf „ganzen Text zeigen“ / „nur den Satz zeigen“
   (`aria-expanded`), Beschriftung über `t()` in der Arcade (de/en, neue Schlüssel). Den Knopf gibt es nur, wenn der
   Ausschnitt kürzer ist als der Text (AK 3: Lücke fehlt, keine Satzgrenze, Ein-Satz-Text → kein Knopf). Ausgeklappt:
   ganzer Text mit `fitAsked`. Zurückgesetzt beim Kartenwechsel (neues Kartenobjekt), Muster „Zustand beim Rendern
   nachziehen“ wie in `Antwortflaeche`.
3. `TaskAnnouncer` sagt den Ausschnitt an (dieselbe Regel, eine Hilfsfunktion in `cloze.ts`, damit Anzeige und Ansage nie
   verschieden reden – B-286).

**Bestandstests, die den ganzen Text erwarten (Freigabe 13), vorher benannt:**

- `frontend/e2e/lueckentext-am-handy.spec.ts:63-83` – Karte 1 fragt Lücke 1 von „1. Go, {{1}}\n2. Be, …“ und misst, dass
  „2. Be“ unter „1. Go“ steht. Mit dem Ausschnitt steht auf Karte 1 nur „1. Go, ?“. Nachzug: erst „ganzen Text zeigen“
  tippen, dann messen (der Zweck des Falls – Zeilenumbrüche bleiben Umbrüche – gilt für den aufgeklappten Text).
- `frontend/src/components/ClozePrompt.test.tsx:168-170` – `TaskAnnouncer` mit „A: {{1}}, how are you? B: I'm {{2}}.“,
  gefragt Lücke 2, erwartet die Ansage des ganzen Texts. Nach AK 5 heißt sie „B: I'm gesuchte Lücke.“ – Erwartung zieht
  nach.
- Geprüft und **nicht** betroffen: `Lektion.test.tsx:427-433` („{{1}} and {{2}}“ – ein Satz), `Formeln.test.tsx:34-40`,
  `:139` (ein Satz bzw. keine Lücke), `e2e/formel.spec.ts:58-67` (Vokabel, `gapIndex` null), `e2e/sprint-82-rollengang.spec.ts:131`
  (prüft nur Zähler/Antworten, nicht den Text), `e2e/bonus-satz-je-karte.spec.ts`, `e2e/nacharbeit*.spec.ts` (prüfen die
  `Passage`, nicht den Lückentext).

## Iteration 1 — umgesetzt

- `frontend/src/lib/cloze.ts`: `hasClozeExcerpt(text, gapIndex)` – ein Ausschnitt nur, wenn der Satz wirklich kürzer ist als der
  Text (beide Seiten getrimmt); Kommentar an `clozeSentence` nennt die Karte und die bekannte Grenze (Abkürzungen, `$…$`).
- `frontend/src/components/ClozePrompt.tsx`: `sentenceOnly` (Vorgabe aus); `TaskAnnouncer` spricht den Satz (`spoken` schneidet
  mit `clozeSentence`), Signatur unverändert.
- `frontend/src/sohn/Lektion.tsx`: `Lueckentext` in `Aufgabe` – Satz, darunter schmal und mittig der Knopf „ganzen Text zeigen“ /
  „nur den Satz zeigen“ (`useChromeT`, 📖 `aria-hidden`), Zustand je Karte über den Schlüssel `itemIndex|gapIndex|prompt`.
- `frontend/src/i18n/de.ts`, `en.ts`: `play.wholeText`, `play.sentenceOnly`.
- Tests: `src/sohn/LueckentextSatz.test.tsx` (neu, 13 Fälle), `ClozePrompt.test.tsx` (+5), `cloze.test.ts` (+2),
  `e2e/lueckentext-satz.spec.ts` (neu), `e2e/lueckentext-am-handy.spec.ts` (nachgezogen).

Rote Probe am Ausgangsbestand (`ClozePrompt.tsx`/`Lektion.tsx` von `d9839bae`, neue Tests): erwartet 10 rot, gemessen **10 rot /
26 grün von 36**. Mutanten-Probe, gemessen an `d9839bae + Arbeitsbaum`:

| Mutante | Stelle | erwartet | gemessen | fällt in |
| --- | --- | --- | --- | --- |
| M1 | `Lektion.tsx:168` `sentenceOnly={false}` | rot | rot | „zeigt den Satz … und einen Knopf“ |
| M2 | `Lektion.tsx:163` ohne `setGanz(false)` | rot | rot | „beginnt die nächste Karte wieder mit dem Satz“ |
| M3 | `Lektion.tsx:163` Schlüssel nur `gapIndex` | rot | rot | „wiederholte Karte“ (später ersetzt, s. Review) |
| M4 | `cloze.ts:82` Knopf immer | rot | rot | Ein-Satz / Lücke fehlt / keine Satzgrenze |
| M5 | `ClozePrompt.tsx:122` Ansage ganz | rot | rot | „sagt nur den Satz … an“ |
| M6 | `ClozePrompt.tsx:49` Ausschnitt immer | rot | rot | Vater-Testmodus, „ohne den Schalter“ |
| M7 | `Lektion.tsx:171` Beschriftung fest deutsch | rot | rot | „beschriftet den Knopf in der Sprache der Arcade“ |

## Runde 1 — Review

`frontend-reviewer` (Freigabe 7: `web-design-guidelines` nicht zusätzlich gefahren – der Knopf ist ein vorhandenes `btn ghost
small` neben `SpeakButton`, die A11y-Fragen hat der Reviewer beantwortet). Keine Blocker. Zähler Freigabe 3, Sprint 260:

| # | Fund | Behebung | zählt |
| --- | --- | --- | --- |
| 1 | `hasClozeExcerpt` verglich den ungetrimmten Rückfall-Text → Knopf ins Leere bei Leerraum am Ende, auch auf Vokabelkarten | beidseitig getrimmt | ja |
| 2 | Schlüssel am Kartenobjekt: „Mach's mir leichter“/neues Bild ersetzen in `SohnPractice.tsx:399/:611` dieselbe Karte → Text klappt zu | Schlüssel `itemIndex\|gapIndex\|prompt`; Preis (dieselbe Lücke sofort wieder) im Kommentar | ja |
| 3 | Knopf voll breit (Flex-Spalte) | `alignSelf: "center"` | ja |
| 4 | 📖 im Vorlesenamen | `<span aria-hidden>`, Schlüssel ohne Emoji | ja |
| – | Abkürzungen schneiden zu früh | am echten Bestand geprüft (unten): kommt nicht vor; Grenze als Kommentar | nein |
| – | veralteter Kommentar an `clozeSentence` | nachgezogen | nein (nur Kommentar) |
| 5 | eigene Spec: 60-s-Testfrist zu knapp für zwölf Karten unter Last | `test.setTimeout(180_000)` | ja |

Nachtrag, roter Test (Freigabe 3 zählt auch ihn): nach der Korrektur der Reihen-Sprache (siehe Abnahme) lief
`lueckentext-satz.spec.ts` in **1,8 min** in die Testfrist von 60 s – die Runde stand schon auf „RUNDE FERTIG!“. Zwölf Karten
unter der Last von fünf Spuren brauchen länger als die Vorgabe; die Spec setzt jetzt `test.setTimeout(180_000)` mit Begründung.
Danach **ok 1** in 2,4 min (Zeile gelesen). Der Lauf endete trotzdem mit exit=1: „worker-0 process did not exit within
45000ms after stop“ (B-605-Frist, nach dem Test) – kein Testfehler.

**Zähler: 5 von 5** – an der Grenze, kein Abbruch (Abbruch erst über 5). `SohnPractice` liegt außerhalb des Reviers; darum kein `kartenId` vom Aufrufer, sondern der
Inhaltsschlüssel in `Lektion.tsx`. Rote Probe der Behebungen: R1 (Trim) rot, R3 (Schlüssel = Objekt) rot, R4 (ohne
`aria-hidden`) rot; R2 (`gapIndex == null`-Wache) blieb grün – äquivalent zum Trim, die Wache wurde gestrichen.

Nachprüfung `frontend-reviewer`: **keine Funde**. Geprüft u. a., ob ein Bildschirm zwei verschiedene Karten mit gleichem
Schlüssel hintereinander zeigen kann: Test/Bonus eine Übung, `MixedReviewService.cs:398` dedupliziert, Probe aus einem
Klassenarbeits-Bündel – nein.

## Risiko „Abkürzungen“ am echten Bestand

Kopie der echten DB über `.claude/scripts/kopie-server.sh` (Ordner im Scratchpad, Port 5207), gelesen nur die Kopie
(`mode=ro`), die echte `pugling.db` und `:5200` nicht berührt; der Server wurde nach dem Kopieren per Task beendet, kein
Prozess blieb am Port. Alle Lückentexte (`Exercises.ConfigJson.text` und `ClozeTexts.Text`) durch das echte `clozeSentence`:

- 43 Texte, 345 Lücken, 341 davon mit kürzerem Ausschnitt.
- Abkürzungen (`M.`, `Mme.`, `Mlle.`, `Dr.`, `St.`, `z. B.`, `etc.`, `bzw.`, `usw.`, `vgl.`, `ca.`, `Nr.`, `p.`, `S.`, `env.`,
  `av.`, `J.-C.`): **0**. Texte mit `$`: **0**.
- 25 heuristische Verdachtsstellen (≤ 3 Buchstaben vor dem Punkt) einzeln gelesen: alle echte Satzenden („day.“, „pas.“, „BD.“,
  „Eye.“).
- Pos. 264 = Übung 185 „Unité 5 · Leicht: Wörter im Satz – Reise und Ferien“, 617 Zeichen, 16 Lücken: 15 Sätze à 27–53
  Zeichen – je Karte ein Satz statt des Absatzes.

Das Risiko trifft den Bestand heute nicht. Kein Umbau an `clozeSentence` (der träfe auch die Ergebnislisten, ohne Fall im Bestand).

## Abnahme B-1564

| AK | Beleg |
| --- | --- |
| 1 Satz, „?“, gelöste Lücken gefüllt | `LueckentextSatz.test.tsx` „zeigt den Satz …“, „füllt schon gelöste Lücken …“; E2E je Karte (12×) |
| 2 Knopf auf/zu, `fitAsked`, nächste Karte zu, de/en | „blendet … ein und wieder aus“ (prüft `.cloze-fit .asked`), „beginnt die nächste Karte …“, „bleibt aufgeklappt, wenn … leichter“, „beschriftet … Arcade“; E2E: aufgeklappt `toBeInViewport`, Karte 2 zugeklappt |
| 3 Lücke fehlt / keine Satzgrenze / Ein-Satz → ganzer Text ohne Knopf | drei Fälle in `LueckentextSatz.test.tsx`, `hasClozeExcerpt`-Fälle in `cloze.test.ts` |
| 4 Vater-Testmodus und Ergebnisliste unverändert | „Vater-Testmodus: der ganze Text, kein Knopf“, „Ergebnisliste: der Satz ihrer Lücke, kein Knopf“; `ExercisePreviewModal.tsx`/`ErgebnisZeile.tsx` nicht im Diff |
| 5 Ansage = Ausschnitt | `ClozePrompt.test.tsx` „sagt nur den Satz … an“; E2E: Ansage nennt nur den eigenen Satzanfang |
| 6 Vitest je Fall, E2E ≥ 10 Lücken am Handy | `e2e/lueckentext-satz.spec.ts`, 12 Lücken, 375 × 812 |

Vitest **2085 von 2085** (179 Dateien), `tsc -b` und `npm run build` grün; ein Frontend-Lint-Skript gibt es nicht (CI lintet nur
Markdown). E2E **4 von 4** (`ok 1`–`ok 4` gelesen), nach den Review-Fixes erneut **4 von 4**. Rollengang: unbeaufsichtigter
Lauf, darum die eigene E2E-Spec als dokumentierter Ersatz (Freigabe 6), dazu zwei Bildschirmfotos gelesen (Satz-Ansicht mit
Knopf; aufgeklappter Absatz im 40-vh-Kasten). Commit `8c8fdefc`. **B-1564 abgenommen.**

Beobachtung am Foto, kein Fund: unter dem Satz stand die deutsche Sonderzeichen-Leiste. Ursache war meine Spec (Reihe mit
`sourceLanguage: "de"`); die Leiste folgt `TextbookSeries.SourceLanguage` (`PositionPlayService.cs:937`), im echten Bestand ist
Friedrichs Reihe 6 `fr`. Spec auf `fr`/`de` korrigiert und erneut gefahren: **ok 1** (nach Fund 5, s. Review).

## Retrospektive Sprint 260

**Nachschau:** keine eigene Vorgänger-Spur; nachgesehen die zuletzt abgenommenen Stories im Revier dieser Spur ohne
`nachgeschaut` – B-1510 (`f3879f28`, gefüllte Lücke setzt Formel) und B-1567 (Frontend-Teil von `e6526b9a` + `5e6c952d`,
„noch N Karten“), `frontend-reviewer` lesend. Beide **sauber** mit benannten Prüfpunkten (je AK Datei:Zeile, Zeile im
`## Verlauf` der Story); beide tragen `nachgeschaut: "2026-12-13"`. Kein neuer Defekt. Index: **Nachgeschaut 681 von 792 abgenommenen** (vorher 679 von 791).

**Was lief gut:** Die Risikoprüfung lief mit dem echten `clozeSentence` über den ganzen Bestand statt über Pos. 264 allein –
aus „könnte bei Abkürzungen schneiden“ wurde eine Zahl (0 von 345), und der Umbau, den der Reviewer vorschlug, blieb aus.

**Was lief schlecht:**

- Der Brief hielt „Kartenwechsel ⇒ neues Objekt“ fest und schloss daraus den Objekt-Schlüssel; die Umkehrung „neues Objekt ⇒
  Kartenwechsel“ prüfte er nicht. `SohnPractice` ersetzt dieselbe Karte bei „leichter“ und neuem Bild – Fund 2.
- Zwei E2E-Läufe verloren (je ~3 min): die Startfrist der API (`playwright.config.ts`, 120 s) reicht unter der Last von fünf
  Spuren nicht – die frische Wegwerf-DB braucht für die Migrationskette allein ~80 s. Umgangen mit einer temporären, nicht
  committeten Konfiguration (Frist 400 s), danach gelöscht.

**Vorschläge (nicht gelandet, Freigabe nötig – Freigabe 3):**

- (f1) `playwright.config.ts` liest die Startfrist aus `PUGLING_E2E_START_TIMEOUT` (Vorgabe 120 s), wie die Ports (B-485) –
  statt einer Wegwerf-Konfiguration je Spur.
- (f2) Für Zustand „je Karte“ verlangt der Entwickler-Brief den Grep nach **jedem** Schreiber des Kartenobjekts
  (`setCards(`, `setItem(`, `setView(`), nicht nur nach den Stellen, an denen die Karte wechselt.

Ungedeckt bleibt: `clozeSentence` kennt keine Abkürzungen und keine Formeln; heute ohne Fall im Bestand, die Grenze steht am
Code.

## Abschlussbericht Spur f

- **Abgenommen:** B-1564 (alle 6 AK belegt, Tabelle oben). Angehalten: nichts.
- **Branch:** `claude/nachtlauf-2026-12-13-f-2d86d8` (Basis `main` `d9839bae` per Fast-Forward), nicht gepusht, nicht gemergt.
  Code-Commit `8c8fdefc`; Doku-Commit folgt diesem Protokoll.
- **Echte Zahlen:** Vitest 2085/2085; E2E 4/4 (zweimal); rote Probe 10 rot / 36; Mutanten 7/7 rot + Behebungen 3/3 rot (1
  äquivalent, Code gestrichen); Review-Zähler 5 von 5 (vier Review-Funde + eine zu knappe Testfrist der eigenen Spec);
  Bestand 43 Texte / 345 Lücken / 0 Abkürzungen. Letzter E2E-Lauf der neuen Spec mit Reihe `fr`: ok 1, exit=1 nur durch den
  Worker-Stopp nach dem Test (B-605-Frist unter Last).
- **Keine Migration, kein Vertragsbruch, kein `.cs` geändert** – darum keine .NET-Suite (Auftrag).
- **Neue Stories:** keine (B-1830–B-1839 unbenutzt).
- **Fragen an den Vater:**
  1. Entscheidung 4 (Knopf je Karte, nicht klebend) bleibt – soll Friedrich im echten Gebrauch beobachtet werden, ob er den
     Knopf oft braucht? Dann würde „Text bleibt offen“ eine eigene Story.
  2. Retro-Vorschläge (f1) und (f2) landen?
- **Für den Merge:** `frontend/src/sohn/Lektion.tsx`, `ClozePrompt.tsx`, `de.ts`/`en.ts` (nur zwei neue Schlüssel unter `play`).
  Spur b nutzt `TaskAnnouncer` aus `SohnProbe`/`SohnMischrunde` – Signatur unverändert, sagt dort jetzt ebenfalls nur den Satz an
  (Entscheidung 3).

## Entscheidungen zu den Vater-Fragen (2026-12-13, nach Empfehlung)

Der Vater hat die beiden Fragen zurückgegeben: „nach deinen eigenen Empfehlungen“.

1. **Entscheidung 4 bleibt, keine Beobachtung eingebaut.** Der Knopf gilt je Karte. Eine Zählung der Klicks wäre neuer Code
   mit Speicher für eine Frage, die der Alltag schneller beantwortet. „Text bleibt offen“ wird erst eine Story, wenn der Vater
   oder Friedrich meldet, dass er den Knopf oft drückt. Bis dahin ist keine Story angelegt.
2. **(f1) und (f2) landen.** Beide sind klein, keines ist ein neues Tor. Sie wiederholen nur ein vorhandenes Muster (Ports aus
   der Umgebung, B-485) bzw. erweitern eine vorhandene Brief-Regel (Schreiber eines Feldes):
   - (f1) `frontend/playwright.config.ts` liest die Startfrist der API aus `PUGLING_E2E_START_TIMEOUT` (Millisekunden,
     Vorgabe 120 000).
   - (f2) Der Abschnitt „Brief and build“ im Skill `pm-loop` verlangt bei Zustand je Karte den Grep nach jedem Schreiber des
     Kartenobjekts.
