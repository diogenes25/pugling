---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/supervisor]
aliases: []
status: abgenommen
prio: P3
art: Aufräumen
groesse: XS
wo: "beides"
migration: nein
vertragsbruch: nein
quelle: "Review von B-712 im Nachtlauf M 2026-11-25 (docs/pm-sitzung-2026-11-25-m.md)"
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1000 · „Gleichung lösen“: Vater-Vorschau mit Mengen-Feldern, Trenner-Hinweis am Server statt im Frontend

Zwei Restpunkte aus dem Review von [B-712](B-712-sohn-eingabe-loesungsmenge.md), bewusst nicht im Sprint, weil das
Sprint-Ziel (der Sohn gibt Lösungsmengen in Feldern ein) ohne sie hält: (1) Der Testmodus des Vaters
(`frontend/src/vater/ExercisePreviewModal.tsx`) liest `PreviewItem.setAnswer` nicht und zeigt weiter das Textfeld mit dem
Trenner-Hinweis – der Vater probiert also eine andere Eingabe aus, als sein Kind bekommt. (2) Die Arcade blendet auf einer
Karte mit `setAnswer` **jeden** Hinweis aus (`SohnPractice`, `SohnBonus`, `SohnMischrunde`), nicht nur den Trenner-Hinweis;
heute trägt eine solche Karte keinen anderen, ein späterer echter Hinweis verschwände aber still. Sauberer: der Server lässt
`SeparatorHint` weg, wo er `SetAnswer` setzt (wie schon auf der Auswahlstufe, `QuadraticEquationExerciseType.CardForStage`).

## Teil 2: Ist-Stand, Entscheidung, Akzeptanzkriterien

- `QuadraticEquationExerciseType.CardForStage` nahm den Trenner-Hinweis nur auf der Auswahlstufe weg. Die Tippstufe nimmt die
  Menge seit B-712 in Feldern (`SetAnswer`, `PositionPlayService.cs:766`), der Hinweis kam dort trotzdem an. Arcade
  (`SohnPractice.tsx:567`, `SohnBonus.tsx:367`, `SohnMischrunde.tsx:201`) und Testmodus (`ExercisePreviewModal.tsx:229`)
  blendeten darum jeden Hinweis einer Mengen-Karte aus.
- **Entscheidung (autonom, `Aufräumen`):** Keine Karte dieses Typs zeigt den Trenner-Hinweis; `CardForStage` nimmt ihn auf
  jeder Stufe weg, das Atom behält ihn als beschriebene Textform. Die Oberfläche blendet Hinweise auf Mengen-Karten nicht mehr
  aus. Begründung: Die Regel gehört an die Karte (die Senke aller sieben Kartenwege), nicht in vier Clients. Kosten: keine
  sichtbare Änderung heute, weil kein Atom dieses Typs einen anderen Hinweis trägt.
- AK: (1) Keine Karte trägt den Trenner-Hinweis, beide Stufen. (2) Ein anderer Hinweis bleibt. (3) Der Testmodus zeigt einen
  echten Hinweis auf einer Mengen-Karte.

## Verlauf

- **2026-11-26** — Teil (1) behoben im Merge-Review von M/N/O (Branch `merge-1125`): der Testmodus zeigt bei `setAnswer`
  dieselbe `Mengeneingabe` wie die Arcade und blendet dort den Hinweis aus wie die Arcade
  (`frontend/src/vater/ExercisePreviewModal.test.tsx` „Lösungsmenge“, rote Probe Zweig entfernt → rot). Commit: `c725f0e1`.
  Teil (2) bleibt offen und ist weiter nötig: der Server liefert `SeparatorHint` auf Karten mit `SetAnswer` noch aus, und
  Arcade wie Testmodus blenden darum jeden Hinweis einer Mengen-Karte aus. Stufe bleibt `idee`.
- **2026-11-29** — Teil 2 gebaut im Nachtlauf R (Sprint R4).
- AK 1 → `QuadraticEquationChoicesTests.Kein_Trenner_Hinweis_Auf_Einer_Karte`, `QuadraticEquationApiTests.Karte_Zeigt_Mengenfelder_Aber_Keine_Loesung`;
  M1 (alte Regel: nur Auswahlstufe) → rot. AK 2 → `Anderer_Hinweis_Bleibt_Auf_Der_Karte` (Absicherung, heute trägt kein Atom einen
  anderen Hinweis); M2 (jeder Hinweis weg) → rot. AK 3 → `ExercisePreviewModal.test.tsx` „zeigt einen echten Hinweis auch auf einer
  Mengen-Karte“; M3 (`!it.setAnswer` zurück) → rot. Die drei Arcade-Stellen haben keinen Komponententest (Regel in
  `frontend/CLAUDE.md`), und ohne einen echten Hinweis auf einer Mengen-Karte gibt es keinen Weg, sie per E2E zu prüfen – benannt, ungemessen.

Mutanten-Probe (`mutant-probe.py`, nach der letzten Änderung, 2026-11-29):

| Mutante | Stelle | erwartet | gemessen |
|---|---|---|---|
| M1 | QuadraticEquationExerciseType.cs:68 | red | red |
| M2 | QuadraticEquationExerciseType.cs:68 | red | red |
| M3 | ExercisePreviewModal.tsx:229 | red | red |

- Review: `frontend-reviewer` ohne Funde mit Zählung (🟢: Arcade ohne Komponententest; kein API-Cache im Service Worker, alte
  Antworten können den Hinweis nicht zurückbringen). `pugling-reviewer`: alle sieben Kartenwege laufen über `CardForStage`, keine
  Stufe nimmt Freitext; 🟡 die Summary von `SeparatorHint` beschrieb noch die Textfeld-Karte → berichtigt (nur Kommentar, ohne
  Zählung); 🟢 zwei Kommentare präzisiert.
- Rollengang (Vater legt an, Sohn tippt die Lösungsmengen): E2E `gleichung-loesen.spec.ts` auf :5232/:5182, 1 passed.
- Suite (Release): 2786 grün, 1 rot (B-1150, außerhalb des Diffs); Vitest 1531/1531.
- **2026-11-29** — `abgenommen` (Nachtlauf R).

