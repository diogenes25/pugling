---
tags: [typ/story, status/idee, bereich/training, bereich/backend, rolle/student]
aliases: [Tipp in der Mischrunde, Seitentür Tipp]
status: idee
prio: P3
art: Frage
groesse: S
wo: beides
migration: nein
vertragsbruch: ja
quelle: docs/pm-sitzung-2026-12-04-k.md
grund: ""
ersetzt_durch: []
---

# B-1520 · Mischrunde und Bonus liefern den Tipp kostenlos

Seit [B-223](B-223-gestufte-hinweise-vor-der-antwort.md) reist der Tipp nicht mehr mit der Übungskarte: der Sohn fordert
ihn an, der Server stempelt `PositionItemProgress.HintedOn`, und eine richtige Antwort am selben Tag zahlt die Hälfte.
Die **Mischrunde** und das **Bonus-Training** bauen ihre Karten aber weiter als `ExtraCard` mit dem Tipp-Text
(`MixedReviewService.cs:443`, `ExtraTrainingService.cs:459`, Frontend `SohnMischrunde.tsx:205`, `SohnBonus.tsx:374`).

## Die Lücke

Die Mischrunde zieht eingeführte, fällige Karten **derselben Leitner-Positionen** und bucht auf dieselben
Fortschrittszeilen. Der Sohn kann den Tipp eines Worts dort ablesen, die Runde ohne Antwort schließen und das Wort danach
im Üben voll bezahlt bekommen – ohne Stempel. Das unterläuft Entscheidung 1 von B-223 („der Text ist nur über den Server
zu haben"). Gefunden vom `pugling-reviewer` im Nachtlauf k (2026-12-04) als 🟡 außerhalb des Diffs; B-223 schließt
`ExtraCard.Hint` ausdrücklich aus („Nicht in dieser Story").

## Offene Frage an den Vater

1. Soll die Mischrunde (und das Bonus-Training) den Tipp **ebenfalls nur auf Anfrage** liefern und am selben
   `HintedOn` stempeln (dann kostet er dort, was er im Üben kostet), oder soll sie den Tipp **gar nicht mehr** zeigen?
   Das Bonus-Training bucht Gems statt Münzen – gilt die Halbierung dort auch?

## Verlauf

- **2026-12-04** — angelegt im Nachtlauf k ([Protokoll](../pm-sitzung-2026-12-04-k.md)) aus dem Review von B-223; die
  Produktfrage ist offen, darum `idee` und nicht gebaut.
