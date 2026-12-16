---
tags: [typ/story, status/in-arbeit, bereich/vokabeln, rolle/creator]
aliases: []
status: in-arbeit
prio: P3
art: Aufräumen
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: B-646
grund: ""
ersetzt_durch: []
wartet_auf: "Vater: Freigabe Datenlauf scripts/uebersetzungssaetze-aus-dem-speicher-2026-12-11.ps1 gegen :5200 (erst nach Heimnetz-Start mit B-649)"
---

# B-649 · Übersetzungssätze im Vokabelspeicher

Teil (c) aus der Teilung von [B-646](B-646-vokabel-schema-nachfuellen.md). Nicht in B-647/B-648 enthalten, weil
deren Ziel ohne diese Story erfüllt ist. Bis hierhin tragen die Sätze nach B-646 Entscheidung 7 die Wortart
`Phrase`.

## User Story

Als **Creator** möchte ich, dass der Vokabelspeicher Wörter und feste Wendungen der Lernsprache enthält und
keine ganzen Übungssätze mit vertauschter Sprachrichtung. **Damit** bleibt „`SourceLanguage` = Lernsprache"
(B-597) überall wahr, und Suchen und Auswertungen über den Speicher treffen nur Vokabeln.

## Ist-Stand am Code

Belegt in B-646, Abschnitt „Die 29 deutschen Einträge sind Übersetzungssätze", und am 2026-12-11 neu gemessen:

