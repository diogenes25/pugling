---
tags: [typ/story, status/abgenommen, bereich/tagesplaner]
aliases: [Zwei-Tage-Entwurf, KI-Auftrag Hausaufgabe]
status: abgenommen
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

## Entscheidungen (Nachtlauf 2026-12-18, nach Empfehlung des Agenten)

4. **Eine eingereichte Hausaufgabe lässt ihre ungespielte Aufgabe Pflicht bleiben (Serie/Truhe), ohne Münzverlust.** Grund: Entscheidung 6 von B-5213 – die Übung macht den Stoff bereit, die Abgabe ist der Beleg *der Hausaufgabe*, nicht des Übens. Kosten: ein Kind, das abgibt, ohne zu üben, verliert die Serie; Gegenvorschlag als Idee [B-7100](B-7100-abgegebene-hausaufgabe-erfuellt-ihre-pflichtaufgabe.md) abgelegt.
5. **Die Prüfung der KI-Übung vor dem Spielen und die Verdrahtung des Agenten sind eigene Stories** ([B-7101](B-7101-ki-uebung-pruefen-und-agent-verdrahten.md)), nicht Teil dieser Story. Grund: Es gibt noch keinen Aufrufer, der eine KI-Übung erzeugt; Prüfen ohne Erzeugen wäre totes Gerüst.
6. **Anzeige im Vater-Web:** Der Entwurf steht als Karte „Entwurf für <Tag>“ unter den Plänen, die Aufträge als Liste „Hausaufgaben ohne Übung“ (Tagesplaner-Fläche, bei eingeschaltetem Planer). Kosten: zwei zusätzliche GETs beim Öffnen der Fläche.

- **2026-12-18** — Freigabe des Nutzers (Autonomer Modus) 2026-12-18, Entscheidung nach Empfehlung des Agenten. Nachprüfung am Code: Backend-Stand von 2026-12-17 stimmt (`daily-plans/next` 204, `exercise-requests` `[]` live gegen Wegwerf-DB Port 5410). Frontend gebaut (`Tagesplaene.tsx`: `EntwurfFuerMorgen`, `HausaufgabenOhneUebung`, `api.childNextDailyPlan/childHomeworkExerciseRequests`), 4 Tests; rote Probe: Aufträge-Komponente ausgehängt → 1 von 28 Tests rot (erwartet 0). Review `frontend-reviewer`: kein 🔴/🟡, 🟢 ohne Zählung. Rollengang-Ersatz (Browser-Rollengang nicht gefahren): Live-Probe der Endpunkte + Vitest. Backend-Suite gefiltert (Tagesplaner/Planer/Ownership/Tower): 202 grün. **abgenommen.**
