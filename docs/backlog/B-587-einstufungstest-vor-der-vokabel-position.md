---
tags: [typ/story, status/abgenommen, bereich/training, rolle/student, rolle/supervisor]
aliases: [Einstufungstest, Vortest, bekannte Wörter überspringen]
status: abgenommen
prio: P3
art: Wunsch
groesse: ""
wo: beides
migration: ja
vertragsbruch: ""
nachgeschaut: ""
quelle: docs/sofatutor-vergleich-plan.md
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-587 · Ein Einstufungstest vor einer Vokabel-Position lässt sicher gewusste Wörter die Einführung überspringen

sofatutor beginnt mit einem kurzen Einstufungs-Quiz, aus dem der Lernplan entsteht. Pugling führt jedes
Wort einer Position neu ein, in Buchreihenfolge und begrenzt durch die Tagesdosis
(`backend/Pugling.Api/Services/Shared/PositionPlayService.cs:201`–`215`,
`backend/Pugling.Api/Models/PlanPositionEntities.cs:40`), auch wenn das Kind es aus früheren Units oder
aus dem Unterricht längst kann. Bei einem Vier-Wochen-Plan aus einer Unit
([B-580](B-580-plan-aus-unit.md)) verbraucht das Bekannte die Tagesdosis, und das Neue kommt später –
für Friedrich, der Erfolge braucht ([B-535](B-535-belohnungen-erreichen-friedrich-nicht.md)), ist das
Langeweile statt Fortschritt, für Theodor ein Grund, die Access-Grundwörter wegzuklicken.

Die Idee: beim Start der Position (oder auf Wunsch des Vaters) ein einmaliger Test über den Pool,
**getippt** und serverseitig bewertet wie der Positions-Test. Sicher gewusste Wörter gelten als
eingeführt und starten in einem höheren Leitner-Kasten; sie belasten die Tagesdosis nicht, kommen aber
in der Wiederholung wieder. Falsch Getipptes bleibt in der normalen Einführung. Der Vater sieht das
Ergebnis als Startpunkt.

Zu klären beim Ausformulieren:

- **Anti-Cheat:** Nur getippte Antworten zählen (keine Selbsteinschätzung), einmal je Position, und ein
  übersprungenes Wort darf die Pflicht nicht billiger machen – es kommt in der Wiederholung wieder.
- **Startkasten** (2? 3?) und ob der Test auch den plan-übergreifenden Stand (`ItemProgress`,
  `backend/Pugling.Api/Services/Shared/ItemProgressService.cs:60`) befüllt.
- **Umfang:** ganzer Pool oder eine Stichprobe mit Abbruch nach N Fehlern, damit der Test nicht länger
  ist als eine Übungsrunde.
- **Münzen:** keine für den Test selbst (sonst lohnt Raten), aber das Überspringen soll sich als
  Fortschritt anfühlen.
- Verhältnis zu B-04 (Tagesdosis) und [B-419](B-419-erstbegegnung-neue-karte-erst-zeigen.md)
  (Erstbegegnung zeigt erst, dann fragt): der Einstufungstest fragt bewusst kalt, aber zählt nicht als
  Fehlversuch.

## Verlauf

- **2026-11-15** — angelegt (Quelle: sofatutor-Vergleich, Etappe 2 des Übernahmeplans; Sammel-Story [B-585](B-585-sofatutor-vergleich-sammel-story.md)).
- **2026-11-15** — umnummeriert von B-547 auf B-587: die Id war auf `origin/main` schon vergeben (main belegt bis B-552, der Backlog-Lauf vom 2026-11-15 bis B-584). Inhalt unverändert.
- **2026-12-14** — Nachtlauf 2/D (Sonnet): nachgeprüft, nicht gebaut. Berührt Positions-Spiel, Leitner-Startkasten, Tagesdosis und Anti-Cheat (getippt, einmal je Position) – Spur der Lern-Ebene (Spur E), nicht der Creator-Ebene. Fünf offene Fragen der Story bleiben (Startkasten, Umfang, ItemProgress, Münzen).

## Entscheidungen (Spur B, Runde 4, Autonomer Modus)

1. **Geteilt: Server zuerst, Oberfläche danach (neue Story B-4300, `idee`).** Der Server-Teil trägt Anti-Cheat und Lernstand; ohne ihn wäre eine Oberfläche leer.
2. **Anti-Cheat:** nur getippt (Stufe Freitext, keine Selbsteinschätzung), **einmal je Position** (`PlanPosition.PlacedOn`, gesetzt beim Auswerten – der erste Durchgang zeigt die Lösungen, ein zweiter würde sie benutzen), nur für eine schlichte Vokabelposition ohne Bauweg und Nacharbeit, nur solange kein Wort der Position eingeführt ist.
3. **Umfang:** höchstens 20 Wörter, fester Zufallsauszug je Position (gleiche Karten bei Neuladen). Kein Abbruch nach N Fehlern – der Test ist ohnehin kurz.
4. **Startkasten 3** (Intervall 2 Tage), `IntroducedAt`/`ImprintedAt` = Vortag: das Wort kostet keine Tagesdosis und kommt nicht als Lernkarte, aber nach zwei Tagen in der Wiederholung. Kein Neu-Wort-Bonus (`NewBonusPaidAt` gesetzt). Der plan-übergreifende `ItemProgress` bleibt unberührt (der Test ist kein Lernen, nur ein Überspringen).
5. **Münzen:** keine für den Test (Raten lohnte sich). Fehlende Antwort = falsch.
6. Kosten: ein glücklich geratenes Wort überspringt die Einführung, kommt aber nach zwei Tagen wieder; die Pflicht wird nicht billiger, weil Pflichtziele aus Wiederholungen gezählt werden, nicht aus Einführungen.

## Verlauf (Fortsetzung)

- **2026-12-15** — Spur B, Runde 4: Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Server gebaut: Migration `PositionPlacement` (eine nullable Spalte), `PlacementService`, `PositionPlacementController` (`placement/start`, `placement/check`), Test `PlacementTests`. Rote Probe (`PlacedOn` nicht gesetzt): 1 von 1 fällt (erwartet ≥1, gemessen 1). Tore `SchemaGuardTests`/`ConventionGuardTests`/`ProblemTextGuardTests` grün (65/65 mit dem Test). Migration nicht an einer DB-Kopie angewendet (nur eine nullable Spalte). **Offen:** Oberfläche (B-4300), Nachweis, dass die übersprungenen Wörter in der nächsten Übungsrunde wirklich fehlen (nur Zeilen geprüft), Vorhersage `FullRunTouchedActions` +2.

- **2026-12-17** — Nachtlauf Spur c (Sonnet), Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Oberfläche gebaut als [B-4300](B-4300-einstufungstest-oberflaeche.md). **Nachweis des offenen Punkts:** `PlacementTests` startet nach dem Test eine Lernrunde auf einer Leitner-Position und liest `total` – 2 (nur die zwei Fehlversuche), nicht 5; die drei bekannten Wörter stehen mit Fälligkeit in vier Tagen im Fortschritt und fehlen in der Runde. Dabei gefunden: auf einer Position **ohne Leitner** (`UseLeitner = false`) ist jedes Wort an jedem Tag fällig – dort spielt die Runde auch die bekannten Wörter (so ist die Leitner-lose Position gebaut, kein Fehler des Tests). Die Vorhersage `FullRunTouchedActions` +2 ist offen geblieben: die beiden Routen stehen in keiner Liste, die Ratsche meldete beim Lauf der Wächter (188/188 grün) nichts – nicht mehr nötig. Abgenommen mit B-4300 (Server + Oberfläche).
