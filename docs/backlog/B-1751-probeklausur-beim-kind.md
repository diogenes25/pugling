---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit, rolle/student]
aliases: [Probeklausur beim Kind]
status: abgenommen
prio: P2
art: Wunsch
groesse: M
wo: frontend
migration: nein
vertragsbruch: nein
quelle: B-249
grund: ""
ersetzt_durch: []
wartet_auf: ""
nachgeschaut: "2026-12-12"
---

# B-1751 · Das Kind schreibt die Probeklausur aus der Klassenarbeits-Karte

Teil 2 von [B-249](B-249-probeklausur-mit-notenprognose.md). Die Karte der nächsten Klassenarbeit auf der Startseite
(`frontend/src/sohn/KlassenarbeitKarte.tsx`, B-750/B-751) bekommt einen Knopf „Probeklausur schreiben“. Er öffnet eine
Seite, die die Fragen von [B-1750](B-1750-probeklausur-lauf-im-backend.md) einzeln stellt (Kartenbild wie die Mischrunde,
`SohnMischrunde.tsx`: `Aufgabe`/`Antwortflaeche` aus `Lektion.tsx`), ohne Zurück und ohne Lösung, und am Ende Prozent,
Prognose-Note und die Liste falscher Antworten mit der Lösung zeigt.

## User Story

Als *Schüler* möchte ich die Probe direkt an der Klassenarbeit starten und am Ende sehen, welche Note herauskäme und was ich
falsch hatte, damit ich weiß, was ich noch üben muss.

## Ist-Stand am Code (2026-12-12, `main` b38015cb)

- `KlassenarbeitKarte.tsx` zeigt die nächste Arbeit mit Bereitschaft (B-750/B-751), aber keinen Weg in eine Probe.
- Die Arcade hat mit `Lektion.tsx` (`Aufgabe`, `Antwortflaeche`, `LektionsRahmen`) und `ErgebnisZeile` schon die
  Darstellung einer getippten Frage und einer gewerteten Antwort; eine Ergebnis-Ansicht mit Note gibt es nicht.

## Entscheidungen

1. Einstieg nur an der Klassenarbeits-Karte (nicht im Pfad): die Probe ist freiwillig und keine Pflicht (B-249 Entscheidung,
   keine Münzen).
2. Die Note heißt sichtbar „Prognose“ (B-249 Punkt 5), damit das Kind sie nicht für eine echte Note hält.
3. Eine unterbrochene Runde wird beim nächsten Öffnen an derselben Stelle fortgesetzt (der Server friert sie ein).
4. Die Vater-Ansicht „als Kind“ zeigt den Knopf nicht an (Supervisor darf nicht starten, B-1750 Entscheidung 5).

## Akzeptanzkriterien

1. Mit anstehender Arbeit zeigt die Karte den Knopf; ein Klick startet bzw. setzt fort und zeigt die erste offene Frage.
2. Nach jeder Antwort kommt die nächste Frage, ein Zurück gibt es nicht; die letzte Antwort führt zur Abgabe.
3. Das Ergebnis zeigt Prozent, „Prognose: Note n“ und die falsch beantworteten Fragen mit Lösung.
4. `no_checkable_content` zeigt einen Satz statt einer leeren Probe.

## Schätzung

**M.** Eine neue Seite (Frage für Frage, Ergebnis), ein Knopf an der bestehenden Karte, eine Route, i18n de/en; die
Karten-Darstellung wird wiederverwendet.

## Testweg

Vitest für Ablauf und Ergebnis; E2E `probeklausur.spec.ts` als Rollengang (Kind startet, beantwortet, sieht Prognose).

## Verlauf

- **2026-12-12** — angelegt beim Teilen von B-249 und geschätzt (Nachtlauf Spur c; Quelle B-249 trägt die Freigabe des
  Nutzers vom 2026-10-23). Entscheidungen stellvertretend für die Ausführung, unbestätigt.
- **2026-12-12** — gebaut (Nachtlauf Spur c): `SohnProbe.tsx`, Knopf an `KlassenarbeitKarte.tsx`, Route in `SohnApp.tsx`,
  i18n de/en. Review `frontend-reviewer`, Funde behoben (Sitzungslog).
- **2026-12-12** — AK-Abbildung, Mutanten (`tsc -b` + Vitest): AK 1 Knopf → `KlassenarbeitKarte.test.tsx:130`, F3 → rot;
  ohne Übungen kein Knopf → :142, F2 → rot; Vater in „Ansicht als Kind“ → :152, F1 → rot. AK 2 (Frage für Frage, Abgabe)
  → nur E2E `probeklausur.spec.ts`, keine Mutante. AK 3 → `SohnProbe.test.tsx:33`/`:40`; Tages-Satz → :47, F6 → rot;
  ohne gewertete Frage keine Note → :56, F5 → rot. AK 4 → :66, F4 → rot. F1 und F5 nachgebessert (erste Fassung
  scheiterte an `tsc`).
- **2026-12-12** — abgenommen. Rollengang Kind = E2E `probeklausur.spec.ts` (Probe 3/4 → „Prognose: Note 3“, zweite
  Runde → Übungs-Satz), nach dem letzten Edit gegen frisch gestarteten Server: 2 passed. Vitest 176 Dateien / 2026 grün.
