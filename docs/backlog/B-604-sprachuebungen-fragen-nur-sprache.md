---
tags: [typ/story, status/abgenommen, bereich/katalog, rolle/creator, lerntechnik/vokabeln]
aliases: [Keine Sachfragen, Nur Sprache abfragen, Keine Satzantworten]
status: abgenommen
prio: P2
art: Wunsch
groesse: M
wo: beides
migration: nein
vertragsbruch: nein
quelle: "Vater im Chat 2026-11-16: Fragen nach der Farbe der U-Bahn in England oder nach Städten in Frankreich, Antworten teils ganze Sätze – beim Vokabellernen irrelevant"
grund: ""
ersetzt_durch: []
wartet_auf: ""
nachgeschaut: "2026-12-01"
---

# B-604 · Sprachübungen fragen nur Sprache ab: keine Sachfragen, keine Sätze als Antwort

Manche Übungen im Sprachbereich stellen Sachfragen aus der Landeskunde des Lehrwerks statt Sprachfragen,
zum Beispiel nach der Farbe der U-Bahn in England oder nach Städten in Frankreich. Die erwarteten Antworten
sind teils ganze Sätze. Wer so eine Frage nicht beantworten kann, scheitert an Sachwissen, nicht an der
Sprache. Eine getippte Satzantwort fällt bei binärer Wertung schon an einem Tippfehler durch, und das trifft
Friedrich mit seiner LRS besonders ([Vokabeltest-Format](B-524-vokabeltest-wie-in-der-schule.md)).

