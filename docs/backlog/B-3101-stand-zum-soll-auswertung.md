---
tags: [typ/story, status/abgenommen, bereich/auswertung, rolle/supervisor]
aliases: [Stand zum Soll]
status: abgenommen
prio: P2
art: Wunsch
groesse: M
wo: beides
migration: "nein"
vertragsbruch: nein
quelle: B-1553
unverifiziert: false
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-3101 · Stand zum Soll in der Auswertung: sichere Wörter durch Wörter des bisherigen Stoffs

Die Auswertung zeigt je Vokabelfach **„x von y Wörtern sicher“** gegen den bestätigten Stoff aus [B-3100](B-3100-hausaufgabe-stoff-zuordnung.md); ohne Stoff „kein Soll bekannt“.

## Entscheidungen

1. **Stoff bis heute = die Vereinigung aller bestätigten Zuordnungen des Fachs** (wächst mit dem Schuljahr). Eine Klassenarbeit ist **keine** Obergrenze. Begründung: zwei Regeln für den Nenner verwickelten die Zahl; die Klassenarbeits-Bereitschaft bleibt als eigene Zahl bestehen.
2. **„Sicher“ = die Schwelle der Klassenarbeits-Bereitschaft** (`ClassTestReadinessService`, `WeakBelowPercent`), keine zweite Messung derselben Sache.
3. **Anzeige:** in der Vater-Auswertung je Fach mit Zähler und Nenner und im Heute-Blick je Kind; die Trefferquote bleibt daneben als eigene, beschriftete Zahl.
4. **Ohne Soll nie 0 % und nie 100 %:** „kein Soll bekannt“.

## Akzeptanzkriterien

1. Hundert Wörter Soll, 31 sicher → „31 von 100 Wörtern“. *Rot, wenn* nur ein Prozentwert erscheint.
2. Wenige, aber perfekt geübte Wörter stehen niedrig (Gegenprobe zum heutigen Fehler der Trefferquote).
3. Fach ohne bestätigten Stoff: „kein Soll bekannt“.


## Verlauf

- **2026-12-14** — Nachtlauf 2/B ([Protokoll](../pm-sitzung-2026-12-14-b2.md)): aus [B-1553](B-1553-soll-stand-aus-hausaufgaben-und-unterrichtsstoff.md) geteilt und gegrillt, Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Nicht gebaut: zu groß für diese Nacht, die Teile bauen aufeinander auf (B-3100 → B-3101 → B-3102).
- **2026-12-14** — Nachtlauf 3/B: nicht begonnen; baut auf die bestätigte Zuordnung aus B-3100, deren Oberfläche noch ohne Setzen von Hand ist. Nächster Schritt: Zähler „x von y“ aus `ClassTestReadinessService` über die bestätigten Wortbereiche.
- **2026-12-15** — Nachtlauf 2026-12-15 Spur A: Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Am Code nachgeprüft: B-3100 liefert die bestätigte Zuordnung (`Homework.StoffSeriesUnitId/-WordFrom/-WordTo`), `ItemProgress.WeakBelowPercent` = 50 ist die Schwelle der Klassenarbeits-Bereitschaft. Gebaut: `TargetStatusService` + `GET supervisor/children/{id}/evaluations/target-status` (je Fach mit bestätigtem Stoff „x von y“, Fächer ohne Stoff fehlen), Vater-Auswertung „Stand zum Soll je Fach“ mit „kein Soll bekannt“; Wortnummer n = n-tes eindeutige Wort der Unit in Übungs- und Item-Reihenfolge (deckt sich mit `WordCountAsync`). Test `Stand_zaehlt_die_Vereinigung_der_bestaetigten_Bereiche_und_nur_diese` grün (62 von 63 im Lauf, der eine rote Wächter war der gepinnte Zähler ungepagter Array-GETs, 41 → 42, nicht vorhergesagt, zählt 1). **Offen:** der Heute-Blick je Kind (Entscheidung 3, zweiter Teil) ist nicht gebaut; rote Probe und Rollengang stehen aus.

- 2026-12-15 Rollengang: Zeile ‚Stand zum Soll je Fach‘ grün (nach Fix für leeres Profil). Bleibt in-arbeit: der Heute-Blick je Kind (Entscheidung 3) ist nicht gebaut – als Idee B-4100 abgelegt.
- 2026-12-15 Heute-Blick je Kind gebaut (`SollZeilen` im Vater-Dashboard, nutzt `stoffZeile`/`target-status`, kein neuer Endpunkt). Test `Stand zum Soll im Heute-Blick` plus rote Probe (Kind 6 liest den Stand von Kind 5 → fällt). Rollengang im Browser: Zeile „Stand zum Soll: kein Soll bekannt“ steht im Blick; der Stoff-Fall ist in der Auswertung grün und im Komponententest gedeckt. Abgenommen.
