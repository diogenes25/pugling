# Pugling.Agent.Creator – KI-Creator

Konsolen-App, die die Creator-Rolle übernimmt – lokal gegen Ollama
(`Microsoft.Extensions.AI`/`IChatClient` + OllamaSharp). Aufrufe und Betriebsarten stehen im Skill
`ki-creator`, die Bedienung im [README](README.md).

**Deterministische Pipeline**: C# besitzt den Ablauf (Briefing → Entwurf → Regelprüfung mit
Reparatur-Runde → Anlegen → nebenwirkungsfreier Selbsttest über `preview`/`preview/check`), das Modell
liefert nur strukturierten Inhalt – kein Tool-Calling. Fachliche Kernregel: **Interessen kleiden den Stoff
ein, sie ersetzen ihn nie** (bei vorgegebenem Wortschatz deterministisch erzwungen).

Das `CreatorBriefing` hat **zwei Quellen**: `ProfileFacts` (der Fachlehrer; Werk und Unit-Stoff stehen als
`MaterialFacts` immer daneben, B-484) und **optional** `ChildFacts` – daran hängt die Betriebsart: mit Kind entsteht eine *individuelle* Übung, ohne
eine *allgemeine* für den geteilten Katalog (dann kommen Klassenstufen-Bereich/Schulart/Quelle aus dem
Profil, und der Agent braucht kein Betreuungsrecht). Ohne `--profile` nimmt der Agent mit Kind das
Profil auf der Reihe seines Buchs (`profiles/match`, `series_match`); mehrere solche Bücher sind eine Fehlbedienung.
**Ort und Stoff entscheidet eine Stelle** (`BuildRequestAsync`, B-484): Reihe, Unit und Fach (das der Reihe, B-488)
stehen danach fest, das Briefing liest den Stoff aus genau dieser Unit und wählt ein ungenanntes Profil nur unter
denen, die passen – das der Reihe, sonst eines ohne Reihe.
Ein werkunabhängiges Profil nimmt die Reihe aus dem Buch des Kindes in seinem Fach – nie die erste des Katalogs.
**Ob ein Profil zum Ort passt** (Reihe und Fach), entscheidet nur `ProfileFit` im Briefing – der Senke, die `create`,
`plan` und `exam` vor dem ersten Schreiben durchlaufen (B-488); die Konsole wählt Buch und Profil mit derselben Regel
(`FitsSubjectOf`), nie mit einer eigenen – und beim Schreiben mit der Sperre der Senke (Reihe ohne Fach, B-510).

Der `ExamPlanner` baut **Übungsklausuren**: ein Pipeline-Lauf je Typ (jeder mit eigenem Selbsttest),
danach – nur mit Kind – ein kind-skopierter Tag und eine `Klassenarbeit` (Status *geplant*) mit genau
diesen Übungen; ein gescheiterter Teil bricht die Klausur nicht ab, macht sie aber sichtbar unvollständig
(Exit 1). Ein Typ in `--types`, den der Agent nicht erzeugt, ist dagegen kein gescheiterter Teil, sondern eine
Fehlbedienung des ganzen Aufrufs – vor dem ersten Modellaufruf, Exit 2 (B-313; gilt ebenso für `plan`).

`--schultest` (B-524) macht aus einem Lückentext den **Vokabeltest der Schule**: Einzelsätze mit je einer Lücke aus
der Wortliste der Unit (das Briefing bekommt dafür wie `Vocabulary` die Scheibe), jede Lücke mit `VocabKey` und – wo
sie abweicht – `Form`, deutsche Ablenker als `CueDistractors` statt englischer Wortbank. Gespielt wird er auf der
Cloze-Stufe „Wortkasten + Freitext“. Ein Wort außerhalb der Liste oder ein Ablenker, der Bedeutung einer Lücke ist,
geht als Verstoß zurück ans Modell. Jede Lücke trägt zudem die Wort-für-Wort-Zeile ihres Satzes (`Gap.Decoding`, B-1421):
dekodiert vom Wortspeicher (`birkenbihl/decode`), das Wort der Lücke als ein Paar mit ihrem Store-Eintrag. Mit `--use-weak`
fallen schwache Wörter weg, die im Katalog schon eine Lücke mit Zeile haben (über `vocabulary/{id}/usage`).