Vorgeschlagene Regel für Creator und KI-Creator: **Die Antwort ist ein Eintrag der Wortliste der Unit**, also
ein Wort oder eine feste Wendung, so wie sie in der Liste steht. Ganze Sätze dürfen nur den Kontext liefern,
etwa im Lückentext, aber nicht die Antwort sein. Eigennamen, die selbst Vokabel sind (*la Manche*,
*l'Angleterre*), bleiben erlaubt; gefragt wird dann nach dem Wort, nicht nach Erdkunde.

## User Story

Als **Lernender** (Friedrich, Theodor) möchte ich in einer Sprachübung nur Sprache gefragt werden – ein Wort
oder eine Wendung der Wortliste –, damit ein Fehler heißt „das Wort kannte ich nicht“ und nicht „das wusste
ich über England nicht“ oder „ich habe in einem langen Satz einen Buchstaben vertippt“.

Als **Creator** (Vater, Lehrer, KI-Creator) möchte ich eine klare Regel, was in eine Sprachübung gehört, damit
meine Übungen sie nicht versehentlich brechen.

## Ist-Stand am Code

Recherchiert am 2026-11-19 gegen `47791819`. Die echte `pugling.db` wird in diesem Lauf nicht angefasst – welche
Bestandsübungen betroffen sind, ist darum **nicht geprüft** (Übung 40 und die U-Bahn-Frage: nicht gefunden, nicht
nachgesehen; `raw/` ist gitignored).

- **Die Landeskunde-Zuordnung wird von einer Anleitung verlangt.** Der Skill `lehrwerk-aufbereiten` sagt für
  `uebungen.json`: „… Wendungen als `translation`, Landeskunde als `matching`“
  (`.claude/skills/lehrwerk-aufbereiten/SKILL.md:169`–`:170`). Das ist die naheliegende Quelle von „Orte in
  Frankreich, Belgien und der Schweiz“. Der Lader prüft bei `matching` nur die Form
  (`.claude/skills/lehrwerk-aufbereiten/laden.py:43`: Felder `instruction`, `pairs`, `left`, `right`); ein Abgleich
  der Paare mit der Wortliste der Unit ist dort **nicht gefunden** (`laden.py` nennt die Wortliste nur in
  Warnungen zu Zeilenzahl und Hinweisen, `:219`).
- **Der KI-Creator erzeugt Zuordnung und Lesetext gar nicht.** Registriert sind vier Strategien
  (`backend/Pugling.Agent.Creator/Program.cs:114`–`:117`: `Vocabulary`, `Cloze`, `Translation`, `Grammar`). Sachfragen
  über `Matching`/`Reading` kommen also von Hand, aus dem Lader oder aus dem Seed, nicht vom Agenten.
- **Wo der Agent die Wortliste erzwingt – und wo nicht.** Nur im Schultest-Lückentext: jede Lücke muss ein Wort der
  Liste tragen, sonst Verstoß (`ClozeStrategy.cs:90`–`:99`, `:145`–`:160`). Im gewöhnlichen Lückentext verlangt
  `CoversRequiredWords` nur, dass Pflichtwörter vorkommen (`DraftRules.cs:94`–`:109`), nie, dass alles aus der Liste
  stammt. Die Übersetzungsübung hat **Sätze als Antwort by design** (`TranslationStrategy.cs:30`–`:34`: „kurze,
  vollständige Sätze“, `target` ist der Satz) und prüft die Wortliste nur als Vorkommen im Ausgangssatz
  (`:50`, `exact: false`). Dass eine Frage eine Sach- und keine Sprachfrage ist, kann keine dieser Prüfungen sehen.
- **Der Server kennt die Regel nicht.** `MatchingExerciseType.Check` vergleicht die rechte Spalte als Text
  (`backend/Pugling.Api/Exercises/BuiltInExerciseTypes.cs:453`–`:463`), ohne Länge, Wortzahl oder Bezug zu einer
  Wortliste. Die rechte Spalte einer Zuordnung ist dort frei – auch der Seed nutzt sie für Bundesland → Hauptstadt
  (`backend/Pugling.Api/Data/Seed.cs:1375`), also genau eine Sachfrage, nur auf Deutsch.
- **Verwandt, aber anderes Problem:** [B-626](B-626-antwort-verlangt-mehr-als-die-vokabel.md) (geschätzt) befreit
  die Antwort von Platzhaltern wie „sth.“ – gleiche Wunde, andere Ursache; [B-596](B-596-vokabeluebung-hoechstens-zehn-vokabeln.md)
  (idee) begrenzt die Größe einer Vokabelübung. B-460 (abgenommen) hat den Agenten für Lückentext und Vokabeln
  deterministisch an die Wortliste gebunden; B-604 verlängert das nicht, es betrifft die Typen daneben.
- Ein Hinweis aus dem Briefing steht schon im Prompt: „Wortschatz und Satzbau passen zu Alter und Klassenstufe“
  (`backend/Pugling.Agent.Creator/Drafting/DraftPrompts.cs:51`) – eine Regel gegen Sachfragen **nicht gefunden**.

## Die echte Lücke

Es sind **zwei Regeln**, und nur eine ist maschinell prüfbar:

1. **Die Antwort ist ein Wortlisten-Eintrag** – prüfbar, aber nur dort, wo es eine Wortliste und eine Antwortspalte
   gibt (Zuordnung rechts, Vokabel, Lückentext-Lücke). Heute erzwingt das nur der Schultest.
2. **Keine Sachfragen** – ein Inhaltsurteil, das C# nicht fällen kann (die Farbe der U-Bahn ist grammatikalisch
   unauffällig). Hier hilft nur ein Regeltext an der Stelle, die die Übungen entstehen lässt: der Skill-Text
   (`SKILL.md:169`) und der Prompt-Block des Agenten.

Die eigentliche Quelle der Beispiele ist wahrscheinlich eine **Anleitung** (Landeskunde als Zuordnung), kein Defekt des
Agenten – und die Regel „Satz als Antwort“ widerspricht dem Zweck des Typs `Translation`, wenn man sie wörtlich nimmt.

## Offene Punkte

1. ~~**Wo gilt die Regel: als Regeltext, als Server-Prüfung, oder beides?**~~ → Entscheidung 1.
2. ~~**Gilt „kein Satz als Antwort“ auch für `Translation`?**~~ → Entscheidung 2.
3. ~~**Was wird aus der Landeskunde-Zuordnung?**~~ → Entscheidung 3.
4. ~~**Bestand.**~~ → Entscheidung 5.
5. ~~**Soll der Lader warnen?**~~ → Entscheidung 4.
6. ~~**Abgrenzung zu B-626.**~~ → Entscheidung 6.
7. ~~**Erreicht die Regel den Vater im Web-Editor?**~~ (beim Grillen gegen die zweite User Story gerechnet) → Entscheidung 1.

