---
tags: [typ/story, status/abgenommen, rolle/supervisor, bereich/training]
aliases: [Zwei Urteile gleichzeitig]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: "docs/pm-sitzung-2026-11-24-k.md (pugling-reviewer, Sprint 151)"
grund: ""
ersetzt_durch: []
nachgeschaut: 2026-11-29
---

# B-971 · Zwei gleichzeitige Urteile über dieselbe Meldung können eine gebuchte Korrektur als „abgewiesen“ zeigen

`ExerciseFeedbackService.CheckChange` prüft „berechtigt ist endgültig“ vor der Transaktion von
`FeedbackCorrectionService.JudgeAsync`, und `ExerciseFeedback` trägt kein Concurrency-Token. Schicken Vater und Mutter
im selben Augenblick „berechtigt“ und „abgewiesen“, kann die Korrektur gebucht sein, während die Meldung „abgewiesen“
zeigt. Unwahrscheinlich (zwei Klicks in derselben Sekunde), aber die Anzeige wäre dann falsch.

Möglicher Weg: den Ausgang nach `BeginTransaction` neu lesen und erst dann prüfen. Gefunden im Review von Sprint 151
(🟢, ohne Zählung), gegen den Code noch nicht reproduziert.

## User Story

Als *Vater* möchte ich, dass eine Meldung genau das Urteil zeigt, das gebucht ist, auch wenn die Mutter im selben Augenblick
anders urteilt, damit eine gebuchte Korrektur nie als „abgewiesen“ dasteht.

## Ist-Stand am Code

- Der Controller liest die Meldung (`backend/Pugling.Api/Controllers/Supervisor/FeedbackController.cs:65`), prüft die Änderung
  gegen diesen Stand (`:69`, `ExerciseFeedbackService.CheckChange`) und ruft `FeedbackCorrectionService.JudgeAsync` (`:74`).
- `JudgeAsync` (`backend/Pugling.Api/Services/Supervisor/FeedbackCorrectionService.cs:24-43`) setzt Status und Urteil am
  geladenen Eintrag. Nur „berechtigt“ öffnet eine Transaktion und bucht. Alles andere speichert ohne Transaktion.
- `ExerciseFeedback` hat kein Concurrency-Token. EF schreibt nur die geänderten Spalten, ohne Bedingung auf den alten Stand.
- Nachgestellt am Code (gelesen): A „berechtigt“ und B „abgewiesen“ lesen beide `Outcome = null`, beide bestehen
  `CheckChange`. A bucht und speichert `Justified`, B speichert danach `Rejected`. Die Korrektur steht, die Meldung zeigt
  „abgewiesen“. Umgekehrt genauso. Zwei gleichzeitige „berechtigt“ bestehen ebenfalls beide.

## Die echte Lücke

Die Prüfung „berechtigt ist endgültig“ läuft gegen einen Stand, den beim Schreiben niemand mehr prüft.

## Entscheidungen

Autonom gegrillt im Nachtlauf R (2026-11-28), `art: Defekt`.

1. **Das Urteil wird bedingt geschrieben:** `JudgeAsync` setzt Status und Urteil per `ExecuteUpdate` nur dort, wo beide noch
   den gelesenen Stand haben, in derselben Transaktion wie die Buchung. Trifft die Bedingung keine Zeile, endet der Aufruf als
   `409 concurrency_conflict` (der Controller fängt `DbUpdateConcurrencyException` schon). Begründung: Es greift genau an der
   einen Stelle, an der geurteilt wird. Verworfen wurde ein Concurrency-Token auf der Spalte: Das prüfte auch das Melden des
   Kindes und das „gesehen“ der Hinweise. Ein gleichzeitiges Urteil ließe dann eine Meldung des Kindes scheitern, die heute
   harmlos ist. Kosten: zwei Schreibbefehle statt einem, der Nicht-berechtigt-Weg läuft jetzt auch in einer Transaktion.
2. **Die Meldung im Konflikt nennt die Meldung, nicht die Münzen.** Der Text des Controllers sprach nur von einer Buchung auf
   die Münzen des Kindes. Neu: Die Meldung oder die Münzen wurden gleichzeitig geändert, bitte neu laden. Kosten: keine.

## Akzeptanzkriterien

1. Ein Urteil, dessen gelesener Stand beim Schreiben nicht mehr gilt, wird nicht gespeichert und bucht nichts. Der Aufruf
   endet mit `concurrency_conflict`. Testfall: der Eintrag wird zwischen Lesen und Urteilen auf „berechtigt“ gesetzt, danach
   kommt „abgewiesen“. *Rot, wenn* das Schreiben ohne Bedingung läuft.
2. Ein „berechtigt“ auf veraltetem Stand bucht keine Korrektur (die Transaktion rollt zurück). *Rot, wenn* die Bedingung
   nach der Buchung oder außerhalb der Transaktion geprüft wird.
