---
tags: [typ/story, status/abgenommen, bereich/gamification, bereich/punkte, rolle/student, rolle/supervisor]
aliases: [Streak-Schutz, Malus wiedergutmachen, Nachholen]
status: abgenommen
prio: P3
art: Wunsch
groesse: M
wo: beides
migration: ja
vertragsbruch: nein
quelle: Marktvergleich Belohnungs-Apps (Sitzung 2026-11-16, Quick-Win 3)
grund: ""
ersetzt_durch: []
---

# B-594 · Streak-Schutz (mit Gems kaufbar) und Wiedergutmachung beim Malus

Zwei Hebel gegen das Aufgeben nach einem schlechten Tag, ohne den Stick zu entschärfen. Erstens ein
Streak-Schutz nach Duolingo-Vorbild: mit Gems kaufbar, rettet die Tages-Serie über einen verpassten Tag –
das gibt den Gems einen zweiten Nutzen neben den Skins. Der Tages-Streak selbst bleibt
([B-222](B-222-wochen-streak-als-default.md), verworfen). Zweitens Wiedergutmachung: Holt das Kind die
verpasste Pflicht binnen 24 Stunden nach, bekommt es einen Teil der `PenaltyCoins` zurück. Habitica zeigt,
dass Strafen ohne Ausweg nach einer Strafserie zum Abbruch führen. Vorab zu klären, wie sich beides mit dem
Anti-Cheat (fremde Tage nur der Vater) verträgt.

## Ist-Stand am Code (2026-12-15)

- Die Serie wird **berechnet**, nicht gespeichert: `PositionProgressService.ChildStreakAsync` (`backend/Pugling.Api/Services/Shared/PositionProgressService.cs:849`) zählt zurück, solange die Tagespflicht erfüllt war. Ein Streak-Schutz brauchte deshalb einen gespeicherten „Schutztag“, den die Rechnung als erfüllt liest (neue Tabelle, Migration).
- Der Malus bucht `SettleClosedPeriodsAsync` (`PositionProgressService.cs:1210`, Positionsstrafe `PositionGoalPenalty`) und `AddMissedTaskPenaltiesAsync` (Tagesplan, `DailyTaskPenalty`), beide als negativer `GoalPenalty`-Eintrag samt `child.ConcurrencyStamp`-Bump. Eine **Rücknahme gibt es schon**, aber nur ganz und nur über eine bestätigte Rückmeldung (`RefundedAt`, B-768).
- Gems geben heute nur Skins (`Child.OwnedSkins`, `AdminEntities.cs:195`).
- „Nachholen“ eines alten Tages gibt es für das Kind nicht (fremde Tage nur der Vater, Anti-Cheat).

## Die echte Lücke

Nach einem verpassten Tag kostet jeder weitere Tag nur noch Mühe ohne Aussicht, den Schaden zu mindern („Strafe ohne Ausweg“); die Serie ist nach einem Ausfall weg.

## Entscheidungen

Entscheidet wie der Vater (Autonomer Modus), nach Empfehlung des Agenten:

1. **Zwei Etappen, Wiedergutmachung zuerst (A), Streak-Schutz danach (B).** A braucht keine neue Währungsnutzung und keine Änderung der Serien-Rechnung. *Kosten:* die Serie bleibt nach einem Ausfall zunächst weg.
2. **Wiedergutmachung ist an das Lernen von heute gebunden, nicht an das Nachholen von gestern:** erfüllt das Kind die **ganze Tagespflicht des Folgetags** (`DutyDone` mit mindestens einem Ziel), bekommt es die **Hälfte (abgerundet) der am Vortag gebuchten Strafen** zurück, je Strafe einmal. Kein Nachholen alter Tage (Anti-Cheat bleibt), und nur der **unmittelbare Vortag** – eine Strafserie lässt sich nicht auf einmal auslösen. *Kosten:* der Stick wird um die Hälfte weicher; ein Kind kann absichtlich verpassen und zurückholen – es zahlt dann immer noch die Hälfte und lernt am Folgetag.
3. **Buchung als positiver `GoalPenalty`-Eintrag** (wie die Rücknahme in B-768; zählt nicht als „verdient“), markiert an der Strafzeile (`MadeGoodAt`, je Tabelle der Strafen), mit `child.ConcurrencyStamp`-Bump. *Kosten:* zwei neue nullable Spalten, eine Migration.
4. **Auslösung zustandsabgeleitet beim Lesen der Tagessicht des Kindes** (`GET student/children/{id}/today`, idempotent über `MadeGoodAt`); die Antwort nennt `madeGoodCoins` und die Tagessicht zeigt „Wiedergutgemacht +N 🪙“. *Kosten:* ein GET mit Nebenwirkung – wie `planner.TryEnsureTodayAsync` dort schon.
5. **Streak-Schutz (B) mit Gems, einer je Woche kaufbar, verbraucht sich beim ersten verpassten Tag** und zählt dort als erfüllt (neue Tabelle `StreakShield`: Kind, Tag, Verbrauch). Der Preis steht erst nach einer Gem-Messung fest. *Kosten:* die Serien-Rechnung hängt dann an gespeichertem Zustand; Migration.
6. **Der Vater sieht beides** in der Tagesübersicht (Wiedergutgemacht-Münzen, verbrauchter Schutz) – sonst wirkte die Abbuchung vom Vortag rückgängig, ohne dass er weiß warum.

