---
tags: [typ/story, status/verworfen, bereich/turmspiel, rolle/student]
aliases: []
status: verworfen
prio: P2
art: Frage
groesse: ""
wo: frontend
migration: offen
vertragsbruch: offen
quelle: Sprint 203, Emulator-Rollengang bzw. Review am 2026-12-10 (docs/pm-sitzung-2026-12-10-turmspiel.md)
unverifiziert: false
grund: "Entscheidung nach Empfehlung (Autonomer Modus 2026-12-14): so lassen. Der Laufstick nimmt seit dem Review-Fix in Sprint 203 keinen Finger, der auf einem Knopf landet; die Knopf-Lage ist die Entscheidung des Vaters aus B-1620. Wiederöffnen, falls die Handy-Runde einen echten Fehlgriff zeigt."
ersetzt_durch: []
wartet_auf: ""
---

# B-1625 · Turmspiel: Auf breiten Handys ragen „geben“, „Verbessern“ und die Wortauswahl in die linke Hälfte

Seit B-1620 stehen die unteren Knöpfe eine Knopfbreite links von der Zielecke (Entscheidung des Vaters). Auf einem
Handy mit 2400×1080 ist das Spielfeld 1600 Punkte breit; dort liegt „geben“ bei x 670–970, „Verbessern“ bei
392–652 und die Wortauswahl aus B-1623 ab etwa x 570, also in der **linken** Hälfte, die dem Laufstick gehört.
Im Emulator (`pl-test`) sichtbar: die Auswahlzeilen beginnen bei x 850 von 2400.

Seit dem Review-Fix in Sprint 203 nimmt der Laufstick keinen Finger an, der auf einem Knopf landet; ein Tipp auf
„geben“ lässt den Ritter also nicht mehr weglaufen. Offen ist nur, ob der Vater die Knöpfe dort haben will oder
lieber näher an der Mitte, etwa in zwei Reihen. **Frage an den Vater:** So lassen oder umstellen?

## Entscheidungen

1. **So lassen.** Begründung: der gemeldete Schaden („Tipp auf ‚geben‘ lässt den Ritter weglaufen“) ist seit dem Review-Fix in Sprint 203
   behoben (`AimStick.on_button`, `game/ui/controls.gd:covers`); übrig bleibt nur die Optik auf breiten Handys, und die Lage der Knöpfe
   ist die ausdrückliche Entscheidung des Vaters aus B-1620 (eine Knopfbreite links der Zielecke). Zwei Reihen oder Verschieben kostete
   Daumenweg für den rechten Daumen und eine neue Layout-Regel für eine Beobachtung am Emulator, nicht am Handy.
   *Kosten:* auf Handys mit 2400×1080 ragt die Wortauswahl in die linke Hälfte; wer dort mit dem linken Daumen läuft, erreicht sie
   zufällig – belegt nur am Emulator, nicht am Gerät.

## Verlauf

- **2026-12-10** — angelegt aus Sprint 203; bewusst nicht im Sprint, weil das Sprint-Ziel ohne sie erreicht ist.
- **2026-12-14** (Nachtlauf A) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Auftrag aus der Eltern-Sitzung `local_152e7a32…`, im Dialog des Nutzers am 2026-12-14 erteilt; Spur A Turmspiel). Frage beantwortet: so lassen, `verworfen` (Ziel, kein Scheitern). Wiedereröffnen bei Befund aus der Handy-Runde.
