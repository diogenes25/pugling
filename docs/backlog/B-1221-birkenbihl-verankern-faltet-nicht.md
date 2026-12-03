---
tags: [typ/story, status/abgenommen, bereich/katalog, rolle/creator, lerntechnik/birkenbihl]
aliases: []
status: abgenommen
prio: P3
art: Aufräumen
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: "pugling-reviewer zu B-648, Nachtlauf C 2026-11-29 (🟢, ohne Zählung zurückgestellt)"
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1221 · Birkenbihl-Verankern legt Dubletten an (Großschreibung, Artikel)

Das Verankern aus [B-648](B-648-birkenbihl-jedes-wort-eine-vokabel.md) (`BirkenbihlController.NormalizeConfigAsync`,
`ConfirmFormAsync`) speichert das Wort so, wie es im Text steht. Ein Satzanfang „Dogs" wird zum Eintrag „Dogs"/„Hunde"
(so legt es `BirkenbihlExerciseTests.Anlegen_Und_Ersetzen_Verankern_Woerter_Mit_Glosse` selbst an), und ein von Hand
geschriebenes „ville"/„Stadt" entsteht neben „la ville"/„die Stadt" als zweiter Eintrag mit Wortart `Other`.

Dazu zwei kleine Funde aus demselben Review:

- `laden.py` vergleicht beim Wiederverwenden eines Eintrags `baseFormId` nicht; dass ein gebeugtes Verb seine Grundform
  bekommt, hängt daran, dass der `verb`-Vergleich zufällig nie gleich ist.
- `ConfirmFormAsync` vergleicht SQLite-`lower()` (nur ASCII) mit `ToLowerInvariant`; ein „Était" verfehlt die erste
  Abfrage, idempotent bleibt es nur über `GetOrCreate` bei gleicher Glosse.

## User Story

Als **Creator** möchte ich, dass ein Birkenbihl-Wort, dessen Bedeutung der Speicher schon kennt, an genau diesen Eintrag
gebunden wird. **Damit** wächst der Vokabelspeicher nicht um Dubletten, die der B-647-Filter `?incomplete=true` danach als
unvollständig meldet, und jede Vokabel sammelt ihren Lernstand an einer Stelle.

## Ist-Stand am Code

Gemessen am 2026-12-01 im Worktree von Nachtlauf c (Stand `main` 46ae88ad). Pfade relativ zu `backend/Pugling.Api/`.

1. **Die Großschreibung erzeugt keine Dublette.** `GetOrCreateManyAsync` sucht über `VocabKey.Identity`
   (`Services/Creator/VocabularyStoreService.cs:34`), und die faltet Groß-/Kleinschreibung und Akzente
   (`Pugling.Contracts/Common/VocabKey.cs:16-20`). Ein „Dogs" findet ein vorhandenes „dogs"/„Hunde". Ist keines da, entsteht
   der Eintrag als „Dogs". Das ist nur ein Schönheitsfehler. Die Behauptung im Titel trifft also nur halb zu.
2. **Der Artikel erzeugt eine Dublette.** „ville"/„Stadt" und „la ville"/„die Stadt" unterscheiden sich im Wort **und** in
   der Übersetzung. Darum hat jedes eine eigene Identität, und `NormalizeConfigAsync`
   (`Controllers/Creator/ExerciseControllers.cs`, vor dem Umbau `:562-576`) legt einen zweiten Eintrag an. Dasselbe gilt
   für die freie Glosse am Wort-Endpunkt (`SetWord`, vor dem Umbau `:679-683`). Die Dekodierung *findet* den Eintrag
   dagegen schon: Ihre Faltung `StoredSpellings` (`Services/Creator/BirkenbihlDecodingService.cs`) probiert „la ville" für
   „ville".
3. **`ConfirmFormAsync`** sucht die Form per `v.Word.ToLower() == lowered`. SQLites `lower()` faltet nur ASCII, ein
   gespeichertes „Était" trifft „était" also nicht. Mit anderer Glosse beim zweiten Bestätigen (ohne Glosse nimmt es die
   der Grundform) verfehlt auch `GetOrCreate` den Eintrag, und es entsteht eine zweite Form.
4. **`laden.py`** (`load_vocabulary`) schickt den PATCH mit `baseFormKey` nur, wenn sich `partOfSpeech`/`noun`/`verb`
   unterscheiden. Ein vorhandener Eintrag mit richtigen Verbangaben und ohne Grundform bleibt ohne Verknüpfung.