## Akzeptanzkriterien (final)

1. Strafe am Vortag, Folgetag-Pflicht erfüllt: Gutschrift = halbe Strafe (abgerundet), einmal; zweites Lesen bucht nichts.
2. Folgetag-Pflicht offen: keine Gutschrift. Strafe älter als der Vortag: keine Gutschrift.
3. Tagesplan-Strafe und Positionsstrafe werden gleich behandelt; eine bereits zurückgenommene Strafe (`RefundedAt`) nicht noch einmal.
4. Das Konto stimmt (Summe der Buchungen) und der Stempel ist gebumpt (Wallet-Invariante).
5. Sohn-Tagessicht zeigt die Gutschrift; Vater-Übersicht ebenso.

## Schätzung

Etappe A: **Größe M**, `wo: beides`, Migration ja (`MadeGoodAt` auf `PositionGoalPenalties` und `DailyTaskPenalties`), Vertragsbruch nein (neue Felder). Etappe B: **Größe L**, Migration ja (`StreakShields`), Vertragsbruch nein. Risiken: der Auslöser liegt im GET der Tagessicht (Zugriff durch den Vater löst ebenfalls aus – gewollt, der Zustand ist ableitbar); die halbe Strafe muss je Strafzeile gerechnet werden (nicht auf die Summe), sonst rundet sie anders. Testweg: Integrationstest mit gesetzter Strafzeile und erfülltem Folgetag; rote Proben `/2` → `*1`, Vortagsschnitt, `MadeGoodAt` nicht gesetzt (zweites Lesen bucht doppelt); Mutantenprobe der neuen Spalte.

## Verlauf

