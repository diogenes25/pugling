---
tags: [typ/story, status/abgenommen, bereich/auswertung, rolle/supervisor]
aliases: [Veraltete Zusammenfassung nach Nachtrag]
status: abgenommen
prio: P3
art: Wunsch
groesse: S
wo: beides
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-d.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1432 · Eine Tageszusammenfassung bleibt stehen, wenn der Tag durch einen Nachtrag neu berechnet wird

## User Story

Als **Vater** möchte ich erkennen, wenn die Sätze zu einem Tag älter sind als seine Zahlen, damit ich nicht zwei widersprüchliche Angaben lese.

## Ist-Stand am Code

Hinweis des `pugling-reviewer` im Nachtlauf d vom 2026-12-03 (B-739, 🟢). B-739 legt die Zusammenfassung bewusst in eine eigene Tabelle
(`DailySummary`), damit sie das Neuberechnen eines Tages (B-1028) übersteht – dann kann ihr Text aber den neuen Zahlen widersprechen.
`DailySummary.WrittenAt` ließe sich gegen `EvaluatedDay.CreatedAt` halten.

Daneben (🟢): Der Agent bildet „heute“/„gestern“ aus der Uhr des Rechners (`DateTime.Now`), der Server aus `LearningDay`; zu Hause gleich,
`FoerderAgentTests` kann um Mitternacht flattern.

## Entscheidungen

Stellvertretend auf Anweisung des Nutzers (Orchestrierung, 2026-12-02: „Beantworte die offenen Fragen der 4 Läufe nach deinen eigenen
Empfehlungen“):

1. **Kennzeichnen, nicht ausblenden, nicht löschen.** Ist `DailySummary.WrittenAt` älter als die jüngste Auswertung des Tages
   (`EvaluatedDay.CreatedAt`), zeigt das Vater-Web die Sätze mit dem Hinweis „geschrieben vor dem Nachtrag“. Der Text bleibt lesbar, der
   nächste `summary`-Lauf überschreibt ihn.
2. **Der Server liefert das Flag**, der Client stellt nur dar (additives Feld an `DailyEvaluationResponse`).
3. **Der 🟢-Nebenbefund wird mitbehoben:** Der Agent bildet „heute“ nicht mehr aus der Rechneruhr, sondern in der Zone des Lerntags
   (`Agent:TimeZone`, Vorgabe `Europe/Berlin` wie `LearningDay:TimeZone`).

## Akzeptanzkriterien

1. Nach einem Nachtrag zum Tag (neue Antwort mit diesem Tag, Tag wird neu ausgewertet) trägt jede Zeile des Tages `summaryStale: true`; ohne
   Nachtrag `false`. *Rot, wenn* der Vergleich fehlt oder umgekehrt ist.
2. Ein neuer `summary`-Lauf nach dem Nachtrag macht das Flag wieder `false`. *Rot, wenn* das Flag hängen bleibt.
3. Das Vater-Web zeigt bei `summaryStale` den Hinweis „geschrieben vor dem Nachtrag“ neben dem Text. *Rot, wenn* der Hinweis fehlt.
4. Der Agent nimmt „heute“ aus der Zone `Agent:TimeZone`. *Absichtserklärung* (die Uhr lässt sich im Agenten-Test nicht verstellen).

## Verlauf

- **2026-12-02** — angelegt im Nachtlauf d (Review-Hinweis zu B-739); Entscheidungen stellvertretend auf Anweisung des Nutzers (Orchestrierung,
  2026-12-02) → direkt `in-arbeit` im Sprint 2 von Nachtlauf d (S, keine Migration, additiver Vertrag).
- **2026-12-02** — `in-arbeit` → `abgenommen` (Nachtlauf d, Sprint 2). Rote Probe vor dem Fix: `Nachtrag_kennzeichnet_die_Zusammenfassung_als_veraltet`
  fiel an Zeile 161 (erwartet `summaryStale: true`, gemessen `false`, der Tag war schon neu ausgewertet: `correctAnswers` 2). Mutanten M18
  (Flag immer `false`) und M19 (Vergleich umgedreht) rot; Vitest F2 (Flag verloren) rot. Re-Review-Fund 🟡: der Nachtlauf schrieb nur
  gestern, ein älterer veralteter Tag behielte sein Flag → `summary` ohne `--day` schreibt jetzt gestern **und** jeden veralteten Tag im
  Fenster; rote Probe `Nachtlauf_schreibt_veraltete_Tage_im_Fenster_neu` an Zeile 426 (Exit erwartet 0, gemessen 3), Mutante M24 rot.
  Hinweistext nach dem `frontend-reviewer` abgeschwächt („die Zahlen *können* sich geändert haben“ – ein Nachtrag ohne neue Antwort öffnet den
  Tag auch). E2E: der zweite Nachtrag zeigt den Hinweis im Browser. 🟢 Seitenlimit der Liste → B-1434.
