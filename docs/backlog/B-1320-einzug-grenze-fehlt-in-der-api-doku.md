---
tags: [typ/story, status/abgenommen, bereich/doku, bereich/belohnung]
aliases: [Einzug ohne Grenze in CLAUDE.md]
status: abgenommen
prio: P3
art: Defekt
groesse: XS
wo: doku
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-02-nachtlauf.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1303]
wartet_auf: ""
---

# B-1320 · Die Domänen-Doku nennt beim Einziehen die Grenze nicht mehr

## User Story

Als **Entwickler** möchte ich in `backend/Pugling.Api/CLAUDE.md` lesen, dass das Einziehen auf −1000…1000 (nie 0) begrenzt ist und
einen Grund verlangt, damit ich die Regel nicht erst im Controller suchen muss.

## Ist-Stand am Code

- B-1303 AK 3 verlangt den Einzug in `backend/Pugling.Api/CLAUDE.md` **„mit Grenze und Pflicht-Grund“**. Commit `aabb9b91` hatte beides,
  `e68e863c` hat den Satz wegen des Dateibudgets auf „das **Einziehen** (negativer Betrag mit Pflicht-Grund, B-1302) nimmt zurück“
  gekürzt (`backend/Pugling.Api/CLAUDE.md:170`). Die Grenze −1000…1000 steht dort nicht mehr.
- Die Regel selbst steht im Code (`Controllers/Supervisor/ChildrenController.cs:387`, Grenze und 0-Sperre) und im Wiki
  (`wiki/05-punkte-und-bonus.md`, Abschnitt „Verschenken und Einziehen“).

## Die echte Lücke

Die Grenze ist eine Regel des Endpunkts (sie gilt für Verschenken **und** Einziehen), die resident geladene Domänen-Doku
nennt sie nicht mehr. Dazu: die Datei lag schon vor dieser Story über Budget – gemessen am 2026-12-03 mit
`bash .claude/scripts/context-budget.sh`: `backend/Pugling.Api/CLAUDE.md 16831 B, Budget 13000 B (+3831)`. AK 2 („bleibt im
Budget“) ist damit wörtlich nicht erfüllbar, ohne 3,8 KB fremden Text umzuziehen.

## Offene Punkte

1. ~~Grenze im Text oder nur Verweis aufs Wiki?~~ → Entscheidung 1.
2. ~~Was heißt AK 2, wenn die Datei schon über Budget ist?~~ → Entscheidung 2.

## Entscheidungen

Autonom gegrillt im Nachtlauf i am 2026-12-03 (`art: Defekt`, Freigabe 1).

1. **Die Grenze steht im Satz selbst** (−1000…1000, nie 0, je Buchung), nicht als Verweis. Begründung: ein Verweis kostet
   fast so viele Bytes wie die Regel und schickt den Leser in eine zweite Datei. Kosten: keine.
2. **AK 2 heißt „die Datei wächst nicht“**: die Zeile wird so umgeschrieben, dass `backend/Pugling.Api/CLAUDE.md` nicht größer
   wird; ausgeglichen über die Aufzählung der entfernten Typnamen des alten Angebots-Systems (stehen weiter in
   `wiki/05-punkte-und-bonus.md:288`, `docs/tutorial-supervisor.md:400`). Begründung: die bestehende Überschreitung ist nicht
   der Defekt dieser Story; sie umzuräumen wäre ein eigenes `Aufräumen`. Kosten: die Datei bleibt über Budget.

## Akzeptanzkriterien

1. `backend/Pugling.Api/CLAUDE.md` nennt beim Einziehen die Grenze (oder verweist ausdrücklich auf den Wiki-Abschnitt, der sie nennt).
   *Rot, wenn* die Datei weiter nur „negativer Betrag mit Pflicht-Grund“ sagt.
2. ~~`.claude/scripts/context-budget.sh` bleibt im Budget.~~ → `backend/Pugling.Api/CLAUDE.md` wird nicht größer (Entscheidung 2).

## Schätzung

**Größe XS**, `wo: doku`, keine Migration, kein Vertragsbruch. Risiko: keins am Code. Angriffsplan: Satz in
`backend/Pugling.Api/CLAUDE.md:169-172` umschreiben, Bytes vorher/nachher messen. Testweg: `wc -c` vorher/nachher,
`context-budget.sh`, Abgleich des Satzes gegen `ChildrenController.cs:390-394`.

## Verlauf

- **2026-12-02** — angelegt in der Nachschau des Nachtlaufs (Retro Sprint A, Protokoll `pm-sitzung-2026-12-02-nachtlauf.md`):
  Entgleitung von B-1303 AK 3, gefunden beim Nachlesen von `e68e863c` gegen den AK-Text.
- **2026-12-03** — Nachtlauf i: ausformuliert und autonom gegrillt (Freigabe 1, `art: Defekt`): Grenze im Satz,
  AK 2 als „Datei wächst nicht“ gelesen (Datei schon vor der Story 3831 B über Budget). Geschätzt XS, `wo: doku`.
- **2026-12-03** — Nachtlauf i: gebaut. `backend/Pugling.Api/CLAUDE.md:169-171` nennt „je Buchung −1000…1000, nie 0“ und den
  Pflicht-Grund beim Einziehen. AK 1 geprüft gegen `ChildrenController.cs:390` (`Amount is 0 or < -MaxManualEntry or >
  MaxManualEntry`, `MaxManualEntry = 1000` an `:44`) und `:393` (Grund nur bei negativem Betrag). AK 2 gemessen mit
  `wc -c backend/Pugling.Api/CLAUDE.md`: erwartet ≤ 16831, gemessen 16809 (vorher 16831). Kein Code, kein Test – eine rote
  Probe gibt es für eine Doku-Zeile nicht; die *Rot, wenn*-Bedingung von AK 1 ist am Text geprüft
  (`grep -n "negativer Betrag mit Pflicht-Grund" backend/Pugling.Api/CLAUDE.md` → kein Treffer mehr).
- **2026-12-03** — Review: `pugling-reviewer` (Lauf über den B-1444-Diff, der die Zeile mit umfasste) hat den Satz gegen
  `ChildrenController.cs:44-45` und `:393-394` gelesen: stimmt, kein Fund. Rollengang: entfällt als Gang – die Story ändert
  kein Verhalten und keine Oberfläche, ihr „Nutzer“ ist der Entwickler, der die Datei liest; belegt durch `wc -c` und den
  Satzvergleich oben. Commit `93c559f7`. → **abgenommen**.
