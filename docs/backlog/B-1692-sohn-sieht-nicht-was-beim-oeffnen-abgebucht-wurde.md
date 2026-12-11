---
tags: [typ/story, status/idee, bereich/student, rolle/student]
aliases: [Abbuchung beim Öffnen unsichtbar]
status: idee
prio: P2
art: Frage
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-11.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: "Vater: Soll der Sohn beim ersten Öffnen nach verpassten Tagen sehen, was abgebucht wurde – und wenn ja, als Summe oder je Tag?"
---

# B-1692 · Der Sohn sieht nicht, was beim Öffnen nach verpassten Tagen abgebucht wurde

**Beobachtet** an der DB-Kopie vom 2026-12-11: Friedrich war seit dem 7.12. nicht in der App. Die Malusse der
verpassten Tage bucht der Server erst beim nächsten Zugriff (Tagesstand wird beim ersten Abruf des Tages gebildet).
Ein `GET student/children/3/today` an der Kopie hat sein Konto von 1258 auf **1092 Münzen** gesetzt: elf Einträge,
8 × −20 (Tagesziele Englisch und Französisch, 7.–10.12.) und 3 × −2 (WebUntis-Hausaufgaben ohne „Ja“).

Die Sohn-Startseite zeigt diese Buchungen nicht. Sie nennt am offenen Ziel Frist und Malus für **heute**
(`SohnHome.tsx`, Zeile zum offenen Pflichtziel), aber nicht, was beim Öffnen schon weg ist. Der Sohn merkt es
erst am Kontostand oder im Verlauf.

Das ist eine Frage an den Vater, keine Reparatur: Der „Stick" wirkt nur, wenn das Kind ihn spürt – aber eine
Meldung „−166 Münzen“ beim Öffnen kann auch das Gegenteil bewirken (App gleich wieder zu). Hängt an
[B-1638](B-1638-tageslast-waechst-waehrend-die-kinder-aussteigen.md): Solange die Tageslast so groß ist, wächst die
Summe mit jedem Tag Abwesenheit um rund 40–80 Münzen.

## Verlauf

- **2026-12-11** — angelegt (PM-Sitzung 2026-12-11), gemessen an der Kopie.
