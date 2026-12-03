---
tags: [typ/protokoll, bereich/pm]
---

# PM-Sitzung: Nachtlauf j – Formeln im Vater-Web (B-1461)

**Datum:** 2026-12-04 (Lauf gestartet am Abend des 2026-12-03) · **Moderation:** PM (autonomer Nachtlauf, Spur j)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Der Vater sieht beim Anlegen und in der Vorschau dieselbe gesetzte Formel, die das Kind auf der Karte sieht.

Auftrag: Orchestrierungs-Sitzung, Spur j von vier parallelen Läufen (i, j, k, l). Freigaben 1–13 aus
[nachtlauf.md](nachtlauf.md) gelten. Branch `claude/nachtlauf-2026-12-04-j-53d633`, Basis `f3c4c208`. Neue Story-Ids
nur B-1510 bis B-1519. Nicht angefasst: WebUntis (i), Hinweise/`SohnPractice` (k), Aufbau-Weg/B-1470 (l).

**Werkzeug:** `frontend/node_modules` ist eine Junction auf den Haupt-Checkout. Dort fehlt `katex`. Darum liegen
`katex` 0.19.1 und `commander` 15.1.0 im `node_modules` des **Worktree-Roots**. Sie wurden in einem Scratch-Ordner per
`npm install katex@0.19.1` geholt und hinüberkopiert. Node löst `katex` aus `frontend/src` über den Eltern-Ordner auf.
Die Junction und der Haupt-Checkout bleiben unberührt.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Vater tippt im Editor „Löse $x^2 - 6x + 8 = 0$“ und sieht darunter die gesetzte Formel. Im
Testmodus („Ausprobieren“) stehen Aufgabe, Auswahl, Hinweis und Auflösung gesetzt da, wie beim Kind.

**Umfang:** B-1461 (`geschaetzt`, M, `wo: frontend`, keine Migration). Wenn Platz ist, folgen B-1496 und B-1495
(beide `Aufräumen`, `idee` → autonom grillbar nach Freigabe 1, Thema KaTeX).

**Ist-Stand am Code geprüft (Basis f3c4c208):**

- `MathText` (`src/components/MathText.tsx`) und `hasMath`/`mathParts` (`src/lib/mathText.ts`) stehen. `Passage`,
  `ClozePrompt`, `CueBox` und `RevealAlternatives` setzen schon Formeln. Sie tun das also auch im `ExercisePreviewModal`.
- Roh im `ExercisePreviewModal` stehen: der Aufgabentext der Ansicht (`it.prompt`, Z. 159), ihr Hinweis (Z. 160), die
  Listen-Anweisung (Z. 198), der Aufgabentext je Karte (Z. 233), der Hinweis je Karte (Z. 234), die Auswahlknöpfe
  (Z. 250), die Auflösung (Z. 295) sowie im Ergebnis die Anweisung (Z. 341), die Aufgabe (Z. 351), die gegebene
  Antwort und die erwartete Lösung (Z. 353).
- Der Editor (`exerciseConfig.tsx`) hat keine Vorschauzeile. Texte mit Inhalt laufen über `RowField` (alle
  Zeilenfelder), `RowRepeatedField`/`RepeatedTextFields` (Auswahl, Auch richtig, Ablenker) und fünf eigene Felder:
  Lückentext, Anweisung, Lesetext, Schreibauftrag und Wortpool. Transkript und Audio-URL sieht das Kind nicht. Sie
  bekommen keine Vorschau.

**Entwickler-Brief:**

1. Neuer Baustein `FormelVorschau({ text })` in `src/components/`. Er rendert nichts, solange `hasMath(text)` falsch
   ist. Sonst rendert er eine Zeile „So sieht es das Kind:“ mit `<MathText>`. Ein Baustein, damit die Bedingung
   „nur bei gepaartem `$…$`“ an genau einer Stelle steht.
2. Den Baustein unter `RowField`, unter jedes Feld von `RepeatedTextFields` (Schalter `vorschau`, im Vater-Editor an)
   und unter die fünf eigenen Felder setzen.
