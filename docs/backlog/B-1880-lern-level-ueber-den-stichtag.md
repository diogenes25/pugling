---
tags: [typ/story, status/abgenommen, bereich/motivation, rolle/student, rolle/supervisor]
aliases: [Lern-Level über den Stichtag]
status: abgenommen
prio: P2
art: Frage
wo: beides
migration: ja
vertragsbruch: nein
quelle: B-1156
grund: ""
ersetzt_durch: []
---

# B-1880 · Soll das Lern-Level den Stichtag überleben?

Fund aus dem Backend-Review von [B-1156](B-1156-lern-level-mit-xp-balken.md) (Nachtlauf j, 2026-12-13), nicht entschieden.

## Frage

Das Lern-Level wird nach Entscheidung 1 von B-1156 beim Lesen aus dem Bestand gerechnet und nicht gespeichert. Der
Stichtag (B-737, `PlannerCutoffService.RunAsync`, `backend/Pugling.Api/Services/Supervisor/PlannerCutoffService.cs:76-78`)
löscht aber genau diesen Bestand: Testversuche, Übungssitzungen samt Antworten und die Pläne samt erfüllten Pflichten. Nach
dem Umschalten auf „verbindlich“ fällt das Kind darum auf Level 1 mit etwa 0 XP zurück – entgegen der Entscheidung 4 von
B-1156 („das Level sinkt nie“). Für die Leiter (B-221) bucht der Stichtag vorher jede erreichte Stufe; für das Lern-Level
gibt es nichts Entsprechendes.

Dazu im Frontend: die am Gerät gemerkte Marke (`pugling.learnLevel.<childId>`) bleibt auf dem alten Level. Das Kind steigt
danach durch die Level 2 … n, ohne dass eine Feier kommt, bis es die alte Marke überholt.

Zu entscheiden:

1. **XP-Untergrenze am Kind** (etwa `LearnXpCarried`), die der Stichtag vor dem Löschen schreibt und die Rechnung dazuzählt.
   Kostet eine Migration (Kette verlängern), widerspricht dem „nichts gespeichert“ aus Entscheidung 1 nur an dieser einen
   Stelle.
2. **Zurücksetzen ist gewollt:** der Stichtag ist ein Neuanfang wie bei Serie und Turm-Trophäen. Dann die Marke am Gerät
   mit zurücksetzen (sonst fehlen die Feiern beim zweiten Aufstieg) und den Satz „sinkt nie“ in B-1156 einschränken.

Stand am 2026-12-13: Vertrag (`LearnLevelResponse`) und Service-Doku nennen den Stichtag als einzige Stelle, an der das Level
fällt. Ob für Theodor und Friedrich der Stichtag schon gelaufen ist, steht im Protokoll `docs/pm-sitzung-2026-12-13-j.md`.

## Entscheidungen (Nachtlauf G, 2026-12-14)

1. **Untergrenze am Kind (Option 1), nicht Zurücksetzen.** `Child.LearnXpCarried` (Migration `LearnXpCarried`, Default 0); der Stichtag
   schreibt in seiner Transaktion den Gesamtstand (inklusive des schon Mitgenommenen) dorthin, bevor er löscht, die Rechnung addiert ihn.
   Begründung: B-1156 Entscheidung 4 verspricht „sinkt nie“; Friedrich (Level 7) und Theodor (Level 6) fielen sonst am Stichtag auf
   Level 1 – für ein Kind, dessen Hebel sichtbarer Fortschritt ist, der falsche Tag für einen Absturz. Die Gerätemarke bleibt gültig,
   weil das Level nie unter sie fällt. Kosten: eine Migration (Kette verlängert, Bestand unberührt) und eine einzige gespeicherte
   Zahl neben dem sonst abgeleiteten Level; die Zähler der Antwort gelten ab dem Stichtag, `carriedXp` nennt den Rest.
2. **Anzeige:** die Antwort bekommt `carriedXp`; der Kind-Hub nennt „N XP aus der Zeit vor dem Stichtag“, damit die Summe zu den Zählern passt.

## Verlauf

- **2026-12-13** — angelegt aus dem `pugling-reviewer`-Fund 1 zu B-1156 (🟡), als Entscheidung an den Vater (Freigabe 8:
  nicht selbst entschieden).
- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten: Option 1 (siehe Entscheidungen). Nachtlauf G, `docs/pm-sitzung-2026-12-14-g.md`.
- **2026-12-14** — gebaut in dc4ebaa7: `StichtagTests.Stichtag_traegt_die_Lern_XP_ueber` (vorher/nachher gleiche XP, `carriedXp` = Altstand,
  Zähler 0). Rote Proben (Debug): B1 Stichtag schreibt 0 → erwartet rot, gemessen rot (`Expected (50, 1, 50) / Actual (0, 1, 0)`);
  B2 Rechnung addiert den Übertrag nicht → erwartet rot, gemessen rot (`Actual (0, 1, 50)`). Kind-Hub: Vitest-Fall „nennt die vor dem
  Stichtag mitgenommenen XP“, Probe (Zweig entfernt) rot. Migration an der Kette verlängert, keine Altzeile berührt (Spalte `INTEGER NOT NULL DEFAULT 0`).
- **2026-12-14** — Nachtlauf 3/B: Stand nachgeprüft: Bau dc4ebaa7 liegt auf diesem Branch (`git merge-base --is-ancestor`). Offen bleibt nur der Rollengang im Browser (Stichtag-Lauf mit Kind-Hub „XP aus der Zeit vor dem Stichtag“).
- **2026-12-15** — Spur B, Runde 4: Rollengang im Browser (Wegwerf-DB): Kind mit 5 richtigen Antworten, echter Stichtag per API (`planner/cutoff`): Level vorher 5 XP / nachher 5 XP, Zähler 0, `carriedXp` 5; Vater-Kind-Übersicht zeigt „5 XP aus der Zeit vor dem Stichtag, dazu 0 richtigen Antworten, 0 erfüllten Pflichten und 0 bestandenen Tests“. **abgenommen.** Hinweis für die Probe: die Level-Metrik zählt `ReviewEvents` (erste Antwort je Karte), eine zweite, richtige Antwort derselben Karte zählt nicht – ich habe die Zeilen in der Wegwerf-DB umgesetzt. Der Balken-Alttext „XP im Level: 5 / 95“ meint „verbleibend“ (Vitest sperrt das), kein Fehler.
