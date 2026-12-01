---
tags: [typ/story, status/idee, bereich/qualitaet, rolle/student]
aliases: [Warteschlange Komponententests schärfen]
status: idee
prio: P3
art: Defekt
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-b.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1413 · Zwei Komponententests der Warteschlange fallen nicht für die Änderung, die sie nennen

Gefunden vom `frontend-reviewer` im Nachtlauf Spur b (B-220, 🟡 5), wegen des Fünfer-Zählers nicht mehr behoben.

## Ist-Stand am Code

`frontend/src/sohn/Warteschlange.test.tsx`:

- „behält die Reihenfolge des Servers“ prüft nur `bekannteEintraege` (ein reiner Filter); ein `.sort` in `Warteschlange`
  bliebe grün.
- „führt Pflicht und Karten in den Weg ihrer Position“ deckt nur `kind: "duty"`; ein Link nur für Pflichten bliebe grün,
  und `setPlanId` beim Tippen wird nie geprüft.

## Was zu tun ist

Zwei Zeilen in umgekehrter Preis-Reihenfolge rendern und die Reihenfolge der `listitem` prüfen; einen `cards`-Eintrag mit
`positionId` ergänzen und per `fireEvent.click` einen `setPlanId`-Spion prüfen (Vorbild `tagessichtWeg.test.tsx`).
Danach die Mutantenprobe für B-220 fahren – die Backend-Fälle stehen als Tabelle im `## Verlauf` von B-220,
Frontend: Reihenfolge, unbekannte Art, Link je Art, „freiwillig“, Frist je Fall.

## Verlauf

- **2026-12-03** — angelegt (Review-Fund zu B-220, Nachtlauf Spur b; Lauf nach Zähler > 5 beendet).
