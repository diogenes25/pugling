---
tags: [typ/story, status/idee, bereich/lernstand, rolle/supervisor]
aliases: []
status: idee
prio: P3
art: Aufräumen
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-h.md
unverifiziert: true
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1480 · Vater-Lernstand: „Einzelheiten“ nennt das Wort nicht

`frontend/src/vater/VaterLernstand.tsx:253-254`: In der Wort-Tabelle des Lernstands trägt jede Zeile einen Knopf „Einzelheiten“/„Schließen“ mit
`aria-expanded`, aber ohne Wort im Namen. Ein Screenreader hört die Zeilen in der Elementliste nicht auseinander – dasselbe Muster wie
[B-1244](B-1244-wortliste-loesung-zeigen-knopfname.md) auf der Sohn-Seite. Auf der Vater-Seite ist kein Wort geheim; der Name dürfte das Wort nennen.

Bewusst nicht in B-1244 mitgenommen: das Sprint-Ziel (Sohn-Wortliste) war ohne diese Fläche erreicht.

## Verlauf

- **2026-12-02** — angelegt im Nachtlauf h (🟢-Hinweis des `frontend-reviewer` zu B-1244).
