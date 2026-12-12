---
tags: [typ/protokoll, bereich/pm]
aliases: [Grill-Runde 2026-12-12]
---

# Grill-Runde 2026-12-12: Wünsche für die nächsten Läufe

Am Abend des 2026-12-12, parallel zu den Nachtläufen a–d (Defekte). Ziel: Wünsche so weit treiben, dass ein Nachtlauf sie nach
Freigabe 8 bauen darf (`geschaetzt`).

## Delegation

Bis B-1204 Entscheidung 8 hat der Vater jede Frage selbst beantwortet. Danach, wörtlich:

> „Nimm für alle weiteren aufkommenden Fragen dein Empfehlung. Ich bin erstmal nicht am Platz und Du sollst daher in eigenregie den
> Sinn der App so weit wie möglich nach bestem Wissen und Gewissen weiter entwicklen.“

Jede Entscheidung danach ist in ihrer Story als **„im Auftrag des Nutzers“** markiert und steht unten in der Liste zur
Nachprüfung. Ausgenommen von der Delegation: pushen, Läufe gegen die echte `pugling.db`, alles mit PIN oder am Handy.

## Ergebnis je Story

| Story | Stufe vorher → nachher | Wer entschied | Bau |
| --- | --- | --- | --- |
| [B-1204](backlog/B-1204-vater-legt-eine-tagesaufgabe-dazu.md) Vater legt Tagesaufgabe dazu | ausformuliert → geschaetzt (M, Migration) | Vater im Dialog (E4–E8), E9 ohne Widerspruch | Nachtlauf e |
| [B-1564](backlog/B-1564-luecketext-gesamttext-nur-einmal.md) Lückentext nur der Satz | idee → geschaetzt (S, frontend) | im Auftrag (E1–E4) | Nachtlauf f |
| [B-1694](backlog/B-1694-vorbereitung-endet-nach-der-klassenarbeit.md) Vorbereitung endet mit der Arbeit | idee → geschaetzt (M) | im Auftrag (E1–E6) | nächster Lauf, Frontend nach Merge c |
| [B-1154](backlog/B-1154-beute-bildschirm-nach-jeder-sitzung.md) Beute-Bildschirm | idee → geschaetzt (L, Migration) | im Auftrag (E1–E7) | nächster Lauf, Frontend nach Merge b |
| [B-748](backlog/B-748-vater-morgenuebersicht-tagesmission-lernstand-klausurchance.md) Vater-Übersicht gestern/Lernstand/Chance | idee → geschaetzt (M) | im Auftrag (E1–E6) | nächster Lauf |
| [B-1840](backlog/B-1840-zwei-pflicht-wahrheiten.md) Zwei Pflicht-Wahrheiten | neu, idee (Frage) | – | Frage an den Vater |
| [B-592](backlog/B-592-erinnerung-vor-pflicht-frist.md) Erinnerung vor der Frist | ausformuliert → geschaetzt (S), verengt auf die Vater-Zeile | im Auftrag (E1–E7) | mit B-748 |
| [B-781](backlog/B-781-lernzeit-anzeige-mit-aktivitaetsnachweis.md) Lernzeit mit Aktivitätsnachweis | idee → geschaetzt (M), B-1549 aufgenommen | im Auftrag (E1–E6) | nächster Lauf, nicht mit B-1154 |
| [B-1549](backlog/B-1549-aktive-lernzeit-timer-mit-mindestzeit.md) Lernzeit-Timer | idee → verworfen (zusammengelegt mit B-781) | im Auftrag | – |
| [B-1156](backlog/B-1156-lern-level-mit-xp-balken.md) Lern-Level mit XP-Balken | idee → geschaetzt (M) | im Auftrag (E1–E6) | nächster Lauf |
| [B-1841](backlog/B-1841-web-push-erinnerung.md) Web-Push-Erinnerung | neu, idee | – | braucht HTTPS + Handy |
| [B-1565](backlog/B-1565-vokabel-fehler-mit-beispielsatz.md), [B-1566](backlog/B-1566-grammatik-erklaerung-je-aufgabe.md) | idee, zurückgestellt | im Auftrag | wartet auf B-1561 |
| [B-1760](backlog/B-1760-lehrer-klasse-beitritt-auth-wand.md)–[B-1762](backlog/B-1762-lehrer-auftrag-sichtbar-beim-kind.md) Lehrer-Klasse | ausformuliert, zurückgestellt | Vater im Dialog | – |

## Zur Nachprüfung durch den Vater (im Auftrag entschieden)

