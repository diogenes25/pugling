---
tags: [typ/story, status/abgenommen, bereich/ki-agent, rolle/creator, lerntechnik/birkenbihl]
aliases: [Satzkarte im KI-Creator]
status: abgenommen
prio: P2
art: Wunsch
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: "B-650 AK 6, abgeteilt im Nachtlauf c 2026-12-02"
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1421 · KI-Creator: jeder Schultest-Satz bekommt die Wort-für-Wort-Zeile

Abgeteilt aus [B-650](B-650-vokabel-im-satz-birkenbihl-karte.md) (dort AK 6), weil der Bau `Pugling.Agent.Creator`
(`AgentCommands.cs`, `Drafting/ClozeStrategy.cs`) braucht. Diese Dateien gehören im Nachtlauf vom 2026-12-03 zu Spur d.

## User Story

Als **Vater** möchte ich, dass der KI-Creator zu den schwachen Wörtern meines Kindes Lückensätze mit Wort-für-Wort-Zeile
entwirft, und zwar nicht für Wörter, die schon eine Satzkarte haben. **Damit** muss ich die Sätze nur noch durchsehen.

## Entscheidungen

*Stellvertretend auf Anweisung des Nutzers (Orchestrierung, 2026-12-02): „Beantworte die offenen Fragen der 4 Läufe nach
deinen eigenen Empfehlungen“.*

1. **Kein eigener Schalter:** Jeder `--schultest`-Satz bekommt eine Wort-für-Wort-Zeile (`Gap.Decoding`, ermittelt über die
   Dekodierung des Vokabelspeichers).
2. **„Hat schon eine Satzkarte“ zählt im Katalog:** jede Lücke mit Zeile zu diesem Wort, nicht nur eine in den Plänen des
   Kindes. So entstehen keine Dubletten, und vorhandene Karten werden wiederverwendet.
3. Die Auswahl schwacher Wörter bleibt die aus B-650 Entscheidung 3 (`child.WeakWords`, `BriefingBuilder.cs`).

## Akzeptanzkriterien

1. (= B-650 AK 6) Der KI-Creator wählt für den Satzkarten-Entwurf ein Wort mit `LastMissed` bzw. niedriger Beherrschung und
   kein sicheres, und er schlägt kein Wort vor, das im Katalog schon eine Lücke mit Zeile hat. Rot: Die Auswahl liefert alle
   oder keine Wörter (`CreatorAgentTests`).
2. Ein `--schultest`-Entwurf trägt je Lücke eine Zeile, in der das Wort der Lücke steht. Rot: Die Zeile fehlt oder ihr fehlt das Paar.

## Verlauf

- **2026-12-02** — abgeteilt aus B-650 (Nachtlauf c, Sprint 1b). Die Entscheidungen hat die Orchestrierung stellvertretend
  auf Anweisung des Nutzers getroffen; gebaut wird nach dem Merge von Spur d durch die Orchestrierungs-Sitzung.
- **2026-12-02** — in Arbeit, gebaut auf `merge-1203` (nach dem Merge von Spur d). AK 2: `ClozeStrategy.SchoolTestConfigAsync`
  dekodiert je Lücke den gelösten Satz über den vorhandenen Endpunkt `POST creator/birkenbihl/decode`
  (`ClozeMarkup.SentenceOf`, Client `CreatorApi.DecodeSentenceAsync`) und setzt `Gap.Decoding`; `SentenceCardLine.From`
  macht das Wort der Lücke zu einem Paar mit ihrem Store-Eintrag und der Buch-Bedeutung (Wortgruppe zusammengefasst, Elision
  über den Wortteil; ohne Treffer keine Zeile). AK 1: `BriefingBuilder.WithoutSentenceCardAsync` streicht im `--schultest`
  aus `child.WeakWords` (Server-Schwelle `onlyWeak`) jedes Wort, das im Katalog eine Lücke mit Zeile hat – Kandidaten über den
  vorhandenen Endpunkt `GET creator/vocabulary/{id}/usage` (Client `GetVocabularyUsageAsync`), entschieden an der Lücke
  (per `VocabKey` oder Paar der Zeile, das die Lösung buchstabiert; ein Füllwort in fremder Zeile zählt nicht). Kein neuer
  Server-Endpunkt. Tests (`CreatorAgentTests`): AK 2 → `Schultest_traegt_je_Luecke_die_Wort_fuer_Wort_Zeile_…` und
  `Satzkarten_Zeile_fasst_Wortgruppe_und_Elision_…`; AK 1 → `Satzkarten_Auswahl_nimmt_schwache_Woerter_ohne_Satzkarte_…`.
  Rote Proben (je Rückbau, danach zurückgespielt): AK 2 – `Decoding` nicht gesetzt: Lücken mit Zeile erwartet 3, gemessen 0;
  Satz mit ungefülltem Platzhalter dekodiert: erwartet 3, gemessen 0; Paar der Lücke ohne Store-Eintrag: Glosse erwartet
  „das Pferd“, gemessen abweichend; Elisionszweig aus: Zeile erwartet, gemessen keine. AK 1 – Filter nicht angewandt: Auswahl
  erwartet 2 Wörter, gemessen 3 (Wort mit Satzkarte bleibt); Filter liefert nichts: erwartet 2, gemessen 0; jede Lücke des Worts
  zählt (auch ohne Zeile): erwartet 2, gemessen 1; jedes Paar des Worts in einer Zeile zählt (Füllwort): erwartet 2, gemessen 1.
  Prüfung: `dotnet build Pugling.sln -c Release` 0 Warnungen/0 Fehler, `dotnet format Pugling.sln --verify-no-changes` Exit 0,
  `dotnet test Pugling.sln -c Release` 3133 grün, 0 rot (Exit 0).
  Offen für die Abnahme: Mit `--use-weak` füllt die Scheibe der Unit wie bisher (B-524) über die schwachen Wörter hinaus auf
  `--count` auf; die Auswahl selbst enthält nur schwache Wörter ohne Satzkarte. Die Probe gegen Ollama und die echte DB steht aus.
