---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/student]
aliases: [Pflicht und Karten einer Position in einer Zeile]
status: abgenommen
prio: P2
art: Frage
groesse: S
wo: beides
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-b.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1414 · Pflicht und fällige Karten derselben Position: eine Zeile oder zwei?

Risiko 1 aus der Schätzung von [B-220](B-220-learning-queue-im-sohn-dashboard.md), im Nachtlauf Spur b gebaut **wie
Entscheidung 3 es sagt** (zwei Einträge) und vom `frontend-reviewer` als 🟡 2 gemeldet. Laut B-220 ist die Darstellung
„mit dem Nutzer bei der Bestätigung zu klären“ – darum eine Frage, keine Reparatur.

## Ist-Stand am Code

`backend/Pugling.Api/Services/Student/ChildQueueService.cs` legt je Position mit offener Pflicht einen `duty`-Eintrag
(mit Preis) und, wenn Karten fällig sind, einen `cards`-Eintrag (Preis 0, `duty = true`) an. In „Heute“ steht die Pflicht
oben (Preis), die Karten derselben Position unten (ohne Preis); beide tragen denselben Titel und führen in denselben Weg.
Die Kartenzeile zeigt weder Preis noch „freiwillig“ und liest sich wie eine zweite, unbeschriftete Aufgabe.

## Offene Punkte

1. Soll der Server Pflicht und Karten einer Position zu **einem** Eintrag zusammenführen (Pflicht mit Kartenzahl), oder
   bleiben es zwei Einträge? *Empfehlung:* zusammenführen auf dem Server – der Client bleibt reiner Darsteller, und die
   Reihenfolge nach dem Preis trägt je Position genau eine Zeile. Überfällige Karten einer Pflicht-Position bräuchten dann
   eine Regel (Zeile unter „überfällig“ mit Preis, oder Pflicht unter „heute“ mit dem Hinweis „Karten überfällig“).

## Entscheidungen

*Getroffen stellvertretend auf Anweisung des Nutzers (Orchestrierung, 2026-12-02) – der Nutzer ließ die offenen Fragen der vier Läufe nach der Empfehlung der Orchestrierung
beantworten.*

1. **Eine Zeile je Position, zusammengeführt auf dem Server.** `ChildQueueService` legt für eine Position mit offener
   Pflicht genau einen `duty`-Eintrag an: Preis wie bisher, die fälligen Karten als `count` („+ n Karten fällig“). Eine
   eigene `cards`-Zeile gibt es nur für Positionen **ohne** offene Pflicht (freie Position, erfüllte Pflicht). Der Client
   bleibt reiner Darsteller.
2. **Überfällige Karten einer Pflicht-Position:** die Zeile bleibt in der Gruppe ihrer Pflicht (Pflicht hat Vorrang) und
   trägt den Hinweis „Karten überfällig“ – im Vertrag das neue Feld `QueueEntry.CardsOverdue` (additiv, kein Bruch).

## Akzeptanzkriterien

1. Eine offene Tagespflicht mit fälligen Karten ist **eine** Zeile (`duty`, Preis, `count` = fällige Karten); es gibt keine
   `cards`-Zeile derselben Position. Rot, wenn die Kartenzeile zurückkehrt oder die Zahl fehlt.
2. Liegen Karten dieser Position vor heute, bleibt die Zeile unter „heute“ mit `cardsOverdue = true`; „überfällig“ trägt
   keine Zeile dieser Position. Rot, wenn die Pflicht nach „überfällig“ wandert oder der Hinweis fehlt.
3. Eine erfüllte Pflicht mit fälligen Karten und eine freie Position erscheinen weiter als `cards`-Zeile (Gruppe nach
   Überfälligkeit). Rot, wenn die Karten nach dem Erfüllen verschwinden.
4. Die Startseite zeigt an der Pflichtzeile „+ n Karten fällig“ und bei `cardsOverdue` „davon welche schon überfällig“
   (Wortlaut nach dem Frontend-Re-Review, vorher „Karten überfällig“). Rot, wenn der
   Client die Zahl oder den Hinweis nicht zeigt.

## Verlauf

- **2026-12-03** — angelegt (Review-Fund zu B-220, Nachtlauf Spur b): Entscheidung des Nutzers nötig.
- **2026-12-02** — entschieden stellvertretend auf Anweisung des Nutzers (Orchestrierung, 2026-12-02) (Entscheidungen 1–2), ausformuliert, geschätzt (S, beides, keine Migration, additives Vertragsfeld) und in-arbeit (Nachtlauf Spur b, Sprint 2).
- **2026-12-02** — abgenommen (Nachtlauf Spur b, Sprint 2). AK 1 → `Pflicht_Mit_Karten_Ist_Eine_Zeile` (Mutanten `else if` → `if`: rot; `count` → 0: rot); AK 2 → `Ueberfaellige_Karten_Einer_Pflicht_Bleiben_Bei_Heute` (Hinweis `false`: rot) und `Wochenpflicht_Mit_Spaeten_Karten_Bleibt_Diese_Woche` (Gruppe nach den späten Karten: rot); AK 3 → `Erfuellte_Pflicht_Behaelt_Ihre_Karten` (`else if (cards > 0 && !duty)`: rot); AK 4 → `Warteschlange.test.tsx` „trägt an der Pflicht ihre Karten …“ (Kartenzahl weg: rot; Hinweis weg: rot). Backend-Re-Review: ein 🟡 – eine Nacharbeit zählte die Leitner-Fälligkeit, die ihre Runde nie spielt → `cards = 0` für Nacharbeit, Fälle `Nacharbeit_Hat_Keine_Ueberfaelligen_Karten` (erweitert) und `Erfuellte_Nacharbeit_Zeigt_Keine_Kartenzeile`, Mutante → rot. Rollengang an der Kopie: Theodors Pflichtzeilen tragen „+ 16 Karten fällig · davon welche schon überfällig“, keine Doppelzeile.