- **B-1564 E1:** Karte zeigt nur den Satz um die Lücke, Knopf „ganzen Text zeigen“.
- **B-1564 E2:** immer, ohne Längengrenze.
- **B-1564 E3:** überall, wo das Kind eine Lücke beantwortet (Üben, Test, Mischrunde, Probe, Bonus); Vater-Testmodus unverändert.
- **B-1564 E4:** der Knopf gilt je Karte, die nächste startet wieder mit dem Satz.
- **B-1565/B-1566:** zurückgestellt bis zur Abnahme von B-1561.
- **B-1694 E1:** `sourceKlassenarbeitId` kommt in den Positions-Vertrag (anlegen, ändern, lesen; Schalter zum Leeren).
- **B-1694 E2:** auch wöchentliche Positionen enden mit der Arbeit; die angebrochene letzte Woche kostet keinen Malus.
- **B-1694 E3:** keine stille Bindung vorhandener Positionen mit Bündel-Übung.
- **B-1694 E4:** Bezug auch bei Klassenarbeit mit Fenster 0 (Theodors Fall).
- **B-1694 E5/E6:** Vater-Web-Auswahl „Vorbereitung auf …“ in derselben Story; keine Datenkorrektur nötig.
- **B-1154 E1:** Beute-Bild zuerst für Übung und Test; Mischrunde/Bonus mit vorhandener Summe; Probe ohne Münzen.
- **B-1154 E2:** Summe vom Server, Zuordnung über eine Sitzungs-Referenz an der Buchung (Migration).
- **B-1154 E3:** Abschlussbildschirm ruft `end` aktiv auf; `end` idempotent.
- **B-1154 E4–E7:** nie leer, nie erfunden; Truhe nur angekündigt; keine Abzüge; kein XP.
- **B-748 E1:** „gestern“ = letzter Pflichttag mit Datum, Pause neutral.
- **B-748 E2:** dieselbe Pflicht-Regel wie die Kurs-Ampel (Abweichung zur Auswertung → B-1840).
- **B-748 E3:** Klausurchance als erwartete Note mit Ampel (1–3 grün, 4 gelb, 5–6 rot), keine Prozentzahl.
- **B-748 E4–E6:** Probe-Note erst mit B-1752; alle Betreuer sehen dasselbe; Lernstand = Notenstufe des maßgeblichen Fachs.
- **B-592 E1–E7:** kein neuer Kanal; nur Vater-Zeile „offen · heute droht −X“ (Woche ab Freitag); Push → B-1841; Bau mit B-748.
- **B-781 E1:** B-1549 zusammengelegt (verworfen, `ersetzt_durch: B-781`).
- **B-781 E2:** aktive Zeit = Abstände zwischen Antworten, je ≤ 60 s, serverseitig; ohne Antwort keine Zeit.
- **B-781 E3:** nur Anzeige – **keine Minuten-Pflicht, kein Ziel** (B-644 E3 bleibt; eine Minuten-Vorgabe wäre deine Entscheidung).
- **B-781 E4–E6:** Tempo (richtig je Minute) daneben; ein Wert für Kind und Vater („Übungszeit“ ändert ihre Bedeutung); WIP-Branch nur als Vorlage.
- **B-1156 E1–E6:** XP abgeleitet (1 je gewertete richtige Antwort, 10 je erfüllte Pflicht, 25 je bestandener Test), Kurve Schritt 100,
  sinkt nie, Level-Up ohne Münzen, getrennt von der Helden-Stufe im Turmspiel, Vater liest im Kind-Hub.
- **B-1204 Schätzung:** M, Migration `AddedByAdultId`.

## Vorschlag für den Lauf nach dem Merge (Sonntag)

Vier Spuren, Reviere disjunkt, eine Migration:

| Spur | Stories | Revier | Migration |
| --- | --- | --- | --- |
| g Vater-Startseite | B-748 + B-592 | `ChildrenGlanceService`, Glance-DTOs, `VaterDashboard`/`HeuteKind` | nein |
| h Vorbereitung endet | B-1694 | Positions-Vertrag, `ClassTestPrepService`, `PlanPositions.tsx` (nach Merge c) | nein |
| i Beute-Bildschirm | B-1154 | Ledger-Referenz, `end`/Submit, Sohn-Rundenbildschirme (nach Merge b) | ja |
| j Lern-Level | B-1156 | XP-Rechnung, `SohnApp`-Kopfzeile, Kind-Hub | nein |

B-781 (Lernzeit) erst nach i: beide fassen `SohnPractice`/`SohnHome` an.

## Verlauf

- **2026-12-12** — B-1204 im Dialog gegrillt und geschätzt; B-1564 ausformuliert, im Auftrag gegrillt und geschätzt; Nachtläufe e (B-1204)
  und f (B-1564) gestartet.
- **2026-12-12** — B-1694, B-1154, B-748 per Recherche-Agent ausformuliert (Kernbelege nachgeprüft), im Auftrag gegrillt und geschätzt; B-1840 als Frage
  angelegt.
- **2026-12-12** — zweite Recherche-Runde: B-592, B-781 (mit B-1549 zusammengelegt), B-1156 im Auftrag gegrillt und geschätzt; B-1841 angelegt.
