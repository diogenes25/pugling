---
tags: [typ/story, status/abgenommen, bereich/sohn-app, rolle/student]
aliases: [Freies Üben ohne Münzen, Info-Modus in der Sohn-App]
status: abgenommen
prio: P2
art: Wunsch
groesse: M
wo: backend+frontend
migration: "nein"
vertragsbruch: ""
quelle: "Nachtlauf B 2026-11-23, Teilung von B-660 (Entscheidung 3, Risiko 1)"
grund: ""
ersetzt_durch: []
entgangen_bei: []
---

# B-821 · Freies Üben ohne Münzen nach einer erledigten Aufgabe

Teil von [B-660](B-660-tagesaufgaben-beliebig-oft-mit-sinkenden-muenzen.md), beim Bauen abgetrennt, wie es B-660 in Risiko 1
vorsah. B-660 führt den Leerzustand des Übens ins Bonus-Training (Münzen, nur Vokabeln im Pool); offen bleibt das
„weiter üben, so oft er will“ für **jeden** Übungstyp, ohne Münzen und ohne Wirkung auf Kasten und Pflicht (B-660
Entscheidung 3: der vorhandene Modus `PlayMode.Info`).

## Warum getrennt

Der Server spielt im Info-Modus den ganzen Pool (`PositionPracticeController.cs:129`), wählt nur auf einer Lernkarten-Stufe
die Anzeigestufe (`PositionPlayService.cs:206`) und antwortet auf `review` mit `204` ohne Rückmeldung (`:569`). Auf einer
**getippten** Stufe tippte das Kind damit ins Leere: keine Lösung, kein Richtig/Falsch. Gelesen am 2026-11-22, nicht
nachgestellt.

## Offene Frage (für den Dialog, `Wunsch`)

Was zeigt das freie Üben auf einer getippten Stufe? Optionen: (a) der Server liefert im Info-Modus eine Anzeigestufe für
jeden Typ (Karteikarte zum Selbst-Einschätzen); (b) der Info-Modus prüft und zeigt die Lösung, bucht aber nichts; (c) das
freie Üben gibt es nur für Typen mit Anzeigestufe. Die Antwort ist eine Produktentscheidung (Anti-Cheat: eine Lösung, die
ohne Wirkung gezeigt wird, ist auch eine Lösung, die der Test danach fragt).

## Verlauf

- **2026-11-22** — angelegt (Nachtlauf B, Sprint B3): aus B-660 abgetrennt; der Leerzustand von B-660 bietet das freie Üben
  darum noch nicht an.

- **2026-12-14** — Nachtlauf 2/E, Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des
  Agenten; **gegrillt, nicht gebaut**. Versuch am Code: den Info-Modus auf getippten Stufen zur Lösungsansicht umzubauen
  (Karte auf ihrer Einführungsstufe zeigen, Karten ohne Anzeigeform auslassen) ließ **30 Bestandstests** in sieben Dateien
  fallen (Cloze, ContentExercisePlay, ExerciseChoices, ListPlay, AufbauStufe, …): `mode: "Info"` ist der geteilte
  „ganzen Pool ohne Wertung ausspielen"-Weg (Tests, Vorschau). Der Versuch ist verworfen, der Stand unverändert.

## Entscheidungen

1. **Option (a), aber als eigener Modus, nicht im Info-Modus.** Das freie Üben bekommt einen eigenen `PlayMode`
   (Arbeitsname `Frei`): ganzer Pool, jede Karte auf ihrer Einführungs-/Anzeigestufe mit Lösung, Selbsteinschätzung,
   keine Buchung. Begründung: `Info` bleibt, was Tests und Vorschau brauchen; ein Vater-Vorschau-Weg darf nicht still
   die Karten wechseln. Kosten: neuer Enum-Wert im Vertrag, Frontend-Knopf im Leerzustand und eine Ansicht für den Modus.
2. **Typen ohne Anzeigeform (Rechnen ohne Rechenweg, Zuordnung u. a.) bekommen kein freies Üben** (Option c als
   Rückfall): der Knopf erscheint dort nicht; der Server lehnt den Start mit `409` ab.
3. **Anti-Cheat:** die gezeigte Lösung zahlt nichts und bewegt keinen Kasten; sie ist am selben Tag die, die Üben und
   Einführung ohnehin zeigen – die Karten, die der Test noch fragt, sind danach nicht leichter als nach der Einführung.

## Gebaut (2026-12-14, Nachtlauf 2/E)

- Vertrag: `PlayMode.Frei = 2` (Enum als Text gespeichert, keine Migration), Fehlercode `free_practice_unavailable` (409).
- Server: `Start` mit `Frei` spielt den ganzen Pool, aber nur Karten mit Anzeigeform (`PositionPlayService.FreelyShowable`);
  getippte Tage zeigen die Karte auf ihrer Einführungsstufe (Lernkarte / Rechenweg); keine solche Karte → 409.
  `review` antwortet wie im Info-Modus mit 204, nichts wird gebucht. `Info` ist unberührt.
- Sohn-App: Knopf „Frei üben" im Leerzustand, `?frei=1` startet den Modus; 409 zeigt „kein freies Üben".
- Tests: `FreiModus_ZeigtJedeKarteMitLoesung_UndBuchtNichts`, `FreiModus_OhneAnzeigeform_WirdAbgelehnt` (Mutante
  „Anzeigestufe aus": 1 von 1 rot), vier Vitest-Fälle in `SohnPractice.test.tsx`. Gefilterte Reihen grün (PositionPlayModes,
  Guards, Remediation, Tagespflicht, ContentExercisePlay, OpenApi/DocsCapture); Vitest `src/sohn` 806 grün, `tsc -b` sauber.
- Nicht gefahren: E2E, Handy.

### Review-Nachtrag (pugling-reviewer, gleicher Tag)

- 🟡 Anti-Cheat: `Frei` war vor der Runde offen und zeigte jede Lösung. **Behoben:** das Kind bekommt `Frei` nur, wenn nichts
  mehr fällig ist, nie auf einer Nacharbeits-Position (B-635), und nur für schon eingeführte Karten (409
  `free_practice_unavailable`). Test: `FreiModus_ZeigtJedeKarteMitLoesung…` prüft zuerst den 409 bei fälligen Karten (Mutante
  „Sperre aus": rot).
- 🟡 Zeit: `Frei`-Sekunden zählen nicht mehr zur Missions-Kennzahl `MinutesPracticed`. Tagesauswertung und Strike-Dienst
  zählen sie weiter wie die von `Info` (vorhanden, unverändert) – bei Bedarf eigene Story.
- 🟢 Doku von `StartPracticeDto` und Hinweis-Kommentar ergänzt; `End` bleibt modus-unabhängig wie bei `Info`.
- Offen: kein Test für Rolle/Eigentum, Leiter-Karte und `Frei`+Nacharbeit (nur durch Code gelesen).
