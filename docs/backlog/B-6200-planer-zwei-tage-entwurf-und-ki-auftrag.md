---
tags: [typ/story, status/in-arbeit, bereich/tagesplaner]
aliases: [Zwei-Tage-Entwurf, KI-Auftrag Hausaufgabe]
status: in-arbeit
prio: P1
art: Wunsch
groesse: L
wo: "backend"
migration: nein
vertragsbruch: nein
quelle: "Schnitt 2 von B-5213, Nachtlauf 2026-12-17 Spur b"
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-6200 · Planer: Entwurf für morgen und KI-Auftrag für Hausaufgaben ohne Übung

Zweiter Schnitt von [B-5213](B-5213-tagesplan-aus-hausaufgaben-und-stundenplan-zwei-tage.md) (Entscheidungen 2 und 3 dort, Vater-Regel vom 2026-12-16: der Entwurf folgt der neuesten Hausaufgabe, bis der Tag beginnt, danach eingefroren, Änderungen als Zusatz ohne Malus).

- Heute plus morgen berechnen; morgen als Entwurf (Kennzeichen am `DailyPlan`), nachts erneuert (`DailyPlanTimer`). Der Entwurf zählt nicht als Tagesplan für Urteil und Strafe, bis der Tag beginnt.
- Hausaufgabe mit bestätigter Unit, aber ohne spielbare Position: Auftrag für den KI-Creator (Tabelle, Skill `ki-creator`, `assign`/`create`); bis zum Eintreffen bleibt es beim Aufwärmen.
- Offen: Prüfung der KI-Übung vor dem Spielen; Verhalten einer eingereichten Hausaufgabe, deren Aufgabe ungespielt blieb (Serie/Truhe).

## Entscheidungen (Nachtlauf 2026-12-17, nach Empfehlung des Agenten)

1. **Der Entwurf wird nicht gespeichert, sondern bei jedem Lesen neu berechnet** (`GET supervisor/children/{id}/daily-plans/next`, 204 bei ausgeschaltetem Planer). Grund: Die Vater-Regel „folgt der neuesten Hausaufgabe, bis der Tag beginnt, danach eingefroren“ ergibt sich von selbst, weil der Tagesplan beim ersten Zugriff ab 6 Uhr entsteht und dann bleibt. Ein Kennzeichen am `DailyPlan` hätte jeden Leser von `DailyPlans` (Strafe, Auswertung, Warteschlange, Zähler) lehren müssen, den Entwurf zu überspringen, und eine Migration gebraucht. Kosten: kein nächtliches Erneuern durch den `DailyPlanTimer` nötig, aber auch kein „gestern gezeigter Entwurf“ als Beleg; der Vater sieht stets den jetzigen Stand.
2. **Der KI-Auftrag ist abgeleitet, nicht gespeichert** (`GET supervisor/children/{id}/homework/exercise-requests`): offene/zurückgegebene Hausaufgabe, bestätigte Unit, noch nicht fällig, und keine Position auf dieser Unit in einem aktiven Plan des Kindes. Er schließt sich von selbst, sobald eine Position existiert; es gibt keinen Zustand, der veralten kann. Bis dahin bleibt es beim Aufwärmen (B-2301). Der Agent holt die Liste ab (`ListHomeworkExerciseRequestsAsync`); der Aufruf von `ki-creator` selbst ist nicht verdrahtet.
3. **Ein heute offen gebliebenes Task steht im Entwurf als „gestern offen“** – so käme es morgen, wenn der Tag jetzt endete. Bewusst, im Doc der Methode genannt.

## Verlauf

- **2026-12-17** — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Schlanke Fassung gebaut (Entscheidungen 1–3), `in-arbeit`: Backend, Client, Tests (rote Probe: Entwurf für heute statt nächsten Pflichttag → erwartet 2026-12-01, gemessen 2026-11-30). **Offen:** Frontend-Anzeige „fällig am …“ im Vater-Web, Prüfung der KI-Übung vor dem Spielen, Verhalten einer eingereichten Hausaufgabe mit ungespielter Aufgabe, Verdrahtung des Agenten. Rollengang steht aus.

- **2026-12-17** — angelegt in Spur b, nicht gebaut (Zeit der Nacht; Schnitt 1 hat Vorrang und ist abgenommenfähig).
