---
tags: [typ/story, status/idee, bereich/frontend, rolle/student]
aliases: [Warteschlange zu lang, Platz der Warteschlange auf der Startseite]
status: idee
prio: P2
art: Frage
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-b.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1418 · Die Warteschlange schiebt auf echten Daten den Pfad drei Bildschirme nach unten

Gefunden im Rollengang zu B-220 (Nachtlauf Spur b, Sprint 2) an einer **Kopie der echten DB** – nicht in den Tests, deren
Kinder je eine Handvoll Positionen haben.

## Ist-Stand am Code

Gemessen am 2026-12-02 als Theodor (Child 1) auf der Kopie (`kopie-server.sh`, Port 5212), Handybreite 375 px:

- Der Block „Was steht an?“ (`frontend/src/sohn/Warteschlange.tsx`, in `SohnHome.tsx` direkt unter der Tagespflicht) hat
  **19 Zeilen** (14 unter „Heute“: 4 Pflichten, 5 Missionen, 5 freie Latein-Kartenzeilen; 3 unter „Diese Woche“; 2 unter
  „Überfällig“) und ist **2128 px** hoch.
- Der erste Fach-Pfad beginnt bei **2447 px** – rund drei Bildschirme Scrollen bis zum Pfad, dem Hauptweg der Arcade.
- Auf 375 px bricht ein Titel neben der Preis-Pille auf drei bis vier Zeilen um; jede Zeile ist dadurch rund 110 px hoch.
  Kein horizontales Scrollen (`scrollWidth` 375).

Entscheidung 4 von B-220 legt nur fest, dass die Warteschlange die Tagessicht **ergänzt** und die Fach-Gliederung bleibt,
nicht wo und wie lang. Der Angriffsplan sagt „unter der Tagessicht“.

## Offene Punkte

1. **Wo steht der Block?** Unter der Tagespflicht (heute), nach den Fach-Pfaden und der Truhe, oder als eigener Reiter?
   *Empfehlung:* zugeklappt unter der Tagespflicht mit einer Kopfzeile je Gruppe („Heute 14 · Woche 3 · Überfällig 2“),
   aufgeklappt die Liste – das „auf einen Blick“ der User Story bleibt, der Pfad bleibt oben.
2. **Was zählt in „Heute“?** Freie Kartenzeilen (5 bei Theodor) und Missionen (5) stehen ohne Preis unten, verlängern die
   Liste aber. Eine Kappung („+ 7 weitere ohne Preis“) wäre eine Regel im Server (Entscheidung 5 ordnet dort).
3. **Zeilenhöhe:** Preis unter den Titel statt daneben, damit der Titel nicht dreifach umbricht – reine Gestaltung.

## Verlauf

- **2026-12-02** — angelegt (Rollengang B-220 an der Kopie der echten DB, Nachtlauf Spur b): Entscheidung des Nutzers
  nötig, darum nicht selbst umgebaut.
