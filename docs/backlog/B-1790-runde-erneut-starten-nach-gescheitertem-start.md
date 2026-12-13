---
tags: [typ/story, status/gegrillt, bereich/frontend, rolle/student]
aliases: [Runde erneut starten]
status: gegrillt
prio: P3
art: Wunsch
groesse: ""
wo: frontend
migration: ""
vertragsbruch: ""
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

## Verlauf

- **2026-12-12** — angelegt im Nachtlauf b ([Protokoll](../pm-sitzung-2026-12-13-b.md)) aus B-1774; angehalten (Wunsch,
  Freigabe 1).
- **2026-12-13** — Vater hat die Fragen delegiert („nach deinen eigenen Empfehlungen“, Nachfrage zum Abschluss von Nachtlauf b, [Protokoll](../pm-sitzung-2026-12-13-b.md)); Entscheidungen oben, `wartet_auf` geräumt → gegrillt.