3. `ExercisePreviewModal`: alle oben genannten Stellen auf `MathText` umstellen.
4. Tests: `FormelVorschau.test.tsx` (mit/ohne/unpaarig/Preis) und je Fläche im Modal ein Fall in
   `ExercisePreviewModal.test.tsx`; ein Fall je Editor-Feldart in einem neuen `FormelEditor.test.tsx`.
5. E2E `formel.spec.ts` um einen zweiten Test ergänzen (AK 3): Der Vater legt über den Editor einen Lückentext an,
   sieht die Vorschauzeile und `.katex` im Testmodus. Der Sohn sieht die Formel auf der Karte.

**Vorhergesagte Bestandstest-Änderungen (Freigabe 13):** keine. `MathText` gibt Text ohne `$` als nackten Textknoten
zurück, die bestehenden Zusicherungen auf Text bleiben gleich.

**Nachtrag Umfang:** B-1495 und B-1496 gehen in diesen Sprint. Beide sind `Aufräumen` und wurden autonom ausformuliert,
gegrillt und geschätzt (Freigabe 1, je eine Entscheidung, Verlauf in der Story). Thema ist dasselbe: Formeln/KaTeX. Mit
B-1461 sind es drei Stories.

## Verlauf

- **Bau B-1461.** Neuer Baustein `src/components/FormelVorschau.tsx`. Er sitzt unter dem Lückentext, der Anweisung,
  dem Lesetext und dem Schreibauftrag sowie unter jedem Feld von `RepeatedTextFields` (Auswahl, Auch richtig, Wortpool,
  Ablenker). Bei `RowField` steht er neben dem Feld (siehe Befund 1). Im `ExercisePreviewModal` setzen jetzt alle
  zehn Stellen aus dem Ist-Stand über `MathText`.
- **Bau B-1495.** `WortZeile.tsx`: Vorgabe und Lösung über `MathText`, der Knopfname über `spokenMath`.
- **Bau B-1496.** `NODE_VERSION` von 20 auf 22 in `ci.yml`, `e2e.yml` und `deploy-azure.yml`. `docs/deployment-azure.md`
  zieht nach.
- **Befund 1 (Selbstfund im Rollengang, 🟡, gezählt: Zähler 1).** Die Editor-Zeile richtet ihre Felder unten aus
  (`alignItems: flex-end`). Eine Vorschauzeile **im** `RowField` hob darum dessen Eingabefeld über die Felder daneben
  (Screenshot im Rollengang: „Aufgabe“ stand höher als „Lösung“). Ein erster Fix richtete die Zeile oben aus und
  vereinheitlichte die Beschriftungshöhen (gemessen: 12 px, mit ⓘ 16 px). Bei 800 px Breite bricht aber
  „Deutsche Vorgabe (optional)“ um, und das Eingabefeld lag dann 8 px tiefer (gemessen per `getBoundingClientRect`:
  271 statt 263). Darum wurde dieser Fix verworfen. Endgültig steht die Vorschau eines Zeilenfelds als Geschwister
  neben dem Feld. Sie bricht per `.zeilen-vorschau { flex-basis: 100%; order: 1 }` als volle Zeile ans Ende der
  Editor-Zeile um und nennt ihr Feld („Aufgabe – so sieht es das Kind: …“). Die Zeile behält `flex-end`. Neuer Fall
  „steht neben dem Feld, nicht darin, und nennt es“ in `FormelEditor.test.tsx`.
- **Tests (gemessen).** Vitest 165 Dateien / **1827 grün** (`exit=0`; vorher 1824 auf derselben Basis mit B-1461,
  ohne B-1495 und Befund 1), `tsc -b` `exit=0`, `vite build` `exit=0`. E2E `formel.spec.ts` auf eigenen Ports
  5231/5191: **2 passed** (Zeile „2 passed (1.6m)“ gelesen). Gemessen wurde vor Befund 1; erneut nach den Review-Fixes.
