---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit, rolle/student]
aliases: [Probe-Knopf nur bei prüfbarem Stoff]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: beides
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-c.md
grund: ""
ersetzt_durch: []
nachgeschaut: "2026-12-12"
wartet_auf: ""
---

# B-1754 · Der Probe-Knopf erscheint nur, wenn der Server etwas abfragen kann

Die Klassenarbeits-Karte zeigt „Probeklausur schreiben“, sobald das Bündel Übungen hat (`stand.exerciseCount > 0`,
`frontend/src/sohn/KlassenarbeitKarte.tsx`). Ob darunter eine **prüfbare** Karte ist, entscheidet aber erst der Start
(`ProbeService.CandidatesAsync`: getippte Stufe, keine Mengen-Wertung). Eine Arbeit nur mit Aufsätzen oder
Selbsteinschätzungs-Übungen zeigt den Knopf also, und der Klick endet im Satz „In dieser Klassenarbeit gibt es nichts, was
sich als Probe abfragen lässt.“ – kein Absturz, aber eine Tür ins Leere.

Gefunden im Frontend-Review von B-1751 (2026-12-12, Fund 1). Bewusst aus Sprint 1 der Spur c herausgelassen: das Sprint-Ziel
(das Kind kann an der Karte eine Probe schreiben) gilt ohne ihn, und die saubere Lösung ist API-First – der Server sagt die
Zahl prüfbarer Karten mit (etwa als Feld an `ClassTestReadinessResponse` oder in der `…/probes`-Übersicht), der Knopf hängt
daran. Das kostet je Kartenaufruf die Kandidatensuche über das Bündel; vor dem Bau messen (Muster B-1610).

## User Story

Als Sohn möchte ich an der Klassenarbeits-Karte den Knopf „Probeklausur schreiben“ nur sehen, wenn die Probe mir auch
Fragen stellen kann, damit ich nicht in eine Seite tippe, die mir nur sagt, dass es nichts gibt.

## Ist-Stand am Code

- Knopf-Bedingung: `frontend/src/sohn/KlassenarbeitKarte.tsx:31` – `stand.exerciseCount > 0` aus der Bereitschaft
  (`api.classTestReadiness`, `:26–27`).
- Der Server zählt in `ClassTestReadinessService.ComputeAsync` (`backend/Pugling.Api/Services/Shared/ClassTestReadinessService.cs:26–57`)
  nur Übungen und Wörter, keine prüfbaren Karten. Dieselbe Rechnung liest der Vater-Blick (`ChildrenGlanceService.cs:74`),
  er übernimmt nur `TotalItems`/`SecureItems` in sein eigenes DTO.
- Was eine Probe fragen kann, entscheidet genau eine Stelle: `ProbeService.CandidatesAsync` (`ProbeService.cs:259–278`) –
  Typ bekannt, keine Mengen-Wertung, eine geprüfte Stufe (Vokabel: Freitext), je Wort die getippte Kartenobergrenze. Sie
  löst dafür je Übung die Inhalte auf (`content.ItemsOfAsync`, eine Abfrage je Übung).
- Ohne Kandidat antwortet der Start `no_checkable_content` (`:84–90`), `SohnProbe` übersetzt das in
  `probe.nothingToCheck` (`SohnProbe.tsx:54`).

## Die echte Lücke

Die Karte kennt nur „Bündel nicht leer“, nicht „Probe kann fragen“. Die Regel dafür steht nur im Start.

## Offene Punkte

1. ~~Wo sagt der Server es: Bereitschaft oder Probe-Übersicht?~~ → Entscheidung 1.
2. ~~Zahl oder Ja/Nein?~~ → Entscheidung 2.
3. ~~Was kostet es je Kartenaufruf?~~ → Entscheidung 3.

## Entscheidungen

1. **Als Feld an der Bereitschaft (`ClassTestReadinessResponse.HasCheckableCards`), gefüllt vom Kind-Endpunkt
   `…/class-tests/{id}/readiness`.** Begründung: die Karte lädt die Bereitschaft ohnehin; die Probe-Übersicht wäre eine
   dritte Anfrage je Startseite. Der Vater-Blick braucht das Feld nicht und rechnet es nicht (der geteilte Dienst bleibt
   frei von der Probe-Regel). Kosten: ein additives Feld im Vertrag; der geteilte Dienst liefert es als `false`, und nur
   der Kind-Endpunkt füllt es – im Doc-Kommentar benannt.
2. **Ja/Nein statt Zahl.** Der Knopf braucht nur das; eine Zahl erzwänge die volle Kandidatensuche über alle Übungen.
3. **Die Prüfung ist dieselbe Kandidatensuche, nur mit Abbruch an der ersten Karte** (eine Regel, ein Ort: der Start und
   die Karte können nicht auseinanderlaufen). Für ein Vokabel-Bündel endet sie an der ersten Übung. Gemessen wird die
   Zahl der Datenbank-Befehle der Bereitschaft vor und nach dem Bau; ein Test hält fest, dass sie nicht mit der
   Bündelgröße wächst.
