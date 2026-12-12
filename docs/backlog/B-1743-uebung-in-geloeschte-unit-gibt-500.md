---
tags: [typ/story, status/verworfen, bereich/backend, rolle/vater]
aliases: [Übung in gelöschte Unit anlegen gibt 500]
status: verworfen
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-b.md
grund: "gegenstandslos: schon behoben durch B-1713 (8ae4807a), auf main seit dem Merge 67a0adff; Spur b las den Code auf b38015cb"
ersetzt_durch: []
entgangen_bei: [B-1710]
wartet_auf: ""
---

# B-1743 · Übung in eine gerade gelöschte Unit anlegen → 500

Fund der Nachschau im Nachtlauf Spur b vom 2026-12-12 (`pugling-reviewer`, 🟢, nicht nachgebaut). Das Anlegen einer Übung in
`ExerciseControllerBase` nimmt die Sperre nur mit Bauziel (`:465`); `WeakWordReviewService` liest die Unit bei `:78`, öffnet seine
Transaktion erst bei `:106`. Beide können in eine eben gelöschte Unit einfügen → FK-Fehler, 500. Selten (derselbe Creator oder
eine handverlesene Förderübung), darum 🟢.

## Verlauf

- **2026-12-12** — angelegt aus der Nachschau von B-1710 im Nachtlauf Spur b ([Protokoll](../pm-sitzung-2026-12-12-b.md)); Backend, außerhalb des Reviers dieser
  Spur, darum nicht gebaut.
- **2026-12-13** — verworfen, gegenstandslos. Am Code nachgestellt in Spur a vom 2026-12-13 ([Protokoll](../pm-sitzung-2026-12-13-a.md)): die Fenster-Fälle in `KatalogLoeschenFensterTests` sind an `515597ff` grün (13/13, Release). Nachgelesen: `ExerciseControllerBase.Create` nimmt die Sperre immer und als Erstes (B-1713), `WeakWordReviewService.cs:62` öffnet die Transaktion vor dem Lesen der Unit (`:83`). Fenster-Fälle `Uebung_Anlegen_Neben_Unit_Loeschen…` und `Wiederholung_Aus_Woertern_Neben_Unit_Loeschen…` grün.
