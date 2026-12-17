---
tags: [typ/story, status/abgenommen, bereich/training, rolle/student]
aliases: []
status: abgenommen
prio: P2
art: Wunsch
groesse: "S"
wo: "frontend"
migration: "nein"
vertragsbruch: "nein"
quelle: "Friedrich-Testdurchlauf 2026-12-08 (Kopie der DB, API-Seite)"
unverifiziert: false
grund: ""
ersetzt_durch: []
nachgeschaut: "2026-12-13"
---

# B-1567 · Sitzung zeigt, wie viele Karten noch kommen, und dass falsche Karten wiederkommen

Pos. 202 hatte 40 Karten. Nach falschen Antworten stieg die Gesamtzahl auf 68, ohne Hinweis.

## User Story

Als Sohn möchte ich wissen, wie viele Karten noch kommen, damit ich mich auf die Länge einstellen kann.

## Ist-Stand am Code

- Falsche Karten kommen am Rundenende wieder: `backend/Pugling.Api/Controllers/Student/PositionPracticeController.cs:1063` (`RepeatsAtEnd: repeats`).
- Der Umfang steht in `SessionResponse.Total` (`backend/Pugling.Contracts/Student/PracticeDtos.cs:23–25`) und wächst mit den Wiederholungen.
- Die Oberfläche (`frontend/src/sohn/SohnPractice.tsx`) wurde auf den Zähler noch nicht geprüft. Ob „noch N“ schon angezeigt wird, ist offen.

## Die echte Lücke

Die API kennt den wachsenden Umfang. Ob die Oberfläche ihn als „noch N Karten“ zeigt und sagt, dass falsche Karten zurückkommen, ist offen. Vermutlich fehlt beides.

## Offene Punkte

1. Zähler-Form: „noch N“ oder „Karte x von y“? Empfehlung: „noch N“, weil y nach Wiederholungen nicht fest ist.
2. Hinweistext beim ersten Wiederholen: einmalig je Sitzung. Empfehlung so.

## Entscheidungen

1. **Zähler „noch N Karten“.** Begründung: y ist nach Wiederholungen nicht fest. Kosten: keine Gesamtzahl „von y“ mehr.
2. **Hinweis einmal je Sitzung.** Begründung: wiederholter Hinweis nervt. Kosten: ein späterer Hinweis in derselben Sitzung entfällt.

## Akzeptanzkriterien (Entwurf)

1. Die Oberfläche zeigt „noch N Karten“, und N sinkt mit jeder Antwort.
2. Eine falsch beantwortete Karte erzeugt einen einmaligen Hinweis, dass sie wiederkommt.
3. Die Zahlen stimmen mit `Total` und `Cursor` der Sitzung überein.

## Schätzung

Größe: S. Wo: frontend (`SohnPractice.tsx`), Quelle `SessionResponse.Total` und `Cursor`. Keine Migration, kein Vertragsbruch.

Angriffsplan: nur Frontend-Anzeige; falls `Total` nicht reicht, ist das eine Backend-Frage und die Story wird neu geschätzt. Testweg: Komponententest für den Zähler (N sinkt je Antwort, Hinweis genau einmal), Probe auf der Kopie.

## Verlauf

- **2026-12-08** — angelegt (Quelle: Friedrich-Testdurchlauf auf einer Kopie der DB, Französisch, siehe Sitzung vom 2026-12-08).
- **2026-12-08** — ausformuliert: Ist-Stand mit Datei:Zeile belegt.
- **2026-12-08** — Entscheidungen 1–2 vom Nutzer bestätigt (Empfehlungen übernommen). Gegrillt, geschätzt.
- **2026-12-08** — gebaut, nur Frontend (`SohnPractice.tsx`): Zähler „noch N Karten“ = Karten der Runde ab der aktuellen, eingeschlossen – dieselbe Zahl wie `Total − Cursor`, weil die Runde eine zurückkommende Karte anhängt wie der Server (`Total` reicht, kein Backend-Umbau). Hinweis einmal je Runde in einer immer vorhandenen Live-Region (`data-testid="wiederholung-hinweis"`), zurückgesetzt beim Start der nächsten Runde. Der Bonus-/Mischrunden-Zähler („Karte x / y“) bleibt bewusst – nicht Teil der Story. E2E-Specs auf die Helfer `lernZaehler`/`nochKarten` umgestellt.
- **2026-12-08** — Abnahme-Belege je Fall:
  - AK 1 (N sinkt je Antwort) → `frontend/src/sohn/SohnPractice.test.tsx:1331` – Mutante Z1.
  - AK 2 (einmaliger Hinweis) → `SohnPractice.test.tsx:1350` – Z2; Rücksetzen bei neuer Runde → `frontend/e2e/lernkarte-leichter.spec.ts:104`.
  - AK 3 (stimmt mit `Total`/`Cursor`) → `SohnPractice.test.tsx:1350` (zurückkommende Karte erhöht N wie `Total`); gegen den Server `TageskappeTests.cs:131` (`total` = Länge der eingefrorenen `Order`).
