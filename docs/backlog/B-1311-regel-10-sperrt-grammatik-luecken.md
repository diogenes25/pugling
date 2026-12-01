---
tags: [typ/story, status/abgenommen, bereich/agent, rolle/creator]
aliases: [Regel 10 und Grammatik-Lücken]
status: abgenommen
prio: P2
art: Defekt
groesse: XS
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-01-nachtlauf-abend.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-604]
nachgeschaut: "2026-12-02"
wartet_auf: ""
---

# B-1311 · Regel 10 des KI-Creators verlangt für jede Lücke ein Wort der Wortliste – auch im Grammatik-Lückentext

## User Story

Als **Creator** (KI-Creator) möchte ich, dass ein Lückentext zu einem Grammatik-Schwerpunkt weiter Formen wie *went* (go) abfragen darf, ohne
dass die feste Regelfolge des Prompts ihm widerspricht, damit das Modell nicht zwischen zwei Anweisungen schwankt und Reparatur-Runden kostet.

## Ist-Stand am Code

- `backend/Pugling.Agent.Creator/Drafting/DraftPrompts.cs:60-64` (Regel 10, B-604): „… eine Lücke fragt **ein solches Wort** in der Form, die
  der Satz verlangt.“ – „ein solches“ bezieht sich auf „ein Wort … der Wortliste“.
- `ClozeStrategy.cs:35-44` (gewöhnlicher Lückentext): „Fragst du eine Form ab (Zeitform, Frageanhängsel, Steigerung), schreibe die Grundform in
  runden Klammern dahinter“, Beispiel `[went] (go)` – die Grundform muss kein Wort der Unit-Liste sein.
- Der Skill `lehrwerk-aufbereiten/SKILL.md` (B-604 nach dem Review) sagt für dieselbe Lage richtig „eine Lücke fragt ein Wort der Wortliste
  **oder eine Form zum Grammatik-Schwerpunkt**“ – Prompt und Skill laufen auseinander (Risiko 1 von B-604).

## Die echte Lücke

Der Prompt braucht dieselbe Ausnahme wie der Skill. Gefunden in der Nachschau zu B-604 (Retro Sprint C), nach dessen Abnahme.

## Entscheidungen

Autonom gegrillt (Freigabe 1, `art: Defekt`):

1. **Regel 10 übernimmt den Wortlaut des Skills:** eine Lücke fragt ein Wort der Wortliste oder eine Form zum Grammatik-Schwerpunkt, in der
   Form, die der Satz verlangt. Begründung: so stehen Skill und Prompt gleich (B-604 Risiko 1), und der Lückentext-Prompt bleibt gültig.
   Kosten: keine; der Schultest bleibt durch seine eigene Anweisung an die Wortliste gebunden (`ClozeStrategy.cs:50-52`).

## Akzeptanzkriterien

1. Die Systemnachricht eines echten Entwurfsaufrufs nennt neben dem Wort der Wortliste die Form zum Grammatik-Schwerpunkt als zulässige
   Lückenantwort. Rot, wenn die Ausnahme fehlt (`CreatorAgentTests.Der_Systemprompt_fragt_Sprache_statt_Sachwissen`).

## Schätzung

**XS**, `wo: backend` (ein Prompt-Satz und eine Zusicherung), keine Migration, kein Vertragsbruch. Testweg: der bestehende Test aus B-604 mit
einer zusätzlichen Zusicherung, Mutante auf die Ausnahme.

## Verlauf

- **2026-12-01** — angelegt aus der Nachschau zu B-604 (Nachtlauf Abend, Retro Sprint C, [Protokoll](../pm-sitzung-2026-12-01-nachtlauf-abend.md)),
  autonom gegrillt und geschätzt. Außerhalb des Diffs von Sprint C, darum ohne Zählung.
- **2026-12-01** — gebaut: Regel 10 sagt jetzt „eine Lücke fragt ein solches Wort in der Form, die der Satz verlangt, oder eine Form zum
  Grammatik-Schwerpunkt“ (`DraftPrompts.cs:62-63`). AK 1 → Zusicherung in `CreatorAgentTests.Der_Systemprompt_fragt_Sprache_statt_Sachwissen`.
  Rote Probe: G1 (Ausnahme durch „in der Form zum“ ersetzt, erste Fassung) rot; nach dem Review neu G1b (Ausnahme gestrichen, `:63`) rot,
  D3c (Satz-Ausnahme, `:64`) rot, Grundlinie grün. **Review `pugling-reviewer`:** keine Widersprüche zu Regel 9, Schultest (bleibt durch seine
  eigene Anweisung und `SchoolTestRules` an die Liste gebunden), `GrammarStrategy`, `TranslationStrategy`; 🟡 die erste Fassung sagte zweimal
  „Form“ und hängte die Bedingung über beide Alternativen → umformuliert wie vorgeschlagen (zählt in Sprint C), dazu ein Selbst-Fund: die
  Zusicherung zur Satz-Ausnahme fiel am neuen Zeilenumbruch und trägt jetzt beide Umbrüche (`\s+`). 🟢 „Grammatik-Schwerpunkt“ heißt im
  Briefing „Grammatik-Themen der Unit“ – so gelassen, gleich lautend mit dem Skill. Agent-Tests 181/181, `dotnet format` sauber, volle Suite
  siehe Protokoll. Rollengang entfällt (Prompt-Text, kein Weg einer Rolle; der echte Agentenlauf braucht Ollama). **Abgenommen.**
- **2026-12-02** — Nachschau im Nachtlauf 2026-12-02: sauber. Geprüft: `DraftPrompts.cs:62-63` trägt die Ausnahme, `CreatorAgentTests.cs:1361` prüft den Soll-Satz per Regex (fällt, wenn die Ausnahme entfernt wird); kein zweiter Test erwartet den alten Satz.
