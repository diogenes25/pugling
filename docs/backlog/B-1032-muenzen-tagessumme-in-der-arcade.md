---
tags: [typ/story, status/abgenommen, bereich/gamification, bereich/frontend, rolle/student]
aliases: [Münz-Tagessumme, „+1“ bündeln]
status: abgenommen
prio: P2
art: Wunsch
groesse: M
wo: beides
migration: nein
vertragsbruch: nein
quelle: B-780
grund: ""
ersetzt_durch: []
---

# B-1032 · Die Münzen des Tages sichtbar machen: Tagessumme in der Arcade, kleine „+1“ gebündelt

Aus [B-780](B-780-muenzen-je-uebung-nachmessen.md), entschieden vom Vater am 2026-11-26: **das Gefühl, nicht die Menge.** Sätze und
Shop-Preise bleiben (gemessen großzügig: Theodor ≈ 11, Friedrich ≈ 25 Münzen je Lernminute; 30 Min Zocken = 200). Was die Söhne
sehen, ist eine Folge einzelner „+1“ (die häufigste Buchung, Selbsteinschätzung), nie die Summe des Tages.

## Richtung (vom Vater gewählt)

- Eine Tagessumme in der Sohn-App („heute +178 🪙“), gut sichtbar beim Üben und am Ende einer Runde.
- Kleine Beträge gebündelt gutschreiben statt jede „+1“ einzeln aufleuchten zu lassen.
- **Vorher die Söhne fragen**, *wann* es sich nach wenig anfühlte: beim Kaufen, beim Üben oder im Vergleich miteinander – die
  Antwort gehört in die Ausformulierung.

## Nicht hier

Sätze anheben, Zufallsbeträge (B-779), Shop-Preise.

## Entscheidungen

Entscheidet wie der Vater (Autonomer Modus), nach Empfehlung des Agenten:

1. **Die Söhne vorher zu fragen entfällt als Bedingung** (der Vater hat die Richtung schon gewählt: „das Gefühl, nicht die Menge“); die Antwort würde nur die Reihenfolge ändern. *Kosten:* wir bauen ohne zu wissen, wo es sich nach wenig anfühlte – darum zuerst die billigste Sicht, die sich leicht wieder ändern lässt.
2. **Reihenfolge:** (a) Tagessumme „heute +N 🪙“ auf der Sohn-Startseite und am Rundenende (Summe der verdienten Münzen des Lerntags, wie `ChildDay.CoinsToday`, B-954), (b) erst danach „+1“ bündeln. *Kosten:* (a) allein ändert noch nicht, was beim Üben aufleuchtet.
3. **Quelle der Summe:** `CoinsToday` an die Antwort des Sohn-`today` hängen (das Vater-Gegenstück liefert sie schon); keine zweite Rechnung im Frontend.
4. **Bündeln:** Beträge unter 3 Münzen werden in einer Runde gesammelt gutgeschrieben und einmal am Rundenende gezeigt; die Buchung selbst bleibt je Antwort (Ledger unverändert). *Kosten:* das einzelne „+1“ fehlt beim Üben – das ist der Zweck.
5. **Nicht in dieser Spur gebaut:** die Änderung berührt Sohn-Web (`SohnHome`, `SohnPractice`) und `TodayResponse`, die andere Spuren dieser Runde anfassen; Bau nach dem Merge.

## Verlauf

- **2026-12-14** (Nachtlauf 3/a) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Entscheidungen 1–5, Status `gegrillt` (am Code: die Sohn-Antwort `today` trägt noch kein `coinsToday`, `bonus.coinsToday` zeigt nur den Bonus-Deckel). Nicht gebaut: Sohn-Web wird von anderen Spuren dieser Runde geändert.
- **2026-12-15** (Nachtlauf Runde 4/D) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Entscheidungen 1–4 gelten; 5 erledigt: gebaut nach dem Merge der Vorrunde). Am Code nachgeprüft: `TodayResponse` trug kein `coinsToday`. Gebaut (Commit `b2d958c2`): `TodayResponse.CoinsToday` und `LootSummary.CoinsToday` (beide aus `WalletService.EarnedCoinsByDayAsync`, dieselbe Zahl wie die Vaterliste), Karte „Münzen heute“ auf der Sohn-Startseite, Zeile „Heute insgesamt“ im Beute-Bild, Beträge unter 3 Münzen (`KLEINBETRAG`) erscheinen nicht mehr je Antwort (Blatt und Toast). Belegt: `MuenzenTagessummeTests` (7 erwartet; Vaterliste gleich) und `BeuteTests` grün (14 von 14 mit Vertragstests), Vitest `src/sohn` 825 von 825 grün vor dem Bündeln-Nachtrag, danach die betroffenen Dateien grün; Rollengang als E2E `tagessumme-karte.spec.ts` (eigene Ports 55300/55301, grün, 2 von 2 mit `beute.spec.ts`; ein erster Lauf riss an einer Wettlaufstelle der Klick-Schleife unter Last). Rote Proben: Spezifikationen nennen die Änderung je Fall; für die Summe: ohne Tagesschnitt 27 statt 7, ohne Art-Filter 24 statt 7 (im Test beschrieben, nicht einzeln gefahren).