- **2026-12-08** — Zusatzentscheidung: Hinweistext spricht von „Karten“, nicht „Wörtern“ (die Runde spielt auch Nicht-Vokabel-Karten). Abweichung von `Total − Cursor` nur, wenn das Kind eine nicht angekommene Antwort überspringt (B-532) – im Code vermerkt.
- **2026-12-08** — Mutanten-Probe (Vitest, an `d0908fc0 + Arbeitsbaum geändert`, 12:51; Grundlinie danach grün):

| Mutante | Stelle | erwartet | gemessen | Anmerkung |
|---|---|---|---|---|
| Z1 | frontend/src/sohn/SohnPractice.tsx:599 (Zähler ohne `- idx`) | red | red |  |
| Z2 | SohnPractice.tsx:291 (Hinweis nie gesetzt) | red | red |  |

- **2026-12-08** — Rundgang als Friedrich (Kopie, Position 202): Start „noch 20 Karten“, nach einer „Nochmal“-Karte „noch 19 Karten“ – Sitzung `Total` 20, `Cursor` 1. Hinweis-Region leer, weil eine Selbsteinschätzungs-Karte nicht ans Rundenende kommt (`repeatsAtEnd` false); den Hinweis selbst zeigt die E2E-Spec `lernkarte-leichter.spec.ts` (Lernkarte mit Hilfe). Auf der Kopie nicht gesehen.
- **2026-12-09** — Rollengang an der Kopie (Browser als Friedrich, Vorbereitungs-Position 270 „Unité 6 · Wörter
  Découvertes“): Start „NOCH 10 KARTEN“, nach der Einprägekarte „noch 9“, Abruf „aus dem Kopf“ absichtlich falsch →
  „Falsch geschrieben … Das Wort kommt am Ende der Runde noch einmal“, Hinweis-Region „Karten, die noch nicht sitzen,
  kommen am Ende der Runde noch einmal – darum wird die Runde länger.“, Zähler „noch 10“; nach „Weiter“ „noch 9“ =
  Server-Sitzung 385 `Order` 11, `Cursor` 2 (AK 1–3 an echten Daten; der Hinweis fehlte am 2026-12-08 auf der Kopie).
- **2026-12-09** — `frontend-reviewer`: kein Defekt. Eingearbeitet (`5e6c952d`): leere Live-Region `sr-only` (kostete jede
  Karte eine Spaltenlücke), Testfall „falsche Antwort ohne Wiederholung schweigt“ (Mutante Z3 „Hinweis an jeder falschen
  Antwort“ vorher grün, jetzt rot), JSDoc in `e2e/helpers.ts`. Übrige Hinweise → [B-1570](B-1570-friedrich-sprint-restpunkte-aus-den-reviews.md).
  Mutanten Z1, Z2, Z3 rot. Suite `dotnet test Pugling.sln -c Release` 3446 grün (exit 0, an `5e6c952d`), Vitest 1885 grün (166 Dateien), `tsc -b` sauber, E2E `lernkarte-leichter`, `truhe`, `zwei-faecher` 3 passed. Commits `e6526b9a`, `5e6c952d`. **Abgenommen.** Protokoll [pm-sitzung-2026-12-09-a.md](../pm-sitzung-2026-12-09-a.md).
- **2026-12-13** — nachgeschaut (Nachtlauf f, Retro Sprint 260, `frontend-reviewer` lesend, nur Frontend-Teil von `e6526b9a` + `5e6c952d`): sauber. AK 1 `SohnPractice.tsx:634` `cards.length - idx`, Test 3 → 2 → 1 und Einzahl; AK 2 Hinweis an `outcome.repeatsAtEnd` gebunden, Gegenfall getestet; AK 3 angehängte Karte gleich `Total − Cursor`, Wiedereinstieg über `sess.cursor`; `cardsLeft_one/_other` de/en. Kosmetik: der Balken weicht beim Anhängen zurück (kein AK).
