---
tags: [typ/story, status/abgenommen, bereich/lehrplan, rolle/student]
aliases: [Begründung in Kindersprache]
status: abgenommen
prio: P3
art: Wunsch
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-01-nachtlauf.md
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-1300 · Die Begründung an der Aufgabe spricht die Sprache des Kindes

Seit B-1206 liest der Sohn an jeder Aufgabe des scharfen Tagesplans, warum sie heute dran ist. Der Text ist die Begründung des Planers für
den Vater, nur ohne Fehlerzahlen (`DailyPlanRules.ChildReason`). Er bleibt deutsch, auch in der englischen Oberfläche („Why today: 2 neue
Wörter …“), und trägt Planer-Begriffe wie „Boden 2, noch kein Tempo“ oder „Deckel 6“, die ein Elfjähriger nicht braucht. Gefunden vom
`frontend-reviewer` im Nachtlauf 2026-12-01 (🟢, ohne Zählung). Nicht mitgenommen, weil die Wortwahl für das Kind eine Produktentscheidung ist
und das Sprint-Ziel (Begründung sichtbar, keine Fehlerstatistik) ohne sie erfüllt ist.

Offen für den Vater: Soll das Kind eine eigene, kürzere Fassung lesen (z. B. „Wiederholen“, „Neue Wörter“, „Klassenarbeit am 05.12.“), und
soll sie übersetzt werden (dann als Codes statt als Text im Vertrag)?

- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten.

## Entscheidungen

1. **Das Kind liest eine kürzere Fassung** („Beim letzten Mal war es schwer, heute ist es etwas leichter; 2 neue Karten"), ohne „Boden", „Deckel", „Tempo", Stufennummern und „aufgefüllt bis zum Boden". Kosten: ein Teil, den die Regeln neu schreiben, muss in `ChildPart` nachgezogen werden (Test pro Teil).
2. **Keine Übersetzung jetzt.** Sie bräuchte Codes statt Text im Vertrag; das ist eine eigene Story (B-4100, `idee`).

- **2026-12-15** — Spur B, Runde 4: Rollengang im Browser (Ports 55100/55101, Wegwerf-DB): Kind mit erzwungenem Tagesplan und gespeicherter Begründung „Test am letzten Lerntag nicht bestanden – eine Stufe leichter (Stufe 2 statt 3); 2 neue Karten (Boden 2, Tempo 1.5); 62 % falsche Antworten im Fach; aufgefüllt bis zum Boden von 2 Aufgaben“. Der Knoten am Pfad trägt im Label „Warum heute: Beim letzten Mal war es schwer, heute ist es etwas leichter; 2 neue Karten“ – kein Boden, keine Stufenzahl, kein Prozentwert. **abgenommen.** Nicht gezeigt: die Begründung der Vater-Seite (unverändert) und Englisch (bleibt B-4100).