## Entscheidungen

*Stellvertretend entschieden im Vorbereitungslauf 2026-11-19 (Sonnet), unbestätigt.*

1. **Die Regel steht als Text an den Stellen, an denen Übungen entstehen – nicht als Server-Prüfung.** Das sind der
   Skill (`SKILL.md:169`), der Systemprompt des Agenten (`DraftPrompts.System`, `DraftPrompts.cs:40`–`:55`, bisher acht
   Regeln) und **eine Hilfezeile im Vater-Editor** (`frontend/src/lib/fieldHelp.ts`, `FIELD_HELP`, die zentrale Stelle
   aller „ⓘ“-Texte). Begründung: Eine Server-Prüfung der rechten Zuordnungsspalte bräche legitime Übungen – der Seed
   fragt „Bundesland → Landeshauptstadt“ (`Seed.cs` um `:1375`, Typ `Matching`) –, und C# kann „Wendung“ nicht von
   „Satz“ und „Sachfrage“ nicht von „Sprachfrage“ unterscheiden (nur die erste der beiden Regeln ist maschinell
   prüfbar, siehe „Die echte Lücke“). Die Hilfezeile kommt dazu, weil die zweite User Story den Vater als Creator
   nennt: ohne sie erreichte die Regel nur den Agenten und die Anleitung, nicht den Vater, der im Web-Editor von Hand
   anlegt. **Verworfen:** Server-Prüfung (bricht den Seed-Fall) und „nur Skill und Prompt“ (lässt den Vater ohne
   Regel). **Ausgeschlossen:** dass eine Hand-Übung des Vaters mit Sachfrage abgelehnt wird – sie bleibt möglich, die
   Regel ist ein Hinweis, kein Tor. **Kosten:** drei Textstellen, die auseinanderlaufen können; an welchem Feld des
   Editors die Hilfezeile hängt, wird beim Schätzen gezählt (die Editor-Felder sind in diesem Lauf nicht gelesen).
2. **Der Typ `Translation` behält Sätze als Antwort.** Dort heißt die Regel „Sprachfrage statt Sachfrage“: der
   Ausgangssatz enthält ein Wort der Unit (das prüft `DraftRules.CoversRequiredWords` bereits,
   `TranslationStrategy.cs:50`). „Antwort = Wortlisten-Eintrag“ gilt für `Vocabulary`, `Matching` und
   Lückentext-Lücken. Begründung: Der Typ **ist** die Satzübersetzung (`TranslationStrategy.cs:30`–`:34`: „kurze,
   vollständige Sätze“); eine Regel „kein Satz“ löschte ihn. **Verworfen:** die Regel auf alle Typen ausdehnen.
   **Ausgeschlossen – und das trifft die User Story:** der Satz „ich habe in einem langen Satz einen Buchstaben
   vertippt“ bleibt für Übersetzungsübungen möglich, denn die Wertung bleibt binär; `AnswerGrader.IsMisspelled`
   (`AnswerGrader.cs:47`) ist nur Anzeige und ändert nichts an der Wertung. Dass das Tippfehler-Problem dort bleibt, löst
   diese Story nicht; das ist die Sache von B-624 (Akzentfehler zählt halb), nicht dieser Regel. **Kosten:** die User
   Story ist für einen Typ nur teilweise erfüllt; Theodors Schulformat („deutsche Vorgabe ganz übersetzen“) braucht den
   Satz aber genau so.
3. **Die Anleitung ändert die Landeskunde-Zeile, statt Landeskunde zu verbieten.** `SKILL.md:169`–`:170` lautet künftig
   „… Wendungen als `translation`, feste Wendungen und Eigennamen **aus der Wortliste** als `matching`“. Landeskunde
   bleibt als Stoff (`topics`, Lesetext) erhalten, wird aber nicht abgefragt. Begründung: Der Lader prüft bei `matching`
   nur die Form (`laden.py:43`), und die Zeile im Skill ist die naheliegende Quelle der Beispiele. **Verworfen:** die
   Landeskunde ganz aus dem Skill streichen (verliert Kontext, den das Buch trägt). **Ausgeschlossen:** eine
   Landeskunde-Abfrage, die der Vater ausdrücklich will – dann legt er sie von Hand an (Entscheidung 1). **Kosten:**
   `lehrwerk-aufbereiten` liefert für künftige Bücher keine Landeskunde-Übungen mehr.
