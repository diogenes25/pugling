---
tags: [typ/story, status/idee, bereich/agent, rolle/creator]
aliases: [Gemeldete Fehlübersetzung aus der Scheibe]
status: idee
prio: P3
art: Wunsch
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
quelle: docs/backlog/B-630-rueckmeldung-im-ki-creator.md
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-1151 · Eine als „falsch übersetzt“ gemeldete Karte landet trotzdem in der nächsten Vokabelübung

Seit B-630 steht im Briefing die Regel „diese Übersetzungen nicht wiederverwenden“. Bei `Vocabulary`, `Translation` und
`--schultest` legt aber C# die Wortpaare fest (`UnitVocabulary.Slice`, B-460), und ein Plan übernimmt die Wortlisten der Unit
ganz. Das Modell schreibt dort nur Titel und Hinweise, die Regel kann also nicht greifen. Passend zu B-460 wäre ein
deterministischer Filter in der Scheibe. Offen ist, ob ein gemeldetes Paar ausgelassen oder nur markiert wird, und ob das ohne
Urteil des Vaters geschehen darf (B-623 E3: keine automatische Reparatur). Aus dem Review von B-630 (🟢, ohne Zählung).

## Verlauf

- **2026-11-29** — angelegt im Nachtlauf R aus dem Review von B-630.
