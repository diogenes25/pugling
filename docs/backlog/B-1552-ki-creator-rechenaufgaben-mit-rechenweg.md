---
tags: [typ/story, status/abgenommen, bereich/ki, rolle/creator]
aliases: [ArithmeticStrategy, KI-Creator Mathe]
status: abgenommen
prio: P3
art: Wunsch
groesse: M
wo: backend
migration: nein
vertragsbruch: nein
quelle: B-1548
grund: ""
ersetzt_durch: []
---

# B-1552 · Der KI-Creator erzeugt Rechenaufgaben mit Rechenweg

Geteilt aus [B-1548](B-1548-mathe-pflicht-blockiert-tagesabschluss.md), Entscheidung 2 („Creator im Editor, KI-Creator
füllt beim Erzeugen vor“). Beim Schätzen zeigte sich, dass der KI-Creator **gar keine** Rechenaufgaben erzeugt. Diese
Story baut das; der Rechenweg im Vertrag, im Editor und in der Lern-Runde ist
[B-1551](B-1551-rechenaufgaben-mit-rechenweg-einfuehren.md) und muss zuerst stehen.

## User Story

Als **Creator** möchte ich Rechenaufgaben samt Rechenweg zu einer Lehrwerk-Unit vom KI-Creator erzeugen lassen, damit
ich 13 Aufgaben zur Scheitelpunktform nicht von Hand schreiben muss und nur noch prüfe.

## Ist-Stand am Code

- Der KI-Creator kennt vier Strategien: Vokabel, Cloze, Übersetzung, Grammatik
  (`backend/Pugling.Agent.Creator/Program.cs:115-118`, gemeinsamer Ablauf `Drafting/ExerciseStrategy.cs:15`, `:31`).
  Eine Strategie für `Arithmetic` gibt es nicht; `QuadraticEquation` erzeugt er ebenfalls nicht.
- **B-460** (`backend/Pugling.Agent.Creator/CLAUDE.md:79`): was nur eine richtige Antwort hat, entscheidet C#, nicht das
  Modell; der Entwurf ist so geschnitten, dass das Modell nur Sprache liefert.
- Zielformat: `ArithmeticProblem(Prompt, Answer, Tolerance)` (`Pugling.Contracts/Exercise/ExerciseConfigs.cs:224`), mit
  B-1551 zusätzlich `Steps`.

## Die echte Lücke

Eine Rechenaufgabe hat genau eine richtige Antwort. Nach B-460 muss C# sie ausrechnen; bei einer Textaufgabe
(„Wie lautet die x-Koordinate des Scheitelpunkts von f(x) = (x − 3)² + 5?“) geht das nicht allgemein. Ohne eine Form,
die C# auswerten kann, liefe das Ergebnis ungeprüft vom Modell in den Katalog – und ein falsches Ergebnis ist für das
Kind schlimmer als keine Aufgabe.

## Akzeptanzkriterien (Entwurf)

1. Der KI-Creator erzeugt zu einer Unit eine `Arithmetic`-Übung; jede Aufgabe trägt Aufgabe, Ergebnis und Rechenweg.
2. Das Ergebnis jeder Aufgabe ist von C# berechnet oder nachgerechnet, nicht vom Modell übernommen (B-460); eine Aufgabe,
   die C# nicht nachrechnen kann, wird nicht angelegt.
3. `--dry-run` zeigt die Aufgaben, ohne zu schreiben.

## Entscheidungen

*Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten.* Beantwortet die vier offenen Punkte.

