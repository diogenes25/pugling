---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/student]
aliases: [Runden-Fehlerzustand von Hand]
status: abgenommen
prio: P3
art: Aufräumen
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-merge.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
nachgeschaut: ""
---

# B-1774 · Probeklausur und Mischrunde bauen ihren Fehlerkasten von Hand und bieten nach einem gescheiterten Start keinen neuen Versuch

`SohnProbe.tsx` (~Z. 576–624) kopiert `SohnMischrunde.tsx` (~Z. 100–230): beide Mutationen laufen über `useAction` (Doppel-POST gesperrt), aber jeder `catch` setzt zusätzlich `setError(…)`, `action.message` bleibt ungerendert, kein `StatusBanner`. Verhalten stimmt (`role="alert"`, Fokus auf den Kasten). Dazu: Scheitert der Start (POST), gibt es nur „Zur Startseite“ – ein „Erneut versuchen“, das `started.current` zurücksetzt, spart den Umweg über die Karte. Für beide Bildschirme zusammen lösen, etwa als gemeinsamer Runden-Helfer.

## User Story

Als Entwickler möchte ich, dass Probeklausur und Mischrunde ihren Fehlerzustand aus einer Quelle und mit einem
gemeinsamen Baustein zeigen, damit eine Änderung am Fehlerkasten (Fokus, Live-Region, Zurück) nicht zweimal von Hand
nachgezogen werden muss und keine Mutation ihren Fehler doppelt hält.

## Ist-Stand am Code

- `frontend/src/sohn/SohnProbe.tsx:35–39`: eigener `error`-State, eigener Kasten-Ref, eigener Fokus-Effekt;
  `:54`, `:65`, `:92`: drei `setError`, zwei davon in `catch`-Blöcken **innerhalb** von `action.run`/`runFor`, die den
  Fehler ohnehin in `action.message` halten (`frontend/src/lib/useAction.ts`); `:115–117`: Kasten von Hand.
- `frontend/src/sohn/SohnMischrunde.tsx:102–107`, `:124`, `:136`, `:182–184`: dieselbe Kopie.
- Der Start beider Seiten läuft **nicht** über `useAction` (`SohnProbe.tsx:47–55`, `SohnMischrunde.tsx:121–124`);
  er hält seinen Fehler nur im `error`-State.
- Verhalten, das bleiben muss (Tests): `SohnProbe.test.tsx` und `SohnMischrunde.test.tsx` prüfen Fehlerkasten mit
  `role="alert"`, Fokus und den Satz für `no_checkable_content`.

## Die echte Lücke

Zwei Teile mit verschiedener `art`: das Zusammenführen ist Aufräumen (kein Verhalten ändert sich); der Knopf „Erneut
versuchen“ ist eine **neue Fähigkeit** – ein `Wunsch`. Im Nachtlauf nicht autonom grillbar (Freigabe 1), darum
abgespalten nach [B-1790](B-1790-runde-erneut-starten-nach-gescheitertem-start.md).

## Offene Punkte

1. ~~Wie sieht der gemeinsame Baustein aus?~~ → Entscheidung 1.
2. ~~Retry-Knopf hier mitbauen?~~ → Entscheidung 2.

## Entscheidungen

1. **Ein Baustein `RundenFehler` (Fehlerkasten mit `role="alert"`, Fokus beim Erscheinen, Zurück-Knopf) in
   `frontend/src/sohn/`; der Fehler beider Seiten kommt aus einer Quelle:** Start, Antwort und Abgabe laufen über
   dieselbe `useAction`-Instanz, angezeigt wird `action.message` (wenn nicht `ok`). Den Sonder-Satz für
   `no_checkable_content` trägt der Formatierer, den die Probe an `useAction` gibt. Kosten: der Start sperrt nun über die
   Aktion – das ist ohnehin der Zustand, in dem noch keine Karte zu bedienen ist.
2. **„Erneut versuchen“ wird nicht hier gebaut** (Wunsch, B-1790). Diese Story ändert kein Verhalten.

## Akzeptanzkriterien

1. Beide Seiten zeigen ihren Fehler über `RundenFehler`; kein eigener `error`-State, kein `setError` mehr.
2. Alle Bestandstests in `SohnProbe.test.tsx`, `SohnMischrunde.test.tsx` und die E2E der Probe bleiben grün
   (Aufräumen: alles so grün wie vorher).
3. Ein gescheiterter Start, eine abgewiesene Antwort und eine abgewiesene Abgabe zeigen weiterhin den Kasten mit Fokus –
   je ein Testfall, falls einer fehlt.

## Schätzung

**Größe: S** — zwei Seiten, ein neuer Baustein. Risiken: der Start über `useAction` könnte den StrictMode-Doppellauf
anders sperren (das Ref-Gate `started` bleibt davor); `action.message` wird beim nächsten `run` geräumt – nach einem
Fehler gibt es keinen nächsten (die Karte ist durch den Kasten ersetzt). Testweg: Vitest beider Seiten; E2E der Probe
als Rollengang.

## Verlauf

- **2026-12-12** — angelegt im Review des Merges der Nachtläufe a–d ([Protokoll](../pm-sitzung-2026-12-12-merge.md)), nur am Code gelesen.
- **2026-12-12** — Nachtlauf b ([Protokoll](../pm-sitzung-2026-12-13-b.md)): ausformuliert gegen den Code; der
  Retry-Knopf ist ein Wunsch und geht nach B-1790 (dort angehalten). Der Aufräum-Teil autonom gegrillt (Freigabe 1),
  Entscheidungen 1–2; geschätzt S.
- **2026-12-12** — Sprint 221 (Nachtlauf b, [Protokoll](../pm-sitzung-2026-12-13-b.md)): erst fünf Fehlerpfad-Fälle
  geschrieben, vor dem Umbau 28/28 grün; dann Baustein `frontend/src/sohn/RundenFehler.tsx`, je Seite eine `useAction`
  für Start, Antwort, Abgabe.
  - AK 1, kein `error`-State/`setError` → `grep -n "setError\|errorBox"` in beiden Seiten leer; M6 (Fehler nicht aus
    `action.message`) → rot
  - AK 2, Bestand grün → Vitest der Seiten 36/36, E2E `probeklausur.spec.ts` + `mischrunde.spec.ts` 2/2 ok; M7
    (Satz `no_checkable_content` im Formatierer) und M8 (`clearAnswers` bei stale) → rot
  - AK 3, Kasten mit Fokus: Start Probe `SohnProbe.test.tsx:107`, Antwort `:119`, Abgabe `:133`; Mischrunde Start
    `SohnMischrunde.test.tsx:270`, Abgabe `:279`; M5 (kein Fokus) → rot
  - Review: StrictMode-Fälle ergänzt (`SohnProbe.test.tsx:99`, `SohnMischrunde.test.tsx:260`) – als Absichtserklärung,
    weil die `useAction`-Sperre den zweiten Start schon allein verwirft (M9/M10 grün gemessen). **Abgenommen.**
