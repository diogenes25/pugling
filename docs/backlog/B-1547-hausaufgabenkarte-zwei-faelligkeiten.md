---
tags: [typ/story, status/abgenommen, bereich/hausaufgaben, bereich/frontend, rolle/student]
aliases: [Hausaufgabenkarte zwei Fälligkeiten]
status: abgenommen
prio: P3
art: Wunsch
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-04.md
grund: ""
ersetzt_durch: []
---

# B-1547 · Die Hausaufgaben-Karte nennt zwei Fälligkeiten nebeneinander

Gesehen am 2026-12-04 in Friedrichs Sohn-App: „Mathematik: S.86 Nr. 9 f,g,h und S.86 Nr.13 zu Ende – **fällig 09.12.**“,
darunter das Schild „**fällig 4.12.**“ und „Sonst −2 Münzen“.

Beides ist so gewollt ([B-1260](B-1260-taeglicher-hausaufgaben-import-aus-webuntis.md), Entscheidung des Vaters
2026-11-30: je Fach eine Hausaufgabe, fällig heute, jede Zeile mit ihrer WebUntis-Fälligkeit). Für das Kind liest es sich
aber wie ein Widerspruch – welches Datum gilt, und warum kostet heute etwas, das erst am 9. fällig ist?

Ansatz: das Schild sagt, was heute verlangt ist („heute abhaken“), die Zeile sagt „in der Schule fällig 09.12.“.
Nur Wortlaut; die Regel bleibt.

## Entscheidungen

1. **Nur Wortlaut: Schul-Zeilen tragen das Schild „heute abhaken“ (bei künftigem `dueOn` „abhaken bis …“), Handaufgaben behalten „fällig“.** Begründung: Die Schulfrist steht schon im WebUntis-Text; das Schild soll nur sagen, was heute verlangt ist. Kosten: Der Knopfname trägt weiter „fällig <dueOn>“ (eindeutig je Zeile), sichtbares Schild und Name sagen Verschiedenes – zulässig, der sichtbare Text steht vorn.

## Verlauf

- **2026-12-04** — angelegt im PM-Loop (Rollengang Sohn an der Kopie).
- **2026-12-14** — Nachtlauf C: Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Gebaut (`fristText`, i18n de/en), Rollengang als Komponententest (Ersatz, kein Browser). `frontend-reviewer`: 🟢 überfällige Schul-Zeile ungetestet → nachgezogen. Rote Probe: `fristText` immer „fällig“ → 1 von 18 Tests fällt (erwartet ≥1, gemessen 1). **abgenommen**.
