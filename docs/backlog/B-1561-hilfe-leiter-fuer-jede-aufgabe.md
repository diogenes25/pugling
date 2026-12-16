---
tags: [typ/story, status/in-arbeit, bereich/training, bereich/backend, rolle/student]
aliases: [Hilfe-Leiter, Hilfe bis zur Auflösung, Erleichterung für jede Aufgabe, Ich komme nicht weiter]
status: in-arbeit
prio: P1
art: Wunsch
groesse: ""
wo: beides
migration: ""
vertragsbruch: ""
quelle: Rückmeldung von Friedrich an den Vater, 2026-12-07 (Französisch, Grammatik- und Satzaufgaben)
unverifiziert: false
grund: ""
ersetzt_durch: []
wartet_auf: "Vater: Probe an der Arcade nach dem Heimnetz-Neustart; Heimnetz-Neustart, dann fünf Skript-Läufe mit PIN (Regelhinweise und Satz-Erklärungen je zwei Datendateien, Rechenwege Kapitel III)"
---

# B-1561 · Hilfe-Leiter für jede Aufgabe: Hilfe, noch eine Hilfe, Auflösung, weiter

Friedrich kommt bei Grammatik- und Satzaufgaben nicht weiter. Bei Vokabeln kann er sich die Aufgabe leichter
schalten (Buchstabenkästchen, Buchstaben sortieren, Auswahl); bei den anderen Aufgaben gibt es das nicht. Der Vater
will, dass er sich jede Aufgabe erarbeiten kann: Hilfe, noch eine Hilfe, am Ende die Auflösung mit Erklärung, dann die
nächste Aufgabe. Dasselbe Konzept soll für Mathematik gelten.

## Ist-Stand am Code

Gelesen am 2026-12-07 an `main` (`32a9e99e`).

| Übungstyp | Leichter schalten | Tipp vor der Antwort | Erklärung nach der Antwort | Aufgeben mit Auflösung |
|---|---|---|---|---|
| Vokabeln | ja, auf der Lernkarte: getippt → Kästchen → Buchstaben sortieren → Auswahl (`VocabularyExerciseType.cs:85`) | ja, kostet die halbe Basis (B-223) | wenn der Autor sie gepflegt hat | ja, nur auf der Lernkarte (`GaveUp`) |
| Lückentext | Leiter vorhanden (`BuiltInExerciseTypes.cs:199`), aber **nur in der Nacharbeit** (`EaseFrom`, `PositionPracticeController.cs:243`) | Übersetzung als bezahlter Tipp (B-1540 offen) | nein | nein |
| Regelaufgaben (Grammatik) | **nein** | nur wenn der Autor einen `RuleHint` gepflegt hat; kostet | derselbe `RuleHint` | **nein** |
| Übersetzung (ganze Sätze) | **nein** | **nein** – der Typ hat kein Feld dafür (`BuiltInExerciseTypes.cs:138`) | **nein** | **nein** |
| Rechenaufgaben | **nein** | nein | Rechenweg `Steps` nach einer falschen Antwort, wenn gepflegt (B-1551) | **nein** |
| Rechen-Drill, quadratische Gleichung, Lesen, Hören, Zuordnen, Liste | nicht im Einzelnen geprüft; keiner der Typen trägt eine Leiter (`EaseLadder` ist nur an Vokabeln und Lückentext überschrieben) | – | – | – |

Dazu drei Befunde:

- Der Knopf „Leichter“ erscheint nur, wo der Server `canEase` setzt (`SohnPractice.tsx:672`), also auf der
  Vokabel-Lernkarte und in einer Nacharbeit-Runde. In einer gewöhnlichen Lernrunde eines Lückentexts fehlt er.
- Einen Weg „ich weiß es nicht“ gibt es außerhalb der Lernkarte nicht. Das Kind muss etwas Falsches abschicken, um die
  Lösung zu sehen. Die Karte gilt dann als falsch und kommt in der Runde nicht wieder.
- Tipp und Erklärung hängen an Feldern, die der Autor füllen muss. Die Übungen aus dem Wochenendplan zum Contrôle
  tragen sie nur zum Teil; ob Friedrichs konkrete Aufgaben einen Tipp hatten, ist nicht geprüft.

## Die echte Lücke

