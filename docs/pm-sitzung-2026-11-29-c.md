---
tags: [typ/protokoll, bereich/pm, bereich/katalog, lerntechnik/vokabeln, lerntechnik/birkenbihl]
---

# PM-Sitzung: Nachtlauf C – Vokabel- und Übungsinhalt

**Datum:** 2026-11-29  ·  **Moderation:** PM (autonomer Nachtlauf, Spur c)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Jede Vokabel trägt ihre Grammatik, und jedes Wort eines Birkenbihl-Textes hängt an einer Vokabel.
**Branch:** `claude/2026-11-29-c-f0c4db` (Worktree `.claude/worktrees/2026-11-29-c-f0c4db`), nichts gepusht.

## Runde 1 — Findung

Auftrag der Orchestrierungs-Sitzung: Spur c mit B-647, B-648, B-650, dann B-604 und B-596; alle stehen auf
`geschaetzt` und tragen ihre Entscheidungen (Freigabe 8 der Nachtlauf-Anleitung: baubar). Gesperrt sind B-1158 und die
Antwort-Verträge der Üben-/Test-/Turm-Endpunkte samt `ReviewOutcome`.

Prüfung am Code vor dem Bau:

- **B-647** hat zwei Hälften. Der Code-Teil (Vertrag, Prüfung, Filter, Tipp, Editor, Ladeweg) ist unbeaufsichtigt
  baubar. Der Datenteil verlangt die Stichprobe des Vaters vor dem Lauf gegen die echte DB (AK 5, 7, 8) und läuft
  darum nicht nachts. Geteilt: der Datenteil steht jetzt als [B-1220](backlog/B-1220-vokabelbestand-nachfuellen.md)
  auf `geschaetzt` mit `wartet_auf`.
- Der B-446-Tipp gehört zur **Karte** (`ContentItem.Hint`, Frageseite), nicht zum Antwort-Vertrag; die B-421-Wertung
  (`ArticleOptionalIn`) bleibt im Code unberührt. Damit stößt B-647 nicht an das Revier der B-1158-Sitzung.
- **B-648** baut auf B-647 auf (Grundform-Vorschläge brauchen `Verb`-Daten); die Faltung braucht es nicht. Der
  Datenlauf an Übung #3 (AK 6) bleibt wie bei B-647 hinter der Freigabe des Vaters.
- Für B-648 fehlte im Frontend jede Oberfläche für die Wort-Endpunkte (`…/sentences`, `…/words/{id}`): der
  Bearbeiten-Dialog zeigte für Birkenbihl nur einen Hinweis. Die Marke „unvollständig" (AK 4) und der
  Bestätigungsdialog (Angriffsplan 5) brauchen sie; das Panel ist darum Teil des Sprints.

## Sprint C1 — Ziel & Umfang

**Sprint-Ziel:** Als Creator lade ich eine Unit und lege einen Birkenbihl-Text an, und danach steht jedes geladene Wort
vollständig im Speicher, jedes glossierte Text-Wort hat eine Vokabel, und die übrigen zeigt der Editor als unvollständig.
**Umfang:** B-647 (Code-Teil), B-648 (Code-Teil).
**Entwickler-Brief:**

- *Quelle der Wahrheit:* `VocabularyGrammar` (neu) entscheidet „vollständig" und „Widerspruch"; `?incomplete=true` und
  das Speichern lesen nur dort. `StageMechanics` bleibt die eine Artikel-Tabelle (neu: `LeadingArticle`, `ArticlesOf`).
  Die Birkenbihl-Suche faltet nur auf der gespeicherten Seite (`StoredSpellings`).
- *Guards:* Widerspruch → `400 validation_error`, geprüft gegen den Stand **nach** dem PATCH, aber **vor** dem Ändern
  der verfolgten Entität (der Batch speichert spätere Einträge im selben Kontext). Grundform aus fremdem Sprachpaar →
  `invalid_reference`. Der Tipp erscheint weiter nur an Einträgen mit Nomen-Artikel (Risiko 2).