4. **Der Lader warnt als `Hinweis`, nicht als `FEHLER`.** `check(book, words, exercises)` (`laden.py:157`) kennt die
   Wortliste je Unit (`words[nr]`, Spalten `wort`/`uebersetzung`, `laden.py:193`–`:200`). Steht eine Seite eines
   `matching`-Paares weder als Wort noch als Übersetzung noch als eine Bedeutung der Übersetzung in der Liste der Unit
   (verglichen über `graded()`, `laden.py:106`), kommt ein Hinweis. Begründung: Die Regel bleibt sichtbar, ohne die
   legitime Ausnahme zu sperren (Eigennamen, Formen in Grammatik-Zuordnungen). **Verworfen:** `FEHLER` (Grammatik-
   Zuordnungen wie Infinitiv ↔ Form stehen nicht in der Wortliste). **Kosten:** Hinweis-Rauschen bei Grammatik-
   Zuordnungen; der Vater liest die Hinweise ohnehin (`laden.py:576`).
5. **Der Bestand wird nicht umgeschrieben, sondern read-only aufgelistet – als einmalige Handarbeit, nicht als Bau der
   Story.** Der Entwickler listet per lesendem API-Abruf (kein Schreibzugriff) die Zuordnungen und Übersetzungen, deren
   Antwort in keiner Wortliste der Unit steht, und legt die Liste dem Vater vor. Begründung: Umschreiben risse
   Item-Ids und Leitner-Stand an den Karten. **Verworfen:** automatisches Umschreiben. **Ausgeschlossen – gegen die
   User Story gerechnet:** Friedrich und Theodor bekommen die betroffenen Bestandsfragen weiter, bis der Vater die Liste
   abgearbeitet hat; die Story ist für **neu** angelegte Übungen erfüllt, für den Bestand erst nach der Entscheidung des
   Vaters. **Kosten:** eine Handarbeit ohne Test; sie wird im `## Verlauf` belegt, nicht durch ein Tor.
6. **B-604 und B-626 bleiben getrennt.** B-626 räumt Platzhalter („sth.“) aus der Antwort, B-604 begrenzt, *was gefragt
   wird*. Beide Verlaufszeilen verlinken einander. **Verworfen:** zusammenlegen (andere Ursache, andere Stelle, B-626 ist
   schon geschätzt). **Kosten:** zwei Stories am selben Satz „die Antwort ist die Vokabel“; wer eine ändert, liest die
   andere mit.

## Akzeptanzkriterien

Je Kriterium die Änderung, die es rot macht.

1. `SKILL.md` verlangt keine Landeskunde-Abfrage mehr als `matching` und nennt die Wortlisten-Regel. *Rot, wenn:* die
   Zeile „Landeskunde als `matching`“ wieder in `SKILL.md` steht – ein neuer Fall in
   `.claude/skills/lehrwerk-aufbereiten/test_laden.py` liest die Datei und prüft beides (der alte Text fehlt, „aus der
   Wortliste“ steht da).
2. `DraftPrompts.System` enthält die Regel „Sprachfrage statt Sachfrage“ und „die Antwort einer Vokabel- oder
   Lückentext-Aufgabe ist ein Wort oder eine feste Wendung der Wortliste“, mit dem Zusatz, dass Übersetzungsaufgaben
   Sätze verlangen dürfen. *Rot, wenn:* jemand die Regel aus `DraftPrompts` entfernt – ein Fall in `CreatorAgentTests`
   liest `chat.LastMessages[0].Text` (wie `CreatorAgentTests.cs:95`) und sucht beide Satzteile.