- **Mutanten-Probe** (`.claude/scripts/mutant-probe.py`, Mutantendateien im Scratch-Ordner `nachtlauf-2026-12-04-j/`),
  Testbefehl Vitest auf `ExercisePreviewModal.test.tsx` + `FormelEditor.test.tsx` bzw. `Wissensgrad.test.tsx`:

  | Mutante | Stelle (nach dem Bau) | erwartet | gemessen |
  |---|---|---|---|
  | M1–M11 | `ExercisePreviewModal.tsx` 160, 161, 199, 234, 235, 251, 296, 342, 352, 354 (zwei) – je `MathText` → Rohtext | rot | rot (11/11, je am benannten Fall) |
  | E1–E4 | `exerciseConfig.tsx` 564, 585, 595, 619 – Vorschau unter Lückentext/Anweisung/Lesetext/Schreibauftrag entfernt | rot | rot (4/4) |
  | E5 | `exerciseConfig.tsx:862` – Vorschau im `RowField` entfernt | rot | rot |
  | E6 | `RepeatedTextFields.tsx:85` – Vorschau entfernt | rot | **ungemessen** (kompiliert nicht: Import verwaist) |
  | E6b | dieselbe Zeile, `text={v}` → `text={""}` | rot | rot |
  | E7 | `FormelVorschau.tsx:10` – Bedingung `hasMath` durch „enthält `$`“ geschwächt | rot | rot |
  | W1–W3 | `WortZeile.tsx` 31, 38, 34 – Vorgabe/Lösung roh, Knopfname mit Quelltext | rot | rot (3/3) |
  | E5b, E8 | `exerciseConfig.tsx:867` (nach Befund 1) – Vorschau leer bzw. ohne `feld` (wieder im Feld-Stil) | rot | rot (2/2) |

  Jede Probe meldete „Grundlinie nach dem Zurückspielen: green“. Die Originalzeilen stehen per `grep` wieder da.
- **Rollengang Vater/Creator** im Browser-Pane gegen den Kopie-Server (`kopie-server.sh … 5202`; dieser Lauf bringt keine
  Migration, der Start lief ohne Fehler). Vite lief auf :5192 mit `PUGLING_API_URL=http://127.0.0.1:5202`. Angemeldet als Papa
  (Adult 1, Test-PIN der Kopie), Creator-Perspektive, „Regelaufgaben“. „Löse $x^2 - 6x + 8 = 0$“ und ein Hinweis mit
  der pq-Formel zeigen je eine gesetzte, benannte Vorschauzeile. Die Lösung „2“ zeigt keine. Angelegt als
  „Rollengang j Formel“ (Mathe-Sammlung / Einmaleins, nur in der Kopie). Im Testmodus stehen Aufgabe und Hinweis
  gesetzt, ebenso das Ergebnis nach der Antwort „4“. **Werkzeug-Artefakt:** Die KaTeX-Schriften liefert der
  Dev-Server mit 403, weil `katex` im Worktree-Root liegt (außerhalb von `server.fs.allow`). Die Formel steht trotzdem
  gesetzt, nur in Ersatzschrift. `vite build` bündelt die Schriften (`dist/assets/KaTeX_*.woff2`). Im Haupt-Checkout
  nach `npm install` tritt das nicht auf.
  **Beobachtung außerhalb des Diffs:** „4“ statt „2“ wertet der Server als „falsch geschrieben“. Bei einer Zahl ist das
  eine seltsame Kategorie. Es ist Bestandsverhalten, gehört nicht zu diesem Sprint und ist hier nur notiert.
- **Rollengang Sohn:** E2E `formel.spec.ts` (Test 2: Der Sohn sieht die vom Vater im Editor angelegte Formel auf der
  Karte). „Meine Wörter“ (B-1495) ist nur per Komponententest belegt. Ein Formel-Wort im echten Sohn-Konto anzulegen,
  hätte die Kopie mit einem Pflicht-Plan verändert und sonst nichts zusätzlich geprüft.
