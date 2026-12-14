---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student]
aliases: []
status: abgenommen
prio: P3
art: Wunsch
groesse: S
wo: game
migration: nein
vertragsbruch: nein
quelle: Chat mit dem Vater, 2026-12-10 (Turmspiel-Wünsche)
unverifiziert: true
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1624 · Turmspiel: Lagerhaus ausbauen (5, 6 … Plätze)

Das Lagerhaus aus [B-1621](B-1621-turmspiel-lagerhaus-in-der-mitte.md) startet mit 4 Plätzen. Später soll es
ausbaubar sein, sodass 5, 6 und mehr Wörter dauerhaft liegen können. Offen ist der Auslöser: Wellen im Lauf, Gems,
richtige Wörter oder eine Schreibrunde wie beim Turm. Je nach Antwort gilt der Ausbau nur im Lauf (reines Spiel) oder
dauerhaft (Server, dann Migration).

## Ist-Stand am Code (2026-12-14)

- `WordStore` (`game/core/word_store.gd`) trägt `places` als Wert des Laufs (B-1621, Entscheidung 4), `_held` hat genau `places` Einträge; `position(index)` rechnet den Winkel aus `places` (`PI/4 + TAU * index / places`), die Ringweite aus `ring_radius(places, GAP)` mit `GAP = 2,4`.
- Gemessen: Ringradius bei 4/5/6 Plätzen **2,00 / 2,04 / 2,40**, bei 7 **2,77**, bei 8 **3,14** (`GAP / (2 sin(π/n))`, nie unter `RING_MIN 2,0`); `Balance.STORE_RADIUS` ist **2,5**. Bis 6 Plätze liegt der Ring also im Lagerkreis, ab 7 außerhalb.
- Bücher setzen ihre Lage beim Einlagern (`book.pos`) und `animate()` folgt `book.pos` jedes Bild: ein Umsetzen nach dem Ausbau ist eine Zuweisung.
- Es gibt seit B-1042 eine Lauf-Währung (`core/run_purse.gd`) und einen Kauf im Stehen beim Turm (`ui/controls.gd` `show_shop`).

## Entscheidungen

Entscheidet wie der Vater (Autonomer Modus), nach Empfehlung des Agenten:

1. **Auslöser sind die Skelettmünzen aus B-1042, nur im Lauf.** Damit ist es reines Spiel: keine Migration, kein Vertrag, kein Server. *Kosten:* jeder Lauf beginnt wieder mit vier Plätzen; ein dauerhafter Ausbau (Gems, Schreibrunde wie beim Turm) wäre eine eigene Story und bleibt dem Vater.
2. **Zwei Stufen: 5 und 6 Plätze, nicht mehr.** Begründung: bei 6 Plätzen liegt der Ring (2,40) noch im Lagerkreis (2,5), ab 7 (2,77) läge er außerhalb und die Wörter ließen sich nicht mehr einlagern. *Kosten:* „5, 6, … und mehr“ aus dem Wunsch ist bei 6 gedeckelt; mehr Plätze verlangen einen größeren Kreis und neue Kartenprüfung (`StorePlace.is_free` rechnet mit dem Radius).
3. **80 Münzen je Stufe** (der Turm-Ausbau kostet 60). Begründung: ein Platz hilft das ganze Lauf-Ende hindurch und Münzen sind knapp (Start 100). *Kosten:* die Zahl ist geschätzt, bis die Handy-Runde zeigt, wie schnell der Beutel wächst.
4. **Gekauft wird im Lager stehend:** ein Knopf „Lager +1 Platz  80“ links unter dem HUD (dieselbe Stelle wie die Turm-Kaufliste; Lager und Türme liegen nie zugleich in Reichweite, `StorePlace.TOWER_CLEARANCE`). Bei zu leichtem Beutel grau, nach der zweiten Stufe weg. *Kosten:* keine.
5. **Beim Ausbau rücken die eingelagerten Wörter auf die neuen Plätze** (der Ring bleibt gleichmäßig); die Platznummer jedes Wortes bleibt, der freie Platz wird angehängt. *Kosten:* die Wörter springen einmal.

