# PM-Sitzung: Nachtlauf c – Fehlerzustände im Vater-Web

**Datum:** 2026-12-12 (Abend, Lauf „2026-12-13 c“)  ·  **Moderation:** PM (Claude, unbeaufsichtigt)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** B-1744 und B-1745 (Frontend-Defekte aus dem Review zu B-369) samt gleichartiger Funde abnehmen oder begründet anhalten.

Freigaben 1–13 aus `docs/nachtlauf.md` gelten wörtlich. Spur c von vier parallelen Spuren (a–d); Revier: Vater-Web-Seiten und
ihre Lade-/Listen-Primitive. Branch `claude/nachtlauf-2026-12-13-c-392b40`.

## Runde 0 — Aufsetzen

- Der Worktree stand beim Start auf `1c6f01fe`, 49 Commits hinter `main` `515597ff` (dort erst liegen B-1744/B-1745 und die
  Protokolle vom 2026-12-12). Per `git merge --ff-only main` vorgespult; Hinweis für die Nachbarspuren im geteilten Notizordner.
- Kein Befund unter `docs/anmerkungen/` zu diesem Thema; keine Story mit `wartet_auf` in diesem Revier.

## Refinement (nicht Teil der Sprint-Größe)

- **B-1744** ausformuliert gegen den Code: statt 4 genannter Stellen **17** in drei Unterformen (F1 Ternär mit Inhalt daneben 11,
  F2 nur Platzhalter daneben 5, F3 handgebauter Kasten 1). Autonom gegrillt (Defekt), geschätzt **M**.
- **B-1745** ausformuliert: 9 frühe Rückgaben bestätigt, keine weitere. Gegrillt, geschätzt **S**.
- Beim Suchen gefunden, **nicht** gezogen (andere Form): **B-1800** stumme Lesefehler (41 `useAsync` ohne Fehleranzeige, idee) und
  **B-1801** (`art: Frage`, an den Vater): soll ein gescheitertes Nachladen Formulare stehen lassen? Nicht gegrillt (Freigabe 1).

## Sprint 230 — Ziel & Umfang

**Sprint-Ziel:** Der Vater sieht bei jeder gescheiterten Ladung im Vater-Web genau einen Kasten mit „Erneut laden“ – nie
„Lade…“ oder eine leere Liste daneben, und der Kasten bleibt stehen, solange die Wiederholung läuft, auch wenn die Seite vorher
schon geladen war.

**Umfang:** B-1744, B-1745.

**Entwickler-Brief:**

- **Senke:** `components/LadenOderAusfall.tsx`. B-1745 fügt dort `useInhaltBereit(abfrage, schluessel)` hinzu
  (`inhaltBereit` + `useGemerkterFehler`); `inhaltBereit` und `LadenOderAusfall` bleiben unverändert – **rückwärtskompatibel**,
  keine Sohn-Seite importiert die Datei (`grep` über `src/sohn`: 0 Treffer).
- **Nachbarn:** jeder Aufrufer von `inhaltBereit` (`grep`: 9 frühe Rückgaben + 23 Inline-Stellen + 2 Ternär-`? null`); nur die
  frühen Rückgaben wechseln auf den Hook. Jede Stelle mit `fehler={x.error}` und Platzhalter in den folgenden Zeilen (17, Liste in
  B-1744). `useGemerkterFehler` bleibt unverändert.
- **Wächter:** `src/lesefehler.test.ts` lernt zwei Muster (Kasten vor Platzhalter; frühe Rückgabe über die Funktion), je mit
  Selbsttest. Vorhergesagt rot gegen den Bestand: Muster 1 meldet die 16 Stellen aus F1/F2, Muster 2 die 9 frühen Rückgaben.
- **Vorhergesagte Bestandstests (Freigabe 13):** keine – keine Komponente der Liste hat einen Test, der „Lade…“ neben einem Kasten
  oder Inhalt neben einem Fehler erwartet (`grep "Lade" src/vater/*.test.tsx` gelesen).