- Auf der DB-Kopie vom 2026-11-17 stammten 29 Einträge mit `SourceLanguage = de` aus sechs Übersetzungsübungen.
  **Auf der Kopie vom 2026-12-11 sind es 113** (17 `de→en`, 96 `de→fr`) aus elf Übungen: #23, #52, #62, #65, #101, #107,
  #146, #167, #179, #182, #183. #12 hat `sourceLang: de`, aber keine Bindung (Seed-Übung). Alle 113 tragen die Wortart
  `Other`. Keiner hat Lernstand (`ItemProgress` 0), keiner steht in einer Vokabelübung (`ExerciseItems` 0), keiner ist
  Grundform eines anderen, keiner hat ein Tag. Jeder wird nur aus Übersetzungs-Configs referenziert (einer, #1657, aus zweien).
- Die Übersetzungsübung verankerte jedes Satzpaar im Speicher (`NormalizeConfigAsync` im `TranslationController`,
  `backend/Pugling.Api/Controllers/Creator/ExerciseControllers.cs:499`).
- Die `vocabularyId` eines Übersetzungspaars liest sonst nur die Verwendungs-/Löschsperre
  (`VocabularyStoreController.cs:497`, `LinkedVocabularyIds`) und `_self` in der Antwort. `ItemsOf` der Übersetzung
  (`BuiltInExerciseTypes.cs:135`) nutzt sie nicht; der Lernstand je Paar hängt am Index (`PositionItemProgress.ItemIndex`).
- Das Frontend reicht die `vocabularyId` nur durch (`frontend/src/vater/exerciseConfig.tsx:369`), eine Anzeige hängt nicht daran.

## Die echte Lücke

Die Übersetzungsübung nutzt den Wortspeicher als Ablage für Satzpaare. Bei `sourceLang: de` widerspricht das der
Festlegung zur Sprachrichtung (`backend/Pugling.Api/Models/VocabEntities.cs:17-23`).

## Offene Punkte

1. ~~Sollen Übersetzungssätze überhaupt im Vokabelspeicher liegen?~~ → Entscheidung 1.
2. ~~Was passiert mit den 29 bestehenden Einträgen und ihren Lernständen?~~ → Entscheidung 2.
3. ~~Wie ändert sich der Vertrag der Übersetzungsübung (`vocabularyId` je Paar)?~~ → Entscheidung 3.

## Entscheidungen

1. **Ein Paar mit `sourceLang: de` wird nicht mehr im Speicher verankert; die Übung hält es selbst.** Begründung: Die
   Bindung trägt nichts zum Lernen bei (Ist-Stand), sie macht nur den Speicher falsch. Kosten: Für diese Paare entfallen
   `_self` und die Verwendungsanzeige. Die Verankerung der *Wörter* eines Satzes (wie bei Birkenbihl, B-648) ist
   zurückgestellt, das AK verlangt sie nicht. Ein Paar mit Lernsprache als Quelle (`en→de`) wird weiter verankert.
   (Autonom gegrillt, Freigabe 1, Nachtlauf d 2026-12-11; Empfehlung der Story übernommen.)
2. **Der Bestand wird gelöscht, nicht als `Phrase` behalten.** Grund: Gemessen hat keiner der 113 Einträge Lernstand. Die
   Empfehlung („ohne Lernstand entfernen, mit Lernstand behalten“) läuft damit auf „alle entfernen“ hinaus. Der Weg führt über
   die Creator-API (Bindung je Übung per `PUT` lösen, dann `DELETE` je Eintrag hinter der Löschsperre), als Skript
   `scripts/uebersetzungssaetze-aus-dem-speicher-2026-12-11.ps1`. Kosten: Ein Eintrag, der bis zum Lauf doch Lernstand
   bekommt, wird trotzdem gelöscht. Das ist unmöglich, solange kein Vokabelpfad ihn liest: `ExerciseItems` 0, und das
   Skript fragt vor jedem Löschen die Verwendung ab. (Autonom, Freigabe 1.)
3. **Kein Vertragsbruch:** `vocabularyId` bleibt ein optionales `int?`. Für ein deutsches Paar kommt `null` zurück, `_self`
   ebenfalls. Eine vom Client mitgeschickte gültige Id bleibt erlaubt, die Prüfung B-386 bleibt unverändert. Kosten: Ein
   alter Editor-Stand mit Id kann eine Bindung zurückschreiben, solange der Eintrag noch existiert. Nach dem Datenlauf
   gibt es den Eintrag nicht mehr, und der Server lehnt die Id mit `invalid_reference` ab. (Autonom, Freigabe 1.)
4. **Die Muttersprache ist die Konstante `VocabularyStoreService.MotherTongue = "de"`**, Vergleich ohne Groß-/Kleinschreibung.
   Begründung: Jeder Speicher-Eintrag trägt `TargetLanguage = de` (gemessen: alle 1641 übrigen der 1754 Einträge; die 113 umgekehrten tragen sie als Quelle), die
   Kinder sind deutschsprachig. Kosten: Eine zweite Muttersprache hieße, die Konstante zu einer Einstellung zu machen.
   (Autonom, Freigabe 1.)

## Akzeptanzkriterien

1. Nach der Bereinigung gibt es keine Vokabel mehr mit `SourceLanguage = de` (die Muttersprache). Probe an einer Kopie
   der echten DB; der echte Lauf wartet auf die Freigabe des Vaters.
2. Neue Übersetzungsübungen mit `sourceLang: de` legen keine Satzpaare als Vokabel an – beim Anlegen und beim Ersetzen,
   auch bei `DE`. Eine Übersetzung mit der Lernsprache als Quelle wird weiter verankert.
3. Lernstände gehen nicht verloren. Probe an der Kopie: `ItemProgress`-Zeilen und `PositionItemProgress` der elf Übungen
   sind vor und nach dem Lauf gleich viele.
4. Satz, Lösung, Alternativen, Erklärung, Reihenfolge und Anzahl der Paare jeder Übung bleiben. Ein zweiter Lauf schreibt nichts.

## Schätzung

**Größe: S** – eine Bedingung in `NormalizeConfigAsync`, eine Konstante, ein Integrationstest mit Gegenfall, zwei
Bestandstests auf die Lernsprache umgestellt, dazu ein Einmal-Skript. Risiken: Bestandstests, die `de→en` als
Verankerungsfall nutzen (vorhergesagt: `CatalogReadDeleteTests` B-392 und B-395, siehe Entwickler-Brief); der echte
Lauf gegen einen Server ohne B-649 (das Skript erkennt das am ersten `PUT` und bricht ab). Angriffsplan: 1. Backend-Bedingung
plus Test, 2. Bestandstests umstellen, 3. Skript, 4. Probe gegen den Kopie-Server `:5204`, zweimal. Testweg:
Integrationstest `CatalogReadDeleteTests.Uebersetzung_Aus_Der_Muttersprache_Legt_Keinen_Satz_Im_Speicher_An`,
Mutanten-Probe, volle Suite, Skript-Probe an der Kopie.

## Verlauf

- **2026-11-17** — aus B-646 geteilt (Entscheidung 8). Stufe `ausformuliert`: Der Ist-Stand ist in B-646 belegt, die offenen Punkte sind noch nicht gegrillt.
- **2026-12-11** — Nachtlauf d: an einer Kopie der echten DB neu gemessen (113 statt 29 Einträge, kein Lernstand). Autonom gegrillt (Freigabe 1, `art: Aufräumen`), Entscheidungen 1–4. Geschätzt S, `in-arbeit`.
- **2026-12-11** — gebaut: `VocabularyStoreService.MotherTongue`, Bedingung in `TranslationController.NormalizeConfigAsync`; Meldung der Sprachpflicht umformuliert. Test `CatalogReadDeleteTests.Uebersetzung_Aus_Der_Muttersprache_Legt_Keinen_Satz_Im_Speicher_An`; B-392/B-395-Tests auf `en→de` umgestellt (vorhergesagt). Skript `scripts/uebersetzungssaetze-aus-dem-speicher-2026-12-11.ps1`.
- **2026-12-11** — AK 2 `de` anlegen/ersetzen → Test (Theorie `de`), Mutante M1 „Regel fehlt“ → rot; AK 2 `DE` → derselbe Test (`DE`), M2 „case-sensitiv“ → rot; AK 2 Gegenfall `en→de` → derselbe Test, M3 „jede Übersetzung ungebunden“ → rot. Gemessen mit `mutant-probe.py` an `1c6f01fe + Arbeitsbaum`, Grundlinie danach grün.
- **2026-12-11** — AK 1/3/4 → Probe an einer frischen Kopie auf `:5204` (Server aus diesem Worktree): `de`-Einträge 113 → 0, Vokabeln 1754 → 1641, `ItemProgress` 325 → 325, `PositionItemProgress` 933 → 933, Positionen der `de`-Übersetzungen 8 → 8; zweiter Lauf „Gelöscht: 0“. Wiederaufnahme nach abgebrochenem Lauf geprobt (113 → 0).
- **2026-12-11** — `pugling-reviewer`: 🟡 Skript löschte jeden unbenutzten `de`-Eintrag (auch von Hand angelegte/getaggte, Cascade auf Tags/Bildwahl) → Kandidat nur noch, wenn `targetLanguage|word` ein Satzpaar einer `de`-Übersetzung ist, getaggt bleibt. Rote Probe: alte Regel „Gelöscht: 114“, Hand-Eintrag #1764 → 404; neue Regel „Gelöscht: 113“, #1764 bleibt. Zähler 1. Dazu 🟢 ohne Zählung: `isOwn` vor dem ersten `PUT`, Meldungstext.
- **2026-12-11** — Rollengang-Ersatz: Creator = Integrationstest + Skriptlauf an der Kopie; Vater/Sohn Regressionszeugen über die volle Suite. Ungeprobt: der Abbruch des Skripts gegen einen Server ohne B-649 (harmlos, siehe Skriptkopf).
- **2026-12-11** — `wartet_auf` Vater: Reihenfolge 1. Branch gemergt und Heimnetz-Server mit B-649 gestartet, 2. `pwsh scripts/uebersetzungssaetze-aus-dem-speicher-2026-12-11.ps1` (fragt die PIN, sichert vorher). Danach AK 1 an der echten DB nachsehen und `abgenommen`.
- **2026-12-16** — Vater gibt den Datenlauf frei; er läuft über `scripts/datenlauf-2026-12-16.ps1` (Sicherung, Vorprüfung, PIN einmal), vom Vater am Heimnetz-Server auszuführen. `wartet_auf` bleibt, bis der Lauf bestätigt ist.
