---
tags: [typ/story, status/idee, bereich/katalog, rolle/creator, lerntechnik/birkenbihl]
aliases: []
status: idee
prio: P3
art: Aufräumen
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: "pugling-reviewer zu B-648, Nachtlauf C 2026-11-29 (🟢, ohne Zählung zurückgestellt)"
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1221 · Birkenbihl-Verankern legt Dubletten an (Großschreibung, Artikel)

Das Verankern aus [B-648](B-648-birkenbihl-jedes-wort-eine-vokabel.md) (`BirkenbihlController.NormalizeConfigAsync`,
`ConfirmFormAsync`) speichert das Wort so, wie es im Text steht. Ein Satzanfang „Dogs" wird zum Eintrag „Dogs"/„Hunde"
(so legt es `BirkenbihlExerciseTests.Anlegen_Und_Ersetzen_Verankern_Woerter_Mit_Glosse` selbst an), und ein von Hand
geschriebenes „ville"/„Stadt" entsteht neben „la ville"/„die Stadt" als zweiter Eintrag mit Wortart `Other`.

Dazu zwei kleine Funde aus demselben Review:

- `laden.py` vergleicht beim Wiederverwenden eines Eintrags `baseFormId` nicht; dass ein gebeugtes Verb seine Grundform
  bekommt, hängt daran, dass der `verb`-Vergleich zufällig nie gleich ist.
- `ConfirmFormAsync` vergleicht SQLite-`lower()` (nur ASCII) mit `ToLowerInvariant`; ein „Était" verfehlt die erste
  Abfrage, idempotent bleibt es nur über `GetOrCreate` bei gleicher Glosse.

## Offene Frage

Soll das Verankern die Schreibweise falten (Satzanfang klein, Artikel weg) oder den gefalteten Treffer der Suche nehmen,
und wer entscheidet bei einem Eigennamen?

## Verlauf

- **2026-11-29** — angelegt aus dem Review von B-648 (Nachtlauf C), bewusst nicht im Sprint: das Sprint-Ziel hält ohne.