- *Migration:* keine (`Noun`/`Verb` sind JSON-Spalten, die Birkenbihl-Config ebenso).
- *Reihenfolge:* B-647 vor B-648; Vertrag, dann Dienst, dann Controller, dann Frontend, dann Ladeweg.
- *Testweg:* `VokabelVollstaendigTests` (neu), `VokabelTippTests` (umgeschrieben), `BirkenbihlDecodingServiceTests`,
  `BirkenbihlExerciseTests`, Komponententest `BirkenbihlWordEditor.test.tsx`, E2E `birkenbihl-unvollstaendig.spec.ts`
  und `vokabel-genitiv.spec.ts`.

## Iteration C1 — umgesetzt

**Backend (API-First).** `NounInfo` beschreibt das Lernwort und trägt `Genitive` (Vertragsbruch in der Bedeutung, wie
geschätzt). `VocabularyGrammar.IsIncomplete` ist Entscheidung 2: Nomen in fr/de/es/it mit Artikel, Genus, Plural; im
Englischen (und jeder anderen Sprache) nur der Plural; Latein Genitiv und Genus; Verb mit Angaben, gebeugte Form mit
Grundform; `Other` immer unvollständig. Der Filter lädt eine schmale Projektion der schon gefilterten Zeilen und grenzt
die Abfrage auf deren Ids ein. `ArticleConflict` weist `la …` mit `noun.article = le` ab (Elision `l'` passt zu le/la).
Der Tipp liest den deutschen Artikel aus der Übersetzung. Birkenbihl: Faltung (`la x`, `l'x`, `(to) x`, `to x`) nur auf
der Speicherseite, Grundform-Vorschlag aus Liste plus englischen Endungen, Verankern beim Anlegen/Ersetzen, Bestätigen
einer Form über `WordOverride.BaseForm`.

