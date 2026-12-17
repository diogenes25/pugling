---
tags: [typ/story, status/abgenommen, bereich/training, rolle/supervisor, rolle/student]
aliases: [Ansicht als Kind im Bonusbereich]
status: abgenommen
prio: P3
art: Wunsch
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: "B-1442, Entscheidung 5 (Grill-Runde 2026-12-02)"
unverifiziert: true
grund: ""
ersetzt_durch: []
wartet_auf: "B-1442"
---

# B-1443 · In der Ansicht als Kind lässt sich auch der Bonusbereich folgenlos spielen

[B-1442](B-1442-vater-sieht-als-sohn.md) macht Pflichtübungen und Tests in der Ansicht als Kind folgenlos spielbar. Den
Bonusbereich, also Mischrunde, Extra-Training, Turmspiel und Tagesbox, zeigt es nur und sperrt seine Startknöpfe
(Entscheidung 5). Diese Story öffnet ihn mit derselben Mechanik: die Endpunkte auf die Freigabeliste, ihre Läufe als
`Impersonated` markieren und rechnen, ohne zu buchen. Jeder Weg hat eigene Buchungen (Gems, Truhen, Turm-Fortschritt,
Box); das Turmspiel allein hat zehn schreibende Endpunkte.

## Verlauf

- **2026-12-02** — angelegt als Folge-Story von B-1442 (Entscheidung 5); wartet auf dessen Mechanik.
- **2026-12-14** — Nachtlauf 2/C: **nicht angefasst.** Zehn schreibende Turmspiel-Endpunkte plus Mischrunde, Extra-Training und Tagesbox, je mit eigenen Buchungen (Gems, Truhen, Turm-Fortschritt, Box), sind mehr als diese Spur trägt; ohne Handy-Gegenprobe des Turmspiels wäre die Abnahme blind. Empfehlung für das Grillen: Mischrunde und Extra-Training zuerst (gleiche Mechanik wie die Pflichtübung), Turmspiel und Tagesbox als eigene Stories.

## Entscheidungen (Spur g, 2026-12-15)

1. **B-1442 ist abgenommen**, die Vorbedingung gilt. Geteilt: Mischrunde + Extra-Training → [B-5203](B-5203-ansicht-als-kind-mischrunde-extra.md) (gegrillt), Turmspiel → [B-5204](B-5204-ansicht-als-kind-turmspiel.md), Tagesbox → [B-5205](B-5205-ansicht-als-kind-tagesbox.md) (Empfehlung: verwerfen). Begründung: die Wand verwirft nur Fremdes, ein eigener Lauf braucht je Weg eine Spalte `Impersonated`; Turmspiel hat zehn Endpunkte und braucht das Handy.

## Verlauf (Fortsetzung)

- **2026-12-15** — Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten. Geteilt statt gebaut (Migration, Tor und zwei Sprints passen nicht neben fünf Stories dieser Spur).
- **2026-12-16** (Nachtlauf 1b, Spur b) — Freigabe des Nutzers (Autonomer Modus) 2026-12-16, Entscheidung nach Empfehlung des Agenten: **nicht gebaut.** Geteilt bleibt geteilt (B-5203/B-5204/B-5205 tragen den Inhalt); eine eigene Spalte `Impersonated` je Weg und das Turmspiel mit zehn Endpunkten sind nicht „klein“, und das Turmspiel braucht die Handy-Gegenprobe. Die Story trägt nur noch die Verweise.

## Verlauf (Spur d)

- **2026-12-17** (Nachtlauf d) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Mischrunde und Extra-Training sind über B-5203 gebaut; die Story trägt weiter nur die Verweise: Turmspiel → B-5204 (idee, XL, Handy), Tagesbox → B-5205 (verworfen). Sie schließt, wenn B-5203 abgenommen ist.

- **2026-12-17** (Nachtlauf d, Abnahme) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Schließt mit B-5203; Rest in B-5204 (idee) und B-5205 (verworfen). Rollengang: kein Browser im Lauf, Ersatz sind die Integrationstests bzw. Komponententests dieser Story (benannt oben); Nachprüfung am echten Kind-/Vater-Web bleibt dem Morgen.
