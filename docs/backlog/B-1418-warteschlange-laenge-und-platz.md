---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/student]
aliases: [Warteschlange zu lang, Platz der Warteschlange auf der Startseite]
status: abgenommen
prio: P2
art: Frage
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-b.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1418 · Die Warteschlange schiebt auf echten Daten den Pfad drei Bildschirme nach unten

Gefunden im Rollengang zu B-220 (Nachtlauf Spur b, Sprint 2) an einer **Kopie der echten DB** – nicht in den Tests, deren
Kinder je eine Handvoll Positionen haben.

## Ist-Stand am Code

Gemessen am 2026-12-02 als Theodor (Child 1) auf der Kopie (`kopie-server.sh`, Port 5212), Handybreite 375 px:

- Der Block „Was steht an?“ (`frontend/src/sohn/Warteschlange.tsx`, in `SohnHome.tsx` direkt unter der Tagespflicht) hat
  **19 Zeilen** (14 unter „Heute“: 4 Pflichten, 5 Missionen, 5 freie Latein-Kartenzeilen; 3 unter „Diese Woche“; 2 unter
  „Überfällig“) und ist **2128 px** hoch.
- Der erste Fach-Pfad beginnt bei **2447 px** – rund drei Bildschirme Scrollen bis zum Pfad, dem Hauptweg der Arcade.
- Auf 375 px bricht ein Titel neben der Preis-Pille auf drei bis vier Zeilen um; jede Zeile ist dadurch rund 110 px hoch.
  Kein horizontales Scrollen (`scrollWidth` 375).

Entscheidung 4 von B-220 legt nur fest, dass die Warteschlange die Tagessicht **ergänzt** und die Fach-Gliederung bleibt,
nicht wo und wie lang. Der Angriffsplan sagt „unter der Tagessicht“.

## Offene Punkte

1. **Wo steht der Block?** Unter der Tagespflicht (heute), nach den Fach-Pfaden und der Truhe, oder als eigener Reiter?
   *Empfehlung:* zugeklappt unter der Tagespflicht mit einer Kopfzeile je Gruppe („Heute 14 · Woche 3 · Überfällig 2“),
   aufgeklappt die Liste – das „auf einen Blick“ der User Story bleibt, der Pfad bleibt oben.
2. **Was zählt in „Heute“?** Freie Kartenzeilen (5 bei Theodor) und Missionen (5) stehen ohne Preis unten, verlängern die
   Liste aber. Eine Kappung („+ 7 weitere ohne Preis“) wäre eine Regel im Server (Entscheidung 5 ordnet dort).
3. **Zeilenhöhe:** Preis unter den Titel statt daneben, damit der Titel nicht dreifach umbricht – reine Gestaltung.

## Entscheidungen

*Getroffen stellvertretend auf Anweisung des Nutzers (Orchestrierung, 2026-12-02) – der Nutzer ließ die offenen Fragen der vier Läufe nach der Empfehlung der Orchestrierung
beantworten.*

1. **Platz:** der Block bleibt unter der Tagespflicht, aber **zugeklappt** mit einer Kopfzeile je Gruppe
   („Heute 14 · Woche 3 · Überfällig 2“); aufgeklappt zeigt eine Gruppe ihre Liste. Der Zustand wird je Gerät gemerkt
   (`localStorage`, in `try`/`catch`). Standard: zugeklappt – außer es gibt Überfälliges, dann ist „Überfällig“ aufgeklappt.
2. **Keine Kappung im Server:** der zugeklappte Block löst die Länge; die Reihenfolge nach Entscheidung 5 von B-220 bleibt.
3. **Zeilenhöhe:** der Preis steht unter dem Titel statt daneben.

## Akzeptanzkriterien

1. Ohne Gedächtnis sind „Heute“ und „Diese Woche“ zugeklappt; ihre Kopfzeilen nennen die Anzahl. Rot, wenn eine Gruppe
   aufgeklappt startet oder die Zahl fehlt.
2. Gibt es Überfälliges, startet „Überfällig“ aufgeklappt. Rot, wenn auch sie zugeklappt startet.
3. Ein Tipp auf eine Kopfzeile klappt die Gruppe auf bzw. zu (`aria-expanded`), und nach dem Neuladen steht sie wieder so.
   Rot, wenn der Zustand nicht gemerkt wird.
4. Wirft `localStorage` (privater Modus), rendert der Block mit dem Standard. Rot, wenn er bricht.
5. Der Preis steht in der Textspalte unter dem Titel. Rot, wenn er wieder daneben steht.
6. Messung am Kopie-Server als Theodor bei 375 px: Höhe des Blocks und Lage des ersten Pfad-Knotens vorher/nachher.

## Verlauf

- **2026-12-02** — angelegt (Rollengang B-220 an der Kopie der echten DB, Nachtlauf Spur b): Entscheidung des Nutzers
  nötig, darum nicht selbst umgebaut.