4. Die Seite fängt `no_checkable_content` weiter ab (`SohnProbe.tsx:54`): zwischen Karte und Start kann der Vater das
   Bündel noch ändern.

## Akzeptanzkriterien

1. Bündel nur aus nicht prüfbaren Übungen (im Test: eine mengen-gewertete Liste, wie in `Buendel_Ohne_Wertbare_Karte_Liefert_No_Checkable_Content`) → `hasCheckableCards: false`, die Karte
   zeigt keinen Probe-Knopf, die Wörter-Zeile bleibt.
2. Bündel mit mindestens einer prüfbaren Karte → `true`, der Knopf erscheint; gemischtes Bündel (nicht prüfbare Übung
   zuerst, prüfbare danach) → `true`.
3. Leeres Bündel → `false` (wie bisher kein Knopf).
4. Die Bereitschaft eines Vokabel-Bündels mit zehn Übungen kostet nicht mehr Datenbank-Befehle als mit einer.
5. Der Vater-Blick bleibt unverändert (Bestandstests grün).

## Schätzung

**Größe: S** — ein Feld, eine Methode, eine Bedingung im Frontend. Risiken: der geteilte Dienst liefert das Feld als
`false` – ein künftiger Leser außerhalb des Kind-Endpunkts müsste es selbst füllen (Doc-Kommentar). Angriffsplan:
Backend zuerst (Test rot → `ProbeService.HasCheckableCardAsync` + Feld + Controller), Vertrag neu erzeugen, dann die
Karte. Testweg: Integrationstests in `ProbeKlausurTests` (Bereitschaft je Bündelart) + Messtest mit
`CommandCountingWebAppFactory`; Vitest `KlassenarbeitKarte.test.tsx`; Rollengang über Probe-E2E/Live-Probe.

## Verlauf

- **2026-12-12** — angelegt aus dem Frontend-Review von B-1751 (Nachtlauf Spur c); bis dahin fängt die Probe-Seite den
  Code `no_checkable_content` mit einem eigenen Satz ab.
- **2026-12-12** — Nachtlauf b ([Protokoll](../pm-sitzung-2026-12-13-b.md)): ausformuliert gegen den Code, autonom
  gegrillt (Defekt, Freigabe 1), Entscheidungen 1–4; geschätzt S.
- **2026-12-12** — rote Probe Backend 1 rot (`KeyNotFoundException`), Frontend 1 rot / 13 grün. Messung Bereitschaft: vor dem Bau 7 Befehle, danach 12 Befehle – bei 1 wie bei 10 Übungen (`ProbeBereitschaftMessungTests`).
- **2026-12-12** — AK 1 (nur mengen-gewertete Liste → false) und AK 3 (leer → false) → `ProbeKlausurTests.Bereitschaft_Sagt_Ob_Die_Probe_Etwas_Fragen_Kann`, Mutante M6 → rot; AK 2 (gemischt, Liste zuerst) → derselbe Test, M7 (Abbruch an der ersten Übung statt Karte) → rot; AK 4 → `Probe_Pruefung_Waechst_Nicht_Mit_Dem_Buendel`, M8 → rot; Karte → `KlassenarbeitKarte.test.tsx` „zeigt keinen Probe-Knopf, wenn das Bündel nichts Prüfbares hat“, M9 → rot; Review-Fall „…aus der Bereitschaft einer anderen Arbeit“, Mutante „Abgleich weg“ → 2 rot. AK 5 Vater-Blick: Bestandstests grün.
- **2026-12-12** — Sprint 220 verifiziert: `dotnet test Pugling.sln -c Release` **3587/3587, exit=0** (dritter Lauf; die ersten beiden scheiterten an Last – Testprozess-Absturz bzw. Zeitlimit, siehe Protokoll); Vitest 2061/2067 im Volllauf, die 6 roten (4 fremde Dateien, 5-s-Grenze) allein 63/63 grün; `tsc -b` grün. Review `pugling-reviewer` + `frontend-reviewer` ohne Blocker ([Protokoll](../pm-sitzung-2026-12-13-b.md)). Rollengang Sohn: E2E `probeklausur.spec.ts` + `klassenarbeit-countdown.spec.ts` **2/2 ok** (Ports 5212/5182) und Live-Probe am Kopie-Server :5202. Commit: siehe Protokoll Sprint 220.
- **2026-12-12** — Live-Probe an der Kopie (:5202): alle 7 echten Klassenarbeiten melden `hasCheckableCards: true` (auch Mathe ohne Vokabeln); Gegenprobe Start für Friedrichs Mathe-Arbeit (Id 6) → 200, 20 Fragen. Eine echte Arbeit ohne prüfbaren Stoff gibt es in der DB nicht – der Nein-Fall ist nur im Test belegt. → abgenommen.
