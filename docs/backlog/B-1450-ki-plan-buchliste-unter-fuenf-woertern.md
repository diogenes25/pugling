---
tags: [typ/story, status/abgenommen, bereich/agent, bereich/katalog, rolle/creator, lerntechnik/vokabeln]
aliases: [Planer und kurze Buchliste]
status: abgenommen
prio: P2
art: Defekt
groesse: XS
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-e.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1450 · Der KI-Planer weist eine Buch-Wortliste unter fünf Wörtern nicht mehr zu

Gefunden vom `pugling-reviewer` zu B-596 (Nachtlauf Spur e, Sprint 1, 🟡); wegen des Fünfer-Zählers nicht mehr behoben.

## Ist-Stand am Code

`backend/Pugling.Agent.Creator/PlanPlanner.cs`, `BookListPosition` (um Zeile 292–314): Hat die Unit eine Buch-Wortliste, plant
der Planer deren Vokabelübungen ganz ein (B-463) und legt je Übung eine Position über `POST …/positions` an – ohne
`AllowShortList`. Seit B-596 lehnt der Server eine Vokabelübung unter 5 Wörtern beim Zuweisen mit `400 validation_error` ab,
außer das Feld ist gesetzt.

- Eine Unit, deren ganze Wortliste 3 Wörter hat (oder eine Altliste, die `laden.py` vor B-596 geschrieben hat), ergibt im
  `plan`-Lauf eine `FailedPosition`; der Plan entsteht ohne diese Vokabelposition.
- B-596 Entscheidung 5 sagt: eine ganze Unit unter 5 Wörtern „wird mit AllowShortList zugewiesen“ – die Buchliste ist per
  Konstruktion genau diese Liste.

Die Testsuite sieht es nicht: der Schalter `Exercises:MinWordsOnAssignEnabled` steht in `PuglingWebAppFactory` für alle Tests auf
`false`.

## Vorschlag

`BookListPosition` setzt `AllowShortList: true`. Ein Agent-Test gegen eine Fabrik mit eingeschalteter Untergrenze
(`VocabWordLimitTests.WordLimitWebAppFactory`) mit einer 3-Wort-Buchliste macht ihn rot, wenn das Feld fehlt.

## Verlauf

- **2026-12-02** — angelegt (Nachtlauf e, Review-Fund 🟡 zu B-596, nicht behoben: Fünfer-Zähler bei 6).
- **2026-12-03** — für Sprint 1b des Nachtlaufs e eingeplant (Fortsetzung nach Halt, Zähler neu ab 0).
- **2026-12-03** — **abgenommen** (Nachtlauf e, Sprint 1b). `PlanPlanner.BookListPosition` setzt `AllowShortList: true` (Entscheidung 5 von
  B-596: die Buchliste ist die ganze Unit). Getragen von `ShortListAgentTests.Buchliste_Unter_Fuenf_Woertern_Wird_Eingeplant` gegen die Fabrik
  mit eingeschalteter Untergrenze; rote Probe am Stand `47dade78` rot, Mutante M10 (Feld weg) rot.