- **2026-12-02** — Merge-Review Fund 1 behoben (Entscheidung der Orchestrierung: Variante (i)): Mit `--schultest --use-weak`
  besteht die Scheibe nur noch aus den schwachen Wörtern ohne Satzkarte (`UnitVocabulary.WeakOnly`, kein Auffüllen aus der Unit),
  `CreatorPipeline` setzt `ItemCount` auf deren Zahl (also `min(--count, Zahl)`); unter `DraftRules.MinItems` endet der Aufruf vor
  dem Modell mit Exit 3 und deutscher Meldung (`AgentNothingToDoException`, in `plan`/`exam` ein gescheiterter Teil). Test
  `Satzkarten_Schultest_entwirft_nur_die_schwachen_Woerter_ohne_Satzkarte` prüft `briefing.WordPairs`, die Satzzahl im Prompt und
  Exit 3 ohne Modellaufruf. Rote Proben: `WeakOnly` → `Slice` zurückgebaut: erwartet die drei schwachen Wörter, gemessen ein
  sicheres Wort („the deer …“) in `WordPairs`; `ItemCount` nicht gekürzt: erwartet „3 einzelne“ im Prompt, gemessen nicht gefunden
  (10). Damit ist der offene Abnahme-Punkt „füllt auf `--count` auf“ erledigt.
- **2026-12-02** — Merge-Review Fund 2 behoben: `create --mode weakness --schultest` meldete „keine schwach beherrschten Wörter“
  auch dann, wenn alle schwachen Wörter schon eine Satzkarte haben. Das Briefing zählt die weggefilterten Wörter
  (`CreatorBriefing.CardedWeakWords`), `WeaknessOutcome` trägt die Zahl, die Konsole nennt den richtigen Grund („Alle n schwach
  beherrschten Wörter … haben im Katalog schon eine Satzkarte“); beide Fälle Exit 3 ohne Modellaufruf. Test
  `FoerderAgentTests.Schultest_Foerderlauf_unterscheidet_keine_schwachen_von_schon_versorgten_Woertern`. Rote Probe: Zahl im
  Outcome auf 0 gesetzt: erwartet rot, gemessen rot („Alle 3 schwach beherrschten Wörter von Kind 4 …“ nicht gefunden).
- **2026-12-02** — abgenommen (Orchestrierung, Merge der Nachtläufe 2026-12-03). Gebaut 1c9324f1, Review-Fund 1 in 87564bf7, Re-Review in 92eedda0: `exam`/`plan` lehnen `--schultest --use-weak` ab (Exit 2, kein Modellaufruf), `--count` unter dem Minimum ist eine Fehlbedienung statt Exit 3 – je Test mit roter Probe. Belege auf `merge-1203` (92eedda0): .NET-Suite 3164/3164 grün (Release, Exit 0), Vitest 1676/1676, `tsc -b` sauber, `dotnet format --verify-no-changes` sauber; `frontend-reviewer`/`pugling-reviewer` im Merge-Review und Re-Review. Rollengang: E2E `satzkarte-birkenbihl` grün (Teil von 10/10); ein echter Modelllauf entfiel – `qwen2.5:14b-instruct` ist lokal nicht installiert (Frage an den Vater).