- **Revier-Grenzen:** `SohnProbe`, `SohnMischrunde`, `Celebration`, `KlassenarbeitKarte`, `game/`, Backend nicht angefasst.
- Keine Migration, kein `.cs`. **Testweg:** Vitest, `tsc -b`, `npm run build`, Mutanten, E2E gegen Kopie-Server auf eigenen Ports
  (tatsächlich: Playwright-eigener Server auf 5213 API / 5313 Vite, Temp-DB; kein Kopie-Server nötig, weil die Wege per
  `page.route` scheitern).

## Iteration 1 — umgesetzt

- **Wächter zuerst, rot gegen den Bestand:** `lesefehler.test.ts` mit den zwei neuen Mustern meldete **25** Funde (erwartet 25:
  16 Kasten-vor-Platzhalter + 9 frühe Rückgaben) – genau die vorhergesagte Liste.
- **Senke:** `components/LadenOderAusfall.tsx` + `useInhaltBereit`; `inhaltBereit`/`LadenOderAusfall` unverändert
  (rückwärtskompatibel, keine Sohn-Seite importiert die Datei).
- **Stellen:** 9 frühe Rückgaben auf den Hook; 11 F1-Stellen auf Senke + `inhaltBereit`, 5 F2-Stellen nur Senke, F3
  (`PlanPositions` Positionssuche) per `!sucheGescheitert`. Danach Wächter grün.
- **Tests:** 5 neue Fälle in `LadenOderAusfall.test.tsx` (Hook), 9 neue Selbsttest-Fälle im Wächter; zwei neue E2E-Specs
  `b1744-kasten-ohne-platzhalter.spec.ts` (Lückentexte) und `b1745-nachladen-scheitert.spec.ts` (Kind-Hub, Nachladen nach dem
  Speichern scheitert) – erster Lauf 3/3 passed (mit `erste-ladung-scheitert`), gezählt an den Titeln.
- **Werkzeug-Fund:** ein Python-Heredoc hat Umlaute doppelt kodiert (`frM-CM-<he`) – bekannte Falle aus den Lehren; Datei aus git
  zurückgeholt und mit dem Edit-Werkzeug neu geschrieben. Ohne Zählung (kein Fund im Increment, eigener Arbeitsfehler vor dem
  ersten Lauf).

### Review (`frontend-reviewer`) und Zähler Sprint 230

| Fund | Stufe | Behebung | Zähler |
|---|---|---|---|
| F3: während „Erneut suchen“ stand „Keine Treffer“ neben dem Kasten (`!exercises.error` statt `!sucheGescheitert`) | 🟡 | `PlanPositions.tsx:957`; Bestands-Spec `wiederholknopf-bleibt` misst es im Ladefenster | 1 |
| `VaterKatalog.tsx` übersehen: zweizeiliger Platzhalter, Wächter blind | 🟡 | Senke + `data !== null` (Entscheidung 6), Wächter-Muster erlaubt den Umbruch, Selbsttest-Fall | 2 |
| Entscheidung 1 nennt zu wenige Zustandsverluste (`VaterLehrwerke`, `VaterMedia`) | 🟢 | Doku in B-1744 und B-1801 | ohne Zählung |
| Wächter-Lücken (`if (a && !inhaltBereit(x))`, Ternär mit Senke) | 🟢 | zurückgestellt: heute keine Stelle; benannt in B-1745 | ohne Zählung |
| versprochene Komponententests an F1/F2-Stellen fehlen | 🟢 | Testweg korrigiert: E2E + Wächter tragen die Klasse | ohne Zählung |

**Zähler Sprint 230: 2** (Grenze 5).

Rote Probe zum 🟡 2: Wächter gegen den alten `VaterKatalog.tsx` (aus `HEAD`) → **1** Fund (erwartet 1), zurückgespielt 31/31 grün.

