---
tags: [typ/story, status/idee, bereich/frontend, rolle/vater]
aliases: [ListenAusfall oben, Platzhalter daneben]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-b.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1744 · `ListenAusfall` oben, „Lade…“ und Inhalt daneben

Fund des Reviews zu B-369 (🟢 6). Eine verwandte Form, die der Wächter `src/lesefehler.test.ts` nicht sieht, weil `x.error`
vor dem Platzhalter steht: oben `<ListenAusfall … fehler={x.error} …/>`, darunter `x.loading && x.data === null ? Lade… : (Inhalt)`.

- Während „Erneut laden“ steht „Lade…“ **neben** dem gemerkten Kasten.
- Nach einem Fehlschlag der ersten Ladung (`loading=false`, `data=null`) rendert der Inhaltszweig neben dem Fehler – etwa eine
  leere Tabelle oder „Noch keine …“ (die Fehlform aus B-369 AK 2).

Fundstellen laut Review (nicht einzeln nachgemessen): `ClozeTexts.tsx:90-91`, `VaterMedia.tsx:62-64`, `VaterLernstand.tsx:117-121`
und `:383-384`; vermutlich weitere aus der B-183-Umstellung (`PublisherAdmin`, `VaterFachlehrer`, `VaterLehrwerke:245`,
`VocabMediaPanel`, `InterestTagAdmin`).

Weg: dieselbe Senke `LadenOderAusfall` + `inhaltBereit` (B-369, Entscheidung 5); der Wächter lernt die Form.

## Verlauf

- **2026-12-12** — angelegt aus dem `frontend-reviewer` zu [B-369](B-369-lesefehler-in-ternaer-form.md) im Nachtlauf Spur b ([Protokoll](../pm-sitzung-2026-12-12-b.md));
  nicht nachgebaut, nicht in B-369 gezogen (andere Form als die Liste der Story).
