---
tags: [typ/story, status/ausformuliert, bereich/turmspiel, rolle/student]
aliases: [Lagerhaus, Wort-Lebensdauer]
status: ausformuliert
prio: P2
art: Wunsch
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: Chat mit dem Vater, 2026-12-10 (Turmspiel-Wünsche)
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1621 · Turmspiel: Lagerhaus in der Kartenmitte, abgelegte Wörter kürzer

## User Story

Als Kind möchte ich bis zu vier Wörter in ein Lagerhaus in der Mitte legen, wo sie **nie verschwinden**, damit ich
mir Wörter für später aufheben kann. Überall sonst abgelegte Wörter sollen kürzer liegen bleiben als heute, aber
länger als fallen gelassene.

## Ist-Stand am Code

- Drei Lebensdauern (`game/data/balance.gd:86-91`): fallen gelassen 30 s, abgelegt 90 s, eingelagert 300 s.
- Ein Lager gibt es schon: `store_spot` je Karte nahe der Burg (`game/data/level_def.gd:27-28`; Werte in
  `burgberg/flussfurt/lichtung/schlucht.tres`), Radius 2,5, **8** Plätze (`balance.gd:93-96`), Plätze in zwei Spalten
  (`game/words/word_books.gd:50-53`). Das Zelt ist ein Hindernis in `MapInfo` (`game/world/map_info.gd:14`).
- Ablaufen prüft `WordBook.expired()` (`game/words/word_book.gd:35-46`).

## Entscheidungen des Vaters (2026-12-10)

1. Das Lagerhaus steht in der **Kartenmitte**, abseits der Skelett-Wege; der Platz an der Burg entfällt.
2. **4 Plätze**, Wörter darin **verschwinden nie** (bis der Ritter sie herausholt).
3. Abgelegte Wörter: kürzer als 90 s, länger als 30 s.
4. Die Platzzahl wird später ausbaubar ([B-1624](B-1624-turmspiel-lagerhaus-ausbauen.md)) – hier nur als Wert
   vorbereitet, nicht fest verdrahtet.

## Akzeptanzkriterien (Entwurf)

1. Auf jeder der vier Karten steht das Lagerhaus mittig, nicht auf einem Weg, und der Ritter kommt von allen Seiten hin.
2. Eingelagerte Wörter laufen nie ab und blinken nicht.
3. Ein volles Lagerhaus (4) nimmt nichts mehr; das Wort wird daneben abgelegt (wie heute).
4. Abgelegte Wörter laufen nach dem neuen Wert ab; fallen gelassene bleiben bei 30 s.
5. Die Anzeige am Lagerhaus zeigt „belegt/Plätze“.
6. Level-Smoke: einlagern, lange warten, Wort ist noch da.

## Offene Punkte

- Wert für „abgelegt“: Vorschlag **60 s**.
- Zählen eingelagerte Wörter weiter **nicht** gegen `MAX_LOOSE_WORDS` (`word_books.gd:39-42`)? Vorschlag: ja, wie heute.
- Die bisherige Plätze-Anordnung (zwei Spalten à 4) passt für 4 nicht mehr – Anordnung für 4…8 Plätze festlegen.

## Verlauf

- **2026-12-10** — angelegt; Entscheidungen 1–4 vom Vater im Chat.
