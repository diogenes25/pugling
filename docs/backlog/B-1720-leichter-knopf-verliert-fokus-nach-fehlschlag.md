---
tags: [typ/story, status/abgenommen, bereich/training, rolle/student]
aliases: [Leichter-Knopf Fokus nach Fehlschlag]
status: abgenommen
prio: P3
art: Defekt
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-11-c.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1600]
wartet_auf: ""
---

# B-1720 · „Mach's mir leichter“ und „Nächster Schritt“ verlieren nach einem Fehlschlag den Fokus

Fund der Nachschau im Nachtlauf Spur c vom 2026-12-11 (🟢, am Code bestätigt): `frontend/src/sohn/SohnPractice.tsx:729-736`
– beide Knöpfe tragen `disabled={action.busy}`. Scheitert `api.easier`/`api.step` (`:395`, etwa `cannot_ease` oder ein
Netzfehler), steht der Fehler nur im Toast (`:403-404`), der Knopf bleibt, der Fokus ist während der Sperre auf `<body>`
gefallen und kommt nicht zurück. B-1600 hat dasselbe nur für den Tipp-Knopf gelöst (`fokusNachFehlschlag`, `:432-440`); sein
Grep deckte nur „Tipp“ ab.

Vorbild für die Reparatur: `fokusNachFehlschlag` je Knopf (oder ein gemeinsamer Ziel-Ref), Fokus nur, wenn er wirklich auf
`<body>` liegt.

## Ist-Stand am Code (geprüft 2026-12-12, Spur b, Stand `b38015cb`)

Trifft zu. `easier` (`SohnPractice.tsx:388-410`) setzt im `catch` nur den Toast; die Knöpfe „Mach's mir leichter“ (`:729`) und
„Zeig mir einen Schritt“ (`:735`) tragen `disabled={action.busy}` und bleiben nach dem Fehlschlag stehen. Die Fokus-Rückgabe von
B-1600 (`:432-440`) kennt nur `tippKnopf`. Grep nach jedem Knopf der Runde, der während `action.busy` gesperrt ist und nach einem
Fehlschlag stehen bleibt (`disabled={action.busy`, `gesperrt={action.busy`):

- „Mach's mir leichter“ der **Lernkarte** (`Lernkarte.tsx:224/247`, `onLeichter` → derselbe `easier`) – dieselbe Lücke.
- „🔄 anderes Bild“ (`CardImage`, `:807-827`, `reshuffleImage` `:597`) – Fehlschlag nur im Toast, Knopf bleibt: dieselbe Lücke.
- „Aufgeben“ (`:743`), „Weiter“ der Kennenlernkarte (`:755`) und die Selbsteinschätzung laufen über `judge`: ein Fehlschlag setzt
  `failed`, die Fläche wird durch „Noch einmal senden“ ersetzt, das den Fokus selbst nimmt (`resendRef`, B-532) – nicht betroffen.

## Entscheidungen

1. **Ein Ziel statt eines Schalters.** `fokusNachFehlschlag` merkt sich das Element, das nach einem Fehlschlag den Fokus
   zurückbekommt (statt `true` für „den Tipp-Knopf“); jeder Fehlschlagszweig trägt seinen Knopf ein. Begründung: die Lücke
   entstand, weil die Regel an einem Knopf hing (B-1600 griff nur „Tipp“); ein Ziel-Ref deckt jeden Knopf mit einer Zeile.
   Kosten: `easier`/`reshuffleImage` bekommen den auslösenden Knopf als Parameter (`e.currentTarget`).
2. **Alle vier Knöpfe derselben Klasse**, nicht nur die zwei der Story: „Mach's mir leichter“ (getippte Karte und Lernkarte),
   „Zeig mir einen Schritt“, „🔄 anderes Bild“. Begründung: derselbe Defekt, dieselbe Senke; eine zweite Story wäre die
   Wiederholung von B-1600. Kosten: `Lernkarte.onLeichter` und `CardImage.onReshuffle` reichen den Knopf durch (Signatur
   erweitert, Aufrufer ohne Parameter bleiben gültig).
3. **Bedingung bleibt die von B-1600:** zurück nur, wenn der Fokus wirklich auf `<body>` liegt, und nur auf einen Knopf, der
   noch im Dokument steht (`isConnected`). Begründung: wer inzwischen ins Feld getippt hat, bleibt dort. Kosten: keine.

## Akzeptanzkriterien

1. Scheitert „Mach's mir leichter“ auf einer getippten Karte, liegt der Fokus danach wieder auf dem Knopf. *Rot, wenn:* er auf
   `<body>` bleibt.