### Verifikation nach dem letzten Edit (2026-12-13, 02:30–02:45)

- **Vitest gesamt:** 178 Dateien, **2080/2080** grün. `tsc -b` exit 0, `npm run build` exit 0.
- **Vitest-Mutanten** (`mutant-probe.py`, nach dem letzten Edit):

| Mutante | Stelle | erwartet | gemessen |
|---|---|---|---|
| U1 | `src/components/LadenOderAusfall.tsx:29` | red | red |
| U2 | `src/components/LadenOderAusfall.tsx:28` | red | red |
| W1 | `src/vater/VaterLernstand.tsx:295` | red | red |
| W2 | `src/lesefehler.test.ts:63` | red | red |
| W3 | `src/lesefehler.test.ts:64` | red | red |

  Grundlinie nach dem Zurückspielen: green.

- **E2E-Mutanten** (Specs `b1744-…`, `b1745-…`, `wiederholknopf-bleibt`, Ports 5213/5313, Grundlinie 4 passed):

| Mutante | Stelle | erwartet | gemessen |
|---|---|---|---|
| E1 | `src/vater/ClozeTexts.tsx:91` | red | ungemessen (kompiliert nicht: einziger `inhaltBereit`-Aufruf gestrichen) |
| E1b | `src/vater/ClozeTexts.tsx:91` (Inhalt auch bei Fehler) | red | red |
| E2 | `src/vater/ClozeTexts.tsx:91` (Platzhalter zurück) | red | red |
| E3 | `src/vater/VaterKind.tsx:71` | red | red |
| E4 | `src/vater/PlanPositions.tsx:879` | red | red |
| E5 | `src/vater/PlanPositions.tsx:957` | red | red |

  Grundlinie nach dem Zurückspielen: green.

- **Breite E2E-Auswahl** der berührten Seiten (29 Specs, u. a. `erste-ladung-scheitert`, `lesefehler-erneut-laden`,
  `ausfall-wird-genannt`, `katalog-arten`, `bilder`, `lehrwerk-bearbeiten`, `interessen`, `notenstufe`, `tagesplan-eingriff`,
  `verlag-*`): **41 passed, 1 skipped** (`tagesplan-schatten` überspringt sich vor 6 Uhr deutscher Zeit), gezählt an der
  Zusammenfassung ohne Webserver-Zeilen.
- **Werkzeug-Fund ohne Zählung:** die E2E-Grundlinie scheiterte zuerst mehrfach am `webServer`-Timeout bzw. „port already used“ –
  zuletzt nachweislich wegen **eines verwaisten API-Prozesses aus meinem eigenen früheren Lauf** auf 5213 (PID per Kommandozeile
  dem Worktree zugeordnet und beendet), dazu eine noch laufende Wiederholschleife. Ob auch die früheren 120-s-Timeouts daher
  rührten oder von der Last der Nachbarspuren, ist nicht belegt. Nach dem Beenden lief die Grundlinie in 1,3 min.

## Runde 1 — Rollengang / Abnahme

Server: Playwright-eigener API-Server (Temp-DB) und Vite, beide von den Läufen nach dem letzten Edit gestartet; kein Kopie-Server
nötig (die Fehlerwege entstehen per `page.route`), `:5200` und die echte `pugling.db` unberührt.

- **Vater — abgenommen.** Lückentexte: gescheiterte erste Ladung zeigt nur den Kasten, „Erneut laden“ hält ihn mit „Lädt…“ und
  Fokus, ohne „Lade…“ und ohne Tabelle daneben, danach die Tabelle. Kind-Hub: scheitert nach dem Speichern das Nachladen, bleibt
  der Kasten über die Wiederholung stehen, danach steht der gespeicherte Name. Planbau-Positionssuche: weder „Lade…“ noch „Keine
  Treffer“ neben dem Kasten. Hingenommen und als Frage abgelegt: ein gescheitertes Nachladen nimmt Formulare/Zeilen hinter den
  Kasten (B-1801).
