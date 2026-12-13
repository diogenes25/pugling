---
tags: [typ/story, status/abgenommen, bereich/lehrplan, bereich/training, rolle/supervisor]
aliases: [Vater-Aufgabe ohne Wörter]
status: abgenommen
prio: P2
art: Wunsch
wo: beides
migration: nein
groesse: S
vertragsbruch: nein
quelle: B-1204
grund: ""
ersetzt_durch: []
---

# B-1820 · Der Vater darf auch eine Position ohne Wörter dazulegen

Fund aus dem Review von [B-1204](B-1204-vater-legt-eine-tagesaufgabe-dazu.md) (Nachtlauf e, 2026-12-13), nicht entschieden.

## Frage (beantwortet, siehe Entscheidung 1)

B-1204 Entscheidung 6 und AK 4 sagen: eine Vater-Aufgabe ohne fällige Wiederholungen **und** ohne neue Wörter wird mit
`409 task_has_nothing_to_do` abgelehnt; die Kostenzeile bestätigt „an einem Tag mit ausgeschöpftem Budget lassen sich nur
Positionen mit fälligen Wiederholungen dazulegen“. So ist es gebaut (`DailyPlanRules.AddedTask`).

Folge, die die Entscheidung nicht ausspricht: **Positionen ohne Wortbegriff** – Lückentext, Rechnen, Satzbau, alles ohne
Einführungsstufe (`DailyPlanner.CandidatesAsync`, `NewAvailable = 0`) – haben nie Wiederholungen oder neue Wörter und sind darum
**nie** dazulegbar. Ebenso eine Vokabel-Position, deren Wörter alle bekannt und heute nicht fällig sind. Der Planer selbst gibt
solchen Positionen durchaus Aufgaben (Boden, „am letzten Lerntag offen“); er schließt nur die *kalte* Position aus (B-1102).

Gebraucht wird vom Vater: Soll für Positionen ohne Wortbegriff (und für bekannte, nicht fällige Vokabeln) die Regel des Planers
gelten – abgelehnt wird nur, wer nichts *spielen* kann (kalt) –, oder bleibt es bei der wörtlichen Fassung?

## User Story

Als Vater möchte ich auch eine Lückentext-, Rechen- oder Satzbau-Position und eine Vokabel-Position mit lauter bekannten Wörtern
zum heutigen Plan dazulegen, damit „heute fehlt noch Englisch“ nicht daran scheitert, dass die Position keine Wörter zählt.

## Ist-Stand am Code

- `backend/Pugling.Api/Services/Supervisor/DailyPlanRules.cs:224` – `AddedTask` lehnt ab, wenn weder neue Wörter noch fällige
  Wiederholungen da sind (`newWords == 0 && c.DueReviews == 0`).
- Der Planer selbst ist weiter: er lässt nur die **kalte** Position weg (`:45` `Cold => NewAvailable > 0 && Introduced == 0`,
  angewandt `:170` und `:186`) und füllt bis zum Boden mit jeder anderen Position auf (`:131`), auch mit einer ohne Wörter.
- Vorschau und Anlegen hängen beide an `AddedTask` (`DailyTaskAddService.cs:59`, `:118`); die Vater-Sicht nennt den Grund über
  `sperrGrund` (`frontend/src/vater/Tagesplaene.tsx:68`), die Dosis über `dosisText` (`:61`).

## Die echte Lücke

Zwei Regeln für dieselbe Frage („hat diese Aufgabe heute etwas zu tun?“): der Planer legt eine wortlose Position an, der Vater
darf es nicht. Positionen ohne Wortbegriff sind für ihn **nie** dazulegbar.

## Entscheidungen (2026-12-13, Vater delegiert: „nach deiner Empfehlung“)

1. **Es gilt die Regel des Planers:** abgelehnt wird nur, wer heute nichts *spielen* kann – `newWords == 0 && c.Cold`.
   Positionen ohne Wortbegriff und Vokabel-Positionen mit lauter bekannten, heute nicht fälligen Wörtern sind dazulegbar.
   *Begründung:* eine Regel statt zwei; der Planer gibt genau solchen Positionen schon Aufgaben (Boden), sie sind also
   erfüllbar. Der Schutz, um den es in B-1204 Entscheidung 6 ging, bleibt: keine neuen Wörter über die Tagesobergrenze, und
   keine Pflicht ohne Chance (die kalte Position bei ausgeschöpftem Budget bleibt `409 task_has_nothing_to_do`).
   *Kosten:* AK 4 von B-1204 wird enger gefasst (der Fall „weder Wiederholung noch neue Wörter“ ist nur noch bei kalter Position
   ein 409); ihr Testfall und die Mutante M2 müssen auf die kalte Position umziehen; der Malus kann nun auch eine wortlose
   Vater-Aufgabe treffen – gewollt, sie ist spielbar.
