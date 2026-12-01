---
tags: [typ/story, status/idee, bereich/doku, rolle/supervisor]
aliases: [Einzug in der Doku]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: doku
migration: ""
vertragsbruch: ""
quelle: "Nachschau zu B-1302, 2026-12-01"
unverifiziert: false
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1302]
---

# B-1303 · Wiki, Tutorial und Domänen-Doku kennen den Einzug nicht und nennen die alten Regeln

B-1302 hat `POST supervisor/children/{id}/points` verschärft (Betrag ≠ 0 und −1000…1000, Pflicht-Grund bei einem Abzug,
Stamp-Bump) und das Konto-Formular zu „Verschenken / Einziehen" gemacht. Die Doku beschreibt weiter nur das Verschenken, ohne
Grenze und ohne Einzug; der Commit hat keine dieser Stellen angefasst.

## Ist-Stand am Code

(Gelesen am 2026-12-01 gegen `main` bei `5fa76262`.)

- `wiki/05-punkte-und-bonus.md:354-371`: Abschnitt „Verschenken (Vater → Kind …)", spricht vom „Verschenken"-Dialog unter
  `/vater/konto` und sagt „zwei vater-getriebene Münz-Bewegungen: der Malus zieht ab, das Verschenken gibt dazu" (`:371`). Der
  Einzug, die Grenze −1000…1000 und der Pflicht-Grund fehlen.
- `docs/tutorial-supervisor.md:503-522` und `:592`: „Manuelle Punkte & Verschenken", Frontend als „Verschenken"-Dialog; keine Grenze,
  kein Pflicht-Grund beim negativen Betrag. Das Tutorial gilt als verifiziert (Skill `supervisor`), nennt aber ein Verhalten, das
  die API jetzt mit `400` ablehnt (negativer Betrag ohne Grund).
- `backend/Pugling.Api/CLAUDE.md:170`: „Verschenken gibt dazu … Druckventil gegen Malus-Schulden"; der Einzug als dritte
  vater-getriebene Bewegung fehlt.
- `.claude/skills/supervisor/SKILL.md:66`: Beispiel `{"amount":30,"reason":"…"}` ohne Hinweis auf Grenze und Pflicht-Grund beim Abzug.

## Die echte Lücke

Vier Stellen nachziehen: Einzug (negativer Betrag, `Manual`), Grenze, Pflicht-Grund, Schuld erlaubt, Name des Formulars. Es gibt kein
Tor, das ein Doku-Wort gegen den Endpunkt hält; ein Regressionstest ist hier nicht möglich, „fertig" heißt alle vier Stellen gelesen und
gegen den Endpunkt gehalten (`markdownlint` grün).

## Verlauf

- 2026-12-01 · angelegt aus der Nachschau zu B-1302 (Fund 1), Stellen mit Zeile belegt.