1. **C# rechnet eine feste Form nach: die Scheitelpunktform `f(x) = a(x − d)² + e` mit vier Fragearten (x-/y-Koordinate des Scheitelpunkts, Funktionswert an einer Stelle, größere Nullstelle).** Das Modell liefert Frageart und Zahlen; **Aufgabentext und Ergebnis entstehen in C#** (`VertexForm`). Begründung: B-460 – ein Ergebnis ohne C#-Rechnung ist für das Kind schlimmer als keine Aufgabe; wenn der Text aus den Zahlen entsteht, kann er dem Ergebnis nicht widersprechen. Kosten: Die Aufgaben klingen gleichförmig, und nur dieses Stoffgebiet ist abgedeckt. Verworfen: Freitext-Aufgaben mit Modell-Ergebnis (nicht prüfbar) und ein Ausdrucks-Parser für beliebige Terme (wäre ein eigenes Projekt).
2. **Der Rechenweg ist Sprache vom Modell; C# prüft nur, dass die letzte Zahl der letzten Zeile das Ergebnis ist** (der Vertrag sagt: der Rechenweg endet im Ergebnis). Kosten: ein falscher Zwischenschritt bleibt möglich – der Creator liest ihn gegen (die User Story: „nur noch prüfe“). Verworfen: Rechenweg aus Vorlagen in C# (kein Sprachmodell nötig, dann wäre es kein KI-Creator).
3. **Nur Kapitel III (quadratische Funktionen).** Weitere Stoffgebiete sind weitere Fälle in `VertexForm`, nicht Teil dieser Story.
4. **Modellgröße bleibt ungemessen**; ohne laufendes Ollama sind Fake-Antworten die einzige Probe. Die Reparatur-Runde fängt falsche Rechenweg-Enden, kostet aber einen Modellaufruf.

## Offene Punkte

1. **Welche Form rechnet C# nach?** Vorschlag: das Modell liefert einen Ausdruck in fester Form (z. B. Scheitelpunktform
   `a(x − d)² + e` mit Zahlen) und die Frageart aus einer festen Liste (Scheitelpunkt x/y, Funktionswert an einer Stelle,
   Nullstelle); C# rechnet das Ergebnis, das Modell schreibt nur den Satz und den Rechenweg. Bindet die Strategie an
   bestimmte Stoffgebiete.
2. **Rechenweg vom Modell oder aus C#?** Der Rechenweg ist Sprache, sein Endergebnis muss mit dem von C# übereinstimmen.
   Prüfen, ob die letzte Zahl im Rechenweg gleich dem Ergebnis ist?
3. **Stoffgebiete:** nur Kapitel III (quadratische Funktionen) oder allgemein?
4. **Modellgröße:** die installierten Ollama-Modelle scheiterten schon an der Förder-Übung (Nachtlauf d, 2026-12-03); ob
   ein kleines Modell brauchbare Rechenwege schreibt, ist ungemessen.

## Verlauf

- **2026-12-06** — angelegt als Teil von B-1548 (geteilt beim Schätzen), `ausformuliert`: Ist-Stand am Code, Lücke
  (B-460 verlangt ein C#-geprüftes Ergebnis), vier offene Punkte. Prio P3: Kapitel III bekommt den Rechenweg in B-1551
  per Skript, das Kind ist ohne diese Story versorgt.
- **2026-12-14** — Nachtlauf 2/D (Sonnet): B-1551 steht (`Steps` im Vertrag). Ausformuliert, entschieden, geschätzt (M, backend, keine Migration, kein Vertragsbruch) und gebaut in einem Zug (Freigabe des Nutzers, Autonomer Modus, nach Empfehlung). Neu: `VertexForm`, `ArithmeticStrategy`, `ArithmeticDraft`; `ArithmeticAgentTests` 16/16 grün. Rote Proben: Rechenweg-Prüfung abgeschaltet → erwartet 1 rot, gemessen 1; Root-Prüfung abgeschaltet → erwartet 2 rot, gemessen 2. Rollengang-Ersatz (reine Konsole): Selbsttest in `Erzeugt_Aufgaben_…` spielt die getippten Ergebnisse über `preview/check` der echten API mit 100 %. Ungemessen: ein echtes Modell (kein Ollama in dieser Nacht).