2. **Texte folgen der Regel:** `sperrGrund`/`GERMAN_PROBLEM_TEXT` für `task_has_nothing_to_do` sagen „noch kein Wort eingeführt
   und keine neuen Wörter mehr frei“; eine leere Dosis heißt in der Vorschau „üben, nichts fällig, nichts neu“ (abgelehnt: „nichts fällig, nichts neu“ neben dem Grund) statt
   „0 Wiederholungen, 0 neu“ (passt auf die wortlose wie auf die ganz bekannte Position); der Grund für das Kind bleibt „Von ‹Name› dazugelegt“.
   *Begründung:* ein Grund, der eine wählbare Position als „nichts zu tun“ beschreibt, wäre falsch. *Kosten:* zwei Textstellen
   und ihre Vitest-Fälle.

## Akzeptanzkriterien

1. Eine Position ohne Wortbegriff (`NewAvailable == 0`, keine fälligen Wiederholungen) ist in der Vorschau wählbar und lässt
   sich dazulegen (`201`, 0 neue Wörter).
2. Eine Vokabel-Position mit lauter eingeführten, heute nicht fälligen Wörtern und ausgeschöpftem Budget ist wählbar.
3. Eine kalte Vokabel-Position (Wörter vorhanden, keins eingeführt) bei ausgeschöpftem Budget → `409 task_has_nothing_to_do`,
   in der Vorschau ausgegraut mit dem neuen Grund.
4. Vater-Vorschau zeigt für eine wählbare leere Dosis „üben, nichts fällig, nichts neu“, für eine abgelehnte nur „nichts fällig, nichts neu“ mit Grund; Vitest je Text.
5. Die wortlose Vater-Aufgabe wird wie jede andere abgerechnet (erledigt → `DoneAt`, offen → Malus).

## Schätzung

- **Größe S** (eine Regelzeile, Texte, ein Integrationsfall). **wo** `beides`, **migration** nein, **vertragsbruch** nein (gleiche
  Felder, gleicher Code; nur seltener).
- **Risiken:** eine leere Aufgabe muss erfüllbar sein – der Planer legt solche Positionen schon als Boden an, die Abrechnung läuft
  über alle gültigen `DailyTask`; im Test zu belegen.
- **Angriffsplan:** Test rot → `DailyPlanRules.AddedTask` auf `newWords == 0 && c.Cold` → Doku/409-Text → Vater-Texte → Reviews.
- **Testweg:** neuer Fall in `TagesaufgabeDazulegenTests` (Rechen-Position D, bekannte Vokabeln B, kalte B weiter 409, Malus);
  Vitest für `dosisText`/`sperrGrund`; volle Suite.

## Verlauf

- **2026-12-13** — angelegt aus dem `pugling-reviewer`-Fund 🟡 zu B-1204 (Nachtlauf e). Nicht behoben, weil AK 4 und die
  Kostenzeile von Entscheidung 6 die wörtliche Fassung tragen (Freigabe 8: nicht selbst entscheiden).
- **2026-12-13** — ausformuliert und gegrillt in einem Schritt: der Vater hat die Antwort delegiert („Beantworte die Fragen an den
  Vater selber nach deinen eigenen Empfehlungen“). Entscheidungen 1–2 nach Empfehlung; `art` Frage → Wunsch, weil die Antwort
  eine neue Fähigkeit ist. Nächste Stufe `geschaetzt`.
- **2026-12-13** — geschätzt (S) und gebaut auf Branch `b-1820-dazulegen-ohne-woerter`, **abgenommen**. `DailyPlanRules.AddedTask`
  lehnt nur noch `newWords == 0 && c.Cold` ab (dieselbe Regel wie `Compose`); 409-Doku und -Texte nachgezogen. Belege: AK 1–3 und 5
  `TagesaufgabeDazulegenTests.Position_ohne_Woerter_und_bekannte_Woerter_lassen_sich_dazulegen` (Rechen-Position und bekannte
  Vokabeln dazulegbar, kalte Position weiter 409, leere Aufgabe bestanden → `DoneAt` ohne Malus, offen → Malus); rot unter der alten
  Regel und unter „lehnt nichts ab“ (dann auch der Bestandsfall AK 4 von B-1204). AK 4 Vitest `Tagesplaene.test.tsx` (wählbar
  „üben, nichts fällig, nichts neu“, abgelehnt ohne „üben“ neben dem Grund), Probe rot in beiden Fällen. Reviews: `pugling-reviewer`
  2 🟡 angenommen (Erledigt-Weg im Test, `v1.json` mitcommitten), `frontend-reviewer` 2 🟡 angenommen (abgelehnte Zeile sagte
  „üben“; E2E-Selektor auf den Titel). E2E `tagesplan-vater-dazulegen.spec.ts` 1 passed. Volle Release-Suite 3607/3608 – der eine
  Fall `LerntagUmstellungTests` (2027-10-31) fiel unter Last mit einer NullReferenceException im Vergleich, allein 3× grün; nicht
  von dieser Änderung berührt.
