---
tags: [typ/story, status/verworfen, bereich/backend, bereich/anti-cheat, rolle/student]
aliases: [Review in Frei ohne Lösung]
status: verworfen
prio: P3
art: Defekt
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: B-3601
unverifiziert: true
grund: >
  Kein Defekt: In Info und Frei beantwortet Review bewusst 204 ohne Ergebnis (PositionPracticeController, FreiUebenGateTests.Frei_Bucht_Weder_Muenzen_Noch_Leitner_Noch_Missionsminuten pinnt es). Die Lösung kommt im Frei-Modus nicht über Review, sondern über die Karte selbst: der Cards-Endpunkt liefert nur Karten, die FreelyShowable zeigt (nicht getippte Stufe oder Lernkarte, also mit Lösung auf der Karte); getippte Karten werden ausgelassen (Frei_Zeigt_Keine_Nie_Eingefuehrte_Karte, B-821).
ersetzt_durch: []
---

# B-4501 · Im freien Üben liefert `Review` auf nicht getippten Stufen 204 ohne die versprochene Lösung

Offener Punkt aus dem Review zu B-821, übernommen aus [B-3601](B-3601-frei-modus-testluecken.md): auf einer nicht getippten Stufe
beantwortet `PositionPracticeController.Review` in `PlayMode.Frei` mit 204 und ohne Ergebnis, obwohl Frei die Lösung zeigen soll
(`FreelyShowable` prüfen). **Ungeprüft am laufenden Spiel**, nur aus dem Review-Text übernommen – vor dem Bauen am Code
reproduzieren.

## Verlauf

- **2026-12-15** — angelegt in Nachtlauf Runde 4, Spur C, beim Abnehmen von B-3601 (der Punkt gehört nicht zu den Testlücken).
- **2026-12-15** — Nachtlauf Runde 4, Spur f (Sonnet), **Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten.** **Nachprüfung am Code:** `PositionPracticeController.ReviewOnceAsync` gibt für `PlayMode.Info or Frei` `NoContent()` zurück, getestet in `FreiUebenGateTests` (Review → 204, keine Münzen/Leitner). `FreelyShowable` (`PositionPlayService.cs:550`) lässt Karten, die noch getippt gefragt würden, aus dem Kartenstapel weg; was bleibt, zeigt seine Lösung auf der Karte. **Entscheidung 1:** verworfen – Review in Frei muss nichts liefern, weil das Kind nichts abgibt. Kosten: keine. Die Prämisse „Review soll die Lösung herausgeben“ wäre sogar ein Rückschritt (ein zweiter Lösungsweg neben der Karte, Lösungsfeld-Regel).