- **Review (`frontend-reviewer`, Runde 1).** Keine 🔴, drei 🟡, vier 🟢. Alle 🟡 wurden behoben und zählen:
  1. E2E-Schritt 3 prüfte `.cloze-prompt .katex`. Das setzt `ClozePrompt` schon seit B-638, der Schritt konnte durch
     B-1461 also nie rot werden. Jetzt prüft er den Wortbank-Knopf (Abfrageform „Wortbank“, Wortpool mit
     `$\frac{1}{2}$`). **Rote Probe M6e2e** gegen die E2E: Knopf `{c}` statt `MathText` → erwartet rot, gemessen rot
     („der Vater sieht sie im Editor“ gefallen). Grundlinie davor und danach grün (2 passed).
  2. „So sieht es das Kind“ stand auch unter Feldern, die das Kind nie gesetzt sieht (Kriterium eines Aufsatzes,
     Birkenbihl-Satz und -Übersetzung). Neu: `RowField formel={false}` an diesen drei Feldern, dazu ein Testfall je
     Feld. **Rote Probe F2** (`formel={false}` am Kriterium entfernt): erwartet rot, gemessen rot.
  3. Die Vorschau war nicht mit ihrem Feld verbunden. Neu: `aria-describedby` am Eingabefeld (Zeilenfeld und
     `RepeatedTextFields`), nur solange die Vorschau steht (`vorschauFuer`). **Rote Proben F3a/F3b**: erwartet rot,
     gemessen rot.
  - 🟢 `ClozePrompt` zeigt eine gefüllte Lücke mit Formel roh (Bestand seit B-638, außerhalb des Diffs). Abgelegt als
    [B-1510](backlog/B-1510-gefuellte-luecke-zeigt-formel-roh.md), ohne Zählung.
  - 🟢 Andere Aufrufer von `RepeatedTextFields` geprüft: harmlos. Der E2E-Schritt 2 ist schwach, aber der
    Komponententest deckt ihn ab. Der Hinweis zu `.sub` ist nur eine Feststellung. Keine Änderung, ohne Zählung.
- **Re-Review** über 70ec84ad: keine neuen 🔴/🟡. Ein 🟢 bleibt liegen, ohne Zählung: `aria-describedby` an den vier
  Einzelfeldern, deren Vorschau ohnehin direkt im DOM folgt.
- **Zähler Sprint 1: 4** (Befund 1 aus dem Rollengang + drei 🟡 aus dem Review). Grenze 5 nicht überschritten.
- **Tests nach den Fixes (gemessen).** Vitest 165 Dateien / **1831 grün** (`exit=0`), `tsc -b` und `vite build`
  `exit=0`. E2E `formel.spec.ts` auf 5231/5191: **2 passed (1.2m)**. Kein `.cs` geändert, darum lief `dotnet test`
  nicht.
- **Commits:** c969210b (B-1496), 5a8718a8 (B-1495), 70ec84ad (B-1461 mit Review-Fixes, B-1510 abgelegt). Danach
  folgt der Protokoll-Commit.
- **Abnahme:** B-1461, B-1495, B-1496 → `abgenommen`.

## Retrospektive

**Nachschau (Pflichthandlung).** Geprüft wurde, was die Abnahme von B-638 (Lauf f, Vorgänger dieses Sprints)
durchgelassen hat. Drei Prüfpunkte:

1. Die Behauptung aus B-1495 („`WortZeile.tsx` ~27–30 roh“) wurde gegen f3c4c208 nachgelesen. Sie stimmt (Z. 27 und
   Z. 30), dazu kommt die Lösung in Z. 34. Durchgelassen von B-638.
2. `ClozePrompt.tsx:66–71`: Die gefüllte Lücke ist roh (B-1510). Ebenfalls von B-638 durchgelassen, gefunden erst im
   Review dieses Sprints.
3. B-1496: commander 15 unter katex mit `engines >=22.12` im Lockfile nachgelesen. Durchgelassen von B-638 (die
   Abhängigkeit kam dort hinzu).

Damit hat B-638 drei Defekte bzw. Lücken an Nachbarflächen durchgelassen. Alle drei sind Stellen, an denen ein Text,
der eine Formel tragen kann, außerhalb der in B-638 gezählten Stellen ausgegeben wird.