Die Hilfe ist heute eine Eigenschaft einzelner Typen und einzelner Runden. Es fehlt eine Regel, die für **jede
geprüfte Karte** gilt: Es gibt immer eine nächste Hilfe, und die letzte Hilfe ist die Auflösung.

## Zielbild

Eine Leiter je Karte, vom Server geführt und gezählt, mit einem Knopf „Hilfe“ in der Arcade:

1. **Denkanstoß** – Regel oder Tipp in Worten (heutiger `Hint`/`RuleHint`).
2. **Leichtere Form** – dieselbe Aufgabe mit Stütze: Wortanfang und Länge, Buchstabenkästchen, bei Sätzen die Wörter
   zum Sortieren, zuletzt die Auswahl. Der Server leitet das aus der Lösung ab, der Autor muss nichts pflegen.
3. **Auflösung mit Erklärung** – die Lösung wird gezeigt, dazu das Warum (Regel, Rechenweg). Das Kind schreibt sie
   einmal ab, dann geht es weiter. Die Karte zählt nicht als gewusst und kommt am Ende der Runde noch einmal.

Für Mathematik heißt Stufe 2: der Rechenweg Schritt für Schritt (`Steps` zeilenweise aufgedeckt), Stufe 3 das Ergebnis.

Grenzen, die bleiben: Im Abschlusstest und in den Probeklausuren gibt es keine Hilfe (Entscheidung vom 2026-11-05,
B-544). Die Lösung verlässt den Server erst auf Anfrage, und jede Anfrage wird gestempelt (Muster `HintedOn`, B-223).

## Vorschlag für den Schnitt

| Etappe | Inhalt | Größe (grob) |
|---|---|---|
| 1 | **Auflösung als letzte Stufe für alle geprüften Karten:** Knopf „Ich komme nicht weiter“ → Lösung + Erklärung, abschreiben, Karte kommt am Rundenende wieder, keine Münzen, kein Kasten-Abstieg über „falsch“ hinaus. Verallgemeinert das `GaveUp` der Lernkarte. | M |
| 2 | **Leichter schalten in jeder Lernrunde des Lückentexts**, nicht nur in der Nacharbeit (`EaseFrom` öffnen). | S |
| 3 | **Leiter für Regelaufgaben und Übersetzung:** Wortanfang + Länge, Kästchen, bei Sätzen Wörter sortieren. Braucht je Typ eine `EaseLadder` und die Facetten dazu; Antworten mit mehreren Wörtern sind der schwierige Teil (heute gilt die Sortier-Stufe nur für Wörter mit 2–12 Buchstaben, B-634). | L |
| 4 | **Mathematik:** Rechenweg schrittweise vor der Antwort, dann Ergebnis. | M |
| 5 | **Inhalt nachziehen:** Erklärungen und Rechenwege für die Übungen, die die Söhne gerade spielen (KI-Creator oder von Hand); ein Feld `Explanation` an der Übersetzungs-Aufgabe. | M |

Etappe 1 allein löst „kann ich nicht“ für alle Typen und ist die kleinste Scheibe mit Wirkung. Etappe 2 ist fast
geschenkt, weil die Leiter schon gebaut ist.

## Fragen an den Vater

1. **Was kostet die Hilfe?** Heute halbiert der Tipp die Münzen der Karte. Vorschlag: Stufe 1 und 2 kosten wie heute
   die Hälfte, die Auflösung zahlt nichts. Oder soll die Hilfe ganz frei sein, damit er sie auch nimmt?
2. **Zählt eine Karte mit Auflösung für die Tagespflicht?** Vorschlag: ja, sobald sie beim Wiederkommen am Rundenende
   ohne Auflösung richtig ist; sonst bleibt sie für morgen offen, ohne Malus allein aus diesem Grund.
3. **Darf er sofort zur Auflösung springen, oder erst nach einem eigenen Versuch bzw. nach den Hilfen davor?**
   Vorschlag: erst nach Stufe 1 und 2 oder nach einem falschen Versuch.
4. **Reihenfolge:** erst Französisch (Etappen 1–3), dann Mathematik (4)? Die Mathearbeit ist am 16.12.

## Verlauf

