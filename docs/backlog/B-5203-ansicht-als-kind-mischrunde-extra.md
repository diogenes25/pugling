---
tags: [typ/story, status/abgenommen, bereich/training, rolle/supervisor, rolle/student]
aliases: []
status: abgenommen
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

## Entscheidungen (Spur d, 2026-12-17)

6. **Gebaut wie gegrillt (1–5), eine Abweichung:** der Zähler „halbiert je Lauf“ und der Tagesdeckel lesen die Läufe des **Kindes** über den Abfragefilter – ein Lauf der Ansicht zählt nirgends. Der Vater spielt darum immer zum vollen Wert (100 %), wie ein Kind beim ersten Lauf. Kosten: er sieht nie die halbierte Stufe; gewollt, weil er den Stand des Kindes sieht, nicht seinen eigenen.
7. **Die offene Runde je Ansicht:** je Konto der Ansicht höchstens eine offene Mischrunde und eine offene Bonus-Runde je Übung (zwei gefilterte Indizes je Tabelle, weil NULL in SQLite nie gleich NULL ist). Der Start in der Ansicht nimmt nie die offene Runde des Kindes auf und umgekehrt.
8. **Sperre bleibt die des Kindes:** das Tor („drei Tagesziele erfüllt“) liest den Stand des Kindes; hat es sein Soll nicht erfüllt, ist der Bonus auch dem Vater zu – er sieht den Grund wie das Kind.

## Verlauf (Fortsetzung)

- **2026-12-17** (Nachtlauf d) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Am Code nachgeprüft: Wand und Abfragefilter trugen nur Übungs- und Test-Läufe; Start und Abgabe beider Controller waren nicht freigegeben. Gebaut in zwei Sprints. **Server:** Migration `AnsichtBonusLaeufe`, Spalten `Impersonated`/`ImpersonatorAccountId` an `MixedReviewRuns`/`ExtraTrainingRuns`, Abfragefilter (auch `MixedReviewCards`), Wand, vier Aktionen auf der Freigabeliste samt gepinnter Liste in `ConventionGuardTests`; neue Tests `AnsichtBonusTests` (3) und `AnsichtBonusLaeufeMigrationTests` (1); 233 grün (Mischrunde, ExtraTraining, Impersonation, Schema-/Konventionstore, alle Migrationstests). **Oberfläche:** Startknöpfe frei, „(zählt nicht)“ am Ergebnis, alter Sperrsatz im Bonusbereich weg; 66 Tests grün, ganze Frontend-Suite 2317/2318 (ein unbeteiligter Filter-Test fiel einmal unter Last und lief einzeln grün). Rote Proben: Abfragefilter der drei Entitäten entfernt → 3 von 3 neuen Backend-Tests rot; Ansichts-Zweig von `OwnRuns` entfernt (Bonus) → 1 von 3 rot (offene Läufe nicht getrennt); Migration ohne `[Impersonated] = 0` im Kinder-Index → Migrationstest rot (UNIQUE constraint failed MixedReviewRuns.ChildId); Startknopf wieder gesperrt → 3 Frontend-Tests rot. Bestandstest angepasst (vorhergesagt: die Ansicht-Sperrliste nutzte den Mischrunden-Start als Beispiel einer gesperrten Aktion, jetzt Turmspiel-Start). Abnahme nach Review am Lauf-Ende.

- **2026-12-17** (Nachtlauf d, Abnahme) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Review: pugling-reviewer ohne 🔴/🟡 (🟢: View-Token ohne `aid` praktisch unerreichbar; Planer-Cutoff löscht offene Ansichts-Runden nicht, der Start räumt sie am Folgetag); frontend-reviewer 🟡 „Suffix im Ergebnis der Bonus-Runde ohne Test“ → behoben (Test `Bonus-Runde – Ergebnis in der Ansicht als Kind`, 41/41 grün; zählt 1 auf den Zähler). Rollengang: kein Browser im Lauf, Ersatz sind die Integrationstests bzw. Komponententests dieser Story (benannt oben); Nachprüfung am echten Kind-/Vater-Web bleibt dem Morgen.
