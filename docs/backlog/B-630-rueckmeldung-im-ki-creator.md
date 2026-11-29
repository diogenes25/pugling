---
tags: [typ/story, status/abgenommen, bereich/agent, bereich/katalog, rolle/creator]
aliases: [Rückmeldung im KI-Creator, Feedback im Briefing]
status: abgenommen
prio: P1
art: Wunsch
groesse: M
wo: backend
migration: nein
vertragsbruch: nein
quelle: B-623
grund: ""
ersetzt_durch: []
nachgeschaut: 2026-11-29
---

# B-630 · Der KI-Creator berücksichtigt die Rückmeldungen beim Erstellen neuer Übungen

Teil 3 von 3 aus [B-623](B-623-feedback-knopf-an-der-karte.md), beim Schätzen am 2026-11-17 geteilt. Hängt an der
API aus [B-628](B-628-rueckmeldung-backend.md).

## User Story

Als **Vater**, der Übungen über den KI-Creator erstellen lässt, möchte ich, dass er berücksichtigt, was meine
Kinder zu bisherigen Übungen gemeldet haben, damit neue Übungen nicht dieselben Fehler wiederholen.

## Ist-Stand am Code

Siehe [B-623 → Ist-Stand am Code](B-623-feedback-knopf-an-der-karte.md#ist-stand-am-code): Das Briefing
(`backend/Pugling.Agent.Creator/Briefing/CreatorBriefing.cs:17`–`:35`) kennt keine Rückmeldungen. Ergänzt beim
Schätzen (2026-11-17):

- Vorbild für kindbezogene Fakten im Briefing: die schwachen Wörter
  (`backend/Pugling.Agent.Creator/Briefing/ChildFacts.cs:23` `WeakWords`, geladen in
  `backend/Pugling.Agent.Creator/Briefing/BriefingBuilder.cs:71`, Obergrenze `:18`).
- Die Prompt-Regeln liegen in `backend/Pugling.Agent.Creator/Drafting/DraftPrompts.cs` und `DraftRules.cs`.
- Agent-Tests liegen in `backend/Pugling.Api.Tests` (Vorbild `AssignAgentTests.cs`).

## Entscheidungen

Übernommen aus [B-623](B-623-feedback-knopf-an-der-karte.md#entscheidungen). Diesen Teil binden **E2** (Reichweite
je Grund: kindbezogene Gründe nur beim Erstellen für dieses Kind, übungsbezogene für alle) und **E3** (wirkt
beim Erstellen neuer Übungen; kein Reparatur-Modus, keine Änderung bestehender Übungen).

## Akzeptanzkriterien

1. (B-623 AK8) Beim Erstellen für ein Kind (`--child`) enthält das Briefing dessen kindbezogene **und** alle
   übungsbezogenen Rückmeldungen der Unit; beim Erstellen für ein Profil nur die übungsbezogenen.
   Testfall: „Hatten wir noch nicht“ von Kind A erscheint nicht im Briefing für Kind B, „Falsch übersetzt“
   erscheint in beiden.
2. Die Rückmeldungen werden zu Regeln im Prompt: „nicht über den Stoff hinaus“ (mit den gemeldeten Wörtern),
   „Antwort nur die Vokabel“ bei `TooMuchAsked`, „Antworten mit wenig Akzent-Fallen“ bei `TooStrict`, gemeldete
   Fehlübersetzungen nicht wiederverwenden, bei `TooHard`/`TooEasy` die Schwierigkeit verschieben.
3. Erledigte Rückmeldungen zählen weiter (sie sind Erfahrung, nicht offene Arbeit); eine Obergrenze wie bei den
   schwachen Wörtern hält den Prompt klein.
4. `briefing` (ohne LLM) zeigt die übernommenen Rückmeldungen, damit der Vater sie sieht, bevor er erzeugt.

## Schätzung

**Größe: M** — ein neuer Faktenblock im Briefing nach dem Vorbild `WeakWords`, eine Client-Abfrage und
Prompt-Regeln; keine Schemaänderung.

- **`migration: nein`**, **`vertragsbruch: nein`** — liest nur die Endpunkte aus B-628 über `Pugling.Client`.

### Risiken

1. **Die Wirkung im Prompt ist ungetestet gegen echte Daten.** Bei Bau gibt es womöglich erst wenige
   Rückmeldungen; die Regeln werden am Briefing (deterministisch) geprüft, die Wirkung am Modell nur stichprobenhaft.
2. **Das kleine lokale Modell** (Ollama) verdaut lange Regelblöcke schlecht – deshalb die Obergrenze (AK3) und
   eine Regel je Grund, nicht je Meldung.
3. **Zugriff.** Erstellt der Agent für ein Profil, liest er mit einem Creator-Token; die Creator-Sicht trägt
   absichtlich keinen Freitext (E7). Der Agent arbeitet also mit Gründen und Karten, nicht mit Kindertexten.

### Angriffsplan

1. Client-Abfrage der Rückmeldungen je Unit (Supervisor-Sicht bei `--child`, Creator-Sicht sonst).
2. `FeedbackFacts` im Briefing, gefiltert nach Reichweite; Ausgabe in `briefing`.
3. Regeln in `DraftPrompts`/`DraftRules` je Grund.

### Testweg

- Integrationstest in `Pugling.Api.Tests` nach dem Vorbild `AssignAgentTests`: zwei Kinder, Meldungen beider
  Reichweiten, Briefing für Kind A, Kind B und ein Profil – AK1 als Tabelle.
- Prompt-Snapshot-Test: die Regeln aus AK2 stehen im Prompt, wenn der Grund im Briefing ist, und fehlen sonst.
- Stichprobe gegen Ollama mit `create --dry-run`; Reviewer: `pugling-reviewer`.

## Verlauf

- **2026-11-17** — angelegt beim Schätzen von B-623 (Teil 3 von 3: KI-Creator), geschätzt M.
- **2026-11-28** — gebaut im Nachtlauf R, Sprint R1 (Wunsch auf `geschaetzt`, Freigabe 8; E2/E3 tragen alles). Rückmeldungen
  kommen als `FeedbackFacts` ins `CreatorBriefing`, die Senke von `create`, `plan`, `exam` und `briefing`. Gründe für alle aus der
  gezählten Creator-Sicht, die Karte aus der nebenwirkungsfreien Vorschau-Prüfung (Lösung offen, weil die Vorschau Listen auch
  rückwärts fragt). Gründe am Kind nur aus der Supervisor-Liste für genau dieses Kind und nie mit `--general`. Ohne Schreibrecht
  an einer Übung liest ein Lauf mit Kind die Meldungen der eigenen Kinder. Kein Kindertext im Prompt.
- AK 1, Kind A/Kind B/ohne Kind/`--general` → `FeedbackBriefingTests.cs` `Reichweite_Je_Grund_Kind_A_Kind_B_Und_Ohne_Kind`; Mutanten
  M1 (Kindfilter weg), M2 (eigene Gründe nicht geladen), M3 (Reichweitenfilter der Creator-Sicht weg), M5 (`child` statt
  `dressedChild`), M10 (Abschnitt nicht gedruckt) → rot.
- AK 1, ohne Schreibrecht (403) → `Ohne_Schreibrecht_Liest_Der_Lauf_Mit_Kind_Die_Eigenen_Kinder`; M4 (Rückfall weg), M11 (Rückfall
  unter `--general` weg) → rot.
- AK 2, je Grund seine Regel → `Jeder_Grund_Wird_Seine_Regel` (8 Fälle); M6 (Schwierigkeit bei Gleichstand), M9 (Grund vertauscht) → rot.
- AK 3, erledigte zählen → `Erledigte_Rueckmeldung_Zaehlt_Weiter`; M2 → rot. AK 3, Obergrenze → `Obergrenze_Haelt_Den_Prompt_Klein_Und_Behaelt_Jede_Regel`
  und `Eine_Karte_In_Mehreren_Zeilen_Belegt_Einen_Platz`; M7 (keine Kappe), M8 (Regel hängt an genannten Karten), M12 (keine
  Summe je Karte) → rot.
- AK 4, `briefing` zeigt den Abschnitt → `AgentCommands.cs:304` druckt `ToPromptText()`, dieselbe Senke; an der Kopie belegt (unten).

Mutanten-Probe nach der letzten Änderung (`mutant-probe.py`, Debug, 2026-11-29 00:14):

| Mutante | Stelle | erwartet | gemessen |
|---|---|---|---|
| M1 | BriefingBuilder.cs:161 | red | red |
| M2 | BriefingBuilder.cs:161 | red | red |
| M3 | BriefingBuilder.cs:184 | red | red |
| M4 | BriefingBuilder.cs:173 | red | red |
| M5 | BriefingBuilder.cs:133 | red | red |
| M11 | BriefingBuilder.cs:133 | red | red |
| M6 | FeedbackFacts.cs:37 | red | red |
| M7 | FeedbackFacts.cs:72 | red | red |
| M12 | FeedbackFacts.cs:69 | red | red |
| M8 | FeedbackFacts.cs:61 | red | red |
| M9 | FeedbackFacts.cs:44 | red | red |
| M10 | CreatorBriefing.cs:168 | red | red |

Grundlinie nach dem Zurückspielen grün.

- **Review** (`pugling-reviewer`): keine 🔴, zwei 🟡, beide behoben und nachgemessen: die Kappe zählte Zeilen statt Karten (M12) und
  `--general` mit Kind verlor den Rückfall (M11). 🟢 ohne Zählung behoben: ein ungefilterter `catch` (jetzt nur 400/404) und eine
  gelöschte Übung zwischen Suche und Zählung. 🟢 als Story: [B-1151](B-1151-falsch-uebersetzt-filtert-die-wortliste.md) (die Regel
  „nicht wiederverwenden“ greift bei C#-gewählten Wortpaaren nicht). 🟢 bewusst offen: ein gemeldeter Lückentext steht mit dem
  ganzen Text im Prompt.
- **Suite:** `dotnet test Pugling.sln -c Release`: 2776 grün, 1 rot (`TowerGameCollectTests…MissionenAbgerechnet`). Der Test fällt
  seit dem Datumswechsel auf Sonntag, auch allein, außerhalb dieses Diffs → [B-1150](B-1150-turm-missionstest-faellt-datumsabhaengig.md).
  `FeedbackBriefingTests` 13/13 grün.
- **Rollengang (Creator)** an der Kopie der echten DB (`kopie-server.sh`, :5231): `briefing --child 1 --series 5 --series-unit 7`
  zeigt Theodors echte Meldungen aus Access Unit 1 als drei Regeln mit Karten („sich drehen = (to) turn“ falsch übersetzt,
  „erstaunlich, unglaublich = amazing“ zu streng …), `--general` dieselben. Unit 24: `--child 4` zeigt das „Gut angekommen“ des
  Testjungen, `--child 1` nicht. Ein Lauf mit dem Sprachmodell (`create`) fand nicht statt (kein Ollama nachts); ob das Modell die
  Regeln befolgt, prüft eine Stichprobe des Vaters.
- **2026-11-29** — `abgenommen` (Nachtlauf R).
- Commit: `00501357` (Sprint R1).
- **2026-11-29** — Nachschau (Retro Sprint R2): ohne Befund. Geprüft: Das Briefing liest die Übungen der Unit mit `take: 50` (`BriefingBuilder.cs:80`) und damit auch nur deren Meldungen; an der Kopie hat die größte Unit 20 Übungen (Unit 7), das Fenster schneidet also nichts ab. Das Fenster ist älter als B-630 und gilt für die Titelliste genauso.
