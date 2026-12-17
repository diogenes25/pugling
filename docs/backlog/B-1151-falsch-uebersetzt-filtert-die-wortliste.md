---
tags: [typ/story, status/abgenommen, bereich/agent, rolle/creator]
aliases: [Gemeldete Fehlübersetzung aus der Scheibe]
status: abgenommen
prio: P3
art: Wunsch
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
quelle: docs/backlog/B-630-rueckmeldung-im-ki-creator.md
unverifiziert: false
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

## Entscheidungen

1. **Auslassen, nicht markieren – aber nur in der Scheibe.** Ein als `WrongTranslation` gemeldetes Paar (Meldung „a = b“, beide Richtungen) ist für neue Scheiben kein Kandidat mehr (`UnitVocabulary.WithoutReported`). Speicher, Buch-Wortlisten und bestehende Übungen bleiben unberührt: ob die Übersetzung falsch ist, entscheidet der Erwachsene (B-623 E3), das Weglassen in *neuen* Übungen repariert nichts, es vermeidet nur, den gemeldeten Fehler noch einmal auszuliefern. Kosten: ein ungerechtfertigt gemeldetes Wort fehlt in neuen Scheiben, bis die Meldung erledigt ist – die Meldung bleibt im Briefing sichtbar.
2. **Nicht gedeckt:** ein Plan, der Buch-Wortlisten ganz übernimmt (`assign`/B-463), filtert nicht – die Liste gehört dem Buch.

## Verlauf (Fortsetzung)

- **2026-12-15** — Spur B, Runde 4: Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Gebaut: `WithoutReported` + Aufruf im `BriefingBuilder` vor der Scheibe. Test `Eine_als_falsch_uebersetzt_gemeldete_Karte_faellt_aus_der_Scheibe`, `CreatorAgentTests` 195/195. Rote Probe (Reason-Filter entfernt): 1 von 2 fällt (erwartet ≥1, gemessen 1). **Lücke:** der Einbau im `BriefingBuilder` selbst (Feedback vor der Scheibe laden) ist nur durch die Suite, nicht durch einen eigenen Fall belegt → bleibt `in-arbeit`.
- **2026-12-15** — Lücke geschlossen: `FeedbackBriefingTests.Eine_gemeldete_Fehluebersetzung_kommt_nicht_in_die_Wortscheibe` (echter Builder gegen die Test-API: ein Kind meldet „goodbye = tschüss“, `WordPairs` trägt das Wort nicht mehr, die Kontrolleinheit ohne Meldung schon). Rote Probe (`slicePool = pool`) → 1 von 14 fällt (erwartet ≥1, gemessen 1). Ein Konsolen-Agent hat keine Oberfläche, ein Rollengang im Browser entfällt. **abgenommen.**
