---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit, rolle/student]
aliases: [Probe-409 nach Übungs-Löschen]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-merge.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1750]
nachgeschaut: "2026-12-12"
wartet_auf: ""
---

# B-1771 · Die Probeklausur meldet „schon beantwortet“, wenn eine Übung mitten in der Runde gelöscht wird

`ProbeService` Answer (~Z. 137) und Submit (~Z. 185): Löscht der Vater die Übung einer geladenen Karte zwischen Laden und Speichern (Cascade auf `ProbeCards`), kommt die `DbUpdateConcurrencyException` als `probe_out_of_order` („schon beantwortet“) bzw. `probe_completed` („schon abgegeben“) zurück. Nichts geht kaputt, der nächste Aufruf läuft, aber der Satz stimmt nicht. Vorschlag: bei einem Stempel-Konflikt die Runde neu laden und nach ihrem tatsächlichen Stand antworten.

## User Story

Als Sohn möchte ich in der Probeklausur nur Sätze lesen, die stimmen, damit ich nicht glaube, ich hätte eine Frage
doppelt abgeschickt oder die Probe schon abgegeben, wenn der Vater nur gerade eine Übung aus dem Bündel genommen hat.

## Ist-Stand am Code

- `ProbeCard.ExerciseId` hängt per Cascade an der Übung (`PuglingDbContext.cs:1210`): löscht der Vater eine Übung, gehen
  ihre Karten aus jeder Runde mit.
- **Antwort, Fenster vor dem Laden** (der häufige Fall – die Karte steht 30 s auf dem Schirm): `AnswerAsync` lädt die
  Runde ohne die gelöschte Karte (`ProbeService.cs:128`), `CurrentCard` ist dann eine andere (`:134`), und
  `probe_out_of_order` geht zurück (`:135–137`). Das Frontend übersetzt den Code mit „Diese Frage ist schon beantwortet –
  die Probeklausur fragt eine nach der anderen.“ (`frontend/src/lib/api.ts:222`), und `SohnProbe` ersetzt die Karte
  durch diesen Fehlerkasten (`frontend/src/sohn/SohnProbe.tsx:92`, `:115–117`). Das Kind muss zur Startseite und neu
  starten, obwohl die Runde gesund ist.
- **Antwort, Fenster zwischen Laden und Speichern**: das `UPDATE` der Karte trifft keine Zeile →
  `DbUpdateConcurrencyException` → „This card has already been answered.“ mit demselben Code (`ProbeService.cs:146–150`).
  Wird statt der Übung die ganze Klassenarbeit gelöscht (Cascade auf die Runde), ebenso.
- **Abgabe, Fenster zwischen Laden und Speichern**: `SubmitAsync` setzt `WasCorrect` an jeder gewerteten Karte
  (`:186`); fehlt eine davon inzwischen, wirft das Speichern, und `probe_completed` („schon abgegeben“) geht zurück
  (`:194–197`) – obwohl die Runde offen ist. Beim Fenster **vor** dem Laden fehlt die Karte schon in `run.Cards`, die
  Abgabe läuft richtig (Test `Geloeschte_Uebung_Haelt_Die_Runde_Nicht_An`, `ProbeKlausurTests.cs:391`).
- Das echte Doppel-Tippen (zweite Antwort auf dieselbe Karte, zweite Abgabe) läuft durch dieselben `catch`-Zweige und ist
  dort richtig benannt.

## Die echte Lücke

Breiter als die Notiz: nicht nur das Millisekunden-Fenster zwischen Laden und Speichern, sondern vor allem der Fall
davor – die angezeigte Karte ist verschwunden, bevor das Kind antwortet. Beide Male nennt der Server einen Zustand, den
die Runde nicht hat.

## Offene Punkte

1. ~~Was antwortet der Server, wenn die beantwortete Karte nicht mehr existiert?~~ → Entscheidung 1.
2. ~~Was antwortet die Abgabe nach einem Stempel-Konflikt?~~ → Entscheidung 2.

## Entscheidungen

1. **Eine Antwort auf eine Karte, die es in der Runde nicht mehr gibt, ist kein Fehler: der Server antwortet mit dem
   aktuellen Stand der Runde (200, nächste Karte).** Begründung: die Karte kann ohnehin nicht gewertet werden (ihre Übung
   ist weg), und genau so behandelt `StateAsync` schon eine Karte, deren Wort entfernt wurde (`ProbeService.cs:299–303`):
   überspringen statt anhalten. Kosten: die Antwort des Kindes auf diese Karte verfällt still – sie hätte nichts gezählt.
   Eine Karten-Id, die zu keiner Karte dieser Runde gehört, gilt gleich (sie schreibt nichts).
2. **Nach einem Stempel-Konflikt lädt der Server die Runde neu und antwortet nach ihrem Stand:** Runde weg → 404;
   abgegeben → `probe_completed`; bei der Antwort: Karte schon beantwortet → `probe_out_of_order` („schon
   beantwortet“), Karte weg → Entscheidung 1; bei der Abgabe: noch offen → einmal neu werten (die verschwundenen Karten
   fehlen dann einfach, wie beim Fenster vor dem Laden). Kosten: ein zusätzlicher Lesezugriff nur im Konfliktfall.