Der `PlanPlanner` ist sein Zwilling für **Lehrpläne**: gleicher Ablauf, anderer Behälter – ein
`StudyPlan` mit je einer `PlanPosition` pro erzeugter Übung, Ziel/Punkte/Malus aus `--intensity`
(dieselben drei Zeilen wie `VaterWizard.INTENSITY`). Hat die Unit eine Buch-Wortliste, plant er für
`Vocabulary` deren Übungen ganz ein statt Scheiben zu erzeugen, mit Karteikasten, Tagesdosis und getipptem
Test (B-463). Zwei Regeln tragen ihn: `--child` ist Pflicht und
wird **vor** dem ersten Modellaufruf geprüft, und der Plan entsteht **inaktiv** – ungeprüfter KI-Inhalt
darf nicht über Nacht zur Pflicht werden, und ein aktiv angelegter Plan würde den laufenden Plan des
Kindes im selben Fach abschalten. Dafür trägt `CreatePlanDto` seit B-19 ein `Active`-Feld (Vorgabe `true`); Fach
und Unit des Plans sind die der erzeugten Übungen (B-539: Fach Pflicht, ein aktiver Plan je Fach).

`assign` (B-20) ist das einzige schreibende Verb **ohne** Sprachmodell: der `PlanAssigner` übernimmt vorhandene Übungen (Ids oder
ein kind-skopierter Tag) als Positionen in den **spielbaren** Plan des Kindes (`IsPlayable`, nie bloß `Active`); sind
es mehrere (ein aktiver Plan je Fach), ist `--plan-id` Pflicht – der Agent rät nie nach Fach (B-610). Erst
alles lesen, dann schreiben; Dubletten prüft der Agent, weil der Server sie annimmt; der erste abgelehnte Schreibaufruf
bricht ab (Exit 1), nichts Neues ist Exit 3 (2 bleibt „falsch aufgerufen“), ein Tag über dem Lesefenster bricht vor
dem Schreiben ab.

`--type Arithmetic` (B-1552) schreibt Rechenaufgaben in **einer** Form, der Scheitelpunktform `f(x) = a(x − d)² + e` (`VertexForm`): das Modell
liefert Frageart (VertexX/VertexY/ValueAt/Root), die Zahlen und den Rechenweg; **Aufgabentext und Ergebnis baut und rechnet C#**
(Zahl ohne eindeutiges Ergebnis = Regelverstoß), und die letzte Zahl des Rechenwegs muss das Ergebnis sein. Zwischenschritte
prüft niemand – das Modell schreibt sie, der Creator liest sie gegen. Eine zweite Form = ein neuer Fall in `VertexForm`.

`build` (B-703) gibt einer Ziel-Übung leichtere Vorstufen (Aufbau-Weg, `BuildLevel` 1–2): `--existing` verknüpft vorhandene Übungen
derselben Unit **ohne Sprachmodell** (Rangfolge Matching < Cloze < Grammar < Translation/Essay, nur Übungen mit Schreibrecht, nie Vokabellisten
– ein PUT ersetzt deren Config), sonst entsteht je freier Stufe ein Lückentext über die gewöhnliche Pipeline (Verknüpfung im selben POST).
Nur **freie** Stufen werden gefüllt, nie eine zweite Vorstufe auf eine belegte (der Server spielt die kleinste Id, die Dublette bliebe unsichtbar);
nichts frei = Exit 3. Das Verb legt nie Position oder Plan an – Pflicht wird eine Vorstufe erst, wenn der Vater die Stufung einschaltet.