3. `laden.py --pruefen` meldet einen `Hinweis`, wenn eine Seite eines `matching`-Paares in der Wortliste der Unit fehlt,
   und schweigt, wenn alle Paare dort stehen. *Rot, wenn:* `test_laden.py` ein Paar „Orte“ ohne Wortlisten-Treffer
   prüft (`laden.check(book, words, [e])`) und keinen Hinweis findet, **oder** ein Paar aus der Liste einen Hinweis
   auslöst.
4. Die Übersetzungsübung des Agenten verlangt weiter Sätze als Antwort. *Rot, wenn:* `TranslationStrategy` einen
   mehrwortigen `target` als Verstoß meldet – das ist **keine** Absichtserklärung mehr: `CreatorAgentTests`
   (`Eine_Uebersetzung_mit_Null_Alternative_entsteht_ohne_sie`, um `:1094`) legt drei Übersetzungen mit
   Satz-`target` an und erwartet `Assert.Empty(outcome.Violations)` – eine Satz-Regel in `TranslationStrategy` färbt ihn rot.
5. Der Vater-Editor zeigt die Hilfezeile „Sprachfrage statt Sachfrage“ am Feld „Rechts“ der Zuordnung. *Rot, wenn:*
   `FIELD_HELP` den Eintrag nicht führt – ein Fall in `frontend/src/lib/fieldHelp.test.ts` prüft den Text (Vorbild dort:
   `FIELD_HELP.pointsGoalMet.text`) –, **oder** das Feld „Rechts“ ohne `topic` gerendert wird – ein Fall in einer neuen
   `frontend/src/vater/ZuordnungHilfe.test.tsx` rendert `ConfigEditor type="Matching"` (Vorbild: `BirkenbihlSprachen.test.tsx`)
   und sucht den Hinweisknopf an der ersten Zeile.
6. Eine Liste der Bestandsübungen, deren Antwort in keiner Wortliste der Unit steht, liegt dem Vater vor (read-only).
   **Absichtserklärung:** kein Code, der rot werden könnte – der Beleg ist die Verlaufszeile mit der Liste.

## Schätzung

**Größe: M** — wie der Batch-Pfad im `MediaSelector`: kein einzelner großer Eingriff, aber vier Stellen mit je eigenem
Test (Skill-Text, Prompt, Lader-Warnung, Editor-Hilfe), dazu eine Handarbeit am Bestand. Keine davon trägt Logik im
Spielpfad.

- **`migration: nein`** — kein Schema berührt; Regel und Hinweis sind Text, die Wortlisten-Prüfung liegt im Python-Lader.
- **`vertragsbruch: nein`** — nachgesehen: nichts in `Pugling.Contracts`; `DraftPrompts` ist ein `const string` im
  Agenten, `FIELD_HELP` reine Frontend-Konstante, `laden.py` liest nur.
- **`wo: beides`** — Backend zuerst: der Agent-Prompt (`backend/Pugling.Agent.Creator/Drafting/DraftPrompts.cs`) und
  `CreatorAgentTests` in `Pugling.Api.Tests`. Dann Skill und Lader (Python, `.claude/skills/lehrwerk-aufbereiten/`), zuletzt
  die Editor-Hilfe im Frontend.

### Risiken

- **Drei Textstellen laufen auseinander** (Entscheidung 1): keine mechanische Klammer. AK 1, 2 und 5 prüfen je ihre Stelle
  auf die Kernsätze, nicht auf Gleichlaut.
- **Prompt-Länge:** `SystemFor` hängt `System` hinter Persona und Didaktik des Profils (`DraftPrompts.cs:19`–`:33`); eine
  neunte Regel verlängert jeden Aufruf. Kleine Modelle (Ollama) verlieren bei langen Prompts Regeln – die Wirkung auf die
  Qualität ist **nicht gemessen**, der Test sichert nur, dass der Text da ist.
- **Hinweis-Rauschen im Lader** (Entscheidung 4): Grammatik-Zuordnungen stehen nicht in der Wortliste. Die Wortliste kann
  fehlen (`words` ist dann leer, wie im bestehenden Test `laden.check(book, {}, [e])`): ohne Liste der Unit **kein** Hinweis,
  sonst warnte jede Zuordnung.