- **2026-12-07** — angelegt aus der Rückmeldung von Friedrich; Ist-Stand am Code gelesen, Schnitt vorgeschlagen.
- **2026-12-07** — Freigabe des Vaters im Dialog: „Ja, Etappe 1“ nach den Vorschlägen zu den vier Fragen. `in-arbeit`.
  **Etappe 1 gebaut** (keine Migration, Vertrag additiv):
  - `PracticeCard.CanGiveUp`: jede geprüfte Karte einer Lernrunde, die nach einem Atom fragt – nicht die Lernkarte
    (eigener Ausweg), nicht die Mengen-Liste, nicht der Info-Modus (`PositionPracticeController.CanGiveUp`).
  - `ReviewDto.GaveUp` gilt jetzt auch dort: Fehlversuch ohne Text (Mitgeschicktes wird verworfen), Lösung und
    Erklärung bzw. Rechenweg im Ergebnis, keine Münzen, die Karte wird heute nicht mehr gewertet (`LastReviewedAt`)
    und hängt ans Rundenende (`RepeatsAtEnd`).
  - Arcade: Knopf „Ich komme nicht weiter“ unter der Antwortfläche; hat die Karte einen Tipp, erscheint er erst nach
    dem Tipp (Frage 3 – nur in der Oberfläche durchgesetzt, der Server verlangt die Reihenfolge nicht, weil das Aufgeben
    nichts zahlt).
  - Tests: `AufgebenTests.cs` (5 Fälle, fünf Mutanten je am eigenen Fall rot gemessen, Debug),
    `SohnPractice.test.tsx` „Aufgeben mit Auflösung“ (3 Fälle).
  **Abweichungen vom Vorschlag:**
  - *Abschreiben:* kein eigener Abschreib-Schritt im Blatt; die Karte kommt am Rundenende wieder und wird dort
    selbst geschrieben.
  - *Vokabeln:* das Aufgeben gibt es, aber ohne Wiederholung in der Runde – eine Wiederholung wäre dort eine Lernkarte
    (`StageAt`), die Runde im Client aber die getippte Karte. Der Karteikasten bringt das Wort wieder.
  - *Tagespflicht (Frage 2):* unverändert – die Pflicht einer Übung ohne Test misst die durchgespielte Runde
    (`PlayedRoundMeetsGoalAsync`); die angehängte Karte gehört jetzt zur Runde und muss mitgespielt werden.
  - *Nacharbeit:* Aufgeben möglich, aber ohne Anhängen – die nächste Runde ist ohnehin die Liste der offenen Aufgaben.
  **Offen:** Rollengang an der laufenden Arcade (live erst nach dem nächsten Heimnetz-Start mit diesem Stand), E2E-Spec, Etappen 2–5.
- **2026-12-07** — **Etappe 2 gebaut** auf Zuruf des Vaters („Mach weiter mit Etappe 2“), keine Migration, Vertrag
  unverändert (nur Beschreibungen):
  - „Mach's mir leichter“ gibt es jetzt in jeder Lernrunde eines Lückentexts, nicht nur in der Nacharbeit
    (`EaseFrom`: Typen mit `SupportsRemediation`). Eine Stufe, die nicht auf der Leiter steht, steigt bei der ersten
    Sprosse ein, wenn sie frei getippt wird (reiner Freitext, Wortkasten-Test): der erste Druck gibt Buchstabenkästchen,
    dann Buchstaben sortieren, dann die Auswahl (`PositionPlayService.EasierStage`). Der Wortkasten mit hinterlegten
    Wörtern ist selbst eine Hilfe und hat keine leichtere Form.
  - Eine leichter geschaltete Karte zahlt nichts und bewegt keinen Kasten (die Regel `eased` aus B-635 gilt
    unverändert); das Blatt sagt es dem Kind: „Mit Hilfe gelöst. Münzen gibt es, wenn du es allein schaffst.“
    **Abweichung vom Vorschlag zu Frage 1** (halbe Münzen): nichts statt der Hälfte, weil die Auswahl-Stufe sonst der
    billige Weg zu Münzen und durch die Kästen wäre. Die Karte bleibt fällig und kommt am nächsten Tag in ihrer
    eigenen Form wieder.
  - Tests: `RemediationPositionTests.cs` – drei Fälle neu bzw. umgeschrieben (Wortkasten-Wächter, Freitext wird
    leichter, Hilfe zahlt nichts; drei Mutanten rot gemessen, Release), `SohnPractice.test.tsx` „mit Hilfe gelöst“.
  **Nicht in dieser Etappe:** Vokabelkarten außerhalb der Lernkarte, Regelaufgaben und Übersetzung (Etappe 3).