2. Dasselbe für „Zeig mir einen Schritt“. *Rot, wenn:* er auf `<body>` bleibt – oder auf dem falschen Knopf landet.
3. Dasselbe für „Mach's mir leichter“ der Lernkarte. *Rot, wenn:* er auf `<body>` bleibt.
4. Dasselbe für „🔄 anderes Bild“. *Rot, wenn:* er auf `<body>` bleibt.
5. Gegenfall: steht der Fokus nach dem Fehlschlag woanders, bleibt er dort. *Rot, wenn:* die Rückgabe ihn wegzieht.
6. Der Tipp-Knopf (B-1600) verhält sich unverändert – die zwei Bestandstests bleiben grün.

## Schätzung

- **Größe XS**, `wo: frontend`, keine Migration, kein Vertragsbruch.
- **Testweg:** Vitest `SohnPractice.test.tsx` (je Knopf ein Fall, Muster B-1600 AK 3), Mutante je AK.
- **Angriffsplan:** `fokusNachFehlschlag` auf `useRef<HTMLElement | null>`; `holeTipp` trägt `tippKnopf.current` ein;
  `easier(card, schritt, knopf)` und `reshuffleImage(knopf)` tragen ihren Knopf im `catch` ein; `Lernkarte`/`CardImage`
  reichen `e.currentTarget` durch.

## Verlauf

- **2026-12-11** — angelegt aus der Nachschau von B-1600 im Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-11-c.md)).
- **2026-12-12** — Nachtlauf Spur b ([Protokoll](../pm-sitzung-2026-12-12-b.md)): am Code bestätigt, allein gegrillt
  (Defekt, Freigabe 1) und geschätzt XS; Umfang um Lernkarte und „anderes Bild“ erweitert (Entscheidung 2).
- **2026-12-12** — gebaut (Spur b, Sprint 1). Rote Probe vor dem Fix: die vier neuen Fälle AK 1–4 rot (4 von 4 erwartet,
  4 gemessen), Gegenfall AK 5 grün (erwartet grün: er sichert die Bedingung, nicht den Fix). Nach dem Fix 103/103 in
  `SohnPractice.test.tsx` + `Lernkarte.test.tsx`.
  - AK 1 → `SohnPractice.test.tsx` „gibt „Mach's mir leichter“ den Fokus zurück“, Mutanten L1 (`easier`-`catch` trägt nichts
    ein) und L2 (Knopf nicht durchgereicht) rot.
  - AK 2 → „gibt „Zeig mir einen Schritt“ den Fokus zurück“ (vergleicht das genaue Element, also auch den Nachbarknopf), L1, L3 rot.
  - AK 3 → „… der Lernkarte den Fokus zurück“ (L4, L5 rot) und `Lernkarte.test.tsx` „reicht den gedrückten Knopf an
    onLeichter, in beiden Formen“ (L5 und L9 = der Zweig der schon leichteren Form, rot).
  - AK 4 → „gibt „anderes Bild“ den Fokus zurück“, L6 rot.
  - AK 5 → „lässt den Fokus stehen, wenn er während des Leichterschaltens woanders hin ging“, L7 (Bedingung `<body>` weg) rot.
  - AK 6 → B-1600 „gibt dem Knopf nach einem Fehlschlag den Fokus zurück“, L8 (Tipp trägt sich nicht ein) rot; die zwei
    B-1600-Fälle unverändert grün.
  - Probe nach der letzten Änderung (`mutant-probe.py`, Build `tsc -b`, Stand `b38015cb` + Arbeitsbaum, 10:23): L1–L9 rot am
    benannten Test, Grundlinie danach grün. Ein erster Lauf um 09:56 maß L1–L7 `ungemessen (kompiliert nicht)` – die
    Mutanten ließen Bindungen unbenutzt (`noUnused…`); umformuliert (`knopf && null`), kein Beleg aus jenem Lauf übernommen.
- **2026-12-12** — `frontend-reviewer`: sauber, keine 🔴/🟡. Drei 🟢, alle behoben (ohne Zählung): Test für den Zweig der
  leichteren Form (`Lernkarte.tsx:227`, jetzt L9); Ziel beim Start jeder Aktion austragen (Härtung gegen einen Render, in dem
  Sperre und Freigabe zusammenfielen – ohne eigenen Test, in der App nicht erreichbar); Hilfsfeld per `onTestFinished`
  abräumen (auch im B-1600-Fall). `web-design-guidelines` nicht gefahren: nichts Sichtbares geändert, nur der Fokus.
- **2026-12-12** — **abgenommen** (Spur b, Sprint 1, Commit `f71344f6`). Rollengang Sohn maschinell im echten Chromium: neue Spec `e2e/fokus-nach-fehlschlag.spec.ts` (Fehlschlag per `page.route`) –
  „leichter“ und „Tipp“ scheitern, der Fokus steht danach auf dem Knopf, Enter löst ihn erneut aus: passed. Daneben
  `tipp-kostet`, `lernkarte-leichter`, `rechenweg` passed (Server und Vite auf 5202/5302, gestartet vom Lauf, nach der
  letzten Änderung). Der erste Versuch scheiterte am Start des Servers (120 s Migrationen unter Last), der zweite lief durch.
