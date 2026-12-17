---
tags: [typ/story, status/idee, bereich/training, rolle/student, rolle/supervisor, lerntechnik/grammatik]
aliases: [Eingabearten Regelaufgaben, Auswahl bei Übersetzung]
status: idee
prio: P3
art: Wunsch
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: B-599 Entscheidung 9 (Grill-Runde 2026-11-16)
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-600 · Eingabearten für Regelaufgaben und Übersetzung

Regelaufgaben (`Grammar`) und Übersetzung kennen nur Freitext; sie haben keine wählbaren Stufen (`StageOptions`
leer). In der echten DB sind das 18 Übungen (2026-11-16). Der Vater möchte wie beim Lückentext
([B-599](B-599-lueckentext-eingabearten-wie-vokabeln.md)) wählen können, ob eine Antwort ausgewählt, aus
Buchstaben geordnet, in Kästen oder frei geschrieben wird. Zu klären: Welche Eingabearten passen zu ganzen Sätzen
(Kästen und Salat eher nicht, eine Auswahl schon), woher die Ablenker einer Regelaufgabe kommen (eigene je Aufgabe wie
beim Leseverständnis oder abgeleitet), und ob das Stufen-Gerüst aus B-599 (Manifest, Station, Stufenplan) unverändert
trägt. Bis dahin lässt sich eine Auswahl über Lückentext oder Leseverständnis bauen (Übung Nr. 67).

## Verlauf

- **2026-11-16** — angelegt aus B-599, Entscheidung 9.
- **2026-12-14** — Nachtlauf 2/D (Sonnet): nachgeprüft, nicht gebaut. Berührt das Stufen-Gerüst von `Grammar`/`Translation` im Server-Manifest und die Sohn-Oberfläche (Eingabearten) – Spur E; die Frage nach den Ablenkern einer Regelaufgabe ist offen (eigene je Aufgabe wie beim Leseverständnis oder abgeleitet).

## Entscheidungen

*Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten.*

1. **Nur die Auswahl kommt dazu** (Antwort aus Optionen antippen). Kästen und Buchstaben-Salat gelten für Wörter, nicht für ganze Sätze: ein Satz aus Kästen ist eine Wortordnungs-Übung (eigener Typ), kein Eingabemodus. Kosten: Regelaufgaben und Übersetzung bleiben für Schreib-Stufen Freitext.
2. **Ablenker sind eigene je Aufgabe**, wie beim Leseverständnis – nicht abgeleitet. Abgeleitete Ablenker aus Nachbaraufgaben wären bei Regeln oft ebenfalls richtig (zwei gültige Antworten) und damit ein Fehler im Spiel. Kosten: der Creator pflegt je Aufgabe 2–3 falsche Antworten; bestehende 18 Übungen bleiben bis zur Pflege ohne Auswahlstufe (kein Stufen-Zwang, Server-Manifest nennt die Stufe nur bei vorhandenen Ablenkern).
3. **Das Stufen-Gerüst aus B-599 trägt unverändert** (Manifest, Station, Stufenplan) – ungeprüft am Code, beim Schätzen zuerst nachlesen. Trägt es nicht, wird die Story geteilt, nicht das Gerüst umgebaut.
4. **Größe L, `wo: beides`**: im Nachtlauf als zwei Sprints (Server mit Manifest/Ablenker-Feld, dann Oberfläche in Vater-Editor und Sohn-Üben). Heute nicht gebaut: die Fläche (Stufen von `Grammar`/`Translation` im Manifest, Sohn-Üben) wird von Spur E parallel angefasst, und eine Schätzung ohne den Befund aus 3 wäre geraten. Kosten: kein Bau in dieser Nacht.

## Verlauf (Fortsetzung)

- **2026-12-15** — Nachtlauf Runde 4, Spur f (Sonnet): Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten. Nachgeprüft: Freitext-Eingabe von `Grammar`/`Translation` unverändert, keine Auswahlstufe vorhanden. Entscheidungen 1–4 oben; Stufe bleibt `idee` (nicht geschätzt, weil Entscheidung 3 offen am Code liegt).

- **2026-12-17** — Nachtlauf Spur e: Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Entscheidung 3 am Code geprüft: `StageOptions` ist bei `Grammar`/`Translation` leer (geerbt), das Gerüst steht nur bei Vokabeln und Gleichung lösen; die Auswahlstufe braucht Stufenwahl in der Sohn-Oberfläche (Spur c). Nicht gebaut; bleibt `idee`, Größe L bestätigt.
- **2026-12-17** — Nachtlauf Spur c (Sonnet), Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. **Am Code nachgeprüft (Entscheidung 3):** das Stufen-Gerüst trägt **nicht unverändert**. `Grammar`/`Translation` haben leere `StageOptions` und werden auf jeder Stufe getippt (`BuiltInExerciseTypes.cs`); die Auswahl des Lückentexts hängt an einer eigenen Stufen-Enum (`ClozeStage.Choice` mit `ChoiceFallbackStage`, `StageOptions`, Stufenplan-Validierung), die des Leseverständnisses an `Choices()` aus den Fragen. `GrammarTask` (`Prompt, Answer, RuleHint`) und `TranslationItem` haben kein Ablenker-Feld. Eine Auswahl-Stufe für beide Typen heißt also: neue Stufen-Optionen (rührt Stufenplan und Tageswahl der 18 Bestandsübungen), ein Ablenker-Feld je Aufgabe/Satz im Vertrag und in der KI-Creator-Pipeline, Vater-Editor und Sohn-Anzeige. **Nach Entscheidung 3 geteilt, nicht gebaut:** erst der Server (Stufe + Ablenker-Feld + Manifest, ohne Zwang für den Bestand), dann die Oberfläche (Vater-Editor, Sohn-Auswahl). Größe bleibt L, `wo: beides`, zwei Sprints. Heute nicht begonnen: die Stufenwahl je Tag (`StageForDay`) hängt an der frischen Hilfe-Leiter (B-1561), deren Abnahme durch die Arcade-Probe des Vaters aussteht – ein Bau auf diesem Stand risse diese Probe auf. Bleibt `idee`.