`build` (B-703) gibt einer Ziel-Übung leichtere **Vorstufen** (`BuildPlanner`): nur freie Stufen 1 und 2, nie eine zweite auf eine
belegte (der Server spielt die kleinste Id, eine Dublette bliebe unsichtbar). `--existing` verknüpft eigene Übungen derselben Unit
ohne Modell nach der Rangfolge `Rank` (Absicht, keine gemessene Schwierigkeit); ohne `--existing` schreibt das Modell je Stufe einen
Cloze durch die gewöhnliche Pipeline (C# prüft, B-460) – Ziele, die nicht über Cloze stehen, sind eine Fehlbedienung. Nie Position, nie Plan.

`create --mode weakness` und `summary` (B-739) sind die Nachtläufe: der `WeaknessRun` legt aus den schwachen Wörtern **eine**
Katalog-Übung je Kind und Tag an, markiert mit dem kind-skopierten Tag „Förderung JJJJ-MM-TT“ (zugleich Idempotenz-Schlüssel) –
nie eine Position, Pflicht wird sie erst durch `assign --tag` (B-681 Entsch. 10). Der `DaySummaryWriter` lässt das Modell nur
Sätze zu den gespeicherten Zahlen eines Tages schreiben; C# lässt keine Zahl durch, die nicht in der Auswertung steht.

`homework`/`create --homework` (B-656) holen die WebUntis-Hausaufgabe **live** über `school-homework` (nichts gespeichert):
Text und Bemerkung werden das Thema, Lehrkraft und Kindname nie; die Reihe ist das Buch des Kindes im **Fach der Aufgabe**
(`SeriesOfHomeworkAsync`, gewertet am Fach der Reihe; ein genanntes Profil mit Reihe in diesem Fach entscheidet selbst), das Profil wählt
sonst wie immer das Briefing. `plan`/`exam` lehnen `--homework` ab. Keine oder mehrere Reihen,
eine Aufgabe ohne Pugling-Fach und `--homework` neben `--topic`/`--words` sind Bedienfehler vor dem ersten Modellaufruf.

`fill --images` (B-375) liest Fotos von Buchseiten mit dem `PageReader`: eine Seite je Aufruf auf
`Agent:VisionModel` (per `ChatOptions.ModelId`), Ergebnis ist ein Stoffauszug als Klartext. Daraus werden nur die
Stoffnotizen. **Das Foto wird Stoff, nicht Übung**: Kein Schritt nach dem Vision-Aufruf sieht das Bild, und es geht
nie an die API (Copyright: Aufgaben und Texte des Buches gelangen nicht in den Katalog).

`images` (B-485) zeichnet über einen **OpenAI-kompatiblen Bild-Dienst**, eingesetzt lokal (LocalAI, siehe README):
`ImageRun` liest `creator/media/demand`, der `MotifPlanner` fragt das lokale Modell „zeichenbar? welche Szene?" und je
Interesse nach der mit dessen `ImagePrompt` verwobenen Szene (nie Label oder Kinddaten; keine Szene → kein
Interessen-Bild). `ImagePromptBuilder` baut Prompt, Schlüssel, Spur und Alt-Text deterministisch, gezeichnet wird über
`IImageGenerator` (`Lazy` – ohne Schlüssel laufen Trockenlauf und alle anderen Befehle). `IImageGenerator` ist
experimentell (`MEAI001`, nur hier und in den Tests unterdrückt). Getestet mit `FakeImageGenerator` (`ImageAgentTests`).

**Was nur eine richtige Antwort hat, entscheidet C#, nicht das Modell** (B-460). Gemeint ist Nummerierung,
Auswahl, Übersetzung aus der Wortliste und Kürzen auf die Anzahl. Der Entwurf ist so geschnitten, dass das
Modell nur Sprache liefert:

- Lückentexte schreibt es als `[Lösung]` im Text, Ablenker getrennt. Daraus baut `ClozeMarkup` Platzhalter,
  Lücken und Wortbank.
- Vokabeln kommen aus der Wortliste der Unit (`UnitVocabulary`, gelesen aus ihren Vokabelübungen). Das Modell
  schreibt nur Titel und Hinweise.
- `Normalize` räumt vor den Regeln auf, was eindeutig ist. Eine Reparatur-Runde kostet einen ganzen Modellaufruf.

Neuer Typ = eine Klasse auf `ExerciseStrategy<TDraft,TConfig>`. Getestet ohne Ollama via `FakeChatClient`
(`CreatorAgentTests`).
