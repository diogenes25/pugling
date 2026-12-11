---
tags: [typ/story, status/abgenommen, bereich/katalog, rolle/creator, lerntechnik/birkenbihl]
aliases: []
status: abgenommen
prio: P3
art: Aufräumen
groesse: S
wo: beides
migration: nein
vertragsbruch: nein
quelle: "frontend-reviewer und pugling-reviewer zu B-650, Nachtlauf c 2026-12-01 (🟢, ohne Zählung zurückgestellt)"
grund: ""
ersetzt_durch: []
nachgeschaut: "2026-12-11"
wartet_auf: ""
---

# B-1420 · Satzkarte: Feinschliff am Editor der Wort-für-Wort-Zeile

Vier 🟢-Hinweise aus den Reviews zu [B-650](B-650-vokabel-im-satz-birkenbihl-karte.md). Sie wurden bewusst nicht im
Sprint behoben, weil das Sprint-Ziel ohne sie hält.

- **Eine getippte Bedeutung löst die Speicherkarte schon beim ersten Zeichen** (`frontend/src/vater/GapDecodingEditor.tsx`,
  `setGloss`). Das passiert auch dann, wenn nur ein Großbuchstabe korrigiert wird. Zurück kommt die Karte nur über
  „Neu ermitteln“, und das überschreibt alle von Hand geschriebenen Bedeutungen. Ein Wort ohne Karte sperrt das Löschen
  der Vokabel nicht. Mögliche Wege: die Karte behalten, solange die Bedeutung ihrer Übersetzung gleicht, oder serverseitig
  verankern wie beim Birkenbihl-Typ (B-648/B-1221).
- **Die Lernsprache steht ohne Speicherschlüssel auf Englisch.** Ein französischer Lückentext ermittelt dann still keine
  Bedeutungen. Besser wäre ein Vorschlag aus der Sprache des Fachs oder der Reihe, sonst ein Hinweis bei null Treffern.
- **„Neu ermitteln“ überschreibt von Hand geschriebene Bedeutungen ohne Rückfrage.** `confirmAction` davor, wenn eine
  Bedeutung ohne Karte dabei ist.
- **`ClozeTextsController` (Lückentext-Speicher) nimmt `Gap.decoding` ohne Prüfung der Vokabel-Ids an.** Der Speicher wird
  nie gespielt, also ohne Folgen für das Kind; die Ids können aber ins Leere zeigen.

## User Story

Als **Creator** möchte ich die Wort-für-Wort-Zeile einer Lücke nachbessern, ohne dass eine Kleinigkeit still die Verbindung
zur Speicherkarte kappt oder „Neu ermitteln“ meine Arbeit überschreibt – und ich möchte merken, wenn die Lernsprache nicht
stimmt.

## Ist-Stand am Code (geprüft 2026-12-10, Spur c, Stand `dea48efb`)

1. `GapDecodingEditor.tsx:107–110` (`setGloss`) setzt `vocabularyId: null` beim ersten Tastendruck. Trifft zu.
2. `learningLangOf` (`:56–59`) fällt ohne Speicherschlüssel auf Englisch; `decode` (`:101–105`) meldet null Treffer nicht.
   Trifft zu.
3. „Neu ermitteln“ (`:133`) ruft `decode` ohne Rückfrage. Trifft zu.
4. `ClozeTextsController.Create`/`Update` übernehmen `Gaps` samt `Decoding` ungeprüft (`:68–79`, `:95–98`); der
   Übungs-Lückentext prüft dieselben Ids (`ExerciseControllers.cs:396`, `VocabularyIdsProblemAsync`). Trifft zu.
5. Sprachen springen bei „Lücke-Nr.“ zurück: **schon behoben** – `GapLangs` liegt einmal je Übung im `ConfigEditor`
   (`exerciseConfig.tsx:567`), bewacht von `LueckenSprache.test.tsx`. Kein Code.

## Entscheidungen

1. **Karte bleibt, solange die Bedeutung der Karte gleicht.** Der Editor merkt sich je Wort die Bedeutung, mit der eine
   Karte kam (aus dem Ermitteln oder aus dem geladenen Stand); `setGloss` behält die `vocabularyId`, solange die getippte
   Bedeutung ihr ohne Rücksicht auf Groß-/Kleinschreibung und Rand-Leerzeichen gleicht, und setzt sie zurück, wenn man zu ihr
   zurücktippt. Begründung: der Weg „serverseitig verankern“ (B-648/B-1221) wäre ein Vertragsthema für einen Speicher, der
   nie gespielt wird; dieser hält die Regel im einzigen Schreiber. Kosten: nach einem Neuaufbau des Editors (Lücke-Nr.
   geändert) ist die Erinnerung an eine schon abgewichene Bedeutung weg.
