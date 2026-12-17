---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/student]
aliases: [Runde erneut starten]
status: abgenommen
prio: P3
art: Wunsch
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/backlog/B-1774-runden-bildschirm-fehlerzustand-von-hand.md
unverifiziert: true
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1790 · Nach einem gescheiterten Start von Probe oder Mischrunde „Erneut versuchen“ anbieten

Scheitert der Start einer Probeklausur (`SohnProbe.tsx`) oder Mischrunde (`SohnMischrunde.tsx`) – Netz weg, Server kurz
nicht erreichbar –, zeigt die Seite nur den Fehlerkasten und „Zur Startseite“. Ein „Erneut versuchen“ an Ort und Stelle
spart dem Kind den Umweg über Karte bzw. Bonus-Training. Abgespalten aus B-1774 (Nachtlauf b, 2026-12-12), weil es eine
neue Fähigkeit ist und keine Aufräumarbeit.

**Gebrauchte Entscheidung (Vater):** Soll der Knopf erscheinen, und wenn ja bei jedem Start-Fehler oder nur bei
Netz-/Serverfehlern (nicht bei `no_checkable_content`, `class_test_not_upcoming`, gesperrtem Bonus-Training, wo ein
neuer Versuch dasselbe sagt)?

## Entscheidungen (2026-12-13, nach Empfehlung, Vater delegiert)

1. **Ja, der Knopf kommt – aber nur, wo ein neuer Versuch etwas ändern kann:** wenn der Start ohne Server-Antwort
   scheitert (Netz weg, kein `ApiError`) oder der Server mit 5xx, 408 oder 429 antwortet. Bei einer fachlichen Absage
   (`no_checkable_content`, `class_test_not_upcoming`, gesperrtes Bonus-Training, `probe_stale` …) bleibt es beim Kasten
   mit „Zurück“. Begründung: ein Knopf, der garantiert wieder dasselbe sagt, ist für ein Kind eine Schleife ohne
   Ausgang.
2. **Nur am Start, nicht an Antwort oder Abgabe.** Eine abgewiesene Antwort oder Abgabe ist fast immer fachlich (Runde
   von gestern, schon beantwortet); ein Netzfehler dort lässt sich über „Zurück“ und erneutes Öffnen heilen, weil der
   Start die offene Runde fortsetzt.
3. **Der Knopf sitzt in `RundenFehler`** (B-1774) als optionale Aktion neben „Zurück“, damit beide Seiten ihn gleich
   zeigen; er setzt das Start-Gate zurück und startet über dieselbe `useAction`-Instanz (Doppelklick gesperrt).

## Akzeptanzkriterien

1. Probe und Mischrunde: Start scheitert ohne Antwort bzw. mit 5xx → Kasten mit „Erneut versuchen“; ein Klick startet
   neu, gelingt es, steht die Karte.
2. Start scheitert mit einer fachlichen Absage (je ein Code je Seite) → kein „Erneut versuchen“.
3. Doppelklick auf „Erneut versuchen“ schickt einen Start-POST.

## Schätzung

**Größe: S** — nur Frontend, keine API-Änderung.

### Risiken

- *Was ist „vorübergehend“?* `http` wirft bei Server-Antworten `ApiError(status, …)` (`frontend/src/lib/api.ts:162`,
  `:449`), bei fehlendem Netz den nackten `fetch`-Fehler (kein `ApiError`). Die Regel gehört in **eine** Funktion
  (`istVoruebergehend(e)`), sonst entscheiden beide Seiten verschieden.
- *Der Start hängt heute an `useAction.message`* (B-1774): die Seite braucht zusätzlich den **Fehler selbst**, nicht nur
  seinen Text – der Formatierer kann ihn nebenbei merken (Ref) oder der Start fängt ihn vor `runFor`. Nicht über den
  Text entscheiden.
- *Start-Gate:* der Klick setzt nichts am Ref `started` zurück, sondern ruft dieselbe Start-Funktion direkt; die
  `useAction`-Sperre hält den Doppelklick (in Sprint 221 gemessen: sie allein verwirft den zweiten Lauf).
- *Mischrunde mit mitgegebener Runde:* scheitert nie am Start (kein POST) – der Knopf erscheint dort gar nicht erst.

### Angriffsplan

1. `istVoruebergehend(e)` in `frontend/src/sohn/` (oder `lib/`), Unit-Test je Klasse: kein `ApiError`, 500, 503, 408,
   429 → ja; 400/404/409 mit Code → nein.
2. `RundenFehler` bekommt eine optionale Aktion `nochmal?: () => void`; ohne sie unverändert.
3. `SohnProbe`, `SohnMischrunde`: den Start in eine Funktion ziehen, den letzten Start-Fehler merken, `nochmal` nur bei
   `istVoruebergehend` und nur für den Start übergeben.

**Testweg:** Vitest – `RundenFehler` (Knopf nur mit Aktion), beide Seiten: Start scheitert mit `TypeError` bzw. 503 →
Knopf, Klick → Karte (AK 1); fachlicher Code → kein Knopf (AK 2); Doppelklick in einem `act` → ein POST (AK 3, unter
`StrictMode`). Keine E2E: ein abgewiesener Server-Zustand gehört an die Komponente (frontend/CLAUDE.md).

## Verlauf

- **2026-12-12** — angelegt im Nachtlauf b ([Protokoll](../pm-sitzung-2026-12-13-b.md)) aus B-1774; angehalten (Wunsch,
  Freigabe 1).
- **2026-12-13** — Vater hat die Fragen delegiert („nach deinen eigenen Empfehlungen“, Nachfrage zum Abschluss von Nachtlauf b, [Protokoll](../pm-sitzung-2026-12-13-b.md)); Entscheidungen oben, `wartet_auf` geräumt → gegrillt.
- **2026-12-13** — geschätzt (Nachfrage nach Nachtlauf b, „Ja, schätzen“), gegen den Code gelesen.
- **2026-12-13** — gebaut in Sprint 222: `istVoruebergehend` (kein `ApiError`, 5xx, 408, 429) und optionaler `nochmal` in `RundenFehler`; Probe und Mischrunde zeigen den Knopf nur nach vorübergehend gescheitertem Start und solange keine Runde da ist.
- Entscheidung 1, Grenze → `frontend/src/sohn/RundenFehler.test.ts:7,15`, F13–F16 rot; Knopf da und neuer Start (StrictMode, Doppelklick ein Start) → `SohnProbe.test.tsx:154`, `SohnMischrunde.test.tsx:294`, F17 rot; zweites Scheitern wieder mit Fokus → `SohnProbe.test.tsx:165`.
- Entscheidung 1, fachliche Absage ohne Knopf → `SohnProbe.test.tsx:176`, `SohnMischrunde.test.tsx:303`, F18/F20 rot.
- Entscheidung 2, an Antwort/Abgabe kein Knopf, auch nach geglücktem neuem Versuch → `SohnProbe.test.tsx:186,198`, `SohnMischrunde.test.tsx:312,324`, F19/F21 rot.
- **2026-12-13** — **abgenommen**: Vitest 2139/2139, E2E Probe/Mischrunde grün; `frontend-reviewer` ohne 🔴 (🟢: Fokus während des Ladens nach „Nochmal“ geht auf `<body>`, nicht behoben). Nicht am Gerät geprüft: Netz wirklich weg auf dem Handy des Sohns.
