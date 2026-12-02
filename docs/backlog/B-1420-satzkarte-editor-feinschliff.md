---
tags: [typ/story, status/idee, bereich/katalog, rolle/creator, lerntechnik/birkenbihl]
aliases: []
status: idee
prio: P3
art: Aufräumen
groesse: ""
wo: beides
migration: nein
vertragsbruch: nein
quelle: "frontend-reviewer und pugling-reviewer zu B-650, Nachtlauf c 2026-12-01 (🟢, ohne Zählung zurückgestellt)"
grund: ""
ersetzt_durch: []
wartet_auf: ""
unverifiziert: true
---

# B-1420 · Satzkarte: Feinschliff am Editor der Wort-für-Wort-Zeile

Vier 🟢-Hinweise aus den Reviews zu [B-650](B-650-vokabel-im-satz-birkenbihl-karte.md). Sie wurden bewusst nicht im
Sprint behoben, weil das Sprint-Ziel ohne sie hält.

- **Eine getippte Bedeutung löst die Speicherkarte schon beim ersten Zeichen** (`frontend/src/vater/GapDecodingEditor.tsx`,
  `setGloss`). Das passiert auch dann, wenn nur ein Großbuchstabe korrigiert wird. Zurück kommt die Karte nur über
  „Neu ermitteln“, und das überschreibt alle von Hand geschriebenen Bedeutungen. Ein Wort ohne Karte sperrt das Löschen
  der Vokabel nicht. Mögliche Wege: die Karte behalten, solange die Bedeutung ihrer Übersetzung gleicht, oder serverseitig
  verankern wie beim Birkenbihl-Typ (B-648/B-1221).
- **Die Lernsprache steht ohne Speicherschlüssel auf Englisch.** Ein französischer Lückentext ermittelt dann still keine
  Bedeutungen. Besser wäre ein Vorschlag aus der Sprache des Fachs oder der Reihe, sonst ein Hinweis bei null Treffern.
- **„Neu ermitteln“ überschreibt von Hand geschriebene Bedeutungen ohne Rückfrage.** `confirmAction` davor, wenn eine
  Bedeutung ohne Karte dabei ist.
- **`ClozeTextsController` (Lückentext-Speicher) nimmt `Gap.decoding` ohne Prüfung der Vokabel-Ids an.** Der Speicher wird
  nie gespielt, also ohne Folgen für das Kind; die Ids können aber ins Leere zeigen.

## Verlauf

- **2026-12-01** — angelegt aus den Reviews zu B-650 (Nachtlauf c, Sprint 1), ohne Zählung zurückgestellt.
- **2026-12-02** — ergänzt aus dem Re-Review (Sprint 1b): Jeder Tastendruck in „Lücke-Nr.“ baut den Wort-für-Wort-Editor
  neu auf (Schlüssel = Lückennummer) und setzt eine von Hand gewählte Lern- bzw. Bedeutungssprache zurück. Weg: die Sprachen
  eine Ebene höher halten (Zeile oder Dialog).