2. **Null Treffer sagen es.** Liefert das Ermitteln Wörter, aber keins aus dem Speicher, steht in der Hinweis-Region:
   „Kein Wort im Vokabelspeicher gefunden (Lernsprache: <Sprache>) – stimmt die Lernsprache?“ Begründung: der Vorschlag aus
   Fach oder Reihe bräuchte deren Sprache im `ConfigEditor`, die dort nicht ankommt; der Hinweis fängt genau den stillen
   Fall. Kosten: kein Vorschlag, nur ein Hinweis.
3. **„Neu ermitteln“ fragt nach**, wenn mindestens ein Wort eine Bedeutung ohne Karte trägt (`confirmAction`, vor `run`).
   Kosten: keine.
4. **Der Lückentext-Speicher prüft die Ids** wie die Übung: unbekannt → `400 invalid_reference`, `≤ 0` → `400
   validation_error`, bei `POST` und `PATCH`. Die Prüfung zieht als statischer Helfer aus `ExerciseControllerBase` heraus,
   beide rufen ihn. Begründung: eine Regel, ein Ort. Kosten: ein Helfer mehr; kein neuer Fehlercode.
5. **Punkt 5 ohne Code** (Ist 5).

## Akzeptanzkriterien

1. Eine Bedeutung, die nur in Groß-/Kleinschreibung von der Karte abweicht, behält die `vocabularyId`. *Rot, wenn:* sie fällt.
2. Eine echt geänderte Bedeutung verliert die `vocabularyId`; zurückgetippt kommt sie wieder. *Rot, wenn:* eins von beidem
   nicht gilt.
3. Ein Ermitteln ohne Speicher-Treffer zeigt den Hinweis mit der Lernsprache; eins mit Treffer nicht. *Rot, wenn:* der Hinweis
   fehlt oder bei Treffern steht.
4. „Neu ermitteln“ mit einer Bedeutung ohne Karte fragt; „Abbrechen“ ermittelt nicht. Ohne solche Bedeutung keine Rückfrage.
   *Rot, wenn:* ohne Rückfrage überschrieben wird oder immer gefragt wird.
5. `POST` und `PATCH` `creator/cloze-texts` mit unbekannter `decoding[].vocabularyId` → 400 `invalid_reference`, mit `0` →
   400 `validation_error`, mit gültiger → 2xx. *Rot, wenn:* eine der Antworten abweicht.

## Schätzung

- **Größe S**, `wo: beides`, keine Migration, kein Vertragsbruch (nur neue 400 auf bisher stille Fehleingaben).
- **Testweg:** Vitest `GapDecodingEditor` (AK 1–4), Integrationstest `ClozeTexts…Tests` (AK 5); Mutante je AK.

## Verlauf

- **2026-12-01** — angelegt aus den Reviews zu B-650 (Nachtlauf c, Sprint 1), ohne Zählung zurückgestellt.
- **2026-12-02** — ergänzt aus dem Re-Review (Sprint 1b): Jeder Tastendruck in „Lücke-Nr.“ baut den Wort-für-Wort-Editor
  neu auf (Schlüssel = Lückennummer) und setzt eine von Hand gewählte Lern- bzw. Bedeutungssprache zurück. Weg: die Sprachen
  eine Ebene höher halten (Zeile oder Dialog).
- **2026-12-10** — Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-10-c.md)): Punkte 1–4 am Code bestätigt, 5 schon
  behoben; allein gegrillt (Aufräumen), geschätzt S.
- **2026-12-11** — Punkte 1–4 gebaut und **abgenommen** im Nachtlauf Spur c, Sprint 3
  ([Protokoll](../pm-sitzung-2026-12-10-c.md)). AK 1 → `GapDecodingEditor.test.tsx` „behält die Karte, wenn nur die
  Schreibweise …“ und „behält auch eine eben ermittelte Karte …“ (Mutanten G1, G2, G4, G5 rot); AK 2 → „löst die Karte …“ (G3
  rot); AK 3 → „sagt, wenn kein Wort …“, „schweigt, wenn ein Wort …“ (zwei Wörter), „nimmt den Hinweis zurück …“ (G6, G7, G8
  rot); AK 4 → „fragt vor dem Überschreiben …“, „fragt nicht, wenn jede Bedeutung …“ (G9, G10 rot); AK 5 →
  `ClozeTextDecodingIdsTests` (B1–B4 rot, Debug). Rote Proben vor dem Fix: Frontend 4 rot/2 grün wie erwartet, Backend 2/2 rot
  (201/200 statt 400). Rollengang maschinell: E2E `satzkarte-birkenbihl` (Vater ermittelt die Wort-für-Wort-Zeile, Sohn sieht
  sie) und `birkenbihl-unvollstaendig` passed, Server von Playwright nach der letzten Änderung gebaut. Suite 3481 grün.
- **2026-12-11** — nachgeschaut im Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-11-c.md)): AK 1/2 `GapDecodingEditor.tsx:140-144` (Id bleibt bei gleicher Bedeutung), AK 3 `:136/:192-193`, AK 4 Rückfrage vor `runFor` `:129-130`, AK 5 `ClozeTextsController.cs:69/98` mit `ClozeTextDecodingIdsTests.cs:54-82`. Kein Befund.
