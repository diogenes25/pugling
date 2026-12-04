---
tags: [typ/story, status/idee, bereich/frontend, rolle/student, rolle/supervisor]
aliases: [Tipp und Formel Feinschliff]
status: idee
prio: P3
art: Aufräumen
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-04-ijkl-merge.md
grund: ""
ersetzt_durch: []
---

# B-1543 · Feinschliff an Tipp-Knopf und Formel-Vorschau (Review-🟢)

Gefunden im Merge-Review der Nachtläufe i–l (2026-12-04, `frontend-reviewer`), an
[B-223](B-223-gestufte-hinweise-vor-der-antwort.md) und [B-1461](B-1461-formeln-im-vater-web.md).

1. Der Tipp-Knopf nennt die Kosten erst nach dem Abruf (`SohnPractice.tsx`). AK 8 von B-223 verlangt genau das; ein
   `aria-describedby` oder `title` mit `practice.hintCost` würde sie vorher nennen.
2. Scheitert der Abruf, fällt der Fokus auf `<body>` (der Knopf war `disabled`). Im `catch` den Fokus zurücksetzen.
3. `FormelVorschau` ohne `aria-describedby` an Lückentext, Anweisung, Lesetext und Schreibaufgabe
   (`vater/exerciseConfig.tsx:563-619`), anders als in `RowField`/`RepeatedTextFields`.
4. Die Lückentext-Vorschau „So sieht es das Kind:“ zeigt `{{1}}` roh, das Kind sieht die Lücken gesetzt.
5. `frontend/package.json` ohne `engines` (`node >= 22.12.0`, Grund B-1496), nur CI pinnt die Version.

## Verlauf

- **2026-12-04** — angelegt aus dem Merge-Review der Nachtläufe i–l (`frontend-reviewer`, 🟢 ×5).
