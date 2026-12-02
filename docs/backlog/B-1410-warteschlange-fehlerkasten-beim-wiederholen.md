---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/student]
aliases: [Warteschlange Fehler verschwindet beim Wiederholen]
status: abgenommen
prio: P3
art: Defekt
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-b.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1410 · Der Fehlerkasten der Warteschlange verschwindet beim Tippen auf „Nochmal versuchen“

Gefunden vom `frontend-reviewer` im Nachtlauf Spur b (B-220, 🟡 1), wegen des Fünfer-Zählers nicht mehr behoben.

## Ist-Stand am Code

`frontend/src/sohn/SohnHome.tsx` (Block „B-220“ nach `NeuLadenFehler`): Der Kasten rendert nur bei
`warteschlange.error && !warteschlange.data`. `reload` setzt `error = null` und `loading = true` sofort – Kasten und Knopf
hängen im Moment des Tippens aus, das `disabled={warteschlange.loading}` greift nie. Scheitert die Wiederholung, erscheint
der Kasten neu. `role="alert"` wird mit dem Inhalt eingehängt und darum unzuverlässig angesagt.

## Was zu tun ist

Dasselbe Muster wie `NeuLadenFehler` (B-216): ein stets vorhandener `<div role="alert">`, gefüllt über
`useGemerkterFehler(warteschlange.error, warteschlange.loading)` – am besten `NeuLadenFehler` um einen Textschlüssel
verallgemeinern. Rot-Probe: Komponententest, der nach dem Tippen auf „Nochmal versuchen“ den Kasten noch findet.

## Verlauf

- **2026-12-03** — angelegt (Review-Fund zu B-220, Nachtlauf Spur b; Lauf nach Zähler > 5 beendet).
- **2026-12-02** — ausformuliert, gegrillt (Defekt, autonom nach Freigabe 1: der Abschnitt „Was zu tun ist“ trägt die eine Reparatur), geschätzt (XS, frontend, keine Migration) und in-arbeit (Nachtlauf Spur b, Sprint 2).
- **2026-12-02** — abgenommen (Nachtlauf Spur b, Sprint 2): `tagessichtWeg.test.tsx` „behält den Fehlerkasten, während die Wiederholung lädt“; Mutante `useGemerkterFehler(fehler, laedt)` → `fehler` (SohnHome.tsx:452) → rot. Gebaut: `NeuLadenFehler` mit `text`-Prop, der Kasten der Warteschlange nutzt ihn – auch im Zweig ohne Plan. Frontend-Re-Review ohne Fund ab 🟡.