**Was gut lief:** Je Stelle eine eigene Formel (`a_1`, `h_1`, …) und die Zusicherung über die MathML-Annotationen.
So fiel jede der elf Modal-Mutanten genau am benannten Fall. Der Rollengang im echten Browser fand den Layout-Befund,
den kein Komponententest sehen kann.

**Was hakte:**

- E2E-Schritt 3 prüfte zuerst eine Stelle, die schon vor dem Sprint galt. Erst die Mutante gegen die E2E hätte das
  gezeigt, und sie lief erst nach dem Review.
- Eine Mutante, die eine ganze JSX-Zeile löscht, verwaist einen Import und misst darum nichts (E6).
- Der erste Layout-Fix (oben ausrichten) war bei 1280 px gut und bei 800 px falsch. Erst die Messung bei schmalem
  Fenster zeigte das.

**Vorschläge (nur vorgeschlagen, nichts gelandet):**

- **(J1)** Je AK-Schritt einer neuen E2E eine Mutante gegen die E2E, und zwar **vor** dem Review. Der Brief nennt sie
  wie eine Bestandstest-Zeile. Das hätte den 🟡 aus Runde 1 vor dem Review gefangen.
- **(J2)** In `mutant-probe.py` oder im pm-loop-Text eine Regel: „Eine Mutante leert den Wert (`text={""}`), statt die
  Zeile zu löschen.“ Wer löscht, verwaist unter `noUnusedLocals` Importe und bekommt `ungemessen`.
- **(J3)** Werkzeug für Worktrees: Liegt `katex` im Worktree-Root, liefert der Dev-Server die Schriften mit 403
  (`server.fs.allow`). Vorschlag: Die Lauf-Einrichtung installiert fehlende Pakete stattdessen in einen eigenen
  `frontend/node_modules`-Ordner (keine Junction), oder `vite.config.ts` nimmt den Repo-Root in `fs.allow` auf.

## Abschlussbericht

- **Abgenommen:** B-1461 (Formeln in Vater-Vorschau und Editor), B-1495 („Meine Wörter“ mit Formel), B-1496
  (CI auf Node 22). **Angehalten:** keine. **Neu abgelegt:** B-1510 (`idee`, Defekt, P3).
- **Branch:** `claude/nachtlauf-2026-12-04-j-53d633`, Basis f3c4c208, ungepusht, nicht gemergt. Letzter Code-Commit
  70ec84ad. Danach folgt der Protokoll-Commit mit diesem Log und dem Index.
- **Tests (gemessen):** Vitest 1831 grün (165 Dateien), `tsc -b` und `vite build` `exit=0`, E2E `formel.spec.ts`
  2 passed auf eigenen Ports. `dotnet test` lief nicht, weil kein `.cs` geändert wurde.
- **Migrationen:** keine.
- **Abhängigkeiten:** keine neuen. `katex` lag für diesen Lauf nur im ungetrackten `node_modules` des Worktree-Roots
  (siehe oben). Der Haupt-Checkout braucht weiter `npm install` in `frontend/` (seit Lauf f bekannt).
- **Berührte Fremdspuren:** keine. Geändert wurden `vater/exerciseConfig.tsx`, `vater/ExercisePreviewModal.tsx`,
  `components/RepeatedTextFields.tsx`, `sohn/WortZeile.tsx`, `index.css`, `e2e/formel.spec.ts` und die drei
  Workflows.
- **Merge-Hinweise:** `.github/workflows/*.yml` heben `NODE_VERSION` auf 22. Ändert eine andere Spur dort etwas, ist
  das ein Konflikt. `index.css` bekommt zwei Zeilen nach `.sub`.
- **Offene Fragen an den Vater:** keine Entscheidung offen. Zur Kenntnis:
  1. Ob CI unter Node 22 grün läuft, zeigt erst der Push.
  2. Retro-Vorschläge J1–J3.
  3. Nebenbefund außerhalb des Diffs: Der Server wertet bei einer Zahlenaufgabe „4“ statt „2“ als „falsch
     geschrieben“. Ist das eine eigene Story wert?
