---
tags: [typ/story, status/idee, bereich/katalog, rolle/creator, lerntechnik/vokabeln]
aliases: []
status: idee
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: "pugling-reviewer zu B-647, Nachtlauf C 2026-11-29 (vorbestehend)"
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1222 · `PATCH creator/vocabulary/batch` speichert einen abgewiesenen Eintrag halb mit

`VocabularyStoreController.UpdateCoreAsync` gibt die Fehler zu `baseFormKey` (eigene Grundform, unbekannter Schlüssel)
erst zurück, nachdem es die verfolgte Entität schon geändert hat (Wort, Übersetzung, Wortart …). Im Batch speichert das
`SaveChanges` des nächsten Eintrags diese halbe Änderung mit, obwohl der Eintrag als `Error` gemeldet wurde. Die
Artikel-Prüfung aus [B-647](B-647-vokabeln-vollstaendig-ladeweg-und-bestand.md) steht deshalb bewusst vor jeder
Änderung; die beiden älteren Prüfungen nicht.

Vermutete Probe: ein Batch aus `{ id: A, word: "neu", baseFormKey: "<A-eigener Schlüssel>" }` und `{ id: B, translation:
"x" }`; danach trägt A das Wort „neu", obwohl seine Zeile `error` meldet. Am Code reproduzieren, bevor gebaut wird.

## Verlauf

- **2026-11-29** — angelegt aus dem Review von B-647 (Nachtlauf C); vorbestehend, nicht im Diff des Sprints.
