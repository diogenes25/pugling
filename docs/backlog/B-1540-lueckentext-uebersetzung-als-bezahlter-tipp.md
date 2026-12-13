---
tags: [typ/story, status/abgenommen, bereich/training, bereich/backend, rolle/student]
aliases: [Übersetzung als bezahlter Tipp]
status: abgenommen
prio: P2
art: Frage
groesse: S
wo: beides
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-04-ijkl-merge.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1540 · Lückentext: die Übersetzung der Stufe „Übersetzung + …“ ist jetzt ein bezahlter Tipp

Gefunden im Merge-Review der Nachtläufe i–l (2026-12-04), Kreuzung von [B-223](B-223-gestufte-hinweise-vor-der-antwort.md)
mit den Lückentext-Stufen.

## Ist-Stand am Code

- Die Cloze-Stufen `TranslationWordBank`, `TranslationFreeText`, `LetterBoxes`, `LetterScramble` und `Choice` sind als
  „Übersetzung + …“ definiert (`Models/ClozeEntities.cs:13-36`).
- Bei einer Lücke aus dem Vokabelspeicher ohne Vorgabe des Autors reist die Übersetzung als `Hint`
  (`PositionPlayService.cs:868`, Test `ClozePlayTests.cs:582-600`). Vor B-223 lag sie hinter dem Knopf, war aber gratis.
- Seit B-223 halbiert ihr Abruf die Basis. Für „The ___ is old.“ gibt es ohne die Bedeutung kaum eine Chance: Jede solche
  Karte zahlt praktisch halb.
- Mischrunde und Bonus zeigen dieselbe Übersetzung weiter offen und gratis (siehe [B-1520](B-1520-mischrunde-liefert-den-tipp-kostenlos.md)).

## Frage an den Vater

Soll die Übersetzung auf Stufen, deren Definition sie enthält, wie die Vorgabe aus B-633 als Material der Aufgabe
erscheinen (kein Tipp, keine Kosten)? Dann gäbe es den bezahlten Tipp nur dort, wo er Zusatzhilfe ist (`FreeText`,
Vokabel-Hinweis). **Empfehlung des Reviews:** ja.

## Verlauf

- **2026-12-04** — angelegt aus dem Merge-Review der Nachtläufe i–l (`pugling-reviewer`, 🟡, Produktfrage).
- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Nachtlauf E).
  Gegen den Code nachgeprüft: `CardFacets` gab die Speicher-Übersetzung auf allen Cloze-Stufen als `Hint`.

  ## Entscheidungen

  1. **Auf den Stufen „Übersetzung + …“ (Wortbank, Freitext mit Übersetzung, Kästchen, Sortieren, Auswahl) ist die
     Übersetzung Material der Aufgabe** (`Passage`), offen und gratis. *Begründung:* die Stufe ist so definiert; ohne
     die Bedeutung ist „The ___ is old.“ nicht lösbar, jede Karte zahlte sonst halb. *Kosten:* wer nur die Übersetzung
     als Tipp-Preis haben wollte, bekommt sie nicht mehr; der bezahlte Tipp bleibt auf `FreeText` und beim Autor-Hinweis.
  2. Umsetzung über `IExerciseType.HintIsMaterial(stage)` (Basis `false`, Cloze überschreibt) statt Sonderfall im
     Frontend – der Server entscheidet, was Tipp ist.

  **Gebaut, abgenommen** (keine Migration, Vertrag unverändert): `ClozePlayTests.Speicherluecke_ohne_Vorgabe_behaelt_den_Tipp`
  (jetzt: Material, kein Tipp) und `Speicherluecke_ohne_Uebersetzungsstufe_behaelt_den_Tipp` (FreeText bleibt Tipp).
  Rote Probe (Debug/Release): `HintIsMaterial` → `false &&` gemessen **1 von 6** der Neu-/Randtests rot (`Speicherluecke_ohne_Vorgabe_behaelt_den_Tipp`); Bestandstest `TippKostetTests.Tipp_Vor_Der_Ersten_Antwort_Legt_Die_Zeile_An` lief auf `TranslationFreeText` und fiel (404) – auf `FreeText` umgestellt (Fünfer-Zähler Sprint 1: 1).
