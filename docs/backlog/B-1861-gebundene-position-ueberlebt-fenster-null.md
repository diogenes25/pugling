---
tags: [typ/story, status/abgenommen, bereich/backend, rolle/vater, rolle/student]
aliases: [Gebundene Position überlebt Fenster 0]
status: abgenommen
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-13-h.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1694]
wartet_auf: ""
---

# B-1861 · Eine von Hand gebundene Position endet zu früh, wenn das Fenster ihrer gestarteten Arbeit auf 0 geht

Gelesen in Sprint 280 (B-1694, Spur h, [Protokoll](../pm-sitzung-2026-12-13-h.md)), **nicht nachgestellt**. Wird das
Vorbereitungsfenster einer schon gestarteten Klassenarbeit nachträglich auf 0 gesetzt, schließt die Regel aus B-758 ihre
Vorbereitung. Nach dem Lesen von `ClassTestPrepService.AlignSpansAsync` trifft das auch Positionen, die der Vater
ausdrücklich per `sourceKlassenarbeitId` gebunden hat. Die Pflicht endet dann sofort statt am Vortag der Arbeit.

**Soll** (B-1694, Entscheidung 10): Eine ausdrücklich gebundene Position folgt dem Termin und läuft bis zum Vortag der
Arbeit, wie bei einer Arbeit, die von Anfang an Fenster 0 hat (B-1694, Entscheidung 4). Die vom Start angelegten
Positionen schließen weiter nach B-758.

**Erst reproduzieren.** Ein Test in `VorbereitungEndetMitDerArbeitTests`: Arbeit in D+5 mit Fenster 7 und Bündel, von Hand
gebundene Position, die Arbeit startet, dann `PATCH class-tests/{id}` mit `prepWindowDays: 0`. Erwartet wird
`dutyUntil == D+4` für die gebundene Position. Ist das schon der Fall, wird die Story `verworfen` (Grund: gemessen).

## Verlauf

- **2026-12-13** — angelegt aus Frage 4 an den Vater (Sprint 280), entschieden im Auftrag des Nutzers als B-1694,
  Entscheidung 10. Am Code gelesen, nicht nachgestellt.
- **2026-12-14** — Nachtlauf b ([Protokoll](../pm-sitzung-2026-12-14-b.md)): reproduziert (rote Probe: erwartet dutyUntil 08.03.2030, gemessen 03.03.2030), gebaut mit Migration `HandGebundeneVorbereitung` (`SourceBoundBySupervisor`; Altzeilen = vom Start gemacht), Test `Fenster_Null_Nach_Dem_Start_Laesst_Die_Gebundene_Position_Bis_Zum_Vortag_Laufen`. **abgenommen**: Suite grün bis auf unabhängige Lastfehler (siehe Protokoll), `pugling-reviewer` (kein 🔴 zu dieser Story; 🟢 HandOver behält das Flag). Commit ae44a95a. Rollengang: kein UI-Pfad, Ersatz Integrationstest. Migration nicht an Heimnetz-Kopie geprobt.