3. Ein Urteil ohne Gegenspieler läuft wie bisher (die bestehenden Tests von B-767/B-768 bleiben grün).

## Schätzung

**Größe S**, `wo: backend`, keine Migration, kein Vertragsbruch.

### Risiken

- `FeedbackCorrectionService` trägt seit B-1037 auch die Rücknahme des Tagesaufgaben-Malus (Revier von Lauf Q). Diese Story
  ändert nur den Anfang von `JudgeAsync` (Schreiben des Urteils), nicht die Rücknahme.
- Der Wettlauf ist im In-Process-Test nicht zeitgleich herzustellen. Der Test setzt den veralteten Stand darum direkt: Er
  lädt den Eintrag, ändert die Zeile in der DB und urteilt dann mit dem geladenen Eintrag.

### Angriffsplan

1. `JudgeAsync`: den gelesenen Status und das Urteil merken, nach `SetStatus` per `ExecuteUpdate` mit Bedingung schreiben,
   0 Zeilen → `DbUpdateConcurrencyException`. Beide Wege in einer Transaktion.
2. Text im Controller anpassen.

### Testweg

Dienst-Test in `ExerciseFeedbackTests` (Service aus dem Scope, veralteter Eintrag): AK 1, AK 2; die bestehende Suite für AK 3.
Reviewer `pugling-reviewer`.

## Verlauf

- **2026-11-24** — angelegt (Nachtlauf K, Sprint 151, Review-Hinweis 🟢 ohne Zählung).
- **2026-11-28** — ausformuliert, am Code nachgestellt, autonom gegrillt (`art: Defekt`) und geschätzt im Nachtlauf R: S.
- **2026-11-29** — gebaut im Nachtlauf R, Sprint R2. `FeedbackCorrectionService.JudgeAsync` merkt Status und Urteil, wie sie
  gelesen und von `CheckChange` geprüft wurden, und schreibt beide per `ExecuteUpdate` nur dort, wo die Zeile sie noch hat
  (`ClaimAsync`), in einer Transaktion für beide Wege; 0 Zeilen → `DbUpdateConcurrencyException` → 409 `concurrency_conflict`.
  Die Rücknahme des Tagesaufgaben-Malus (B-1037) ist unverändert.
- AK 1, nur das Urteil unterscheidet sich → `UrteilWettlaufTests.cs` `Abgewiesen_Auf_Veraltetem_Stand_Ueberschreibt_Berechtigt_Nicht`;
  M1 (Bedingung aufs Urteil weg), M4 (`claimed < 0`) → rot. AK 1, nur der Status unterscheidet sich →
  `Berechtigt_Auf_Inzwischen_Wieder_Geoeffneter_Meldung_Bucht_Nichts`; M2 (Bedingung auf den Status weg) → rot.
- AK 2, kein Buchen auf veraltetem Stand → `Berechtigt_Auf_Veraltetem_Stand_Bucht_Nichts`; M5 (`ClaimAsync` weg) → rot. Dass die
  Prüfung in der Transaktion der Buchung liegt, ist im Prozess nicht messbar (Kommentar im Test).
- AK 3, ohne Gegenspieler → `Ohne_Gegenspieler_Landet_Das_Urteil`; M3 (Vergleich mit dem neuen statt dem gelesenen Stand) → rot;
  dazu die Bestandstests von B-767/B-768 (`MeldungBuchtNachTests`, `ExerciseFeedbackTests`) grün.
- Mutanten-Probe mit B-1029 gemeinsam (Tabelle dort), M1–M5 rot. Die erste Messung fand M1 grün (beide Fälle unterschieden
  sich auch im Status) → Fall umgestellt, nachgemessen rot.
- Review (`pugling-reviewer`): keine Funde an B-971 außer zwei 🟢 (Kommentar zum Schreib-Lock präzisiert, Testkommentar „außerhalb
  der Transaktion“ als nicht messbar beschriftet). Bewusst hingenommen: zwei gleichzeitige gleiche Urteile geben dem zweiten 409.
- Rollengang (Vater): E2E `meldung-berechtigt.spec.ts`, `rueckmeldung.spec.ts`, `ein-meldungsplatz.spec.ts` auf :5232/:5182 gegen
  die Wegwerf-DB, 4 passed.
- **2026-11-29** — `abgenommen` (Nachtlauf R).
- **2026-11-29** — Nachschau (Retro Sprint R3): ohne Befund. Geprüft: `JudgeAsync` hat genau einen Aufrufer (`Supervisor/FeedbackController.cs:72`), der `DbUpdateConcurrencyException` fängt; der Eintrag kommt dort getrackt aus demselben Kontext (`:63`), sodass der gelesene Stand in `JudgeAsync` der von `CheckChange` geprüfte ist.
