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
| B-649-Skript löschte **jeden** unbenutzten Eintrag mit Quellsprache `de` – auch einen von Hand angelegten oder getaggten (Cascade auf `VocabularyTag`, `VocabTagLink`, `MediaLink`, `ChildMediaPick`) | 🟡 | Kandidat nur, wenn `targetLanguage|word` ein Satzpaar einer `de`-Übersetzung ist; ein Eintrag mit Tag bleibt | **1** (Skript-Code) |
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
