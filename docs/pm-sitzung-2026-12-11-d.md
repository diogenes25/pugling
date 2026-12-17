---
tags: [typ/protokoll, bereich/pm, bereich/vokabeln]
---

# PM-Sitzung: Nachtlauf d 2026-12-11 (Inhalte aufräumen)

**Datum:** 2026-12-11  ·  **Moderation:** PM (Nachtlauf, unbeaufsichtigt, Spur d von vier)
**Teilnehmer:** Creator · Vater · Sohn (Regressionszeuge) · Entwickler
**Auftrag:** [nachtlauf.md](nachtlauf.md#der-auftragstext), Freigaben 1–13 mit den Auflagen 4 und 5. Spur d: B-1312 und B-649
(beide `Aufräumen`, `ausformuliert`). Worktree `.claude/worktrees/nachtlauf-2026-12-11-d-d2331b`, Branch
`claude/nachtlauf-2026-12-11-d-d2331b`, Basis `main` `1c6f01fe` (beim Start geprüft: HEAD = main). Nichts gepusht, nichts nach `main`.
Neue Story-Ids hätten aus B-1730–B-1739 kommen müssen; gebraucht wurde keine.

**Grundsatz dieser Spur:** Beide Stories ändern Daten der echten `pugling.db`. Gebaut wird nur das Werkzeug, geprobt wird an einer
Kopie auf Port 5204 (`.claude/scripts/kopie-server.sh`). In die echte DB schreibt dieser Lauf nicht.

## Refinement (nicht Teil der Sprintgröße)

Erst gemessen, an einer Kopie der echten DB (SQLite-Backup, nur lesend, Stand 2026-12-11 21:44):

| Story | Behauptung der Story | gemessen |
| --- | --- | --- |
| B-1312 | sechs Zuordnungen fragen Sachwissen ab | bestätigt: #17 (11 Paare), #18 (8), #40 (6), #95 (7), #104 (6), #162 (5). Zuordnungen binden keine Vokabel (`MatchPair(Left, Right)`, `ExerciseConfigs.cs:195`), 0 `ExerciseItems` |
| B-1312 | Lernstand je Paar könnte verloren gehen | 6 `PositionItemProgress`-Zeilen (Position 57, Plan 8 inaktiv, Übung 40, `Box` ≤ 1, `ReviewCount` 0), 0 `ItemProgress`, 0 `TestAttempts` |
| B-649 | 29 Einträge mit `SourceLanguage = de` aus sechs Übungen | **113** Einträge (17 `de→en`, 96 `de→fr`) aus **elf** Übungen. Kein Lernstand, keine Vokabelübung, kein Tag, keine Grundform; einer (#1657) steht in zwei Übungen |
| B-649 | Lernstände an den Einträgen | `ItemProgress` 0. Die Bindung liest sonst nur die Löschsperre und `_self` (`VocabularyStoreController.cs:497`); gespielt wird über den Index |

Beide autonom gegrillt (Freigabe 1, `art: Aufräumen`): B-1312 Entscheidungen 3–6, B-649 Entscheidungen 1–4, je mit Begründung
und Kosten in der Story. Keine Produktentscheidung offen geblieben: Entscheidung 1 von B-1312 (Vater, 2026-12-01) legt das Ziel fest,
bei B-649 trägt die Empfehlung der Story selbst. Beide geschätzt S, `in-arbeit`.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Sobald der Vater die zwei Datenläufe freigibt, findet der Creator im Vokabelspeicher nur noch Wörter der
Lernsprache (kein deutscher Satz mehr als „Vokabel“), und jede der sechs Landeskunde-Zuordnungen fragt Wörter der Unit ab – ohne
dass eine Position, ein Plan oder eine Lernstandszeile der Söhne verloren geht.
**Umfang:** B-1312, B-649.

**Entwickler-Brief:**

- **Senke (B-649):** `TranslationController.NormalizeConfigAsync` – die einzige Stelle, an der eine Übersetzung Speicher-Einträge
  anlegt (gegrept: `GetOrCreateManyAsync` hat drei Aufrufer; Birkenbihl, `ExerciseControllers.cs:628`, und Vokabelübungen,
  `ExerciseItemService.cs:53`, legen Wörter der Lernsprache an und bleiben unberührt).
- **Nachbarn (B-649):** weitere Leser der `vocabularyId` eines Übersetzungspaars: die Löschsperre/Verwendung
  (`VocabularyStoreController.LinkedVocabularyIds`), `_self` in `ConfigForResponse`, das Frontend reicht sie durch
  (`exerciseConfig.tsx:369`). Keine Regel hält dort etwas zurück, das sich ändert. Validierung B-386 (gesetzte Id muss existieren)
  bleibt.
- **Vorhergesagte Bestandstests, die kippen (Freigabe 13):** `CatalogReadDeleteTests.Geaenderte_Uebersetzung_Legt_Ihr_Neues_Paar_Im_Speicher_An`
  (Zeile 176) und `…Uebersetzung_Ersetzen_Mit_Gemischter_Liste_Behaelt_Und_Findet` (Zeile 216) nutzen `de→en` als Verankerungsfall →
  auf `en→de` umstellen. `Store_Vokabel_An_Einer_Uebersetzung_Ist_Benutzt` (B-386) und `UnknownReferenceCodeTests` senden eine Id
  ausdrücklich mit und bleiben grün. `DocsCaptureTests` legt die Übersetzung schon `en→de` an.
- **Pflichtzeilen:** keine neue Route, kein Fehlercode, keine Migration, keine Ratsche.
- **B-1312:** kein Code. Einmal-Skript nach dem Muster `scripts/regelhinweise-franzoesisch-2026-12-08.ps1`.
- **Testweg:** Integrationstest + Mutanten-Probe (B-649), volle Suite, Probe beider Skripte an der Kopie auf `:5204` (je zweimal,
  Zählung vorher/nachher), `pugling-reviewer`.

## Verlauf

- B-649 gebaut: `VocabularyStoreService.MotherTongue = "de"`, Bedingung in `NormalizeConfigAsync`
  (`ExerciseControllers.cs:501`). Erster Build rot (CS8604, `?.Trim()` machte `SourceLang` für den Fluss-Analyzer nullbar) →
  `Trim` entfernt. Eigenbau vor dem ersten grünen Stand, **ohne Zählung**.
- Test `CatalogReadDeleteTests.Uebersetzung_Aus_Der_Muttersprache_Legt_Keinen_Satz_Im_Speicher_An` (Theorie `de`/`DE`: anlegen,
  ersetzen, Gegenfall `en→de`); die zwei vorhergesagten Bestandstests auf `en→de` umgestellt (**vorhergesagt, ohne Zählung**).
  `CatalogReadDeleteTests` 18/18 grün.
- **Rote Proben** (Auflage 5), `.claude/scripts/mutant-probe.py`, Dateien `scratchpad/nachtlauf-2026-12-11-d/mutanten*.jsonl`,
  gemessen an `1c6f01fe + Arbeitsbaum`, 2026-12-11 22:01 (M3 erneut 22:03, erste Form kompilierte nicht):

| Mutante | Stelle | erwartet | gemessen |
| --- | --- | --- | --- |
| M1 Regel fehlt (Ausgangszustand) | `ExerciseControllers.cs:501` | red | red |
| M2 Vergleich case-sensitiv | `ExerciseControllers.cs:501` | red | red |
| M3 jede Übersetzung bleibt ungebunden | `ExerciseControllers.cs:501` | red | red |

  Grundlinie nach dem Zurückspielen: grün.

- B-1312: Datendatei `scripts/landeskunde-vokabeln-2026-12-11.json` aus der Kopie erzeugt (jedes Wort genau einmal in den Wortlisten
  der Unit gefunden, Sprache geprüft, rechte Seiten je Übung verschieden, Paaranzahl gleich), Skript
  `scripts/landeskunde-vokabeln-2026-12-11.ps1`.
- B-649: Skript `scripts/uebersetzungssaetze-aus-dem-speicher-2026-12-11.ps1`. Erste Probe fand zwei Fehler im noch unfertigen
  Skript (vor dem ersten grünen Stand, **ohne Zählung**): (1) PowerShell 7 reicht die leere Verwendungsliste als *ein* Objekt
  weiter, alle 113 galten als „verwendet“ → per Pipe aufzählen; (2) nach einem abgebrochenen Lauf kennt der zweite die gelösten Ids
  nicht mehr (gemessen: 113 blieben stehen) → Kandidaten sind jetzt alle Einträge mit Quellsprache `de`, die Verwendung entscheidet.
  Der Wiederaufnahme-Fall ist damit selbst geprobt: an der halb bereinigten Kopie 113 → 0.
- **Probe an einer frischen Kopie** (Kopie-Server `:5204`, aus diesem Worktree gebaut, also mit B-649), Zählung per SQL vor und
  nach den Läufen:

| Zählung | vorher | nachher |
| --- | --- | --- |
| Vokabeln mit `SourceLanguage = de` | 113 | 0 |
| Vokabeln gesamt | 1754 | 1641 |
| `PositionItemProgress` an den sechs Zuordnungen / Positionen | 6 / 9 | 6 / 9 |
| `PositionItemProgress` / `ItemProgress` / Positionen an den zwölf `de`-Übersetzungen | 0 / 0 / 8 | 0 / 0 / 8 |
| `ItemProgress` gesamt / `PositionItemProgress` gesamt | 325 / 933 | 325 / 933 |

  Lauf 1: Zuordnungen „6 Übungen, 43 Paare“ geschrieben; Übersetzungen 11 Übungen gelöst, 113 gelöscht. Lauf 2: „schon
  umgeschrieben“ ×6, „davon mit Speicher-Bindung: 0 … Gelöscht: 0“ (AK 4 beider Stories). Danach `matching/95/check` als Creator
  mit den neuen rechten Seiten: 7/7, 100 %.

- Erster Lauf der Suite (Stand vor den Review-Fixes): **zählt nicht** – er meldete „Passed 1404, Total 1404“ und war damit
  abgeschnitten (die volle Suite hat 3511 Tests). Ich hatte seinen Testhost für hängend gehalten (~9 s CPU) und beendet; die Arbeit
  lief im xUnit-Kindprozess `Pugling.Api.Tests.exe` (2377 s CPU), den ich danach ebenfalls beendete. Lehre: unter Last den
  Kindprozess ansehen, nicht den Testhost.

## Review

`pugling-reviewer` (nur lesend, ohne Build): kein 🔴, ein 🟡, acht 🟢.

| Fund | Stufe | Behebung | Zählung |
| --- | --- | --- | --- |
| B-649-Skript löschte **jeden** unbenutzten Eintrag mit Quellsprache `de` – auch einen von Hand angelegten oder getaggten (Cascade auf `VocabularyTag`, `VocabTagLink`, `MediaLink`, `ChildMediaPick`) | 🟡 | Kandidat nur, wenn `targetLanguage\|word` ein Satzpaar einer `de`-Übersetzung ist; ein Eintrag mit Tag bleibt | **1** (Skript-Code) |
| Schreibrecht nicht vor dem ersten `PUT` geprüft (403 mitten im Lauf) | 🟢 | beide Skripte prüfen `isOwn` vor der Sicherung | ohne Zählung |
| Landeskunde-Skript prüft `seriesId` nicht (404 mitten im Lauf) | 🟢 | Vorprüfung vergleicht `seriesId` | ohne Zählung |
| Meldung „required to create translation pairs in the store“ falsch für `de`-Paare | 🟢 | umformuliert („… for translation pairs without a vocabularyId“), kein Test erwartete den alten Text (gegrept) | ohne Zählung |
| vorhandene Bindung eines `de`-Paars bleibt; Trim/`de-DE`; Vokabelübung mit `de`; Nachprüfung ohne Alternativen; Lernstand nur an der Kopie gemessen | 🟢 | dokumentiert (B-649 Entscheidung 3, Brief), keine Änderung | ohne Zählung |

**Fünfer-Zähler Sprint 1: 1** (Freigabe 10/11). Eigenfunde vor dem ersten grünen Stand (CS8604, zwei Skriptfehler der ersten Probe) laufen
ohne Zählung, die zwei umgestellten Bestandstests als „vorhergesagt, ohne Zählung“ (Freigabe 13).

- **Rote Probe zum 🟡** (Auflage 5): an einer frischen Kopie vor dem Lauf ein unbenutzter Hand-Eintrag `de→fr` „Handeintrag der Probe“
  (#1764) angelegt. **Rot** mit der alten Kandidatenregel (Wegwerf-Kopie des Skripts ohne die zwei neuen Zeilen,
  `scratchpad/nachtlauf-2026-12-11-d/rot/alt.ps1`, eigene frische Kopie): erwartet #1764 gelöscht, gemessen „Gelöscht: 114 Einträge“,
  `GET creator/vocabulary/1764` → 404. **Grün** mit der neuen Regel, an einer weiteren frischen Kopie: erwartet 113 gelöscht + #1764 bleibt, gemessen „Gelöscht: 113 Einträge.
  bleibt: 1764 (Handeintrag der Probe): kein Satz einer Übersetzung“, `de` im Speicher 114 → 1. Zweiter Lauf: 0 gelöscht.
- **Abbruch-Probe B-1312 AK 3:** Datendatei vorübergehend mit Tippfehler `platfrom` (Übung 17, Paar 4) → erwartet Abbruch vor dem
  Schreiben, gemessen „ABBRUCH: Übung 17: 'platfrom' → 'Bahnsteig' steht so nicht im Vokabelspeicher – nichts geändert.“, Paar 4 danach
  weiter `platform`. Datei byteweise zurückgeschrieben (`git status` zeigt sie unverändert als neu).
- **Ungeprobt:** der Abbruch des B-649-Skripts gegen einen Server **ohne** B-649 (verlangte einen Kopie-Server aus `main`). Die Prüfung
  sitzt nach dem ersten `PUT` und ist harmlos (der alte Server findet den Eintrag und verknüpft ihn wieder), steht aber nur als Code da.
- **Volle Suite, Endstand** (Release, alle Fixes, `dotnet test backend/Pugling.Api.Tests`): **3509/3511**, 37 min 32 s unter Last.
  Zwei Fehlschläge, beide Zeitüberschreitungen im Test-Client („The client aborted the request“):
  `SchreibwegMessungTests.Messung_Verlauf` (1 m 48 s) und `OpenApiExampleTests.OpenApi_Schema_BeschreibtEnumWerteUndPflichtOptionaleFelder`
  (2 m 11 s). Keiner berührt Übersetzung oder Speicher. Einzeln nachgefahren: **2/2 grün** (51 s). Das Test-Tor (Stop-Hook) misst
  wegen `$CLAUDE_PROJECT_DIR` den Haupt-Checkout, nicht diesen Worktree.

## Rollengang (Step 6)

Kein Browser-Rollengang: unbeaufsichtigter Lauf, keine UI-Datei berührt. Ersatz je Rolle, ausdrücklich benannt:

- **Creator** (geänderte Ebene): Integrationstest `Uebersetzung_Aus_Der_Muttersprache_Legt_Keinen_Satz_Im_Speicher_An` fährt anlegen
  und ersetzen über die echte Creator-API. Beide Skripte liefen über die Creator-API gegen eine Kopie der echten DB, dazu
  `matching/95/check` mit den neuen Paaren (7/7). → **Abgenommen bis auf den Datenlauf** an der echten DB.
- **Vater:** sieht die neuen Titel und Paare erst nach seinem Datenlauf. Bis dahin Regressionszeuge: volle Suite 3509/3511, die zwei
  Zeitüberschreitungen einzeln grün; kein Pfad des Vater-Webs im Diff.
- **Sohn:** Regressionszeuge. Positionen und Lernstandszeilen an allen betroffenen Übungen waren vor und nach dem Lauf gleich viele
  (Tabelle oben). Kein Sohn-Pfad im Diff.

Beide Stories bleiben `in-arbeit` mit `wartet_auf` Vater (Freigabe Datenlauf). Erst danach ist das Sprint-Ziel an den echten Daten
erfüllt; der Code von B-649 ist fertig und geprüft.

## Retrospektive

**Nachschau (Pflicht):** Vorsprint dieser Spur = Nachtlauf d 2026-12-10, B-1416 und B-1441 (`nachgeschaut` war leer).
Prüfpunkte: (1) Behauptung „beide messen heute 0 Funde“ auf `1c6f01fe` nachgerechnet – `vitest run src/sohn/jahreszahl.test.ts
src/sohn/arcadeA11y.test.ts`: 2 Dateien, 58/58 grün. (2) Die im Merge-Review vom 2026-12-10 benannte Grenze des Jahreszahl-Wächters
(„feste Uhr gilt je Datei“) gegen den Code geprüft: `findeJahreszahlen` gibt bei `FESTE_UHR.test(ohne)` für die ganze Datei `[]`
zurück (`jahreszahl.test.ts:44`). Die Grenze ist wahr beschrieben und wurde im Merge entschieden (`28233f5a`). Kein neuer Defekt,
beide `nachgeschaut: 2026-12-11`. Index: „Nachgeschaut: 658 von 768 abgenommenen“ (vor diesem Eintrag).

**Was die eigenen Tore verfehlt haben:** Den 🟡 (Löschmenge zu weit) fand nur der Reviewer. Die Probe an der Kopie konnte ihn nicht
zeigen: Die Kopie enthielt keinen einzigen von Hand angelegten deutschen Eintrag. Das Skript war richtig für die Zeilen, die es gab,
aber nicht für die, die bis zum echten Lauf entstehen können. Das ist die Familie „enger Betrachtungsraum“ aus `nachtlauf.md`. Von
außerhalb der Schleife kam kein Fund.

**Vorschläge (Freigabe 3: nur vorgeschlagen, nicht gelandet):**

- **(D-1)** Ein Datenlauf-Skript, das löscht, nennt im Brief jedes Cascade-Ziel der gelöschten Entität (hier `VocabularyTag`,
  `VocabTagLink`, `MediaLink`, `ChildMediaPick`). Die Probe an der Kopie legt **vor** dem Lauf eine fremde Zeile derselben Art an,
  die stehen bleiben muss, und zählt sie nachher. Ort: `pm-loop` Step 4, neben „A new rule over data the supervisor enters …
  gets a dry run on the copy“. Hätte den 🟡 vor dem Review rot gezeigt (gemessen: alte Regel „Gelöscht: 114“).
- **(D-2)** Unter Parallellast sieht der Testhost hängend aus, die Arbeit läuft im Kindprozess `Pugling.Api.Tests.exe`. Wer einen
  Lauf abbricht, beendet beide. Ein abgebrochener Lauf meldet trotzdem „Passed!“ mit kleinerem Total (hier 1404 statt 3511). Darum
  das Total gegen die bekannte Größe prüfen, nicht nur „Failed: 0“. Gehört in die Werkzeug-Lehren, nicht in eine Regel.

## Offene Punkte für den Vater

1. **Datenlauf B-1312 freigeben?** `pwsh scripts/landeskunde-vokabeln-2026-12-11.ps1` aus dem Haupt-Checkout (fragt die PIN, sichert
   die DB vorher als `pugling.db.bak-vor-landeskunde-vokabeln`). Läuft auch mit dem heutigen Server. Die neuen Paare stehen in
   `scripts/landeskunde-vokabeln-2026-12-11.json`, bitte einmal ansehen: z. B. „community → Gemeinde“ (erste Bedeutung laut
   Wortliste, Entscheidung 5).
2. **Datenlauf B-649 freigeben?** Erst nach dem Merge und einem Heimnetz-Start mit diesem Stand, dann
   `pwsh scripts/uebersetzungssaetze-aus-dem-speicher-2026-12-11.ps1` (sichert vorher). Ein Server ohne B-649 wird am ersten `PUT`
   erkannt, das Skript bricht dann ab.
3. Retro-Vorschläge (D-1), (D-2): landen oder verwerfen.

**Stand:** Branch `claude/nachtlauf-2026-12-11-d-d2331b`, Commits `6c02e501` (B-649), `d023ec3d` (B-1312 + Protokoll), dazu der
Abschluss-Commit. Keine Migration. Abgenommen: keine (beide warten auf den Datenlauf). Fünfer-Zähler Sprint 1: 1. Weitere Stories nicht
genommen: Die Nacht ging an die Suite unter Parallellast (zwei Läufe je 21–38 min). Ein zweiter Sprint hätte einen weiteren vollen
Lauf gebraucht.
