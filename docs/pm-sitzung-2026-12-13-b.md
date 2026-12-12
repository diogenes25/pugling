# PM-Sitzung: Nachtlauf b – Probeklausur, Mischrunde, Feier

**Datum:** 2026-12-12 (Lauf „2026-12-13-b“, abends gestartet)  ·  **Moderation:** PM
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Die Review-Reste des Merges vom 2026-12-12 ([Protokoll](pm-sitzung-2026-12-12-merge.md)) rund um
Probeklausur, Mischrunde und Feier abarbeiten – unbeaufsichtigt nach `pm-loop`, Freigaben 1–13 aus
[nachtlauf.md](nachtlauf.md).

**Branch:** `claude/nachtlauf-2026-12-13-b-56d58b` im eigenen Worktree. Basis: der Worktree stand auf `1c6f01fe`
(origin), nicht auf main `515597ff`; per `git merge --ff-only 515597ff` vorgespult (Vorfahre, sauber).

**Revier:** `ProbeService` + Tests, `KlassenarbeitKarte`, `SohnProbe`, `SohnMischrunde`, `Celebration` + Tests;
Leiter nur als Testziel (B-1770). Nicht: Schreibsperren (Spur a), Vater-Seiten (Spur c), `game/` (Spur d).

## Refinement

Alle fünf Stories gegen den Code belegt (Ist-Stand mit `Datei:Zeile` in der jeweiligen Story):

| Story | art | Ergebnis |
| --- | --- | --- |
| [B-1771](backlog/B-1771-probe-meldet-falschen-code-wenn-uebung-geloescht.md) | Defekt | Lücke **breiter** als notiert: Alltagsfall ist die Karte, die **vor** dem Laden verschwindet (30 s auf dem Schirm) – dann `probe_out_of_order` „schon beantwortet“. Gegrillt, S |
| [B-1770](backlog/B-1770-probe-bucht-nichts-prueft-die-leiter-nicht.md) | Aufräumen | Vorbedingung per Turm-Lauf Welle 27 (ungebuchte Stufen), Kontrollauswertung im Test. Gegrillt, XS |
| [B-1754](backlog/B-1754-probe-knopf-nur-bei-pruefbarem-stoff.md) | Defekt | Feld `hasCheckableCards` an der Kind-Bereitschaft, dieselbe Kandidatensuche mit Abbruch. Gegrillt, S |
| [B-1774](backlog/B-1774-runden-bildschirm-fehlerzustand-von-hand.md) | Aufräumen | **geteilt**: Zusammenführen bleibt (S); „Erneut versuchen“ ist ein Wunsch → [B-1790](backlog/B-1790-runde-erneut-starten-nach-gescheitertem-start.md), angehalten |
| [B-1773](backlog/B-1773-kleine-feier-schneidet-meilenstein-ab.md) | Defekt | zweiter Fall (Reihenfolge) gefunden. Gegrillt, XS |

**Angehalten (Freigabe 1):** B-1790 (Wunsch). Gebrauchte Entscheidung des Vaters: Soll nach einem gescheiterten Start
von Probe/Mischrunde ein „Erneut versuchen“ erscheinen – bei jedem Fehler oder nur bei Netz-/Serverfehlern?

## Sprint 220 — Ziel & Umfang

**Sprint-Ziel (Sohn):** An der Klassenarbeits-Karte führt der Probe-Knopf nie ins Leere, und in der Probe liest das Kind
keinen Satz über einen Zustand, den die Runde nicht hat – auch wenn der Vater gerade eine Übung aus dem Bündel nimmt.

**Umfang:** B-1771, B-1770, B-1754.

**Entwickler-Brief:**

- *Quelle der Wahrheit:* `ProbeService` – die Kandidatensuche (`CandidatesAsync`) ist die einzige Regel, was eine Probe
  fragen kann; die Bereitschaft fragt dieselbe Methode mit Abbruch an der ersten Karte (B-1754). Die Konfliktzweige
  in `AnswerAsync`/`SubmitAsync` antworten nach dem neu geladenen Stand (B-1771).
- *Senke / Nachbarn (Brief-Regel 2026-12-03):* Feld `HasCheckableCards` – **Schreiber:** nur der Kind-Endpunkt
  `ChildClassTestsController.Readiness`; der geteilte `ClassTestReadinessService.ComputeAsync` liefert `false`, sein
  zweiter Leser `ChildrenGlanceService` liest das Feld nicht. **Andere Zurückhalter am selben Ausgang:**
  `KlassenarbeitKarte` zeigt den Knopf nicht in der Ansicht-als-Kind (`!ansicht`) und nicht ohne Bündel – beide bleiben.
  **Faule Vorbedingung:** keine (die Kandidatensuche ist ein reiner Lesezugriff).
  Konfliktzweige – **andere Schreiber der Kartenzeilen:** Cascade beim Löschen von Übung und Klassenarbeit,
  `DiscardIfStaleAsync`, `StateAsync` (überspringt Karten ohne Wort). Je Reihenfolge ein Test: Löschen vor dem Laden,
  Löschen zwischen Laden und Speichern (`DeleteInWriteWindow`).
- *Guards:* kein neuer Fehlercode, keine neue Route, kein neuer Routen-Parametertyp → keine Pflichtzeile vorhergesagt.
  Additives Response-Feld → Vertrag (`frontend`-Typen) im Worktree neu erzeugen. **Vorhergesagte Bestandstests
  (Freigabe 13):** `KlassenarbeitKarte.test.tsx` – die Fälle, die den Knopf an `exerciseCount` hängen, kippen mit der
  gewollten Änderung (Zeilen beim Bau benannt).
- *Migration:* keine.
- *Reihenfolge:* B-1770 (nur Test) → B-1771 → B-1754 Backend → Vertrag → B-1754 Frontend.
- *Testweg:* `ProbeKlausurTests` (Integration), Messtest Bereitschaft (`CommandCountingWebAppFactory`), Vitest
  `KlassenarbeitKarte.test.tsx`; Rollengang: Probe-E2E + Live-Probe gegen den Kopie-Server `:5202`.

**Fünfer-Zähler Sprint 220:** 0

## Verlauf Sprint 220
