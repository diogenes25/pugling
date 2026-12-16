---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/sohn]
aliases: [Lesefehler Arcade übersetzt]
status: abgenommen
prio: P3
art: Wunsch
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: B-369
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1740 · Lesefehler in der Arcade bieten einen erneuten Versuch – übersetzt

Abgeteilt von [B-369](B-369-lesefehler-in-ternaer-form.md) nach dessen Entscheidung 4 („größer als L heißt teilen in Vater-Web und
Arcade“). Der Vater-Web-Teil lief im Nachtlauf Spur b vom 2026-12-12; dieser Teil blieb liegen.

Die Arcade zeigt gescheiterte Lesevorgänge als nackte `error-box`/`banner err` ohne erneuten Versuch. `ListenAusfall` ist fest
deutsch, die Arcade spricht über `t()` – sie braucht eine übersetzte Fassung (B-369, Entscheidung 3), gern auf der Senke
`LadenOderAusfall` aus B-369. `SohnPractice`/`SohnTest` bleiben draußen (B-369, Entscheidung 3: sie haben schon einen Ausweg).

Stellen (nachgemessen 2026-11-14, im Bau neu zählen): `SohnKonto.tsx:30`, `SohnShop.tsx:190`, `SohnHome.tsx:39/73`,
`SohnProgress.tsx:17/49`, `SohnInterests.tsx:145`, `SohnSkins.tsx:64`, `SohnBonus.tsx:70`. Der Wächter `src/lesefehler.test.ts`
führt sie seit B-369 in einer Ausnahmeliste, die mit dieser Story leer werden soll.

**Freigabe:** Die Entscheidungen 1–4 von B-369 tragen diese Story inhaltlich. Die Freigabe des autonomen Modus vom 2026-11-05
steht aber in B-369 und gilt nach `docs/nachtlauf.md` Freigabe 9 nicht für eine Nachbarin – der Vater muss sie für B-1740
ausdrücklich erteilen, bevor ein Lauf sie baut.

## Verlauf

- **2026-12-12** — abgeteilt von B-369 im Nachtlauf Spur b ([Protokoll](../pm-sitzung-2026-12-12-b.md)).
- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (B-1740 ausdrücklich freigegeben).
  Nachgemessen: die Ausnahmeliste hatte noch sechs Stellen, nicht acht. Gebaut: `SohnLadenOderAusfall` (übersetzt, `loadError.*`), fünf Stellen umgestellt;
  `MyObjectives` bleibt bewusst still (optionale Karte). Die Liste wird nicht leer, sondern heißt jetzt `ARCADE_ABSICHTLICH_STILL`. `SohnShop`, `SohnHome`, `SohnInterests`, `SohnSkins`
  standen nie in der Liste und sind unverändert. `frontend-reviewer`: keine Funde, drei 🟢.
- **2026-12-16** (Nachtlauf 1b, Spur b) — Freigabe des Nutzers (Autonomer Modus) 2026-12-16, Entscheidung nach Empfehlung des Agenten. Am Code nachgeprüft; Rollengang: `b1740-arcade-lesefehler.spec.ts` gegen Wegwerf-Instanz (Ports 5420/5421) grün. **abgenommen.**