- **Bestandsliste (AK 6)** braucht die laufende echte DB; ein lesender API-Abruf, nie ein Schreibzugriff, nie eine zweite
  Instanz auf :5200 (Heimnetz). Die Liste ist Handarbeit des Entwicklers beim Bau, kein Code.

### Angriffsplan

1. **Backend:** Regel 9 in `DraftPrompts.System` („Sprachfrage statt Sachfrage“, Antwort = Wort/Wendung der Wortliste für
   Vokabel, Zuordnung, Lückentext-Lücke; Übersetzung darf Sätze) und der Test in `CreatorAgentTests` (AK 2, 4).
2. **Skill:** Zeile `SKILL.md:169`–`:170` ändern; `test_laden.py` liest die Datei (AK 1).
3. **Lader:** Hinweis in `check()` für `matching`-Paare, über `graded()` gegen `wort`, `uebersetzung` und deren Bedeutungen
   (Aufteilung wie bei `meanings`, `laden.py:215`), nur wenn die Unit eine Wortliste hat (AK 3).
4. **Frontend:** `FIELD_HELP.answerIsWord` (Titel „Sprachfrage statt Sachfrage“) und `topic` am Feld „Rechts“ des
   `Matching`-Zweigs (`exerciseConfig.tsx:703`), erste Zeile (AK 5).
5. **Bestand:** read-only Liste der Zuordnungen/Übersetzungen ohne Wortlisten-Treffer, in die Verlaufszeile (AK 6).
6. `dotnet build Pugling.sln` und `dotnet format Pugling.sln`; `./node_modules/.bin/vitest` für die beiden Frontend-Tests.

### Testweg

- `CreatorAgentTests` (`backend/Pugling.Api.Tests/CreatorAgentTests.cs`) – neuer Fall: `chat.LastMessages[0].Text` enthält
  beide Satzteile (AK 2); der vorhandene Fall mit Satz-`target` bleibt grün (AK 4). Rot: Regel aus `DraftPrompts` löschen.
- `.claude/skills/lehrwerk-aufbereiten/test_laden.py` – Fälle für SKILL.md-Text (AK 1) und Hinweis bei fehlendem/vorhandenem
  Treffer (AK 3). Rot: je die Änderung aus der AK-Zeile.
- `frontend/src/lib/fieldHelp.test.ts` und neue `frontend/src/vater/ZuordnungHilfe.test.tsx` (AK 5).
- Kein E2E nötig: der Editor-Hinweis ist ein bestehender Mechanismus (`InfoHint`, `e2e/feldhilfe.spec.ts` prüft ihn je Feld);
  wer ihn dort ergänzen will, hängt an der Plan-Seite, nicht am Katalog-Editor – nicht gelesen, daher kein Kriterium.
- Vor der Abnahme: `pugling-reviewer` und `frontend-reviewer`; Rollengang als Vater im Editor (Hinweis erscheint am Feld).

## Verlauf

- **2026-11-16** — angelegt aus dem Chat mit dem Vater (Regeln für den Creator).
- **2026-11-19** — ausformuliert (Vorbereitungslauf, Sonnet): Quelle der Landeskunde-Zuordnung ist die Anleitung
  `SKILL.md:169`; der Agent erzeugt `Matching`/`Reading` nicht; zwei Regeln, nur eine maschinell prüfbar; Bestand in
  der echten DB nicht geprüft.
- **2026-11-19** — gegrillt (Vorbereitungslauf, Sonnet, stellvertretend, unbestätigt): Regel als Text an Skill,
  Agent-Prompt und Vater-Editor statt als Server-Prüfung; `Translation` behält Sätze; Lader warnt nur; Bestand nur
  gelistet. Verwandt: [B-626](B-626-antwort-verlangt-mehr-als-die-vokabel.md).
- **2026-11-19** — geschaetzt (Vorbereitungslauf, Sonnet): M, beides (Backend zuerst), keine Migration, kein
  Vertragsbruch; AK 4 ist keine Absichtserklärung (`CreatorAgentTests` hat Satz-`target`); AK 5 am Feld „Rechts“.
  `wartet_auf` bleibt.
