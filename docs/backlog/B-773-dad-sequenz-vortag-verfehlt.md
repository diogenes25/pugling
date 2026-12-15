---
tags: [typ/story, status/abgenommen, bereich/gamification, bereich/frontend, rolle/student]
aliases: [Learning Dad Wutsequenz, Vortag verfehlt Animation]
status: abgenommen
prio: P2
art: Wunsch
groesse: ""
wo: frontend
migration: ""
vertragsbruch: ""
quelle: Nutzer, Sitzung 2026-11-21
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-773 · Learning Dad reagiert auf verfehlte Tagesziele vom Vortag (wütend → Monster → Kampfansage)

Die Clips sind fertig und im Frontend als Aktionen von `LearningDad` angelegt: `become-angry` (5 s), `become-monster`
(10 s), `starts-fight` (10 s). Nichts löst sie aus: im Sohn-Frontend und in den Vertragstypen gibt es kein Signal
„Tagesziel von gestern verfehlt". Heute lassen sie sich nur über `celebrate(…, "become-angry")` bzw. den `DadShowcase`
abspielen.

## User Story

Als *Student* möchte ich beim Öffnen der App sehen, dass Learning Dad auf meine verfehlten Tagesziele vom Vortag reagiert,
damit mir der Verlust (Malus) spürbar wird und ich heute die Tagesmission angehe.

## Hinweise für das Ausformulieren (ungeprüft, nicht der Ist-Stand)

- Backend zuerst (API-First): der Server müsste je Kind sagen, ob am Vortag Pflichtziele offen blieben (Anzahl, Malus
  in Münzen). Zu prüfen, ob die Malus-Buchung im Ledger schon genügt oder ein Feld an der Tagessicht fehlt.
- Tagesbegriff in deutscher Zeit: [B-730](B-730-tagesbegriff-in-deutscher-zeit.md).
- Verwandt: [B-748](B-748-vater-morgenuebersicht-tagesmission-lernstand-klausurchance.md) (Vater sieht „Vortag erfüllt?")
  und [B-680](B-680-taeglicher-lehrplan-je-fach-just-in-time.md) (Leitbild Privatlehrer); dieselbe Frage, andere Rolle.
- Offen: genau einmal pro Tag? Eskalationsstufen (wütend → Monster → Kampf je nach Zahl der Fehlschläge oder je nach
  Folgetag)? Überspringbar? Ton für ein Kind: Friedrich (15) und Theodor (12) reagieren verschieden auf Druck, siehe
  Memory zu Friedrichs Motivation.
- Klären, ob es eine Gegenstück-Reaktion gibt (`applause` bzw. `boxing-complete` bei erfüllten Zielen); die Clips
  existieren bereits.
- Zugänglichkeit: bei „Bewegung reduzieren" greift das Standbild; die Aussage muss zusätzlich als Text im DOM stehen.

## Ist-Stand am Code (2026-12-14)

Das Signal „Vortag verfehlt" gibt es seit B-1692: `student/me/penalty-notice` liefert die seit der letzten Bestätigung gebuchten
Malusse (Summe + Einträge), `AbbuchungsHinweis` zeigt sie auf der Startseite. Backend und Vertrag brauchen nichts Neues.

## Entscheidungen

1. **Auslöser = die vorhandene Abbuchungs-Karte, kein neues Feld.** Begründung: der Server bucht Malusse ohnehin lazy beim Login
   und hat damit schon „was wurde abgebucht"; ein zweites Signal könnte der Karte widersprechen. Kosten: die Reaktion kommt nach
   Login-Buchung, nicht nach Kalendertag – gleichbedeutend, da Buchung = verpasster Tag.
2. **Genau einmal:** die Karte (und damit der Clip) verschwindet nach „Verstanden", der Clip spielt einmal (`playKey` = neueste Id).
3. **Eskalation nach Zahl der verpassten Pflichten:** 1 → `become-angry`, 2–3 → `become-monster`, ab 4 → `starts-fight`
   (`dadReaktion`). Nicht nach Münzhöhe. Kosten: Schwellen sind Schätzwerte, eine Konstante.
4. **Kein Gegenstück bei erfüllten Zielen** in dieser Etappe (kein Signal, die Truhe feiert das schon) → Idee B-4200.
5. **Überspringbar** über „Verstanden"; Ton: Dad ist Dekoration (`alt=""`), die Aussage steht als Text, bei „Bewegung
   reduzieren" greift das Standbild. Friedrich/Theodor-Unterschied bleibt offen (kein Kind-spezifischer Schalter).

## Verlauf

- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Gebaut: `AbbuchungsHinweis` zeigt Dad (`xs`) neben der Summe. Vitest `src/sohn`+`src/components` 991/991;
  rote Probe: Schwelle 4→5 rot (1/5), feste Stufe statt `dadReaktion` rot (1/5). **Offen:** Rollengang Sohn im Browser
  (Malus-Kind) und Frontend-Review – darum noch `in-arbeit`, nicht `abgenommen`.
- **2026-12-15** — Spur B, Runde 4: Rollengang im Browser (eigene Ports 55100/55101, Wegwerf-DB, zwei `GoalPenalty`-Zeilen direkt eingetragen): Startseite zeigt „10 Münzen abgezogen“ mit Dad und „Wofür? (2 Aufgaben)“; „Verstanden“ räumt die Karte weg, sie bleibt nach Neuladen weg (erster Versuch scheiterte am zu frühen Neuladen, nicht am Code). `frontend-reviewer` (lesend): kein 🔴, ein 🟡 – „reduzierte Bewegung → Standbild“ war nicht getestet. Behoben: Fall „zeigt Dad bei reduzierter Bewegung als Standbild, sonst animiert“; rote Probe (`reducedMotion` fest `false`) → 1 von 7 fällt (erwartet ≥1, gemessen 1). 🟢-Hinweise (Selektor `img[alt='']`, Inline-Style) ohne Zählung; Obergrenze der Einträge im Server nicht geprüft. **abgenommen.** Nicht im Browser belegt: welcher Dad-Clip bei zwei Pflichten spielt (nur durch Vitest).
