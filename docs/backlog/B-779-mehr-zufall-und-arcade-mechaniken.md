---
tags: [typ/story, status/in-arbeit, bereich/gamification, rolle/student]
aliases: [Mehr Arcade, Zufallsboxen ausbauen]
status: in-arbeit
prio: P2
art: Wunsch
groesse: L
wo: beides
migration: nein
vertragsbruch: nein
quelle: "Feedback der Söhne, vom Vater weitergegeben am 2026-11-21 (Sitzung)"
grund: ""
ersetzt_durch: []
---

# B-779 · Mehr Arcade: Zufallsboxen und Bindungs-Mechaniken über die eine Tagestruhe hinaus

Die Söhne wünschen sich die App „mehr Arcade-Style“: Boxen mit zufälligem Inhalt und die Mechaniken, die
Spiele-Apps einsetzen, um am Spielen zu halten (variable Belohnung, Serien, Beinahe-Treffer, Sammeln). Der
Vater will das ausdrücklich – dieselbe Linie wie [B-535](B-535-belohnungen-erreichen-friedrich-nicht.md)
(„Münzen und Zufalls-Kisten sind Friedrichs Hebel“). Heute gibt es genau **eine** Zufallsquelle: die tägliche
Truhe ([B-105](B-105-taegliche-belohnungsbox.md), [B-527](B-527-belohnungsbox-als-truhe-zum-oeffnen.md);
`Gamification:DailyBox` in `appsettings.json`, 10–30 Münzen, 0–2 Gems, Serien-Multiplikator). Zwischen den
Übungen passiert nichts Überraschendes.

Ideen-Sammlung für das Ausformulieren (ungeprüft): Zwischen-Kisten im Lauf (z. B. nach jeder N-ten richtigen
Antwort, Seltenheitsstufen gewöhnlich/selten/episch), Treffer-Serien mit steigendem Multiplikator, Glücksrad
nach erfüllter Pflicht, Kisten mit Gems/Skin-Splittern statt nur Münzen. Abzugrenzen vom verworfenen
Sammelalbum ([B-376](B-376-sammelalbum-fuer-gems.md) – Grund dort nachlesen) und von der Münz-Ökonomie
([B-780](B-780-muenzen-je-uebung-nachmessen.md)): mehr Kisten sind auch mehr Münzen.

Leitplanke für die Grill-Runde (Empfehlung): Jede Zufallsbelohnung hängt an **Lernleistung** (richtige
Antworten, erfüllte Pflicht), nie an bloßer Verweildauer oder am Öffnen der App – sonst belohnt die Mechanik
genau das Absitzen, das [B-781](B-781-lernzeit-anzeige-mit-aktivitaetsnachweis.md) verhindern soll. Kein
Echtgeld, keine kaufbaren Kisten.

## Ist-Stand am Code (2026-12-15)

- Die einzige Zufallsquelle ist die Tagestruhe: `DailyBoxService` (`backend/Pugling.Api/Services/Student/DailyBoxService.cs:22`), Sätze in `appsettings.json:53` (`Gamification:DailyBox`). Zwischen den Übungen fällt nichts Zufälliges an; die Beute einer Runde (`LootService`) ist reine Summe der gebuchten Posten.
- Die Münzmenge je Lernminute ist bereits großzügig (B-780: Theodor ≈ 11, Friedrich ≈ 25); der Vater will **das Gefühl, nicht die Menge** (B-1032, Entscheidung vom 2026-11-26).

## Die echte Lücke

Die Söhne wollen „Arcade“: etwas, das beim Üben überrascht. Bisher überrascht nur die Truhe einmal am Tag.

## Entscheidungen

Entscheidet wie der Vater (Autonomer Modus), nach Empfehlung des Agenten:

1. **Leitplanke gilt:** jeder Zufall hängt an Lernleistung (richtige Antworten in einer Runde), nie an Verweildauer oder App-Öffnen; kein Echtgeld, keine kaufbaren Kisten.
2. **Die erwartete Münzmenge je Lernminute steigt nicht.** Eine Mini-Kiste **ersetzt** feste Beträge (sie hat denselben Erwartungswert wie das, was sie ersetzt) und kommt nicht obendrauf. *Kosten:* weniger „geschenkt“-Gefühl, dafür bleibt B-780 unberührt; der Erwartungswert braucht einen eigenen Test.
3. **Erste Mechanik: die Mini-Kiste der 10. richtigen Antwort** einer Runde (nicht „in Folge“ – ein Fehler soll die Serie nicht zerstören). Inhalt gewöhnlich 70 % / selten 25 % / episch 5 % (Münzen, bei „episch“ zusätzlich ein Gem), Erwartungswert = 10 Münzen. Der Zufall wird **vom Server je Runde und Zählstand festgelegt** (deterministisch aus Runden-Id und Zählstand) – kein Neuwürfeln durch erneutes Absenden. *Kosten:* „Gefälschte“ Zufälligkeit ist nicht möglich, aber auch nicht beliebig nachrechenbar.
4. **Gezeigt wird gebündelt am Rundenende** (zu B-1032 passend): das Beute-Bild nennt „Mini-Kiste: +12 🪙 (selten)“; je Antwort leuchtet nichts auf. *Kosten:* der Lauf selbst bleibt ruhig – die Überraschung kommt gesammelt.
5. **Nicht in dieser Runde:** Beinahe-Treffer (Glücksspiel-Muster, ein Kinderschutzthema), Glücksrad, Treffer-Serien-Multiplikator (hebt die Menge, siehe 2).