- **2026-11-19** — Entscheidungen 1 bis 6 bestätigt. Stellvertretend auf Anweisung des Nutzers („nimm für alle Fragen deine Empfehlung“): die Empfehlung der Sonnet-Entscheidungen wurde übernommen.
- **2026-12-01** — Nachtlauf Abend ([Protokoll](../pm-sitzung-2026-12-01-nachtlauf-abend.md)), Sprint B: **gebaut** an den vier Stellen der
  Entscheidung 1. Keine Migration, kein Vertragsbruch.
  - AK 1 → `test_laden.py`, `Sprachfrage.test_skill_fragt_keine_landeskunde_ab` (alte Zeile fehlt, „**aus der Wortliste** als `matching`“
    und „Sprachfrage statt Sachfrage“ stehen da); P6 (alte Zeile in `SKILL.md:170` zurück) → rot.
  - AK 2 → `CreatorAgentTests.Der_Systemprompt_fragt_Sprache_statt_Sachwissen` liest die Systemnachricht eines echten Entwurfsaufrufs
    (`chat.History[0]`), nicht die Konstante. Regel 10 in `DraftPrompts.System`. D1 (Überschrift weg, `DraftPrompts.cs:60`), D2 („der
    Wortliste“ weg, `:62`), D3 (Satz-Ausnahme weg, `:63`) → je rot.
  - AK 3 → `test_laden.py`: Sachfrage ohne Worttreffer gibt genau einen Hinweis (P1 Prüfung aus → rot), Paare aus der Liste schweigen –
    auch über eine Bedeutung („der Ort“ aus „die Stadt, der Ort“) und eine andere Schreibweise („La ville.“) (P4 ohne `graded` → rot,
    P5 ohne Bedeutungen → rot), eine fehlende Seite reicht (P3 nur `left` → rot), ohne Wortliste kein Hinweis (P2 → rot). `laden.py`:
    `wordlist_entries` und der Hinweis in `check()`; Python 15/15.
  - AK 4 → bestehend `CreatorAgentTests.Eine_Uebersetzung_mit_Null_Alternative_entsteht_ohne_sie` (Satz-`target`, `Assert.Empty(Violations)`),
    im Lauf grün; kein eigener Mutant (eine Satz-Regel in `TranslationStrategy` ist keine Ein-Zeilen-Änderung) – benannt, nicht gemessen.
  - AK 5 → `FIELD_HELP.answerIsWord` (`fieldHelp.test.ts`, F3 Satz-Ausnahme weg → rot) und `ZuordnungHilfe.test.tsx`: der Hinweis hängt an
    „Rechts“ der **ersten** Zeile (F1 `topic` weg → rot) und bei drei Paaren genau einmal (F2 `topic` an jeder Zeile → rot). Vitest 12/12.
  - AK 6, Absichtserklärung, read-only an der Kopie der echten DB (`:5206`-Kopie, `sqlite` nur lesend): 9 Zuordnungen, 9 Übersetzungen.
    Die Vokabeln liegen im Store (Referenzen statt `front`/`back` im Config), darum hat das Lese-Skript keine Wortliste je Unit gefunden; die
    Liste ist von Hand eingeordnet. **Sachfragen (Landeskunde), dem Vater vorzulegen:** #17 „Unit 1 · Tube-Linien und ihre Farben“ (11 Farben),
    #18 „Unit 1 · Sehenswürdigkeiten in London“ (Satzantworten), #40 „Au début · Orte in Frankreich, Belgien und der Schweiz“, #95 „Unit 1 ·
    Australien in Zahlen und Fakten“, #104 „Unit 4 · Neuseeland in Fakten“, #162 „Unit 1 · Aboriginal people: Begriffe“ (deutsche
    Umschreibungen als Antwort). **Kein Fall dieser Story:** #7 „Bundesland → Landeshauptstadt“ (Seed, Entscheidung 1), #121 „Fragen mit -ne,
    nonne, num“ und #160 „Meinung äußern“ (Grammatik bzw. Wendungen), alle neun Übersetzungen (Sätze sind dort gewollt, Entscheidung 2).
    Nichts umgeschrieben (Entscheidung 5).
  - **Review `frontend-reviewer`:** keine Blocker. 🟡 der B-607-Kommentar stand nach dem Einfügen über `answerIsWord` → Eintrag davor
    verschoben, eigener B-604-Kommentar (ein Kommentar: ohne Zählung, Freigabe 11). 🟢 Wortlaut „darf ganze Sätze verlangen“ statt
    „verlangt“ (Test nachgezogen, F3b neu gemessen: rot). Bestätigt: der Bearbeiten-Dialog nutzt denselben `ConfigEditor`, Zeile 0 existiert immer.
  - **Review `pugling-reviewer` (Agent und Lader):** keine Blocker. 🟡 (1) „so wie es dort steht“ widersprach dem Lückentext (Formen wie
    *went*, Schultest `[patients] (patient)`) und Regel 9 → Regel 10 sagt jetzt: Vokabel/Zuordnung = Wort der Wortliste (falls genannt),
    eine Lücke fragt ein solches Wort **in der Form, die der Satz verlangt**. (2) Der Skill widersprach sich bei Grammatik-Lücken → „eine Lücke
    fragt ein Wort der Wortliste oder eine Form zum Grammatik-Schwerpunkt“. Beim Umschreiben fiel mein eigener Test rot (klein geschriebenes
    „nur“) – als Selbst-Fund mitgezählt. **Fund-Zähler Sprint B: 3.** 🟢 behoben ohne Zählung: Zusicherung „kein Sachwissen aus der
    Landeskunde“ ergänzt, Testkommentar „der Ort“, bekannte Fehlalarme des Lader-Hinweises (Artikel, Elision, Kernform nach Regel 9) im
    Kommentar benannt. 🟢 bewusst so gelassen: „nur Übersetzung darf Sätze“ gilt auch für `Grammar` (heute keine Satzantworten dort).
  - Nachprobe nach den Fixes: D2b `DraftPrompts.cs:62`, D3b `:64`, D4 `:60` („kein Sachwissen“), D5 `:62` (Form der Lücke) – 4 von 4 rot;
    Python P1–P6 an den verschobenen Zeilen (`laden.py:404`, `:404`, `:409`, `:410`, `:259`, `SKILL.md:170`) – 6 von 6 rot.
  - **Rollengang Vater/Creator** im echten Vater-Web gegen die Kopie der echten DB (Vite `:5179` mit `PUGLING_API_URL=:5206`, In-App-Browser,
    Desktop-Breite emuliert): Anmelden als Konto 1, „Neue Übung“, Typ „Zuordnung“ → genau ein „ⓘ“ an „Rechts“, Knopfname
    „Erklärung zu „Sprachfrage statt Sachfrage"“, das Popover zeigt den Text. „Jetzt weiß ich beim Anlegen, warum die Tube-Farben nicht
    hineingehören.“ Sohn: Zeuge (kein Pfad im Diff).
  - Verifikation: volle Suite Release **3051/3051, Exit 0** (zusammen mit B-1310), Vitest 1627/1627, `tsc -b` sauber, Python 15/15,
    `dotnet format --verify-no-changes` sauber. **Abgenommen.** Offen beim Vater: die Bestandsliste aus AK 6 (sechs Landeskunde-Zuordnungen).
- **2026-12-01** — Nachschau (Retro Sprint C): Regel 10 gegen `ClozeStrategy.cs:35-44` gelesen – der gewöhnliche Lückentext fragt Formen wie `[went] (go)`, Regel 10 verlangte für jede Lücke ein Wort der Wortliste. **Fund → [B-1311](B-1311-regel-10-sperrt-grammatik-luecken.md)**, im selben Lauf behoben.
- **2026-12-01** — Vater zum Bestand (Entscheidung 5): die sechs Landeskunde-Zuordnungen (#17, #18, #40, #95, #104, #162) werden **auf Vokabeln umgeschrieben** (dieselben Themen, Paar = Wort ↔ Übersetzung), nicht zurückgezogen; Positionen und Lernstand bleiben. Als eigene Story [B-1312](B-1312-landeskunde-zuordnungen-auf-vokabeln.md).