## Die echte Lücke

Das Verankern nutzt die Faltung der Suche nicht. Die Bestätigung vergleicht in SQL, wo es um Nicht-ASCII-Zeichen geht.
Der Lader prüft die Grundform nicht.

## Offene Punkte

1. ~~Soll das Verankern die Schreibweise falten oder den gefalteten Treffer der Suche nehmen?~~ → Entscheidung 1.
2. ~~Wer entscheidet bei einem Eigennamen?~~ → Entscheidung 2.

## Entscheidungen

*Autonom gegrillt im Nachtlauf c (2026-12-01), `art: Aufräumen`, Freigabe 1.*

1. **Das Verankern nimmt zuerst den Treffer der gefalteten Suche, wenn seine Bedeutung gleich ist.** Gleich heißt: gleich
   nach `StageMechanics.Normalize`, ohne führenden Artikel der Muttersprache („die Stadt" = „Stadt"). Nur ohne einen
   solchen Treffer entsteht ein Eintrag. Die Regel gilt für Anlegen, Ersetzen und die freie Glosse am Wort-Endpunkt.
   Begründung: Die Faltung liegt schon im Decoder. Eine zweite Faltregel beim Anlegen würde von ihr abweichen. Kosten: eine
   Abfrage mehr je Speichern. Ein Wort mit anderer Bedeutung („ville"/„Dorf") bekommt weiter einen eigenen Eintrag. Das ist
   gewollt, denn es ist ein anderes Wort (Homonym).
2. **Die Schreibweise bleibt, wie sie im Text steht; kein Kleinschreiben des Satzanfangs.** Begründung: „Tom" ist ein Name.
   Kleinschreiben hieße, über Eigennamen zu entscheiden, und die Identität des Speichers ignoriert die Großschreibung
   ohnehin (Ist-Stand 1). Kosten: Ein neuer Eintrag am Satzanfang heißt „Dogs" statt „dogs". Ausgeschlossener Fall: Ein
   Eintrag wird beim Verankern umbenannt.
3. **`ConfirmFormAsync` vergleicht im Speicher** (`OrdinalIgnoreCase`) unter den Formen derselben Grundform. Kosten: Alle
   Formen einer Grundform werden geladen; das sind wenige.
4. **`laden.py` verknüpft einen wiedergefundenen Eintrag auch dann, wenn nur die Grundform fehlt.** Verglichen wird
   `baseFormId` mit der Id der Grundform aus demselben Lauf.

## Akzeptanzkriterien

1. Steht „la ville"/„die Stadt" (fr→de) im Speicher, verankert das Anlegen einer Übung mit „ville"/„Stadt" das Wort an
   diesem Eintrag, und der Speicher hat danach keinen zweiten. Rot: das Verankern legt nach der Schreibweise an.
2. Dasselbe gilt für eine freie Glosse am Wort-Endpunkt. Rot: `SetWord` legt nach der Schreibweise an.
3. „ville"/„Dorf" bekommt einen eigenen Eintrag. Rot: Das Verankern nimmt jeden gefalteten Treffer, egal mit welcher Bedeutung.
4. Eine Form, die zuerst als „Était…" (mit Glosse) bestätigt wurde, wird beim zweiten Bestätigen von „était…" ohne Glosse
   wiedergefunden. Rot: der SQL-Vergleich mit `lower()`.
5. `laden.py` schickt für einen vorhandenen Eintrag ohne Grundform einen PATCH mit `baseFormKey`, für einen vollständigen
   keinen. Rot: Der Vergleich prüft `baseFormId` nicht.

## Schätzung

**Größe: S**: zwei Stellen im `BirkenbihlController`, eine im Lader, keine neue Route, kein Vertragsfeld.
`migration: nein`, `vertragsbruch: nein`, `wo: backend` (plus Skript).

- **Risiko:** Der gefaltete Treffer könnte ein Homonym mit gleicher Bedeutung sein; dann wird an das erste gebunden (Ordnung
  der Kandidaten: exakt vor gefaltet, dann Id). Das entspricht der Regel der Dekodierung.
- **Angriffsplan:** `AnchorAsync` im Controller (Decoder-Suche, Bedeutungsvergleich, Rest über `GetOrCreateManyAsync`),
  aufgerufen aus `NormalizeConfigAsync` und `SetWord`; `ConfirmFormAsync` im Speicher vergleichen; `laden.py` `unlinked`.
