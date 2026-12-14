---
tags: [typ/story, status/abgenommen, bereich/lernen, rolle/student, rolle/supervisor]
aliases: [Rechenweg abtippen am selben Tag]
status: abgenommen
prio: P3
art: Frage
groesse: S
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

## Entscheidungen

Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten:

1. **(b) Nein – am Einführungstag zählt die getippte Antwort nur für die Leitner-Stufe.** Begründung: das Kind hat das Ergebnis
   eben gelesen, das Abtippen ist noch kein Abruf; die Mischrunde verweigert eine heute gesehene Karte aus demselben Grund
   (`seenToday`), und B-598 hält es für Vokabel-Lernkarten genauso. Kosten: ein Kind, das den Rechenweg liest und dieselbe
   Runde noch einmal tippt, bekommt am Einführungstag keine Münzen; ab dem Folgetag zahlt die Aufgabe voll.
2. Umsetzung eng: nur Aufgaben, deren Einführung eine Nur-Anzeige-Stufe ist, mit `ReviewCount == 0` und `IntroducedAt == Tag`,
   gelesen vor dem Erstkontakt-Stempel; Box steigt (oder fällt bei falscher Antwort), `ReviewCount` bleibt, keine Münzen, kein Combo.

## Verlauf (Fortsetzung)

- **2026-12-14** — entschieden und gebaut (Nachtlauf 2/F): `typedAfterIntroduction` in `PositionPracticeController` (nimmt den Weg
  `climbs` ohne Token-Münze). Test `Getippte_Antwort_Am_Einfuehrungstag_Steigt_In_Die_Box_Und_Zahlt_Nichts`; rote Probe (Bedingung im
  `scored` entfernt): 1/16 `RechenwegTests` rot. Breiter Lauf Arithmetic/AufbauStufe/Erstbegegnung/Practice/Review/Scoring/
  Einführung/LearnCard 235/235 grün. Keine Migration.

- **2026-12-14** — Merge: Nachtlauf 2/E hatte B-1560 parallel mit anderer Regel gebaut (`copiesIntroduction`, ReviewCount 1); verworfen zugunsten der Fassung aus 2/F (`typedAfterIntroduction`, ReviewCount 0, deckt auch die falsche Antwort).