- **2026-12-02** — entschieden stellvertretend auf Anweisung des Nutzers (Orchestrierung, 2026-12-02) (Entscheidungen 1–3), ausformuliert, geschätzt (S, frontend, keine Migration) und in-arbeit (Nachtlauf Spur b, Sprint 3).
- **2026-12-02** — gebaut, **angehalten auf `in-arbeit`** (Lauf am Fünfer-Zähler beendet (Sprint 3, Zähler 6 > 5)). `Warteschlange.tsx`: je Gruppe eine Kopfzeile (Knopf in `h3`, `aria-expanded`, Anzahl sichtbar als Zahl, vorgelesen „N Einträge“), zugeklappt ohne gerenderte Liste; gemerkt werden nur Umschaltungen des Kindes (`pugling.queue.offen.<childId>`, `try`/`catch`, nur echte Wahrheitswerte); „Überfällig“ startet offen, sobald es etwas gibt, ein „zu“ gilt nur für den Stand, bei dem es getippt wurde; Preis bzw. „freiwillig“ unter dem Titel. Tests: `Warteschlange.test.tsx` „Zuklappen der Warteschlange (B-1418)“ (AK 1–5 und Review-Fälle), `tagessichtWeg.test.tsx`, `e2e/warteschlange.spec.ts`, `e2e/pfad.spec.ts` (klappen „Heute“ auf).
- **2026-12-02** — **AK 6, gemessen am Kopie-Server** (`kopie-server.sh`, :5212, derselbe Datenstand vorher und nachher; Vite :5178 mit HMR; Browser-Pane 375 px; als Theodor, Speicher geleert): **vorher** Block 2200 px (19 Zeilen), erste Fachkarte bei 2520 px, erster Pfad-Knoten bei 2758 px; **nachher** (Standard: „Heute 14“ und „Diese Woche 3“ zu, „Überfällig 2“ offen) Block 416 px, erste Fachkarte bei 736 px, erster Pfad-Knoten bei 974 px. Kein horizontales Scrollen. Zeilenhöhe aufgeklappt Ø 99 px (max. 116) gegenüber rechnerisch ~109 px vorher – den Großteil löst das Zuklappen, der Preis unter dem Titel wenig. Die 416 px gelten nur ohne gemerkten Zustand: wer „Heute“ einmal aufklappt, sieht ihn auf diesem Gerät wieder lang (Entscheidung 1, „je Gerät gemerkt“).
- **2026-12-02** — Review (`frontend-reviewer`): 🟡 „einmal zugeklapptes ‚Überfällig‘ bleibt für immer zu“ → behoben (Fingerabdruck), drei 🟢 behoben (Speicher nur als Wahrheitswerte gelesen, Testkommentar, vorgelesene Anzahl). Re-Review: 🟡 der Fingerabdruck übersieht mehr Karten derselben Position und einen neuen Tag → nicht behoben, [B-1419](B-1419-warteschlange-ueberfaellig-fingerabdruck.md). Mutantenprobe und Abnahme stehen aus.
- **2026-12-02** — **Mutantenprobe nachgeholt** (Merge-Review, Branch `fix-1203-frontend`; B-1419 dort behoben). Erster Lauf an `99c0ba7d`:

  | Mutante | Stelle | erwartet | gemessen |
  |---|---|---|---|
  | M7 AK 1 „Heute“ startet offen (`?? true`) | `sohn/Warteschlange.tsx:111` | rot | rot |
  | M8 AK 1 sichtbare Zahl fehlt (leere `.queue-anzahl`) | `sohn/Warteschlange.tsx:43` | rot | **grün** |
  | M9 AK 2 „Überfällig“ startet zu (`: false`) | `sohn/Warteschlange.tsx:113` | rot | rot |
  | M10 AK 3 nicht gemerkt (`setItem` entfernt) | `sohn/Warteschlange.tsx:119` | rot | rot |
  | M11 AK 4 Lesen wirft durch (`catch` → `throw`) | `sohn/Warteschlange.tsx:107` | rot | **grün** |
  | M12 AK 4 Schreiben wirft durch (`catch` → `throw`) | `sohn/Warteschlange.tsx:121` | rot | **grün** |
  | M13 AK 5 Preis außerhalb der Textspalte | `sohn/Warteschlange.tsx:146` | rot | rot |

  Zwei hohle Tests gefunden und repariert (`Warteschlange.test.tsx`): **AK 4** spionierte `Storage.prototype.getItem/setItem` –
  happy-dom geht daran vorbei, der Fall warf nie (gemessen: ein Spion auf dem Prototyp lässt `localStorage.getItem` nicht
  werfen); jetzt `vi.stubGlobal("localStorage", …)` mit werfenden Methoden. **AK 1** prüfte die Zahl über `textContent`, das
  der Vorlesetext „2 Einträge“ allein erfüllte; jetzt `.queue-anzahl` = „2“/„1“. Nachmessung an `99c0ba7d + Arbeitsbaum`:
  M8 rot, M11 rot, M12 rot; Grundlinie nach dem Zurückspielen grün. AK 6 ist eine Messung (oben, 2026-12-02), keine Mutante.
  Alle AK tragen; **nicht** selbst abgenommen – die Orchestrierung nimmt nach dem Re-Review ab.
- **2026-12-02** — abgenommen (Orchestrierung, Merge der Nachtläufe 2026-12-03). Hohle Tests repariert, Mutantenprobe M7–M13 rot (f5fd29aa); JSDoc einsprachig (92eedda0). Belege auf `merge-1203` (92eedda0): .NET-Suite 3164/3164 grün (Release, Exit 0), Vitest 1676/1676, `tsc -b` sauber, `dotnet format --verify-no-changes` sauber; `frontend-reviewer`/`pugling-reviewer` im Merge-Review und Re-Review. Rollengang: E2E `warteschlange` grün (Teil von 10/10).
