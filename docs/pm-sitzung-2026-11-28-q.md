# PM-Sitzung: Nachtlauf Q – Tagesplaner, Pflicht und Malus

**Datum:** 2026-11-28  ·  **Moderation:** PM (autonomer Nachtlauf, Revier Tagesplaner/Pflicht/Malus)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Die Abrechnung je Tagesaufgabe (B-1037) abnehmen, ihre Restpunkte (B-1041) und den doppelt zählenden Termin-Druck (B-1040)
beheben, danach die Dosis aus der Tagesaufgabe (B-1038).

Parallel läuft Lauf R über den übrigen Backlog; neue Ids dieses Laufs kommen aus B-1100..B-1149.

## Runde 1 — Findung

Kein neuer Befund unter `docs/anmerkungen/`. Ausgangslage aus Nachtlauf P (`docs/pm-sitzung-2026-11-27-p.md`): B-1037 gebaut, aber ohne
Rollengang und mit sechs Review-Funden über dem Zähler; zwei davon (🟡) und fünf 🟢 liegen ungebaut in B-1041. B-1040 kam aus dem
Rollengang an echten Daten (Friedrichs Plan 16: Tages- und Wochenposition auf derselben Übung). B-1038 ist geschätzt; B-1039 ist eine
Vater-Frage und bleibt liegen.

- **Vater (Top-3):** „Was in der Tagesansicht als Malus steht, muss das sein, was abgebucht wurde.“ · „Die Klassenarbeits-Meldung darf
  nicht 99 neue Wörter pro Tag verlangen, wenn Friedrich die Hälfte kennt.“ · „Steht in der Aufgabe 0 neue Wörter, will ich auch keine
  neuen sehen.“
- **Sohn:** Kein Kind ist scharf geschaltet (die API setzt den Modus erst mit B-737); er ist in diesem Lauf Regressionszeuge.
- **Creator:** kein Pfad im Revier.

## Sprint Q1 — Ziel & Umfang

**Sprint-Ziel (Vatersicht):** Der Malus, den ich an einem Tag sehe, ist der, der gebucht wurde, und der Termin-Druck einer Klassenarbeit
zählt jedes Wort einer Übung einmal. Widerlegt, wenn ein abgerechneter Tag nach einer Betragsänderung eine andere Zahl zeigt als das
Kassenbuch, ein Tag ohne Plan doch Positions-Malus kostet, oder Friedrichs Plan an der Kopie für die Arbeit am 04.12. Wörter der
Wochenposition mitzählt.
**Umfang:** B-1041, B-1040; dazu der ausstehende Rollengang von B-1037.
**Entwickler-Brief:** *Quelle der Wahrheit* für den Preis ist die gebuchte Zeile `DailyTaskPenalty.Points` (geladen in `DutyCalendar`, der
einen Senke aller Pflicht-Leser); für den Termin-Druck die Fortschrittszeilen aller Positionen des Kindes auf der gespielten Übung.
*Guards* `DailyPlanRules` bleibt eine reine Funktion (neues Feld mit `null` = wie bisher). *Migration* keine. *Testweg*
`TagespflichtScharfTests`, `MeldungBuchtNachTests`, `TagesplanerTests`, Mutanten, Trockenlauf an der Kopie.
