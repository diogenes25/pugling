---
tags: [typ/story, status/verworfen, bereich/belohnung, rolle/supervisor, rolle/student]
aliases: []
status: verworfen
prio: P3
art: Wunsch
groesse: S
wo: beides
migration: nein
vertragsbruch: nein
quelle: "B-1443 (Spur g, Nachtlauf 2026-12-15)"
unverifiziert: false
grund: "Folgenloses Öffnen zeigte dem Vater eine Zufallsbelohnung, die es nicht gibt; die Lesesicht (Wartend, Serie) steht seit B-1442."
ersetzt_durch: []
wartet_auf: ""
---

# B-5205 · Ansicht als Kind: die Tagesbox zeigen, aber nie öffnen

Aus [B-1443](B-1443-ansicht-als-kind-bonusbereich.md). Empfehlung beim Grillen: **kein** folgenloses Öffnen – eine Truhe, die nur „simuliert“ wird, zeigt dem Vater eine Zufallsbelohnung, die es nicht gibt; die Lesesicht (Wartend, Serie) genügt und ist seit B-1442 schon da. Damit würde die Story **verworfen** statt gebaut, sobald der Vater das bestätigt.

## Verlauf

- **2026-12-15** — angelegt in Spur g beim Teilen von B-1443; Empfehlung: verwerfen.

## Entscheidungen (Spur d, 2026-12-17)

1. **Verworfen, wie in der Story empfohlen.** Begründung: eine nur simulierte Truhe zeigt dem Vater eine Beute, die das Kind nie sieht – schlimmer als eine gesperrte Truhe. Die Truhe bleibt in der Ansicht gesperrt (Hinweis „In der Ansicht als Kind nicht verfügbar“), ihre Lesesicht (wartend, Serie) steht. Kosten: der Vater kann die Truhen-Animation nicht vorab sehen; dafür gibt es das Kind.

## Verlauf (Fortsetzung)

- **2026-12-17** (Nachtlauf d) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Am Code nachgeprüft: `SohnHome.tsx` sperrt die Truhe in der Ansicht (`disabled` bei `ansicht` plus `AnsichtGesperrt`), Lesesicht unberührt. `status: verworfen`.
