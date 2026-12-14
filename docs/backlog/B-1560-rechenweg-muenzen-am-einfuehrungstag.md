---
tags: [typ/story, status/abgenommen, bereich/lernen, rolle/student, rolle/supervisor]
aliases: [Rechenweg abtippen am selben Tag]
status: abgenommen
prio: P3
art: Frage
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: pm-sitzung-2026-12-06-a.md
grund: ""
ersetzt_durch: []
---

# B-1560 · Zahlt eine Rechenaufgabe am Tag ihrer Einführungskarte schon Münzen?

Fund des `pugling-reviewer` zu [B-1551](B-1551-rechenaufgaben-mit-rechenweg-einfuehren.md) am 2026-12-06. Kein
Code-Fehler, sondern eine offene Produktfrage an den Vater. Sie wurde bewusst nicht in B-1551 entschieden, weil
das Sprint-Ziel ohne sie erreicht ist.

## Ist-Stand

Eine Rechenaufgabe mit Rechenweg kommt in der Lern-Runde zuerst als Einführungskarte. Die Karte zeigt Rechenweg
und Ergebnis und kostet nichts. Danach ist die Aufgabe eingeführt und **am selben Tag fällig**: Die Anzeigekarte
setzt kein `LastReviewedAt`, deshalb ist `alreadyScoredToday` falsch.

Startet das Kind gleich danach eine zweite Runde, tippt es die eben gesehenen Ergebnisse ab. Jede Aufgabe wird
dann voll gewertet: Neuinhalts-Punkte, Basis-Münzen, Kombo und Box-Aufstieg.

- Fundorte: `PositionPracticeController.cs`, der Review-Pfad um das Wertungs-Flag `scored`, und der
  Lernkarten-Wächter B-598 (`:715`). Der Wächter greift nur bei Vokabel-Lernkarten.
- Vergleich: Die Vokabel-Lernkarte zahlt erst nach einem freien Abruf (`LearnCardReviewAsync`). Die Mischrunde
  verweigert eine am selben Tag gesehene Karte ausdrücklich (`MixedReviewService.cs:227-232`, `seenToday`).

## Frage an den Vater

B-1551, Entscheidung 6, sagt: kein Abzug für „Rechenweg ansehen, dann abtippen“, und die Leitner-Stufe steigt.
Offen bleibt, ob am **Tag der Einführung** auch Münzen und Punkte fließen sollen.

- **(a) Ja.** Das ist der heutige Stand.
- **(b) Nein.** Am Einführungstag zählt die getippte Antwort nur für die Leitner-Stufe. Technisch wäre das
  `IntroducedAt == session.Day` beim Flag `scored` mit ausschließen, analog zu `seenToday`.

## Verlauf

- **2026-12-06** — angelegt aus dem Review von B-1551 (Nachtlauf a). Ist-Stand dort dokumentiert, nichts geändert.
- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Nachtlauf 2/E).

  ## Entscheidungen

  1. **(b) Nein: am Einführungstag zahlt das Abtippen eines Rechenwegs nichts.** *Begründung:* der Sohn hat die Lösung eben gesehen; Münzen fürs
     Abschreiben widersprechen der Regel der Vokabel-Lernkarte und der Mischrunde (`seenToday`). *Kosten:* die Aufgabe verdient erst am
     nächsten Tag; der Kasten steigt trotzdem (B-1551 Entscheidung 6).
  2. **Eng geschnitten:** nur eine getippte Antwort auf eine Aufgabe mit Rechenweg (`item.Steps`) und Einführungsstufe, am Tag der
     Einführung (`prog.IntroducedAt == session.Day`). Auch die Neuinhalts-Punkte warten (kein `NewBonusPaidAt`). Vokabeln und andere Typen unberührt.

  Gebaut und abgenommen: `RechenwegTests.Abtippen_Am_Einfuehrungstag_Zahlt_Nichts_Am_Tag_Danach_Schon`; Mutant (Tagesbedingung `false`): 1 von 1 rot;
  98 Rechenweg-/Hilfe-/Aufgeben-Tests grün (Debug). Kein Vertrag, keine Migration.
