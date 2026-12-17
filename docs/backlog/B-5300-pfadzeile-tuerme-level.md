---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student]
aliases: []
status: abgenommen
prio: P3
art: Wunsch
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: "B-5202 (Nachtlauf 2026-12-16, Spur turm)"
unverifiziert: false
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-5300 · Pfad-Zeile „Türme: x von y Level“ im Kinder-Web

Gegenstück im Frontend zu [B-5202](B-5202-tagesmission-pflicht-level.md): `PositionStatus.levelsRequired/levelsPassed` (additiv, steht im Vertrag) zeigt die Pfad-Zeile eines Vokabel-Knotens in `SohnHome.tsx` nur bei `levelsRequired > 0`. Nur TS-Typ, Komponente, Übersetzung, Test; keine Backend-Änderung.

## Verlauf

- **2026-12-16** — angelegt, weil die Oberfläche am Kinder-Web hängt, das in dieser Nacht eine andere Spur anfasst.

## Entscheidungen (Spur d, 2026-12-17)

1. **Eine Zeile unter dem Knoten** („Türme: x von y Level“, Klasse `pfad-level`, die Optik der Grund-Zeile) und derselbe Satz im Vorlesenamen des Knotens; nur bei `levelsRequired > 0`. Der Stand wird auf das Ziel gedeckelt (5 von 2 wird 2 von 2). Begründung: das Kind soll am Knoten sehen, was fehlt, ohne in die Pflicht zu tippen. Kosten: eine Zeile mehr unter manchen Knoten.
2. Godot-Teil bleibt B-5216 (Handy), nicht angefasst.

## Verlauf (Fortsetzung)

- **2026-12-17** (Nachtlauf d) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Am Code nachgeprüft: Vertrag trägt `levelsRequired/levelsPassed` (contract.ts), im Frontend kein Treffer. Gebaut: `SohnHome.tsx` Knoten, `pfad.levels` de/en, Test in `SohnHome.test.tsx`. Rote Probe: Bedingung `> 0` → `>= 0`: 2 von 30 Tests rot (der neue und ein bestehender). 30/30 grün, `tsc -b` sauber. Abnahme nach Review am Lauf-Ende.

## Godot-Folgestory

Der Godot-Teil von B-5216 (Eintrag „Freies Spiel“ mit Id −1 in Wortwahl, Handy-Probe) bleibt: **ungeprüft, braucht Handy** – siehe B-5216, Abschnitt Verlauf.

- **2026-12-17** (Nachtlauf d, Abnahme) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Review: frontend-reviewer ohne Fund (a11y: Zeile `aria-hidden`, im Vorlesenamen des Knotens; Tests je Fall rot gemessen). Rollengang: kein Browser im Lauf, Ersatz sind die Integrationstests bzw. Komponententests dieser Story (benannt oben); Nachprüfung am echten Kind-/Vater-Web bleibt dem Morgen.
