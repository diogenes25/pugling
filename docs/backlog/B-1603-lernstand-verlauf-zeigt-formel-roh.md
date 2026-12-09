---
tags: [typ/story, status/idee, bereich/frontend, rolle/supervisor]
aliases: [Lernstand-Verlauf zeigt Formel roh]
status: idee
prio: P3
art: Defekt
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-09-d.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: [B-638]
wartet_auf: ""
---

# B-1603 · Der Antwort-Verlauf im Lernstand des Vaters zeigt eine Formel-Antwort roh

`frontend/src/vater/VaterLernstand.tsx:346` setzt die Antwort des Kindes als Zeichenkette in den Satz
`` · geantwortet „${h.givenAnswer}" `` – eine Formel-Antwort (`$\frac{1}{2}$`) steht dort als LaTeX. Die Ergebnisliste des
Testmodus (`ExercisePreviewModal.tsx:354`) setzt sie schon mit `MathText`. Vorschlag: `SatzMitFormel`/`MathText` wie dort.
Gefunden vom `frontend-reviewer` zu B-1510, außerhalb des Diffs; nicht mitgenommen, weil das Sprint-Ziel (Lücke und
Editor-Vorschau) ohne diese Stelle erfüllt ist.

## Verlauf

- **2026-12-09** — angelegt im Nachtlauf Spur d ([Protokoll](../pm-sitzung-2026-12-09-d.md)), Review-Fund 🟢 zu B-1510.
