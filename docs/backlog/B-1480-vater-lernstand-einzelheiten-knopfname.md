---
tags: [typ/story, status/abgenommen, bereich/lernstand, rolle/supervisor]
aliases: []
status: abgenommen
prio: P3
art: Aufräumen
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-h.md
unverifiziert: true
grund: ""
ersetzt_durch: []
nachgeschaut: "2026-12-11"
wartet_auf: ""
---

# B-1480 · Vater-Lernstand: „Einzelheiten“ nennt das Wort nicht

`frontend/src/vater/VaterLernstand.tsx:253-254`: In der Wort-Tabelle des Lernstands trägt jede Zeile einen Knopf „Einzelheiten“/„Schließen“ mit
`aria-expanded`, aber ohne Wort im Namen. Ein Screenreader hört die Zeilen in der Elementliste nicht auseinander – dasselbe Muster wie
[B-1244](B-1244-wortliste-loesung-zeigen-knopfname.md) auf der Sohn-Seite. Auf der Vater-Seite ist kein Wort geheim; der Name dürfte das Wort nennen.

Bewusst nicht in B-1244 mitgenommen: das Sprint-Ziel (Sohn-Wortliste) war ohne diese Fläche erreicht.

## Entscheidungen

1. **Alle fünf Aufklapp-Knöpfe** der Ansicht (Wort-Einzelheiten, Verlauf je Vorkommen, Units je Fach, Übungen je Unit, Wörter
   je Übung) bekommen den Namen „<sichtbarer Text>: <Gegenstand>“. Begründung: Label in Name (WCAG 2.5.3) – das Gesprochene
   beginnt mit dem Sichtbaren, Sprachsteuerung trifft weiter. Kosten: Bestandstests, die den Knopf exakt per Name suchen.
2. **Eine Formel im Gegenstand heißt „Formel“** (`spokenMath`), wie in der Arcade. Kosten: zwei Formel-Wörter heißen gleich.

## Akzeptanzkriterien

1. Der Wort-Knopf heißt „Einzelheiten: <Wort>“ bzw. „Schließen: <Wort>“. *Rot, wenn:* der Name wieder nur „Einzelheiten“ ist.
2. Verlauf-, Units-, Übungen- und Wörter-Knopf nennen ihren Gegenstand. *Rot, wenn:* einer davon ohne Gegenstand heißt.
3. Ein Formel-Wort heißt „Einzelheiten: Formel“, kein LaTeX im Namen. *Rot, wenn:* `spokenMath` fehlt.

## Schätzung

- **Größe XS**, `wo: frontend`, keine Migration, kein Vertragsbruch. Testweg: `VaterLernstand.namen.test.tsx`, Mutante je Knopf.

## Verlauf

- **2026-12-02** — angelegt im Nachtlauf h (🟢-Hinweis des `frontend-reviewer` zu B-1244).
- **2026-12-10** — Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-10-c.md)): am Code bestätigt, auf alle fünf
  Aufklapp-Knöpfe der Ansicht erweitert; allein gegrillt (Aufräumen), geschätzt XS.
- **2026-12-10** — gebaut und **abgenommen** im Nachtlauf Spur c, Sprint 1. AK 1 → `VaterLernstand.namen.test.tsx`
  „Einzelheiten“ (Mutante L1 rot); AK 2 → „Verlauf“, „Fach, Unit …“ (L2, L4, L5, L6 rot); AK 3 → „Formel im Knopfnamen“ (L7
  rot). Vorhergesagte Bestandstests `VaterLernstand.test.tsx:214/215/219/220/304/305/310` angepasst, sonst keine. Rollengang
  maschinell: E2E `schwache-woerter-zuweisen`, `responsive-vater` passed.
- **2026-12-11** — nachgeschaut im Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-11-c.md)): Alle fünf Aufklapp-Knöpfe über `knopfName` (`VaterLernstand.tsx:262/322/394/430/462`), je mit exaktem Namen im Test; kein weiterer Aufklapp-Knopf in der Ansicht. Kein Befund.