3. Ein zweiter Konflikt beim Neu-Werten endet in derselben Prüfung ohne weitere Schleife (höchstens ein erneuter
   Versuch) – ein Dauerkonflikt ist kein Zustand, den dieser Pfad heilen muss.

## Akzeptanzkriterien

1. Der Vater löscht die Übung der angezeigten Karte, **bevor** das Kind antwortet: die Antwort liefert 200 mit der
   nächsten Karte (bzw. ohne Karte, wenn es die letzte war); die Runde lässt sich abgeben.
2. Dasselbe, wenn die Übung **zwischen Laden und Speichern** der Antwort gelöscht wird: 200, kein `probe_out_of_order`.
3. Die Klassenarbeit wird zwischen Laden und Speichern einer Antwort gelöscht: 404, nicht `probe_out_of_order`.
4. Die Übung einer gewerteten Karte wird zwischen Laden und Speichern der **Abgabe** gelöscht: die Abgabe liefert 200 mit
   dem Ergebnis ohne diese Karte, nicht `probe_completed`.
5. Doppel-Tippen bleibt benannt: zweite Antwort auf dieselbe Karte → `probe_out_of_order`; zweite Abgabe →
   `probe_completed` (Bestandstest `Zweite_Abgabe_Wertet_Nicht_Noch_Einmal`).

## Schätzung

**Größe: S** — zwei Konfliktzweige und eine Bedingung in einem Dienst. Risiken: die Neu-Wertung darf nicht doppelt
werten (Stempel `CompletedAt` bleibt der Riegel). Angriffsplan: rote Proben per `DeleteInWriteWindow` (Antwort, Abgabe)
und per direktem Löschen (Fenster davor) → Fix in `AnswerAsync`/`SubmitAsync`. Testweg: Integrationstests in
`ProbeKlausurTests`; Rollengang über die bestehende Probe-E2E plus Live-Probe gegen den Kopie-Server.

## Verlauf

- **2026-12-12** — angelegt im Review des Merges der Nachtläufe a–d ([Protokoll](../pm-sitzung-2026-12-12-merge.md)), nur am Code gelesen.
- **2026-12-12** — Nachtlauf b ([Protokoll](../pm-sitzung-2026-12-13-b.md)): ausformuliert gegen den Code – die Lücke
  ist breiter (Fenster **vor** dem Laden, der eigentliche Alltagsfall); autonom gegrillt (Defekt, Freigabe 1),
  Entscheidungen 1–3; geschätzt S.
- **2026-12-12** — rote Probe: 4 neue Fälle erwartet rot, gemessen 4 rot / 21 grün (AK 1–4 je mit dem falschen 409). Fix in `ProbeService.AnswerAsync`/`SubmitAsync`.
- **2026-12-12** — AK 1 Karte weg vor dem Laden → `ProbeKlausurTests.Antwort_Auf_Karte_Ohne_Uebung_Liefert_Den_Stand_Der_Runde`, Mutante M1 → rot; AK 2 Fenster Laden/Speichern → `Antwort_Neben_Uebung_Loeschen_Liefert_Den_Stand_Der_Runde`, M2 → rot; AK 3 Klassenarbeit gelöscht → `Antwort_Neben_Klassenarbeit_Loeschen_Liefert_404`, M2 → rot; AK 4 Abgabe → `Abgabe_Neben_Uebung_Loeschen_Wertet_Den_Rest`, M4 → rot; AK 5 Doppel-Tippen → `Zweite_Antwort_Auf_Dieselbe_Karte_Bleibt_Out_Of_Order`, M3 → rot (zweite Abgabe: Bestandstest `Zweite_Abgabe_Wertet_Nicht_Noch_Einmal`). Review: Swagger-Text nachgezogen, zweiter Konflikt im Neu-Lauf wieder 409 statt 500.
- **2026-12-12** — Sprint 220 verifiziert: `dotnet test Pugling.sln -c Release` **3587/3587, exit=0** (dritter Lauf; die ersten beiden scheiterten an Last – Testprozess-Absturz bzw. Zeitlimit, siehe Protokoll); Vitest 2061/2067 im Volllauf, die 6 roten (4 fremde Dateien, 5-s-Grenze) allein 63/63 grün; `tsc -b` grün. Review `pugling-reviewer` + `frontend-reviewer` ohne Blocker ([Protokoll](../pm-sitzung-2026-12-13-b.md)). Rollengang Sohn: E2E `probeklausur.spec.ts` + `klassenarbeit-countdown.spec.ts` **2/2 ok** (Ports 5212/5182) und Live-Probe am Kopie-Server :5202. Commit: siehe Protokoll Sprint 220.
- **2026-12-12** — Rollengang: Fehlerpfade (Löschen mitten in der Runde) sind im Browser nicht stabil zu treffen; belegt durch die Integrationstests mit `DeleteInWriteWindow`. Der normale Weg (Probe schreiben) ist im E2E gefahren. → abgenommen.
