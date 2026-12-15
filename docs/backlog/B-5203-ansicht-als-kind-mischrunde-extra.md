---
tags: [typ/story, status/gegrillt, bereich/training, rolle/supervisor, rolle/student]
aliases: []
status: gegrillt
prio: P3
art: Wunsch
groesse: L
wo: beides
migration: ja
vertragsbruch: nein
quelle: "B-1443 (Spur g, Nachtlauf 2026-12-15)"
unverifiziert: false
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-5203 · Ansicht als Kind: Mischrunde und Extra-Training folgenlos spielbar

Erste Hälfte von [B-1443](B-1443-ansicht-als-kind-bonusbereich.md): die beiden Bonus-Wege mit gleicher Mechanik wie die Pflichtübung.

## Entscheidungen

1. **Dieselbe Wand, zwei neue eigene Läufe.** `MixedReviewRun` und `ExtraTrainingRun` (samt Antwortzeilen) bekommen die Spalte `Impersonated` (Migration, Bestandszeilen `false`); `ImpersonationWall.IsOwnRun` kennt sie, der globale Abfragefilter blendet sie für alle anderen Leser aus, `ImpersonationWriteFilter` nimmt Start und Abgabe beider Controller in die Freigabeliste. Begründung: ohne eigenen Lauf verwürfe die Wand die Startzeile, die Abgabe fände keinen Lauf. Kosten: eine Migration, vier Ausnahmen mehr in einer Liste, die bewusst klein bleiben soll.
2. **Gerechnet wird wie beim Kind, gebucht wird nichts** (B-1442 Entscheidung 4): Münzen, Gems, Box, `IntroducedAt` bleiben beim Kind unberührt; die Antwort trägt die Punkte „zählt nicht“. Kosten: der Vater sieht Punkte, die nie ankommen – so gewollt.
3. **Tagesdeckel und Spielzeit des Kindes zählen nicht gegen den Vater:** Läufe unter `imp` sind für `ExtraTrainingService`/`MixedReviewService`-Zähler unsichtbar (Filter aus Entscheidung 1). Prüfen: jede Zählung „heute schon n Läufe“ liest über den Filter.
4. **Turmspiel und Tagesbox bleiben gesperrt** → [B-5204](B-5204-ansicht-als-kind-turmspiel.md), [B-5205](B-5205-ansicht-als-kind-tagesbox.md).
5. **Oberfläche:** Startknöpfe von Mischrunde und Extra-Training in der Ansicht als Kind freischalten, Banner „zählt nicht“ wie bei der Pflichtübung. Tor in `ConventionGuardTests`: jeder Eintrag der Freigabeliste mit Fall-Nachweis (wie B-1442).

Geschätzt M–L, `wo: beides`, Migration ja → im Nachtlauf als zwei Sprints (Server, dann Oberfläche).

## Verlauf

- **2026-12-15** — Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten. Aus B-1443 geteilt (Empfehlung der Vornacht übernommen); `gegrillt`, nicht gebaut: Spur g hatte in dieser Nacht fünf andere Stories, die Migration und das Tor brauchen einen eigenen Review-Zähler.
