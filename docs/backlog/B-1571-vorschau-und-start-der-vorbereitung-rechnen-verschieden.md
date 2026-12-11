---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit]
aliases: []
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: "backend"
migration: nein
vertragsbruch: nein
quelle: "B-944 (geteilt im Nachtlauf a 2026-12-09, Befunde am Code geprüft)"
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
nachgeschaut: 2026-12-11
---

# B-1571 · Vorschau und Start der Vorbereitung rechnen die Tagesdosis verschieden

**User Story.** Als Vater möchte ich, dass die Karten je Tag in der Klassenarbeits-Liste dieselbe Zahl sind, die das Kind
nach dem Start der Vorbereitung täglich spielen muss, damit ich die Last vor dem Anlegen richtig einschätze.

**Ist-Stand.** Die Vorschau teilt durch das ganze Fenster: `DailyCards(c, WindowOf(k))`
(`Services/Shared/ClassTestPrepService.cs:161`). Der Start teilt durch die Resttage: `days = ScheduledDate − today`,
`DailyCards(c, days)` (`:315`, `:320`).

**Die echte Lücke.** Eine Arbeit, die 3 Tage vorher angelegt wird (Fenster 7), oder eine Vorbereitung, die spät startet, zeigt
ceil(n/7) Karten und verlangt danach ceil(n/3).

**Akzeptanzkriterien (Entwurf).**

1. Vor dem Start rechnet die Vorschau mit denselben Tagen, die der Start an diesem Tag nähme (`min(Fenster, Resttage)`).
2. Regressionstest: Arbeit 3 Tage voraus, Fenster 7. Die Vorschau zeigt dieselbe Zahl wie `NewItemsPerDay` der angelegten Position.

**Offene Punkte.**

- Welche Zahl soll die Vorschau zeigen, solange das Fenster noch nicht offen ist? Vorschlag: die Dosis am ersten Fenstertag, denn dann startet die Vorbereitung.

## Entscheidungen

1. **Die Vorschau rechnet mit `min(Fenster, Resttage)`.** Das sind genau die Tage, die ein Start an diesem Tag nähme;
   vor dem Fenster ist das Minimum das Fenster selbst, also die Dosis am ersten Fenstertag (Vorschlag des offenen Punkts).
   Begründung: Der Vater soll die Last lesen, die das Kind bekommt. Kosten: Die Vorschau ist eine Vorhersage für „Start
   heute“; startet das Kind erst Tage später, wird die Dosis danach höher – das ist dieselbe Regel, nur später angewandt.
2. **Eine Funktion rechnet die Tage für Vorschau und Start.** Begründung: zwei Rechnungen sind der Defekt. Kosten: keine.

## Akzeptanzkriterien

1. Vor dem Start rechnet die Vorschau mit `min(Fenster, Resttage)`. *Rot, wenn* eine Arbeit im Fenster, noch nicht
   gestartet, mit aktivem Plan (der Plan entstand nach der Arbeit) in der Liste eine andere Zahl zeigt als die Summe der
   `NewItemsPerDay` nach dem Login.
2. Vor dem Fenster bleibt die Vorschau bei `ceil(n / Fenster)`. *Rot, wenn* eine Arbeit weit voraus die Resttage nimmt.

## Schätzung

**Größe: S**, keine Migration, kein Vertragsbruch. Eine Zeile in `ClassTestPrepService.SummaryAsync` plus Test.

## Verlauf

- **2026-12-09** — aus [B-944](B-944-vorbereitungs-pflicht-restpunkte.md) herausgelöst (Nachtlauf a, Protokoll [pm-sitzung-2026-12-09-a.md](../pm-sitzung-2026-12-09-a.md)); Ist-Stand am Code des Branches `claude/nachtlauf-2026-12-09-a-a1db3e` geprüft.
- **2026-12-10** — gegrillt (autonom, Freigabe 1: `art` Defekt) und geschätzt im Nachtlauf a ([pm-sitzung-2026-12-10-a](../pm-sitzung-2026-12-10-a.md)); Ist-Stand am Code von `dea48efb` nachgeprüft.
- **2026-12-11** — rote Probe: `VorbereitungsRaenderTests.cs:104` `Vorschau_Im_Fenster_Vor_Dem_Start_Zeigt_Die_Dosis_Des_Starts` vor dem Fix **erwartet 4, gemessen 2** (ceil(10/7) statt ceil(10/3)). Ist-Stand präzisiert: das Szenario „3 Tage voraus“ aus dem Entwurf war schon grün, weil das Anlegen im Fenster sofort startet – die Lücke braucht einen Plan, der nach der Arbeit entsteht.
- **2026-12-11** — gebaut: `ClassTestPrepService.DoseDays` = min(Fenster, Resttage), gelesen von Vorschau (`SummaryAsync`) und `AddPositionsAsync`. AK 1 → `VorbereitungsRaenderTests.cs:104`, Mutante `B-1571-a` (Vorschau wieder `WindowOf`) → rot. AK 2 (vor dem Fenster) → `VorbereitungsRaenderTests.cs:125` (vor dem Fix schon grün, hält das Bestehende), Mutante `B-1571-b` (nur Resttage) → rot.
- **2026-12-11** — Rollengang Kopie `:5201`: Friedrichs echte Mathe-Arbeit (16.12., Bündel schon im Plan 19) zeigt vor und nach dem Start beim Login 4 Karten/Tag; der Start legte keine Position an (alles im Plan). Der Fall „Plan nach der Arbeit“ ist im Integrationstest belegt, nicht an echten Daten.
- **2026-12-11** — **abgenommen** (Sprint 1 Nachtlauf a): Commit `9fc932be`; Rollengang an der Kopie `:5201` (Vater + Sohn abgenommen, Creator Regressionszeuge), `pugling-reviewer` ohne Blocker (1 🟡 behoben), Mutanten nach der letzten Änderung alle belegt; volle Suite 3495 von 3496 grün – der eine rote Test (`DayPreviewTests`, UTC-Fenster, allein 5/5 grün) liegt außerhalb des Diffs → [B-1651](B-1651-tagesvorschau-test-kippt-um-utc-mitternacht.md).
- **2026-12-11** — Nachschau (Nachtlauf a, [Protokoll](../pm-sitzung-2026-12-11-a.md)): `DoseDays` (`ClassTestPrepService.cs:150`) liest Vorschau (`SummaryAsync`) und Start (`AddPositionsAsync`) gleich; der Divisor bleibt ≥ 1, weil die Vorschau bei `today >= ScheduledDate` vorher zurückkehrt und der Start nur im Fenster (`InWindow`: `today < ScheduledDate`, `:75-80`) läuft; `DailyCards` hat zusätzlich `Math.Max(1, days)` (`:154`). Kein Befund.
