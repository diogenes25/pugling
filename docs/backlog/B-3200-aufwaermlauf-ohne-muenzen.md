---
tags: [typ/story, status/abgenommen, bereich/hausaufgaben, rolle/student]
aliases: [Aufwärmlauf ohne Münzen]
status: abgenommen
prio: P3
art: Wunsch
groesse: M
wo: beides
migration: ""
vertragsbruch: nein
quelle: docs/backlog/B-2302-vorab-uebung-in-der-tageskarte-anzeigen.md (Entscheidung 1)
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-3200 · Die Vorab-Übung aus der Morgen-Karte spielen, ohne Münzen

Das Kind soll die Übung „Zum Aufwärmen“ ([B-2302](B-2302-vorab-uebung-in-der-tageskarte-anzeigen.md)) antippen und spielen können. Sie hängt an keiner
Position, zahlt nichts und bucht nichts (B-1448 Entscheidung 1). Offen für das Ausformulieren: ein eigener Lauf-Endpunkt `student/children/{id}/warm-up/{exerciseId}/runs`
(Vorbild `ExtraTrainingController`, aber ohne Sperre und ohne Buchung; nur für die `prep`-Übung von morgen freigegeben) – oder die Mischrunde erweitern.
Anti-Cheat: Antworten nur nach Abgabe zeigen wie sonst; kein Lernstand-Schreiben, damit das Aufwärmen keinen Leitner-Fortschritt kauft.

## Verlauf

- **2026-12-14** — angelegt (Nachtlauf 2/C) als Teil aus B-2302; nicht ausformuliert.
- **2026-12-15** — Nachtlauf 2026-12-15 Spur A (Planer): Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten; Runde 4 am 2026-12-15 freigegeben. Gebaut als **zustandsloser** Lauf: `POST student/children/{id}/warm-up/{exerciseId}/runs` und `…/check` (ExtraTrainingController), nur für die Übung, die `day-preview` als `prep` nennt (sonst 404 – keine Hintertür um die Bonus-Sperre), keine Münzen, kein Deckel, keine gespeicherte Runde, kein Lernstand (`preview.CheckAsync`), Antworten erst nach der Abgabe. Vokabel = Selbsteinschätzung, sonst festgelegte geprüfte Stufe. Oberfläche: `/sohn/warm-up/:id` = derselbe Spieler (`SohnBonusRun warmUp`), Link in der Morgen-Karte. Test `Vorab_Uebung_Laesst_Sich_Ohne_Muenzen_Spielen_Und_Nur_Diese` (9 von 9 grün). Entscheidung (neu): kein eigener Lauf-Typ und keine Tabelle – ein Aufwärmen ohne Spur braucht keinen Zustand; Kosten: das Kind kann es beliebig oft spielen und sieht die Lösungen nach jeder Abgabe (folgenlos).

- 2026-12-15 Rollengang (Browser, Wegwerf-DB, Port 55000/55001): Morgen-Karte-Link führt zu warm-up/13, 6 Karten, Ergebnis 5/6, Münzen unverändert 50, kein Lernstand. Abgenommen. Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten.
