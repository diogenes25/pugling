---
tags: [typ/story, status/abgenommen, bereich/supervisor, rolle/supervisor]
aliases: []
nachgeschaut: "2026-12-11"
status: abgenommen
prio: P2
art: Defekt
groesse: S
wo: beides
migration: ""
vertragsbruch: "nein – vier Felder additiv an GlanceDuty"
quelle: docs/pm-sitzung-2026-12-10.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1640 · Kind-Hub: „Tagesziel heute“ zählt die Wochenziele mit

## User Story

Als Vater will ich im Kind-Hub dieselbe Aufteilung „heute / Woche“ sehen wie auf meiner Startseite und beim Sohn,
damit ich nicht zwei verschiedene Zahlen für denselben Tag lese.

**Fund aus dem Review von B-1636** (am Code): `VaterKindUebersicht.tsx:62-63` beschriftet `duty.goalsTotalToday` aus
`at-a-glance` als „Tagesziel heute“. Die Zahl kommt aus `ChildrenGlanceService` → `GlanceDayAsync` → `DayGoalsAsync`
und zählt die Wochenziele mit – derselbe Fehler, den B-1636 auf der Startseite behebt, eine Seite weiter. Bei Friedrich
stünde dort wieder 15, während die Startseite „heute 0/11 · Woche 0/4“ zeigt.

Möglicher Weg: `PlanDayGoals` zählt in derselben Schleife getrennt nach `IsDailyDuty(cadence)`, `GlanceDuty` bekommt
die Teile additiv (wie `ChildDay` in B-1636); mindestens die Beschriftung darf nicht mehr „Tagesziel“ heißen.

## Akzeptanzkriterien

1. `at-a-glance` trägt je Kind `dailyGoalsTotalToday`/`dailyGoalsMetToday` und `weeklyGoalsTotalToday`/`weeklyGoalsMetToday`,
   nach derselben Regel wie `ChildDay` und `today` (B-1636): heute = täglich und „täglich bis erledigt", Woche = jede andere
   Taktung mit Ziel. Beide Teile ergeben `goalsTotalToday`.
2. Der Kind-Hub zeigt im Kasten „Pflicht" die Zeile „Ziele heute n/m · Woche n/m" (dieselbe Regel wie die Startseite, eine
   Funktion für beide) und je einen Balken für heute und für die Woche; „Tagesziel heute" verschwindet.
3. Ein Kind nur mit Wochenziel zeigt keinen Balken für heute.
4. An der Kopie der echten DB stimmen Kind-Hub, Startseite und Arcade für alle Kinder überein.

## Verlauf

- **2026-12-10** — angelegt (Review B-1636, Sprint 204). Nicht in B-1636: die Story nannte die Startseite und die
  Sohn-Startseite; der Blick braucht ein eigenes Vertragsfeld in `GlanceDuty`.
- **2026-12-10** — ausformuliert, gegrillt und geschätzt in einem Schritt (Freigabe des Vaters „Ja, B-1640 bauen"; der Weg
  stand in der Story, keine offene Frage): Größe S, keine Migration, Vertrag additiv. Weitere Leser derselben Zahl
  (Retro-Regel Sprint 204) gesucht: außer dem Kind-Hub liest niemand `goalsTotalToday`, auch Agent und Client nicht.
- **2026-12-10** — gebaut und abgenommen. Server: `DayGoalsAsync` zählt den Heute-Anteil in derselben Schleife
  (`IsDailyDuty`), `GlanceDay` leitet die Woche als Rest ab (die Teile ergeben immer die Summe), `GlanceDuty` trägt vier
  Felder additiv. Frontend: `zieleText` liegt jetzt einmal in `blick.ts` und wird von Startseite und Kind-Hub gelesen; der Hub
  zeigt die Zeile und je einen Balken für heute und Woche, beide als Schmuck (`aria-hidden`), weil die Zeile die Zahlen
  trägt. Tests: `ZieleHeuteUndWocheTests` prüft den Blick mit, `SchlankeTagesrechnungTests` vergleicht auch den
  Heute-Anteil mit der Tagessicht (Hinweis des Backend-Reviews), `VaterKindUebersicht.test.tsx` neu, `blick.test.ts`.
  - **Rollengang** an der Kopie der echten DB (:5201 / :5197): Blick, Startseite und `today` gleich für alle drei Kinder –
    Friedrich heute 0/11 · Woche 0/4, Testjunge 0/5 · 0/4, Theodor 1/4 · 0/11. Kind-Hub Friedrich und Theodor im Browser:
    „Ziele heute 0/11 · Woche 0/4“ bzw. „1/4 · 0/11“, kein „Tagesziel heute“ mehr.
  - **Mutanten** (gemessen an 999af96f + Arbeitsbaum, 2026-12-10):

    | Mutante | Stelle | erwartet | gemessen |
    |---|---|---|---|
    | M1 Woche zählt als heute | PositionProgressService.cs:794 | rot | rot |
    | M2 „bis erledigt“ nicht heute | PositionProgressService.cs:794 | rot | rot |
    | M3 Woche = Summe | ChildrenDashboardService.cs:57 | rot | rot |
    | M4 Teile vertauscht | ChildrenGlanceService.cs:43 | rot | rot |
    | M5 Balken heute aus der Summe | VaterKindUebersicht.tsx:66 | rot | rot |
    | M6 Text-Teile vertauscht | VaterKindUebersicht.tsx:64 | rot | rot |
    | M7 Woche fehlt im Text | blick.ts:29 | rot | rot |
    | M5b wie M5, nach dem Review | VaterKindUebersicht.tsx:66 | rot | rot |
    | M8 Balken nicht Schmuck | VaterKindUebersicht.tsx:66 | rot | rot |
    | M9/M10 wie M1/M2 gegen den Tagessicht-Vergleich | PositionProgressService.cs:794 | rot | rot |

    Grundlinie nach jedem Zurückspielen grün.
  - **Reviews:** pugling-reviewer ohne Blocker (Suite 3479/3479 grün, Solution-Build 0 Warnungen); frontend-reviewer ohne
    Blocker, ein „Sollte“ (Balken-Label widerspricht der Zeile → Schmuck) und zwei „Kann“ (Fixture getypt übernommen;
    Beschriftung der zwei Balken nicht – die Zeile darüber nennt heute vor Woche in derselben Reihenfolge).
