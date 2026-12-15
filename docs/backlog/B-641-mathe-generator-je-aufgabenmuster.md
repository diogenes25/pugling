---
tags: [typ/story, status/verworfen]
aliases: []
status: verworfen
prio: P3
art: Wunsch
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: "Chat mit dem Vater, 2026-11-17 (Mathe in die App; Material raw/Math/lambacher-schweizer-9-sh-pugling/md)"
unverifiziert: true
grund: >
  Geteilt am 2026-12-15 in B-5101, B-5102, B-5103 (Teilen-Mechanismus; Zuschnitt in den Entscheidungen unten).
ersetzt_durch: [B-5101, B-5102, B-5103]
---

# B-641 · Mathe-Generator: Leitner je Aufgabenmuster statt je Aufgabe

Mathe ist Können, kein Merkstoff: wird eine feste Aufgabe per Leitner wiederholt, merkt sich das Kind „2 und 3“
statt des Verfahrens. Das Leitner-Atom soll deshalb das **Aufgabenmuster** sein (x² = e, x² − dx = 0, Vieta mit
ganzzahligen Lösungen, pq-Formel, „keine Lösung“), mit jedes Mal frischen Zahlen – rückwärts aus den Lösungen
erzeugt, damit sie glatt bleiben. Heute erzeugt `ArithmeticDrill` nur Grundrechenarten und hat keine einzeln
adressierbaren Inhalte (`ItemsOf` ist leer); er scheint nur am Katalog-Endpunkt spielbar, nicht in einer
Plan-Position – **ungeprüft**. Der große Schritt ist, generierte Typen in Positionen spielbar zu machen. Erst sinnvoll,
wenn B-640 zeigt, dass Mathe in der App angenommen wird.

## Verlauf

- **2026-11-17** — angelegt (Quelle: Konzept „Mathe in die App" aus dem Chat, Lambacher Schweizer 9, Kapitel IV).
- **2026-12-14** — Nachtlauf 2/D (Sonnet): nachgeprüft, nicht gebaut. Die Story ist faktisch XL (generierte Typen in Positionen spielbar machen = Eingriff in Positions-Spiel, Leitner-Atom, Server-Manifest) und hängt an B-640 (Annahme von Mathe in der App, nicht belegt). Beim Schätzen zu teilen: (a) Muster-Atom im Leitner, (b) Generator je Muster, (c) Spielbarkeit in Positionen. Nach Freigabe 3 im Nachtlauf nicht gebaut.
- **2026-12-14** — Nachtlauf 3/d: erneut nachgeprüft, nicht gebaut; Befund aus 2/D gilt (XL, hängt an B-640).
- **2026-12-15** — Nachtlauf Runde 4, Spur C: nachgeprüft, nicht gebaut (Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten). **Entscheidung 1:** B-641 bleibt `idee`, weil seine Voraussetzung B-640 (Annahme von Mathe durch das Kind) ein Beobachtungsurteil ist, das kein Nachtlauf fällen kann; vorher zu bauen hieße einen XL-Typ auf Verdacht zu errichten. Kosten: Mathe bleibt Rechen-Drill, bis der Vater B-640 bestätigt. Zuschnitt steht oben (Teilen beim Schätzen).
- **2026-12-15** — Fortsetzung Spur C (Auftrag des Koordinators: bauen), erneut nachgeprüft, **nicht gebaut** (Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten). **Entscheidung 2:** B-640 ist inzwischen durch B-710–B-712 ersetzt und abgenommen (der Typ „Gleichung lösen“ steht), aber „Mathe wird vom Kind angenommen“ ist weiter unbeobachtet – die Story nennt genau das als Bedingung, und `unverifiziert: true` gilt weiter. Der Bau ist XL (neues Leitner-Atom je Aufgabenmuster bzw. neuer Typ mit geführten Schritten, Eingriff in Spielbarkeit der Positionen und Server-Manifest) und im selben Zug mit Spur E/Üben an derselben Fläche nicht sicher. Kosten: Mathe bleibt Rechen-Drill plus Gleichungs-Typ. Zuschnitt für den Bau steht in der Story (Teilen beim Schätzen); er braucht eine Sitzung mit Plan-Kenntnis und die Bestätigung des Vaters, dass Mathe läuft.

## Entscheidungen

*Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten.*

1. **Die Bedingung „B-640 beobachtet“ entfällt als Sperre für das Schneiden**, nicht für das Bauen: der Typ „Gleichung lösen“ steht (B-710–B-712), und Zuschnitt auf Papier kostet nichts. Ob das Kind Mathe annimmt, bleibt ein Beobachtungsurteil des Vaters und gehört zur Abnahme von Teil 1, nicht davor.
2. **Geteilt in drei Stories** (Teilen-Mechanismus, die Gründe stehen oben): [B-5101](B-5101-generierte-typen-in-positionen-spielbar.md) Spielbarkeit generierter Typen in Positionen (Voraussetzung für alles), [B-5102](B-5102-leitner-atom-aufgabenmuster.md) Leitner-Atom je Aufgabenmuster, [B-5103](B-5103-generator-je-aufgabenmuster.md) Generator je Muster (rückwärts aus glatten Lösungen). Reihenfolge 5101 → 5102 → 5103; jede einzeln abnehmbar. Kosten: drei Stories statt einer, dafür keine XL im Nachtlauf.
3. Nicht heute gebaut: 5101 verlangt das Positions-Spiel zu öffnen – dieselbe Fläche wie Spur E, und ohne Nachlesen der Itemmodelle (`ItemsOf` leer) ist die Größe nur geraten.

## Verlauf (Fortsetzung)

- **2026-12-15** — Nachtlauf Runde 4, Spur f (Sonnet): Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten. Geteilt in B-5101/B-5102/B-5103 (Entscheidungen 1–3), nicht gebaut.
