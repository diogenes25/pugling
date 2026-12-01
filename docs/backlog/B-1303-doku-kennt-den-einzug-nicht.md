---
tags: [typ/story, status/ausformuliert, bereich/doku, rolle/supervisor]
aliases: [Einzug in der Doku]
status: ausformuliert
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

## User Story

Als **Entwickler** (und als Modell, das die Doku statt des Codes liest) möchte ich, dass Wiki, Tutorial und Domänen-Doku die
manuelle Buchung so beschreiben, wie der Endpunkt sie behandelt, damit niemand einen negativen Betrag ohne Grund schickt und
über das `400` stolpert oder den Einzug für eine Lücke hält.

## Ist-Stand am Code

(Gelesen am 2026-12-01 gegen den Stand `5fa76262` auf `main`; der Endpunkt gegen `ChildrenController.cs:375-413`.)

- **`wiki/05-punkte-und-bonus.md:354-371`**, Abschnitt „Verschenken (Vater → Kind, 🪙 Münzen **oder** 💎 Gems)": nennt
  `negativ = abziehen` nur in einer Klammer (`:357`), beschreibt den Zweck als Belohnung und Druckventil (`:366-367`), das Frontend als
  „Verschenken"-Dialog (`:368`) und fasst zusammen: „der **Malus** zieht Münzen ab (§2), das **Verschenken** gibt welche dazu" (`:371`).
  Fehlt: der Einzug als eigene Handlung, die Grenze −1000…1000, der Pflicht-Grund beim Abzug, dass das Konto dabei ins Minus darf.
- **`docs/tutorial-supervisor.md:503-522`** („Manuelle Punkte & Verschenken") und **`:592-597`**: `amount` negativ = abziehen
  (`:506`), alle Beispiele positiv und mit Grund, das Frontend als „Verschenken"-Dialog (`:522`). Keine Aussage ist falsch, aber
  Grenze, Pflicht-Grund und der Einzug im Formular fehlen; der Schuldenfall (`:520-522`) kennt nur den Malus als Ursache.
- **`backend/Pugling.Api/CLAUDE.md:169-171`**: „zwei vater-getriebene Münz-Bewegungen: der Malus … zieht ab, das **Verschenken** gibt
  dazu"; der Einzug als dritte Bewegung (vom Vater ausgelöst, ohne Lernbezug) steht nicht da, ebenso nicht Grenze und Pflicht-Grund.
- **Kein Fehler, nur gelesen:** `.claude/skills/supervisor/SKILL.md:66` (`{"amount":30,"reason":"…"}` → `Manual`) und
  `docs/REST/Supervisor.http:148-155` (positiver Betrag mit Grund) sind gültig und verlangen nichts. Der erste Entwurf dieser Story nannte
  das Skill-Beispiel als Fund und das Tutorial als „nennt ein Verhalten, das die API ablehnt"; beides war überzogen und ist hier berichtigt.
- **Kein Tor deckt das.** Es gibt keinen Test, der ein Doku-Wort gegen den Endpunkt hält (nicht gefunden in `ConventionGuardTests`,
  `DocsCaptureTests` fängt nur die Beispiele unter `docs/api-examples/`, und dort steht `points` nur mit positivem Betrag, `DocsCaptureTests.cs:920`).

## Die echte Lücke

Drei Stellen nachziehen (Wiki-Abschnitt, Tutorial-Abschnitt, Zeilen in `backend/Pugling.Api/CLAUDE.md`): der Einzug als zweite Handlung
neben dem Verschenken, mit Grenze −1000…1000 je Buchung, Pflicht-Grund bei negativem Betrag, Schuld erlaubt, Buchungsart `Manual` und dem
Formular „Verschenken / Einziehen". Schmaler als gemeldet: SKILL.md und `Supervisor.http` bleiben unverändert.

## Offene Punkte

1. **Tutorial von Hand nachziehen oder neu schreiben lassen?** Das Tutorial entsteht im Skill `supervisor` aus einem echten Lauf gegen die API;
   ein Neuschreiben ist ein ganzer Rollenlauf für drei Zeilen Änderung. *Empfehlung:* von Hand, nur der Abschnitt „Manuelle Punkte & Verschenken", mit
   einer Beispielzeile für einen Einzug samt Grund, und die Fassung beim nächsten Skill-Lauf ohnehin gegen den Endpunkt prüfen lassen.
2. **Wiki-Überschrift umbenennen?** „Verschenken (Vater → Kind …)" trifft den Einzug nicht. Verweise im Wiki laufen über Paragraphen („§7", `wiki:107`),
   nicht über den Text der Überschrift. *Empfehlung:* umbenennen in „Verschenken und Einziehen", Verweise per `grep` auf den alten Wortlaut prüfen.
3. **Ein Tor?** Ein Test, der den Satz „zwei vater-getriebene Münz-Bewegungen" gegen den Code hält, wäre Wortklauberei. *Empfehlung:* keins; die Regel
   „Doku zieht mit, wenn ein Endpunkt sein Verhalten ändert" steht schon in `backend/Pugling.Contracts/CLAUDE.md` für die `/// <summary>`, nicht für Wiki und Tutorial.
   Entscheidung, ob sie dorthin gehört, liegt beim Retro, nicht bei dieser Story.

## Akzeptanzkriterien (Entwurf)

1. `wiki/05-punkte-und-bonus.md` beschreibt den Einzug (Handlung, Grenze −1000…1000, Pflicht-Grund, Schuld erlaubt, `Manual`) und nennt im Merksatz drei
   vater-getriebene Münz-Bewegungen (Malus, Verschenken, Einziehen); die Überschrift passt.
2. `docs/tutorial-supervisor.md` enthält im Abschnitt „Manuelle Punkte & Verschenken" ein Beispiel für einen Einzug mit Grund und die Grenze; das Frontend heißt dort „Verschenken / Einziehen".
3. `backend/Pugling.Api/CLAUDE.md` nennt den Einzug als dritte Bewegung mit Grenze und Pflicht-Grund, in einem Satz.
4. Die neuen Sätze halten gegen den Endpunkt (Beträge, Meldungen, Statuscodes, Namen im Formular) gelesen; `grep` nach dem alten Wortlaut „Verschenken gibt dazu" und der alten Überschrift findet nichts Veraltetes mehr.
5. `markdownlint-cli2` bleibt grün für die geänderten Dateien.

## Verlauf

- 2026-12-01 · angelegt aus der Nachschau zu B-1302 (Fund 1), Stellen mit Zeile belegt.
- 2026-12-01 · `ausformuliert`: die vier gemeldeten Stellen noch einmal gelesen; SKILL.md und `Supervisor.http` sind gültig und fallen aus dem Umfang, die Aussage über das Tutorial berichtigt. Drei offene Punkte mit Empfehlung.