## Akzeptanzkriterien (final)

1. Im Lager stehend mit mindestens 80 Münzen: ein Kauf macht aus 4 Plätzen 5, danach 6; dann kein Knopf mehr.
2. Der Kauf nimmt 80 Münzen (Beutel sinkt genau um 80); zu leichter Beutel: nichts geschieht, nichts wird abgebucht.
3. Belegte Plätze bleiben belegt (gleiche Platznummer, gleiches Wort), der neue Platz ist frei und nimmt das nächste Wort; die Anzeige sagt „Lager n/5“ bzw. „n/6“.
4. Alle Bücher im Lager liegen nach dem Ausbau auf ihrer Ringposition (Abstand ≥ `GAP` zueinander, innerhalb `STORE_RADIUS`); Regeltest auf `WordStore`, Smoke im Level.

## Schätzung

S, `wo: game`, keine Migration.

## Verlauf

- **2026-12-10** — als Idee angelegt; der Vater weiß den Auslöser noch nicht.
- **2026-12-10** — Hinweise aus dem Review von B-1621 (Sprint 203), für den Bau: `WordStore.places` wird nur beim
  Aufbau gesetzt, ein Ausbau im Lauf braucht ein `grow()`, das freie Plätze anhängt, ohne belegte zu verschieben. Der
  Ring wächst mit der Platzzahl: bei 8 Plätzen läge er mit Radius 3,14 außerhalb von `STORE_RADIUS` (2,5), dann muss
  der Lagerkreis mitwachsen und `StorePlace.is_free` den größeren Kreis prüfen (Abstände zu Weg, Türmen, Start).

- **2026-12-14** (Nachtlauf 2/A) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Auftrag der Eltern-Sitzung `local_152e7a32…`, Dialog des Nutzers 2026-12-14; Spur A Turmspiel). Der Auslöser („Vater weiß ihn noch nicht“) ist nach Empfehlung entschieden: Skelettmünzen aus B-1042; Front-Matter berichtigt (`wo: game` statt `frontend`, `migration: nein`, `vertragsbruch: nein`, `wartet_auf` leer); Entscheidungen 1–5, am Code gemessen (Ringradius 2,40 bei 6 Plätzen, 2,77 bei 7). `idee` → `gegrillt` → `geschaetzt` (S).
- **2026-12-14** (Nachtlauf 2/A) — gebaut und abgenommen: `WordStore.can_grow()/grow()`, `WordBooks.grow_store()` (Bücher rücken auf den neuen Ring), `Balance.STORE_MAX_SLOTS 6`/`STORE_PLACE_PRICE 80`, Knopf „Lager +1 Platz  80" (`Controls.show_store_grow`), `Level.buy_store_place`, Ereignis `store_grown`.
  - AK 1–4 → Regeltests (2 neue in `test_word_book.gd`; Proben `places += 2` → 1 rot, `STORE_MAX_SLOTS 7` → 1 rot, am benannten Fall) und Smoke `_store_grow` (fern vom Lager kein Knopf; 4→5 für 80, Beutel 20, Bücher behalten Platz und liegen auf `slot_position`; grauer Knopf, Kauf mit 20 Münzen geht nicht; sechs Plätze Grenze; neuer Platz nimmt das nächste Wort). Mutanten alle rot am benannten Check: Umsetzen der Bücher entfernt, Abbuchung entfernt (Beutel 100 statt 20), `can_grow` immer wahr (7. Platz), Lager-Prüfung entfernt (Knopf/Kauf fern vom Lager).
  - Review gemeinsam mit B-1042 (Diff ohne B-1624, der Fund-Stand davor); Rollengang = Smoke, kein Handy.