## Akzeptanzkriterien (final)

1. Die 10. richtige Antwort einer Runde löst genau eine Mini-Kiste aus; Antwort 20 eine zweite; ein erneutes Senden derselben Antwort keine weitere.
2. Der Erwartungswert über viele Runden gleicht dem ersetzten Betrag (Test über die Verteilung, nicht über eine Zufallszahl).
3. Das Rundenende nennt die Mini-Kisten mit Seltenheit; im Verlauf je Antwort steht nichts.
4. Wallet-Stempel gebumpt; die Buchung trägt die Rundenmarke (`PracticeSessionId`), damit das Beute-Bild sie summiert.

## Schätzung

**Größe L**, `wo: beides` (Server zuerst: Auslösung, Verteilung, Buchung; danach Beute-Bild), Migration offen (ein Zähler an `PracticeSession` genügt, wenn die Kisten nach Zählstand abgeleitet werden), Vertragsbruch nein (neue Zeile in `LootLine`). Risiken: Erwartungswert und Datenschutz des Zufalls; `LootService` summiert nach `PointKind` – eine neue Art braucht `PointKindCurrency`-Eintrag und deutschen Text. Wird im Nachtlauf als zwei Sprints gebaut (Server, dann Oberfläche). Nicht gebaut in Runde 4 (Spur D): L mit Wallet-Pfad, nach B-1032/B-594 an der Reihe.

## Verlauf

- **2026-11-21** — angelegt (Quelle: Kinder-Feedback, vom Vater in der Sitzung weitergegeben).
- **2026-12-15** (Nachtlauf Runde 4/D) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Am Code nachgeprüft (einzige Zufallsquelle `DailyBoxService`), `idee` → `geschaetzt`: Entscheidungen 1–5, Größe L. Nicht gebaut.
- **2026-12-15** (Nachtlauf Runde 4/D) — gebaut, Entscheidungen 2 und 3 **am Code verengt** (Entscheidung nach Empfehlung des Agenten): Gemessen ist die Basis je richtiger Antwort `max(2, 8 − Box)` bzw. `NewContentPoints`, mal Tageszeit-Faktor – also 2 bis etwa 12 Münzen, nicht 10; Combo und Tempo zahlen **Gems**. Darum ersetzt die Mini-Kiste die **Basis der zehnten richtigen Antwort** der Runde (nicht 10 Münzen) und ihr Erwartungswert ist **genau diese Basis**: Faktor 0,5 (70 %) / 1,5 (25 %) / 5,5 (5 %, dazu 1 Gem), der Bruchteil wird nach seinem Anteil zufällig auf- oder abgerundet, damit der Erwartungswert für jede Basis stimmt. Die Ziehung ist eine reine Funktion von Runden-Id und Zählstand (`new Random(Seed)`, nie `GetHashCode`), ein erneutes Senden kann nicht neu würfeln; gezählt wird aus den `ReviewEvent`s der Runde, **keine Migration** (die Seltenheit zeichnet `LootService` aus demselben Seed nach). Neue Arten `PointKind.MiniChest` (Münzen, zählt automatisch als verdient) und `MiniChestGems`; `LootSummary.Chests` (neu, mit Seltenheit), die Antwort der zehnten Karte meldet 0 (nichts blitzt auf, Entscheidung 4). **Befund:** ein Vokabelübung hält höchstens zehn Wörter (`validation_error`), eine Runde erreicht die zehnte richtige Antwort also nur bei genau zehn gewerteten Karten (oder Richtung „beide“, mehreren Stufen, Mischrunden gehören nicht dazu) – die Kiste fällt dadurch selten; Schwelle `MiniChest.EveryHits` (10) ist die eine Stellschraube, ein Folgevorschlag. Belegt: `MiniKisteTests` (Erwartungswert über 40.000 Runden für Basis 2/5/7, Zehnerschwelle, feste Ziehung, Rundengang mit Kiste statt Basis, Resend ohne Neubuchung, Beute nennt die Kiste), 188 Tests der Punkte-/Beute-/Vertragsfamilie grün; rote Proben: Faktor 0,5 → 0,6 (3 von 5 fallen), Zeilenfilter im Beute-Bild entfernt (Vitest fällt). Beute-Bild zeigt „🎁 Mini-Kiste +N 🪙 (selten)“ je Kiste. **Offen:** Rollengang im Browser (Runde mit zehn Wörtern), Handhabung der Schwelle nach Erfahrung.
- **2026-12-17** (Nachtlauf a) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Nachgeprüft: gebaut laut Verlauf darüber; offen bleibt der Rollengang im Browser (zehn Wörter) und die Schwelle nach Erfahrung – nicht dieser Lauf (Frontend/Browser-Probe liegt in keiner Spur-a-Zuständigkeit ohne Zusatzaufwand). Bleibt `in-arbeit`.