- **Testweg:** `BirkenbihlAnchorTests` (AK 1–4), `test_laden.py` Klasse `Grundform` (AK 5).

## Verlauf

- **2026-11-29** — angelegt aus dem Review von B-648 (Nachtlauf C), bewusst nicht im Sprint: das Sprint-Ziel hält ohne.
- **2026-12-01** — ausformuliert, gegrillt (autonom, `Aufräumen`, Freigabe 1) und geschätzt im Nachtlauf c (Sprint 1).
  Am Code korrigiert: Die Großschreibung erzeugt keine Dublette (Identität faltet sie), nur der Artikel tut es.
- **2026-12-01** — in Arbeit. Rote Proben vor dem Fix (`BirkenbihlAnchorTests`): AK 1 an `:68` erwartet Id 28, gemessen 29
  (zweiter Eintrag); AK 2 an `:86` erwartet 32, gemessen 33; AK 4 an `:142` erwartet 26, gemessen 27; AK 3 grün (Gegenprobe,
  hält vorher wie nachher). `test_laden.py` `Grundform`: erwartet 1 PATCH, gemessen 0; Gegenprobe grün. Nach dem Fix:
  Filter `Birkenbihl` 33/33 grün, `test_laden.py` 17/17.
- **2026-12-01** — Belege: volle Suite 3074/3074; `test_laden.py` 17/17. Kein eigener Reviewer-Lauf über B-1221 (gebaut nach dem `pugling-reviewer`-Lauf zu B-650, der Lauf endete vor dem Re-Review) – bleibt `in-arbeit`, `wartet_auf` gesetzt.
  Mutanten-Probe (`.claude/scripts/mutant-probe.py`, Debug, nach dem letzten Code-Edit, Arbeitsbaum ungecommittet auf 46ae88ad; M6 und A2 nach Schärfung des Tests bzw. kompilierbarer Mutante neu gemessen; Grundlinie nach dem Zurückspielen grün):

| Mutante | Stelle | erwartet | gemessen | Anmerkung |
| --- | --- | --- | --- | --- |
| A1 | backend/Pugling.Api/Controllers/Creator/ExerciseControllers.cs:589 | red | red | |
| A2 | backend/Pugling.Api/Controllers/Creator/ExerciseControllers.cs:606 | red | red | |
| A3 | backend/Pugling.Api/Controllers/Creator/ExerciseControllers.cs:712 | red | red | |
| A4 | backend/Pugling.Api/Controllers/Creator/ExerciseControllers.cs:738 | red | red | |
| P1 | .claude/skills/lehrwerk-aufbereiten/laden.py:243 | red | red | |

- **2026-12-02** — `pugling-reviewer` (Sprint 1b): zu B-1221 keine 🔴/🟡. Bestätigt: Die gemeinsame Suche über verbundene
  Wörter kann kein Wort falsch zuordnen. Ein vom Tokenizer zerlegtes Wort fällt aufs Anlegen zurück, wie vorher. Homonyme
  mit anderer Bedeutung werden übersprungen. Die Formen werden im Speicher verglichen. 🟢 behoben ohne Zählung: Gegentest
  `test_schon_verknuepfte_form_bekommt_keinen_patch`; ohne ihn blieb die Mutante `unlinked = "baseFormKey" in body` grün.
  🟢 hingenommen: Verglichen wird nur die Übersetzung, nicht die Alternativen eines Eintrags (innerhalb Entscheidung 1).
- **2026-12-02** — **abgenommen** (Nachtlauf c, Sprint 1b). Belege: volle Suite `dotnet test Pugling.sln -c Release` 3078/3078 (Stand 62073a81; danach nur Frontend geändert), Vitest 1642/1642 und E2E 2/2 auf 25c2188e, `test_laden.py` 18/18; Mutanten A1–A4, P1, N4 rot. Reviewer: `pugling-reviewer`
  (Sprint 1b) ohne 🟡/🔴. Rollengang ersatzweise: `BirkenbihlAnchorTests` fährt die echten Creator-Endpunkte (Anlegen,
  Ersetzen, Wort-Endpunkt, Bestätigen). Die E2E `birkenbihl-unvollstaendig.spec.ts` (Glosse setzen, Grundform bestätigen im
  Vater-Web) ist grün. Einen Browser-Gang mit Artikel-Vokabel gab es nicht. Commits: c325f9ef, f6a33298.
