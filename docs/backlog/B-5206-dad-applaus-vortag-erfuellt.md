---
tags: [typ/story, status/abgenommen, bereich/belohnung, rolle/student]
aliases: []
status: abgenommen
prio: P3
art: Wunsch
groesse: S
wo: beides
migration: nein
vertragsbruch: nein
quelle: "B-4200 Teil 2 / B-773 (Spur g, Nachtlauf 2026-12-15)"
unverifiziert: false
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-5206 · Learning Dad klatscht, wenn der Vortag erfüllt war

Gegenstück zur Abbuchungs-Karte ([B-773](B-773-dad-sequenz-vortag-verfehlt.md)). Braucht ein Server-Signal „der Vortag war erfüllt, noch nicht gefeiert“ – ohne Zustand würde jedes Öffnen klatschen. Entscheidungen (nach Empfehlung, noch nicht gebaut):

1. **Signal statt Zustand ohne Migration:** `GET student/me/penalty-notice`-Nachbar `…/day-praise` liefert `{ day, allMet }` für den **letzten Lerntag mit Pflicht**; das Kind-Web merkt sich „gefeiert für Tag X“ in `localStorage`. Kosten: ein zweites Gerät feiert nochmal – harmlos.
2. **Nur bei mindestens einer Pflicht und allen erfüllt;** ein Tag ohne Pflicht feiert nicht. Clip `applause`, einmal.
3. Kein Kontoeffekt, nie Münzen – nur Dad.

## Verlauf

- **2026-12-15** — angelegt in Spur g aus B-4200 Teil 2; Entscheidungen 1–3 nach Empfehlung, Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten.
- **2026-12-17** — Backend gebaut (Spur b): `GET student/me/day-praise` → `DayPraiseResponse(Day, AllMet)` oder 204; zustandslos (`DayPraiseService`), Client `GetMyDayPraiseAsync`. Gilt für den letzten Pflichttag mit mindestens einer nicht gestrichenen Aufgabe eines Enforced-Plans; „erfüllt“ = `DoneAt` oder `IsTaskMetAsync`. Fund beim Bau: ohne `Include(Exercise)` urteilt die Zielregel falsch (Test rot, dann behoben). Tests `Tageslob_Nennt_…` und `Tageslob_Ohne_Pflichttag_Ist_204_Und_Nur_Fuers_Kind`; Ratsche `FullRunTouchedActions` 411 → 412 (neue Route). Oberfläche (Klatschen, `localStorage`) offen: Kind-Web, Spur c.

- **2026-12-18** — Freigabe des Nutzers (Autonomer Modus) 2026-12-18, Entscheidung nach Empfehlung des Agenten. Kind-Web gebaut: `sohn/TagesLob.tsx` (Clip `applause`, `localStorage`-Marke je Kind, einmal je Tag und Gerät, in der Ansicht als Kind keine Marke), eingehängt in `SohnHome`, i18n de/en, `api.myDayPraise`. 4 Tests; rote Probe: Marke nicht schreiben → 1 von 4 rot (erwartet 0). Review `frontend-reviewer`: kein 🔴/🟡, vier 🟢 (Einrückung, Kommentarreihenfolge) behoben ohne Zählung. Handy-Optik des Clips offen (Handy-Runde). **abgenommen.**
