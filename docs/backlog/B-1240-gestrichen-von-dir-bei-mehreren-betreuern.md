---
tags: [typ/story, status/abgenommen, bereich/lehrplan, rolle/supervisor]
aliases: []
status: abgenommen
prio: P3
art: Frage
groesse: ""
wo: beides
migration: nein
vertragsbruch: nein
quelle: "frontend-reviewer, Merge-Review merge-1129 (2026-11-29)"
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1240 · „von dir gestrichen“ stimmt bei mehreren Betreuern nicht

Aus [B-1203](B-1203-vater-streicht-eine-tagesaufgabe.md): Der Vermerk an einer gestrichenen Tagesaufgabe lautet
„von dir gestrichen <Zeitpunkt>“ (`frontend/src/vater/Tagesplaene.tsx`, ebenso die Zählung in `VaterAuswertung.tsx`).
Der Server speichert nur `DailyTask.StruckAt`, **keinen Akteur**. Ein Kind hat aber mehrere Betreuer (`SupervisorLink`):
streicht der Vater, liest die Mutter „von dir gestrichen“.

**Ist-Stand (bewusst so gemergt):** Text „von dir gestrichen“, kein Akteur am Server.

## Frage an den Vater

- **A** neutral formulieren („gestrichen am …“), kein Vertragsbruch, nur Frontend und zwei Tests.
- **B** den Akteur speichern (`StruckBySupervisorId`, Migration) und „von Mama gestrichen“ zeigen.
- **C** so lassen, weil im Haushalt praktisch nur einer streicht.

## Entscheidungen

1. **Variante A: neutral „gestrichen am …“ / „n gestrichen“.** Begründung: Der Server kennt keinen Akteur; eine Migration für „von Mama gestrichen“ lohnt bei einem Haushalt, in dem praktisch einer streicht, nicht (B wäre ein späteres Wunsch-Item). Kosten: kein Hinweis, wer gestrichen hat.

## Verlauf

- **2026-11-29** — angelegt aus dem Merge-Review `merge-1129` (Nachtläufe a–d + B-1158).
- **2026-12-14** — Nachtlauf C: Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Gebaut (`Tagesplaene.tsx`, `VaterAuswertung.tsx`, zwei Unit-Tests, e2e-Matcher nachgezogen; e2e nicht gelaufen). `frontend-reviewer`: ohne Fund. **abgenommen**.
