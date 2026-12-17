---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/student]
aliases: [Vorab-Übung in der Tageskarte]
status: abgenommen
prio: P3
art: Wunsch
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/backlog/B-1448-hausaufgaben-check-vor-schulbeginn.md (Teilung Nachtlauf C 2026-12-14)
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-2302 · Die Sohn-Tagesvorschau zeigt die Vorab-Übung

Das Feld `prep` aus [B-2300](B-2300-vorab-uebung-in-der-tagesvorschau.md) ist am Server fertig; die Karte „Morgen in der Schule“
der Sohn-App und der Vater-Stundenplan zeigen es noch nicht. Wunsch: unter der Stunde „Zum Aufwärmen: <Titel>“ als Link in die Übung.
Eine Produktfrage bleibt: Soll das Kind die Übung dort direkt spielen (außerhalb jeder Position → keine Münzen) oder nur lesen?

## Verlauf

- **2026-12-14** — angelegt (Nachtlauf C).

## Entscheidungen

1. **Das Kind darf die Übung spielen – empfohlen, ohne Münzen.** Begründung: sie ist ein Aufwärmen für morgen, keine Pflicht; Münzen für einen frei gewählten Lauf lüden zum Abschöpfen ein. Kosten: ein Lauf außerhalb jeder Position braucht einen eigenen Weg im Server (`ExtraTraining` ist gesperrt, bis die Tagesziele erfüllt sind, und zahlt) – das ist [B-3200](B-3200-aufwaermlauf-ohne-muenzen.md).
2. **Geteilt:** diese Story zeigt nur „Zum Aufwärmen: <Titel>“ in der Sohn-Karte (reiner Text, kein Knopf – ein Knopf ohne Weg wäre tot). Das Spielen und der Link folgen mit B-3200. Der Vater-Stundenplan zeigt `prep` nicht: er liest `day-preview` nicht (geprüft: `ChildCarePanels.tsx` kennt nur Einträge).

## Verlauf (Fortsetzung)

- **2026-12-14** — Nachtlauf 2/C: Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Gebaut: `MorgenKarte.tsx` + i18n de/en (`dayPreview.warmUp`), Test `nennt die Vorab-Übung nur, wo der Server eine trägt`. Rote Probe: Zeile hinter `false &&` → 1 von 3 fällt (erwartet ≥1, gemessen 1). Rollengang: nicht im Browser (Ersatz: Vitest). Bleibt `in-arbeit` bis B-3200 das Spielen liefert.

- **2026-12-15** — Spur B: B-3200 liefert das Spielen, der Link steht in der Karte (`MorgenKarte.test.tsx`, Rollengang bei B-3200). **abgenommen**.
