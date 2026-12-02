---
tags: [typ/story, status/in-arbeit, bereich/katalog, rolle/creator, lerntechnik/vokabeln]
aliases: []
status: in-arbeit
prio: P3
art: Defekt
groesse: S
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

## User Story

Als **Creator** möchte ich, dass ein abgewiesener Eintrag im Sammel-PATCH unverändert bleibt. **Damit** stimmt die Meldung
„Fehler“ mit dem gespeicherten Stand überein, und ein Lader wie `laden.py` kann sich auf sie verlassen.

## Ist-Stand am Code

Gemessen am 2026-12-02 (Nachtlauf c, Stand 91c55e90): `VocabularyStoreController.UpdateCoreAsync` setzt Wort, Übersetzung,
Wortart usw. an der verfolgten Entität und prüft danach erst `baseFormKey`. Bei „eigene Grundform“ und „Schlüssel
unbekannt“ kehrt es mit Fehler zurück, ohne `SaveChanges`. `UpdateBatch` ruft es für jeden Eintrag über denselben Kontext
auf, und das `SaveChanges` des nächsten Eintrags speichert die halbe Änderung mit. Die Artikel-Prüfung (B-647) steht
schon vor jeder Änderung. Rote Probe (`VocabularyBatchPatchTests`, beide Fälle): `:37` erwartet „nicht neu“, gemessen „neu“.

## Entscheidungen

*Autonom gegrillt (Nachtlauf c, `art: Defekt`, Freigabe 1).*

1. **Alle Prüfungen vor der ersten Änderung:** Die Grundform wird aufgelöst, bevor die Entität angefasst wird. Kosten: keine;
   die Reihenfolge der Meldungen bleibt (Artikel, dann Grundform).

## Akzeptanzkriterien

1. Ein Batch-Eintrag mit eigenem bzw. unbekanntem `baseFormKey` meldet `Error`. Wort und Übersetzung bleiben unverändert,
   auch wenn ein späterer Eintrag desselben Batches speichert. Der spätere Eintrag wird angewendet. Rot: Die Prüfung steht
   wieder nach den Zuweisungen.

## Schätzung

**S**, `wo: backend`, keine Migration, kein Vertragsbruch. Testweg: `VocabularyBatchPatchTests` (Theorie, zwei Fälle).

## Verlauf

- **2026-11-29** — angelegt aus dem Review von B-647 (Nachtlauf C); vorbestehend, nicht im Diff des Sprints.
- **2026-12-02** — ausformuliert, autonom gegrillt (Defekt, Freigabe 1), geschätzt und gebaut im Nachtlauf c (Sprint 1b):
  `UpdateCoreAsync` löst die Grundform vor der ersten Änderung auf. Rote Probe `VocabularyBatchPatchTests`, beide Fälle an
  `:37`: erwartet „nicht neu“, gemessen „neu“. Nach dem Fix grün; der Filter `VocabularyStore|VocabularyBatchPatch` ist grün.
