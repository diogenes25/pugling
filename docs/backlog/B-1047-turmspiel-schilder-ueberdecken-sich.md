---
tags: [typ/story, status/verworfen, bereich/turmspiel, rolle/student]
aliases: [Turmspiel-Schilder und HUD überlappen]
status: verworfen
prio: P2
art: Defekt
groesse: ""
wo: "game"
migration: ""
vertragsbruch: ""
quelle: "Emulator-Runde 2026-11-28 (2400×1080 quer), Bildschirmfotos der Sitzung"
grund: "geteilt: Bündel aus vier Schild-Befunden (B-1811, Defekt), der Banner-Reihenfolge und der Zielstick-Ecke (B-1812, B-1813, beide Frage)"
ersetzt_durch: [B-1811, B-1812, B-1813]
entgangen_bei: []
nachgeschaut: ""
---

# B-1047 · Turmspiel: Schilder, HUD und Banner überdecken sich und den Helden

Im Lauf liegen Anzeigen übereinander, sodass Wörter nicht zu lesen sind:

- Das Schild des Turms, an dem der Held steht (volle Bedeutung, z. B. „antworten (auf); erwidern, entgegnen“),
  liegt **über dem Helden** und seinen Schuss-Balken.
- Der Pause-Knopf oben rechts verdeckt ein Turmschild („ein Koffer“).
- Das HUD oben links (Welle/Punkte/Burg/Wörter, Lager) liegt über Turmschildern.
- Wortschilder liegender Bücher überdecken einander und Turmschilder („un sandwich“ unter „etw. lassen“).
- Das große Wellen-Banner liegt über Turmschild und Held; zwei Meldungen stehen zugleich („Turm steigt auf Stufe 2!“
  über „Welle 2 geschafft!“), dazu die Aufheben-Liste.
- Der Zielstick liegt in der Ecke über der Burg.

**Am Code:** `Overlay._draw` (`game/ui/overlay.gd`) zeichnet jedes Schild an seiner projizierten Stelle, ohne die
anderen zu kennen; Banner und Meldezeile kommen aus `LevelControls`.

**Richtung:** Schilder am Bildschirmrand und an HUD/Knöpfen abweisen, überlappende Schilder auseinanderschieben,
das Schild am Helden über den Turm statt über den Helden setzen, Banner nacheinander statt gleichzeitig.

## Verlauf

- **2026-11-28** — Idee aufgenommen aus der Emulator-Runde.
- **2026-12-12** (Nachtlauf d 2026-12-13) — geteilt nach „Teilen und Zusammenlegen“ (Freigabe 3): die Punkte 1–4
  (Schilder über Held, Pause-Knopf, HUD, einander) sind ein Defekt mit einer gemeinsamen Ursache in
  `game/ui/overlay.gd` → [B-1811](B-1811-turmspiel-schilder-weichen-einander-und-hud-aus.md). Punkt 5 (zwei
  Meldungen zugleich) braucht eine Vorrang-Regel → [B-1812](B-1812-turmspiel-banner-und-meldezeile-zugleich.md)
  (`Frage`). Punkt 6 (Zielstick über der Burg) stößt an die Entscheidung des Vaters zur Zielstick-Ecke →
  [B-1813](B-1813-turmspiel-zielstick-ueber-der-burg.md) (`Frage`).