**Frontend.** Vokabel-Editor: Feld Genitiv, Beschriftung „Substantiv (Lernwort)", Zusammenfassung „Gen. …". Neues Panel
„Wort für Wort" im Bearbeiten-Dialog einer Birkenbihl-Übung; jede Zeile schreibt über ihren Endpunkt und lässt den Dialog
nachladen (sonst schickte „Übung speichern" die alte Config zurück, B-210).

**Ladeweg.** `laden.py`: zwölf Spalten (die alten sechs mit Warnung), `--pruefen` meldet jede Lücke je Sprache, jedes Wort
entsteht zuerst im Speicher (Grundform vor Form), die Wortlisten verweisen per `vocabularyId`. Probe: Probebuch mit fünf
Wörtern besteht, eine Kopie ohne Plural und mit fremder Grundform meldet genau die zwei Fehler.

**Verifikation.** Volle Suite vor dem Commit: 2831 von 2832 grün; der eine rote war ein eigener neuer Test mit falsch
sortierter Erwartung (`Dogs` vor `bark` ordinal), behoben, danach Birkenbihl-Filter 26/26 grün. Vitest 1551 gesamt, drei
rot in `ExerciseEditSpeichern.test.tsx` (das Panel las `config.sentences` einer Alt-Übung ohne Sätze) – behoben, danach
grün. E2E `birkenbihl-unvollstaendig.spec.ts` und `vokabel-genitiv.spec.ts` grün (je ein Fehler der Spec selbst vorher:
Teiltext „unvollständig" im Einleitungssatz, Route `/vater/vocab` mit Sprachpaar). Fund-Zähler des Sprints (Freigabe
11, strenge Lesart): 2 – der rote Bestandstest in `ExerciseEditSpeichern` (Code-Fix) und der rote eigene Test mit
falscher Sortierung. Die zwei E2E-Korrekturen zähle ich nicht: die Specs liefen zum ersten Mal, sie trafen das Produkt
nicht, sondern sich selbst.

Commits: `a57deef9` (B-647), `44985ba7` (B-648). Migration: keine.

## Runde 2 — Review und Halt

`pugling-reviewer` (Backend, Diff `d7568d4e..44985ba7`): Build 0 Warnungen, 2834 von 2834 grün an seinem Stand; keine 🔴,
fünf 🟡, sechs 🟢.

| Fund | Einstufung | Behandlung |
| --- | --- | --- |
| `ConfirmFormAsync` übernahm eine vorhandene Form einer anderen Grundform (oder ein Nomen, oder die Grundform selbst) und schrieb ihre Verbangaben um | 🟡 | behoben, Test `Fremd_Verknuepfte_Form_Wird_Nicht_Umgeschrieben`, Probe R2 rot |
| Der Wort-Endpunkt nahm jede Vokabel als Grundform (gebeugte Form, Nomen) | 🟡 | behoben (dieselbe Regel wie der Vorschlag), Theorie `Grundform_Muss_Eine_Grundform_Sein`, Probe R1 rot |
| Sichtbarer Tipp ändert sich (Risiko 2) | 🟡 | schon gemessen: 7 Seed-Einträge, keiner in einem aktiven Plan; nur Doku |
| `laden.py --pruefen` kannte den Artikel-Widerspruch nicht, der Lauf hätte mittendrin abgebrochen | 🟡 | behoben, Probe mit `la gare`/`le` meldet genau den einen Fehler |
| Faltung ohne typografischen Apostroph (`l’école`) | 🟡 | behoben, Fall in `Lookup_Findet_Eintrag_Mit_Artikel`, Probe R3 rot |
| Summaries `WordOverride`/`SetWord` | 🟢 | nachgezogen |
| „goes" prüft nur den Ausgangszustand | 🟢 | als Absichtserklärung beschriftet |
| Verankern faltet Großschreibung/Artikel nicht; `lower()`-Abgleich; `laden.py` vergleicht `baseFormId` nicht | 🟢 | zurückgestellt als [B-1221](backlog/B-1221-birkenbihl-verankern-faltet-nicht.md) |
| `BaseFormKey`-Fehler im Batch nach geänderter Entität | 🟢, vorbestehend | [B-1222](backlog/B-1222-vokabel-batch-patch-halb-angewendet.md) |

Rote Proben der Fixes (`mutant-probe.py`, Datei `mutanten-c1-fix.jsonl` im Lauf-C-Scratchpad, Debug, Filter Birkenbihl),
gemessen an `44985ba7 + Arbeitsbaum`:

| Mutante | Stelle | erwartet | gemessen |
|---|---|---|---|
| R1 | `ExerciseControllers.cs:633` (Grundform-Regel aus) | red | red |
| R2 | `ExerciseControllers.cs:689` (fremde Grundform nicht abweisen) | red | red |
| R3 | `BirkenbihlDecodingService.cs:123` (kein `l’`) | red | red |

Grundlinie nach dem Zurückspielen: grün.

**Halt.** Fund-Zähler des Sprints: 2 (vor dem Review) + 4 (🟡 mit Code-Änderung) = **6 > 5**. Nach Freigabe 3 (strenge
Lesart, Freigabe 11) endet der gesamte Lauf. Ich habe die vier bekannten 🟡 noch behoben, weil der Branch sonst bekannte
Fehler in den Merge trüge, und danach nichts Neues mehr angefangen. Nicht mehr gelaufen: `frontend-reviewer`, die
vorbereitete Mutanten-Probe über alle Fälle (`mutanten-c1.jsonl` mit 32 Backend-, `mutanten-c1-fe.jsonl` mit 5
Frontend-Mutanten, beide im Lauf-C-Scratchpad), der Rollengang an der DB-Kopie (`kopie-server.sh`, Port 5203). B-647 und
B-648 bleiben `in-arbeit` mit `wartet_auf`.

**Rollengang – ausgefallen**, benannt je Rolle:

- *Creator* (geänderte Ebene): nicht an der Kopie gegangen. Ersatzbeleg: E2E `birkenbihl-unvollstaendig.spec.ts` (Marke,
  Glosse, Grundform bestätigen) und `vokabel-genitiv.spec.ts` (Genitiv anlegen und nach dem Neuladen lesen), beide grün
  gegen einen frisch gestarteten Server auf 5203; `laden.py --pruefen` an einem Probebuch. Ein Mensch müsste noch: an einer
  echten Unit `laden.py` gegen eine Kopie laufen lassen und `?incomplete=true` lesen.
- *Vater, Sohn* (Regressionszeugen): kein Pfad ihrer Ebene im Diff außer dem Tipp auf Karten; dessen Wirkung auf die
  echten Pläne ist gemessen (0 betroffene Positionen aktiver Pläne). Volle Suite siehe Abschlussbericht.

## Retrospektive

**Nachschau:** nicht gelaufen – der Lauf endete am Zähler, bevor Step 8 dran war. Index: Nachgeschaut 605 von 657
abgenommenen.

Was die eigenen Tore durchgelassen haben: Beide Endpunkt-Funde (R1, R2) sind dieselbe Klasse – eine Regel, die die
**Vorschlagsseite** schon hielt (nur Verb/unbestimmt ohne eigene Grundform), fehlte an der **Schreibseite**, die einen
beliebigen Wert annimmt. Das ist die Sink-Regel aus `pm-loop` Step 4 („a self-reported claim must not move state"),
diesmal zwischen Vorschlag und Bestätigung. Dazu der Zähler: zwei der sechs Funde fielen beim ersten Lauf eigener neuer
Tests an, nicht im Review.

**Vorschlag (nur vorgeschlagen, Freigabe 3):** In den Entwickler-Brief eine Pflichtzeile „Jede Regel, nach der der Server
etwas **vorschlägt**, gilt auch beim **Bestätigen**; Test: die Bestätigung mit einem Wert, den der Vorschlag nie
liefert." Kein neues Tor. Bewusst ungedeckt bleibt die Frage, ob rote erste Läufe eigener Tests auf den Zähler gehören –
das ist eine Auslegung von Freigabe 11, die dem Vater gehört.

## Abschlussbericht

- **Stand:** angehalten nach Sprint C1 (Fund-Zähler 6 > 5). **Abgenommen: keine.** B-647 und B-648 gebaut und
  committet, `in-arbeit` mit `wartet_auf` (frontend-reviewer, Mutanten-Probe, Rollengang). Nicht begonnen: B-650, B-604,
  B-596, B-625.
- **Branch:** `claude/2026-11-29-c-f0c4db`, nicht gepusht, nicht nach `main` gemergt. Letzter Commit: siehe
  `git log -1` (Review-Fixes und dieses Log, nach `44985ba7`).
- **Tests:** volle Suite vor dem Review 2831/2832 (der eine rote eigene Test danach behoben); Testlauf des Reviewers
  2834/2834; nach den Review-Fixes Birkenbihl- und Vertragstests 32/32, **volle Suite am Endstand 2837/2837 grün** (Release, 9 m 50 s). Vitest
  1551 gesamt grün nach dem Fix; E2E 2/2 neue Specs grün.
- **Migrationen:** keine.
- **Neue Stories:** B-1220 (Datenteil von B-647, `geschaetzt`, wartet auf den Vater), B-1221, B-1222 (`idee`).
- **Offene Fragen an den Vater:**
  1. B-1220: Stichprobe je Buch und Freigabe des Nachfüll-Laufs gegen die echte DB (Wortart und Formen für rund 1.100
     Wörter); erst danach läuft auch der Datenteil von B-648 (Übung #3).
  2. Tipp (Risiko 2): Nach dem Merge zeigen die sieben Seed-Einträge einen anderen Tipp (`house` keinen mehr, die sechs
     französischen „die/das/der"). Keiner steckt in einem aktiven Plan. Einverstanden?
  3. Auslegung Entscheidung 2: Ein englisches Nomen gilt mit Plural als vollständig (kein lexikalischer Artikel, kein
     Genus). Passt das?
  4. Zählen rote **erste** Läufe gerade geschriebener Tests auf den Fünfer-Zähler (Freigabe 11)? Ohne sie stünde der Sprint
     bei 5 und wäre weitergelaufen.
