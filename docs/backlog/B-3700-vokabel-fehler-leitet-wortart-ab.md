---
tags: [typ/story, status/idee, bereich/training, bereich/backend, rolle/student]
aliases: [Wortart und Geschlecht ohne gepflegte Erklärung]
status: idee
prio: P3
art: Wunsch
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
quelle: Nachtlauf Spur e 2026-12-17, Ernte aus B-1565
unverifiziert: false
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-3700 · Vokabel-Fehler: Wortart und Geschlecht aus dem Vokabelspeicher ableiten, wenn keine Erklärung gepflegt ist

B-1565 zeigt nach einem Fehler die gepflegte Erklärung (Beispielsatz). Hat der Autor keine geschrieben – bei den Bestandsübungen der
Söhne fast überall –, bleibt das Blatt bei Wort und Lösung. Der Vokabelspeicher kennt Wortart (`PartOfSpeech`) und den Artikel
(`ArticleHint`); der Server könnte daraus eine Ersatzzeile bilden („Nomen, maskulin“).

Offene Fragen: Wortlaut deutsch/englisch (Produktinhalt oder Oberfläche?), nie die Lösung verraten (Artikel steckt oft in der
Lösung), Bestandstests mit `explanation: null` bei Vokabeln.

## Verlauf

- **2026-12-17** — angelegt (Nachtlauf Spur e, Ernte).