- **2026-12-08** — **Etappe 3 gebaut** auf Zuruf des Vaters („Ja, Etappe 3“), keine Migration, Vertrag additiv
  (`PracticeCard.WordTiles`):
  - Regelaufgaben und Übersetzung tragen eine Leiter (`HelpLadderExerciseType`, Stufen `HelpStage`): frei getippt →
    **Wortanfänge** (Kästchen mit der Länge jedes Worts, der erste Buchstabe jedes Worts ab zwei Buchstaben steht da)
    → **Sortieren**. Sortiert werden bei einem Satz ab drei Wörtern die Wörter (neue Kacheln `WordTiles`), bei ein
    oder zwei kurzen Wörtern die Buchstaben (die vorhandenen Kacheln). Eine Antwort, die sich nicht sortieren lässt
    („l'école“), endet bei den Wortanfängen.
  - Die Hilfe kommt allein aus der Lösung; der Autor pflegt nichts. Sie zahlt nichts und bewegt keinen Kasten (Regel
    aus Etappe 2), das Blatt sagt „Mit Hilfe gelöst“.
  - `EaseFrom` gilt jetzt für jeden Typ mit Leiter außer dem mit Lernkarte (Vokabeln behalten ihre Leiter für die
    Lernkarte).
  - Eine Hilfe-Form lässt sich nicht als Stufe einer Position oder Übung setzen (`StageValidation`) – dort zahlte sie
    voll.
  - Arcade: `WordTiles.tsx` (antippen, Zurück, Neu anfangen), Arbeitsanweisung „Bring die Wörter in die richtige
    Reihenfolge“.
  - Tests: `HilfeLeiterTests.cs` (11 Fälle), Wächter in `AufgebenTests.cs` (Vokabelkarte bleibt ohne „leichter“),
    `WordTiles.test.tsx` (5 Fälle), `aufgabenform.test.ts`.
  **Abweichungen vom Vorschlag:**
  - *Keine Auswahl-Stufe:* für eine Regelaufgabe oder einen Satz gibt es keine gepflegten falschen Antworten; die
    anderen Aufgaben der Übung als Auswahl wären bei Sätzen keine echte Frage.
  - *Erstes Wort und Satzzeichen bleiben an den Wort-Kacheln sichtbar* (Großbuchstabe, Punkt). Das verrät Anfang und
    Ende des Satzes; auf der leichtesten Stufe, die nichts zahlt, ist das gewollt.
  - *Nur das Üben:* Test, Bonus-Training und Mischrunde kennen die Hilfe-Formen nicht (Entscheidung B-544 bleibt).
  **Offen:** Rollengang an der laufenden Arcade, E2E-Spec, Etappen 4–5.
- **2026-12-08** — **Etappe 4 gebaut** auf Zuruf des Vaters („Ja, Etappe 4“), keine Migration, Vertrag additiv
  (`PracticeCard.CanShowStep`/`ShownSteps`, `POST …/practice-sessions/{id}/step`):
  - Auf einer abgefragten Rechenaufgabe mit Rechenweg deckt „Zeig mir einen Schritt“ je Druck eine Zeile des
    Rechenwegs auf. Die letzte Zeile – nach dem Vertrag das Ergebnis – verlässt den Server vor der Antwort nie; ein
    Rechenweg aus einer Zeile hat darum keinen Schritt. Danach bleibt „Ich komme nicht weiter“ (Etappe 1), das
    Ergebnis und ganzen Rechenweg zeigt; der Knopf erscheint erst, wenn kein Schritt mehr offen ist.
  - Wie viele Schritte offen liegen, zählt der Server je Platz der Runde (`PracticeSession.EasedStages`, negativer
    Wert = Zahl der Schritte, keine Stufe). Damit gilt die Regel der leichter geschalteten Karte unverändert: keine
    Münzen, kein Kasten, „Mit Hilfe gelöst“.
  - Nur die aktuelle Karte, nur in der Lernrunde; Test, Info-Modus, Bonus-Training und Mischrunde kennen den Schritt
    nicht.
  - Tests: `RechenwegSchritteTests.cs` (7 Fälle), `SohnPractice.test.tsx` „Rechenweg Schritt für Schritt“.
  **Grenzen:**
  - Nur der Typ „Rechenaufgaben“ trägt einen Rechenweg. Rechen-Drill (erzeugte Aufgaben) und quadratische Gleichung
    haben keinen, also auch keine Schritte.
  - Die Hilfe ist so gut wie der gepflegte Rechenweg: eine Aufgabe ohne `Steps` bekommt nur die Auflösung. Welche der
    Mathe-Übungen der Söhne einen mehrzeiligen Rechenweg tragen, ist nicht geprüft (Etappe 5).
  **Offen:** Rollengang an der laufenden Arcade, E2E-Spec, Etappe 5.
- **2026-12-08 – Bestandsprüfung für Etappe 5** (echte `pugling.db`, nur lesend; aktive Pläne von Friedrich und Theodor):

  | Kind · Plan | Typ | Übungen | Aufgaben | davon mit Hilfe-Inhalt |
  |---|---|---|---|---|
  | Friedrich · 15 Französisch | Regelaufgaben | 18 | 235 | 133 mit Regelhinweis (6 Übungen vollständig) |
  | Friedrich · 15 Französisch | Übersetzung | 5 | 81 | 0 – der Typ hat kein Erklärungsfeld |
  | Friedrich · 16 Englisch | Regelaufgaben | 3 | 22 | 16 (2 Übungen vollständig) |
  | Friedrich · 19 Mathe | Rechenaufgaben | 4 | 50 | 0 – keine einzige trägt einen Rechenweg |
  | Theodor · 13 Englisch | Regelaufgaben | 1 | 16 | 0 |
  | Theodor · 13 Englisch | Übersetzung | 1 | 9 | 0 – kein Feld |
  | Theodor · 14 Latein | Regelaufgaben | 8 | 88 | 47 (keine Übung vollständig) |

  Lesart:
  - **Mathe:** Etappe 4 greift bei Friedrich heute nirgends – alle 50 Aufgaben (Übungen 142–145) sind ohne `Steps`.
    Er bekommt dort nur „Auflösen“. Das ist die größte Lücke.
  - **Französisch-Regelaufgaben:** ganz ohne Hinweis sind die acht älteren Übungen 39, 44, 45, 47, 55, 56, 148, 149
    (76 Aufgaben); die Révision-/Leicht-Übungen der Unité 5 sind vollständig, die beiden Probeklausuren je 21 von 30.
  - **Übersetzung:** 90 Sätze ohne Erklärung; dafür fehlt erst das Feld (`Explanation` an `TranslationItem`).
    Wortanfänge und Wort-Kacheln (Etappe 3) wirken dort trotzdem.
  - **Lückentext** braucht keinen gepflegten Inhalt: die leichteren Formen (Etappe 2) kommen aus der Lösung selbst.
  - Die leichteren Formen und „Auflösen“ gelten überall; es fehlt nur der erklärende Text bzw. der Weg.
- **2026-12-08 – Etappe 5, Teil Französisch (vorbereitet, nicht eingespielt):** Für die 102 Regelaufgaben ohne Hinweis
  in Plan 15 (Übungen 39, 44, 45, 47, 55, 56, 148, 149 ganz; 165, 166, 180, 181 zum Teil) steht je ein Regelhinweis in
  `scripts/regelhinweise-franzoesisch-2026-12-08.json`; `scripts/regelhinweise-franzoesisch-2026-12-08.ps1` spielt sie
  über die API ein (Vorprüfung am Wortlaut, Sicherung, Vollersatz, Nachprüfung). Der Hinweis nennt die Regel, nicht die
  Lösung – er ist auch der Tipp **vor** der Antwort.
  **Probe an einer Kopie der echten Datenbank** (Port 5391, Test-PIN nur in der Kopie): 133 → 235 von 235 Aufgaben mit
  Hinweis, zweiter Lauf ändert nichts, `PositionItemProgress` Zeile für Zeile gleich (926 Zeilen). Die echte Datenbank
  ist unberührt; das Einspielen braucht die PIN des Vaters und keinen Heimnetz-Neustart (das Feld ist alt).
  **Nebenbefund Mathe:** Die Rechenwege für die Übungen 142–145 liegen seit B-1551 fertig in
  `scripts/rechenweg-kapitel3-2026-12-06.ps1` – das Skript ist an der echten Datenbank nur noch nicht gelaufen.
  **Offen in Etappe 5:** Feld `Explanation` an der Übersetzungs-Aufgabe (90 Sätze), Hinweise für Theodors Latein
  (41 Aufgaben) und Englisch (Übung 22, 16 Aufgaben; Friedrichs Übung 161, 6 Aufgaben).
- **2026-12-08 – Etappe 5, Erklärung am Übersetzungs-Satz:** `TranslationItem` trägt ein optionales `Explanation`.
  Das Kind sieht es **nach** der Antwort (richtig, falsch oder aufgelöst), nie davor – anders als der Regelhinweis darf
  eine Satz-Erklärung Wörter der Lösung nennen, darum ist sie kein Tipp (`hasHint` bleibt `false`). Kein Schema, keine
  Migration: das Feld liegt in der Config. Der Vater-Editor hat je Satz das Feld „Erklärung“, hin und zurück.
  Tests: `Uebersetzung_Erklaert_Nach_Der_Antwort_Und_Nie_Davor` (zwei Mutanten rot: Erklärung fällt weg; Erklärung auch
  als Tipp), Editor-Rundlauf in `exerciseConfig.test.ts`.
  **Grenze:** Das Feld ist leer, bis jemand Erklärungen schreibt – die 90 Sätze der Söhne haben noch keine, und der
  KI-Creator erzeugt keine. Live erst nach dem Heimnetz-Neustart.
- **2026-12-08 – Etappe 5, Erklärungen für Friedrichs Übersetzungssätze (vorbereitet, nicht eingespielt):** Für alle
  81 Sätze der Übungen 146, 167, 179, 182, 183 (Plan 15) steht je eine Erklärung in
  `scripts/satz-erklaerungen-franzoesisch-2026-12-08.json`; `scripts/satz-erklaerungen-franzoesisch-2026-12-08.ps1`
  spielt sie ein (Vorprüfung an Satz und Übersetzung, Sicherung, Vollersatz, Nachprüfung).
  **Probe an einer Kopie der echten Datenbank:** 0 → 81 von 81 Sätzen mit Erklärung, zweiter Lauf ändert nichts,
  Vokabel-Bindungen und Vokabelspeicher unverändert (1754 Einträge), `PositionItemProgress` Zeile für Zeile gleich.
  **Reihenfolge am echten Server:** erst Heimnetz-Neustart (der alte Stand lehnt `explanation` mit 400 ab, das Skript
  bricht dann ohne Änderung ab), dann das Skript mit der PIN des Vaters.
  **Offen in Etappe 5:** Hinweise für Theodors Latein (41 Aufgaben) und Englisch (Übung 22, 16 Aufgaben; 9 Sätze in
  seiner Übersetzung), Friedrichs Englisch-Übung 161 (6 Aufgaben).
- **2026-12-08 – Etappe 5, Latein und Englisch (vorbereitet, nicht eingespielt):** 63 Regelhinweise in
  `scripts/regelhinweise-latein-englisch-2026-12-08.json` (Theodor: Latein-Übungen 72–77, 116, 118, 120 mit 41 Aufgaben,
  Englisch-Übung 22 mit 16; Friedrich: Englisch-Übung 161 mit 6) und 9 Satz-Erklärungen in
  `scripts/satz-erklaerungen-englisch-2026-12-08.json` (Theodors Übung 23). Die beiden Ladeskripte nehmen dafür
  `-DataFile`; die Reihe steht jetzt je Übung in der Datendatei, die Sicherung trägt den Namen der Datei.
  **Probe an einer Kopie der echten Datenbank**, alle vier Datendateien, je zweimal: danach trägt jede Regelaufgabe der
  aktiven Pläne beider Söhne einen Hinweis (235/235, 22/22, 16/16, 88/88) und jeder der 90 Übersetzungssätze eine
  Erklärung; der zweite Lauf ändert nichts; Lernstand und Vokabelspeicher unverändert.
  **Damit ist Etappe 5 inhaltlich fertig vorbereitet.** Offen bleibt nur das Einspielen (fünf Läufe mit der PIN des
  Vaters, die Satz-Erklärungen und die Rechenwege erst nach dem Heimnetz-Neustart) und die Probe an der Arcade.
- **2026-12-08** — Code-Review nachgearbeitet: (1) **Aufgeben im Nachtrag des Vaters** stempelt die Karte jetzt auch (vorher nur beim Kind) – sonst zahlte die abgeschriebene Lösung in der Wiederholung dem Kind voll, auf einer Position ohne Kartenkasten → `backend/Pugling.Api.Tests/AufgebenTests.cs:137`, rote Probe (Stempel wieder nur beim Kind) rot. (2) **„Leichter“ und „Schritt“ sperren sich gegenseitig**: beide schreiben in `EasedStages` an denselben Platz (Stufe ≥ 0, Schrittzahl < 0); eine leichter geschaltete Karte zeigt keinen Schritt mehr an, eine Karte mit aufgedecktem Schritt bietet kein „Leichter“ (`HelpStepsOf`, `StepsShownAt`, 409 `cannot_ease`). **Ohne Test:** heute hat keine Übungsart Leiter *und* Rechenweg (Rechnen hat keine Leiter), der Fall ist über die API nicht herstellbar – eine Absicherung für die erste Art, die beides bekommt.
- **2026-12-16** — Vater bestätigt alle vier Vorschläge vom 2026-12-07 (Fragen 1–4 beantwortet: Hilfe 1+2 halbe Münzen, Auflösung frei; Karte mit Auflösung zählt erst beim richtigen Wiederkommen; Auflösung erst nach Hilfe 1+2 oder Fehlversuch; erst Französisch, dann Mathe). Etappen 2–4 sind ohne Rückfrage baubar.
- **2026-12-16** — Vater gibt den Datenlauf frei; er läuft über `scripts/datenlauf-2026-12-16.ps1` (Sicherung, Vorprüfung, PIN einmal), vom Vater am Heimnetz-Server auszuführen. `wartet_auf` bleibt, bis der Lauf bestätigt ist.
- **2026-12-16 – Nachtlauf, Spur B:** Etappen 2–4 an die bestätigten Antworten angeglichen, keine Migration, Vertrag additiv
  (`give_up_too_early`): (1) Hilfe 1+2 (leichtere Form, Rechenweg-Schritt) zahlt die halbe Basis ohne Speed-Bonus, der Kasten
  bleibt; (2) die Auflösung verlangt serverseitig den Tipp (wo vorhanden) und die leichtere Form / alle Schritte, sonst 409;
  (3) die angehängte Karte wird wieder angehängt, bis sie ohne Hilfe richtig kommt. Protokoll und Proben:
  `docs/pm-sitzung-2026-12-16-hilfe.md`. **Offen:** Rollengang, E2E-Spec, Datenlauf (`wartet_auf`).
- **2026-12-17** — Nachtlauf Spur e (Sonnet), Freigabe des Nutzers (Autonomer Modus) 2026-12-16, Entscheidung nach Empfehlung des Agenten.
  **Rollengang als Sohn per API gegen eine Wegwerf-Instanz** (Port 5450, frische DB, eigene Regelübung mit Tipp, eigener Plan):
  Aufgeben ohne Hilfe → `409 give_up_too_early`; nach Tipp allein → weiter 409; nach Tipp + „leichter“ (`stage` 101, Wortanfang `m_`) →
  Aufgeben `200`, `expected: "me"`, `explanation` = Regelhinweis, `repeatsAtEnd: true`, `awarded: 0`. Das deckt Frage 3 des Vaters
  (Auflösung erst nach Hilfe 1+2) am echten HTTP-Weg. Frontend: `Lektion.test.tsx`/`SohnPractice.test.tsx` 140/140 grün.
  **Nicht gemacht:** die Vaterprobe an der Arcade nach dem Heimnetz-Neustart (kein Heimnetz-Lauf erlaubt); die E2E-Spec
  `frontend/e2e/hilfe-leiter.spec.ts` ist geschrieben und kam im ersten Lauf bis Schritt 2 (Selektor danach korrigiert), die
  Wiederholungen scheiterten am Start des Servers unter Last (`Timed out waiting … webServer`) – **nicht grün gelaufen**.
  **Abnahme angehalten** (`wartet_auf`: E2E-Spec grün + Vaterprobe an der Arcade nach Heimnetz-Neustart + Datenlauf).
