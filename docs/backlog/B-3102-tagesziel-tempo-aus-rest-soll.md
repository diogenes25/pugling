---
tags: [typ/story, status/abgenommen, bereich/auswertung, rolle/supervisor]
aliases: [Tagesziel Tempo]
status: abgenommen
prio: P2
art: Wunsch
groesse: S
wo: beides
migration: "nein"
vertragsbruch: nein
quelle: B-1553
unverifiziert: false
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-3102 · Tempo gegen ein Tagesziel: Rest-Soll durch Tage bis zur nächsten Klassenarbeit

Das Tempo „Wörter je Lerntag“ steht gegen ein **Tagesziel** = Rest-Soll ÷ Lerntage bis zur nächsten Klassenarbeit des Fachs ([B-3101](B-3101-stand-zum-soll-auswertung.md)).

## Entscheidungen

1. **Ziel nur mit Klassenarbeit im Fach**; ohne Termin kein Ziel, das Tempo bleibt ohne Maßstab (kein erfundener Stichtag). Begründung: ohne Frist ist „je Tag“ nicht ableitbar.
2. **Lerntage zählt `ChildDutyDays`** (Pausen, Wochenenden nach Vater), nicht der Kalender.
3. **Einheit „Karten“** im Planer ist unberührt ([B-1100](B-1100-planer-zaehlt-karten-nicht-woerter.md)); das Ziel hier zählt Wörter des Soll-Stands.

## Akzeptanzkriterien

1. Rest 40 Wörter, 4 Lerntage → Ziel 10 je Tag. *Rot, wenn* Kalender- statt Lerntage zählen.
2. Ohne Klassenarbeit steht kein Ziel.


## Verlauf

- **2026-12-14** — Nachtlauf 2/B ([Protokoll](../pm-sitzung-2026-12-14-b2.md)): aus [B-1553](B-1553-soll-stand-aus-hausaufgaben-und-unterrichtsstoff.md) geteilt und gegrillt, Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Nicht gebaut: zu groß für diese Nacht, die Teile bauen aufeinander auf (B-3100 → B-3101 → B-3102).
- **2026-12-14** — Nachtlauf 3/B: nicht begonnen; baut auf B-3101.
- **2026-12-15** — Nachtlauf 2026-12-15 Spur A: Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Gebaut im selben `target-status` wie B-3101 (additive Felder `nextClassTestOn`, `learningDaysLeft`, `dailyTarget`): Rest = Soll − sicher, geteilt durch die Pflichttage (`ChildDutyDays.IsDutyDay`: Pausen und freier Sonntag zählen nicht) von heute bis **vor** dem Tag der nächsten geplanten Klassenarbeit des Fachs, aufgerundet; ohne Klassenarbeit kein Ziel. Entscheidung (neu): der Tag der Arbeit selbst zählt nicht als Lerntag; heute zählt. Test `Tagesziel_teilt_den_Rest_durch_Lerntage_bis_zur_Klassenarbeit` (3 Kalendertage, 1 Pause → 2 Lerntage → Ziel 3; Kalendertage gäben 2). Oberfläche: Zeile in „Stand zum Soll je Fach“ und unter dem Tempo im Profil. 65 von 65 grün (Lauf mit Wächtern), Frontend 836 grün.

- 2026-12-15 Rollengang (Browser, Wegwerf-DB, Port 55000/55001): Auswertung zeigt ‚Ziel 1 Wort je Lerntag (5 Lerntage bis 20.12.2026)‘; Einzahl-Fehler und leeres Profil im Rollengang gefunden und behoben (91b7eef1). Abgenommen. Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten.