- **Creator — Regressionszeuge:** Katalog-, Lehrwerks-, Lückentext- und Bilder-Specs grün; nichts darüber hinaus behauptet.
- **Sohn — Regressionszeuge:** kein Sohn-Pfad im Diff (`git diff --name-only` nur `src/vater/`, `src/components/LadenOderAusfall*`,
  `src/lesefehler.test.ts`, E2E, Doku); Vitest gesamt grün.

**Zähler Sprint 230: 2** (Grenze 5) – der Lauf darf weiter, im Revier steht aber keine weitere Story auf `geschaetzt`.

## Retrospektive

**Nachschau:** Vorsprint dieses Reviers war B-369 (Nachtlauf b, 2026-12-12). Nachgesehen: seine Senke trägt, die übrigen Formen
hatte sein eigenes Review schon als B-1744/B-1745 abgelegt – nichts **entgangen**; `VaterKatalog` (zweizeilig) gehörte zur Form
aus B-1744 und ist dort nachgetragen. `nachgeschaut: 2026-12-13` an B-369 gesetzt. Index: **Nachgeschaut 680 von 793**.

- **Was die eigenen Tore durchließen:** der erste Zählgang (grep je Zeile) übersah `VaterKatalog`, weil Platzhalter und Klasse auf
  zwei Zeilen standen; gefunden hat es der Reviewer, nicht der Wächter. Der Wächter erlaubt den Umbruch jetzt.
- **Von außen kam nichts** (keine Anmerkung, kein Nutzerfund).
- **Mechanismus – nur vorgeschlagen (Freigabe: Retro-Mechanismen nie landen):**
  1. *(empfohlen)* `mutant-probe.py` zeigt bei einer nicht grünen Grundlinie die letzten Zeilen der Testausgabe (heute nur „Grundlinie
     ist nicht grün“) – hier hätte es sofort „port already used“ gezeigt statt eines vermuteten Last-Problems.
  2. Ein E2E-Vorlauf, der vor dem Start prüft, ob `PUGLING_E2E_API_PORT` belegt ist, und den Prozess samt Kommandozeile nennt.
  3. Die Wächter-Lücken aus Review 🟢 4 (`if (a && !inhaltBereit(x))`, Ternär mit Senke) schließen, sobald eine Stelle auftaucht.
- **Bewusst ungedeckt:** F3 (handgebauter Kasten in `PlanPositions`) sieht kein Wächter – die Form gibt es einmal, die E2E hält sie.

## Abschlussbericht

- **Abgenommen:** B-1744 (17 + 1 Stellen, Wächter-Muster), B-1745 (Hook `useInhaltBereit`, 9 Stellen, Wächter-Muster).
- **Angehalten / neu:** B-1800 (`idee`, Defekt: 41 stumme Lesefehler, zur Sichtung) · B-1801 (`art: Frage`, wartet auf den Vater).
- **Geteiltes Primitiv:** `components/LadenOderAusfall.tsx` um `useInhaltBereit` **erweitert**; `inhaltBereit` und
  `LadenOderAusfall` unverändert (rückwärtskompatibel). Revier-Grenzen eingehalten, keine Migration, kein `.cs`.
- **Branch:** `claude/nachtlauf-2026-12-13-c-392b40`, ungepusht, nicht nach `main` gemergt. Commits: je Story (siehe `git log`).
- **Testzahlen:** Vitest 2080/2080; E2E 41 passed / 1 skipped; Mutanten 5/5 Vitest und 6/6 E2E rot (E1 ungemessen, ersetzt durch
  E1b).
- **Offene Fragen an den Vater:** B-1801 – soll ein gescheitertes Nachladen den Kasten **über** die stehende Fläche setzen
  (Formulare behalten ihren Zustand), statt sie zu ersetzen? B-1800 zur Sichtung, welche stummen Stellen zuerst.