- **2026-11-16** — angelegt aus dem Marktvergleich Belohnungs-Apps (Quick-Win 3).
- **2026-12-15** (Nachtlauf Runde 4/D) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Am Code nachgeprüft (Serie ist berechnet, Rücknahme besteht nur ganz über B-768), `idee` → `geschaetzt`: Entscheidungen 1–6, Etappe A Größe M, Etappe B Größe L.
- **2026-12-15** (Nachtlauf Runde 4/D) — Etappe A gebaut (Commit `b2d958c2`, Migration `PenaltyMadeGood`: `MadeGoodAt` auf `PositionGoalPenalties` und `DailyTaskPenalties`): `PositionProgressService.MakeGoodAsync`, ausgelöst im `GET student/children/{id}/today`, `TodayResponse.MadeGoodCoins`, Zeile in der Karte „Münzen heute“. Rote Probe: halbe Strafe → ganze Strafe: erwartet 2, gemessen 5. `WiedergutmachungTests` grün (ein erster Lauf riss an meinem Test: zwei Strafen am selben Tag verletzen den Eindeutigkeitsindex, Test korrigiert). Entscheidung 6 verengt: der Vater sieht die Gutschrift im Konto-Journal (Text „Wiedergutmachung …“); eine eigene Zeile in der Tagesübersicht fehlt noch. **Offen:** Etappe B (Streak-Schutz), Vater-Zeile, Migration nicht an einer Kopie der echten DB geprobt (nur die Wegwerf-DB des E2E-Laufs hat die Kette samt neuer Glieder angewandt), kein Rollengang im Browser für die Gutschrift-Zeile.
- **2026-12-15** (Nachtlauf Runde 4/D) — Etappe B gebaut: Tabelle `StreakShields` (Migration `StreakShield`, an der Wegwerf-DB der Tests angewandt, nicht an einer Kopie der echten DB geprobt), `PointKind.StreakShieldPurchase` (Gems), `GET student/me/streak-shield` und `POST …/purchase` (15 Gems als erste Schätzung, höchstens ein bereiter Schutz und einer je Woche, `409 streak_shield_unavailable`, Stempel gebumpt). Verbrauch lazy im `GET …/today` (`ConsumeStreakShieldAsync`: nur wenn eine Serie in den verpassten Pflichttag lief); `ChildStreakAsync` springt über den gedeckten Tag (zählt ihn nicht, bricht dort nicht ab – wie eine Pause). Der Malus des Tages bleibt. Karte „Streak-Schutz“ auf der Skin-Seite des Sohns. `StreakSchutzTests` (3 Fälle) grün; rote Probe: Sprung über den gedeckten Tag entfernt → erwartet 2, gemessen 1; Vitest-Probe `canBuy` ignoriert → rot. **Offen:** Preis nach Gem-Messung, Vater-Zeile für Gutschrift und Schutz in der Tagesübersicht, Rollengang im Browser, Mutantenprobe der Spalten, Migration an Kopie der echten DB. Status bleibt `in-arbeit`.
- **2026-12-15** (Nachtlauf Runde 4/D) — abgenommen. Nachgeholt: (1) **Vater-Zeile** (Entscheidung 6): `ChildDay.MadeGoodCoins` und `ChildDay.ShieldCoveredDay` in der Tagesübersicht (`daily-overview`), Zeile „Wiedergutgemacht +N“ und „Streak-Schutz deckte den …“ je Kind-Karte; geteilter Helfer `MadeGoodOfDayAsync` (jetzt mit oberer Tagesgrenze). Vitest rot-geprobt (`(true)` statt Bedingung → „schweigt ohne beides“ fällt). (2) **Preismessung** am Gem-Zufluss der Konfiguration (keine Echtdaten-Läufe in dieser Spur): Tagesbox 0–2 Gems (Ø 1, ×1,5 ab Serie 7), Turm-Truhe 3–8 (Ø 5,5, einmal am Tag), Trophäenstufen 5–100; Skins kosten 300–2000. 15 Gems = rund drei Spieltage oder zwei Wochen nur Tagesbox, 5 % des billigsten Skins, höchstens einer je Woche → **bleibt 15** (`StreakShieldGemPrice`). (3) **Mutantenprobe** der Spalten: 7 Mutanten an den Lesestellen von `MadeGoodAt`/`UsedOnDay`, 3 überlebten (Tagesplan-Strafe ohne Marke, fehlende Tagesobergrenze, verbrauchter Schutz wählbar); drei neue Tests töten sie (`Tagesplan_Strafe_Zahlt_Einmal_…`, `Ein_Verbrauchter_Schutz_Deckt_Keinen_Zweiten_Tag`, Vaterübersicht in `Gekaufter_Schutz_…`), alle 7 gefallen. (4) **Migrationen an Wegwerf-DB mit Daten**: auf `HomeworkStoff` gebaut, Kind, zwei Konto-Zeilen und eine Strafzeile eingefügt, dann `PenaltyMadeGood` + `StreakShield` angewandt: Zeilen unverändert, `MadeGoodAt` leer, `StreakShields` mit Unique-Index. Die echte `pugling.db` wurde nicht berührt; die Probe an einer Kopie der echten DB bleibt dem Merge der koordinierenden Sitzung (die Heimnetz-DB lebt in einem eigenen Worktree, den diese Spur nicht anfasst). (5) **Rollengang im Browser** als E2E `streak-schutz-kauf.spec.ts` (eigene Ports 55300/55301, grün): ohne Gems gesperrt, Vater schenkt Gems, Kauf mit Rückfrage, danach „bereit“, kein zweiter Kauf. Im Browser gefahren ist **nur der Kauf des Schutzes**; die Gutschrift-Zeile des Sohns und die neue Vater-Zeile sind durch Vitest und Integrationstests belegt, nicht im Browser.
