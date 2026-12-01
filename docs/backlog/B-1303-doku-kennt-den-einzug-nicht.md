---
tags: [typ/story, status/abgenommen, bereich/doku, rolle/supervisor]
aliases: [Einzug in der Doku]
status: abgenommen
prio: P3
art: Defekt
groesse: XS
wo: doku
migration: nein
vertragsbruch: nein
quelle: "Nachschau zu B-1302, 2026-12-01"
unverifiziert: false
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1302]
nachgeschaut: "2026-12-02"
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

Alle am 2026-12-01 im Dialog mit dem Vater entschieden (Entscheidungen 1-3).

1. ~~Tutorial von Hand nachziehen oder neu schreiben lassen?~~ → Entscheidung 1.
2. ~~Wiki-Überschrift umbenennen?~~ → Entscheidung 2.
3. ~~Ein Tor?~~ → Entscheidung 3.

## Entscheidungen

1. **Das Tutorial wird von Hand nachgezogen,** nur der Abschnitt „Manuelle Punkte & Verschenken" (`docs/tutorial-supervisor.md:503-522`):
   ein Einzug-Beispiel mit Grund, die Grenze −1000…1000, das Formular heißt „Verschenken / Einziehen". Die Zeilen werden gegen
   `ChildrenController.cs:375-413` und `ManuelleBuchungTests.cs` gelesen. Kosten: Das Tutorial trägt bis zum nächsten Lauf des Skills
   `supervisor` keinen Live-Beleg für den Einzug; ein Neuschreiben wäre ein ganzer Rollenlauf für drei Absätze.
2. **Die Wiki-Überschrift wird umbenannt** in „Verschenken und Einziehen (Vater → Kind, 🪙 Münzen **oder** 💎 Gems)"
   (`wiki/05-punkte-und-bonus.md:354`). Vorher `grep` nach dem alten Wortlaut und nach Anker-Links (`#verschenken`). Kosten: ein Anker von
   außen könnte brechen; ein Fund wird gemeldet und nicht still mitgeändert.
3. **Kein Tor und keine neue Regel in dieser Story.** Ob „Doku zieht mit, wenn ein Endpunkt sein Verhalten ändert" in eine verschachtelte
   `CLAUDE.md` gehört, entscheidet die Retro. Kosten: der nächste Endpunkt mit geändertem Verhalten kann dieselbe Doku-Drift durchlassen;
   ein Wort-Test (Satz gegen Code) wäre Wortklauberei und brächte keinen messbaren Nutzen (Regel: neue Regel erst messen).

Außerhalb des Umfangs bleiben `.claude/skills/supervisor/SKILL.md` und `docs/REST/Supervisor.http` (gültig, siehe Ist-Stand); in
`backend/Pugling.Api/CLAUDE.md:169-171` kommt der Einzug als dritte vater-getriebene Bewegung in einem Satz dazu.

## Akzeptanzkriterien (Entwurf)

1. `wiki/05-punkte-und-bonus.md` beschreibt den Einzug (Handlung, Grenze −1000…1000, Pflicht-Grund, Schuld erlaubt, `Manual`) und nennt im Merksatz drei
   vater-getriebene Münz-Bewegungen (Malus, Verschenken, Einziehen); die Überschrift passt.
2. `docs/tutorial-supervisor.md` enthält im Abschnitt „Manuelle Punkte & Verschenken" ein Beispiel für einen Einzug mit Grund und die Grenze; das Frontend heißt dort „Verschenken / Einziehen".
3. `backend/Pugling.Api/CLAUDE.md` nennt den Einzug als dritte Bewegung mit Grenze und Pflicht-Grund, in einem Satz.
4. Die neuen Sätze halten gegen den Endpunkt (Beträge, Meldungen, Statuscodes, Namen im Formular) gelesen; `grep` nach dem alten Wortlaut „Verschenken gibt dazu" und der alten Überschrift findet nichts Veraltetes mehr.
5. `markdownlint-cli2` bleibt grün für die geänderten Dateien.

## Schätzung

**Größe XS** (Anker: zwei Sätze in `lib/fieldHelp.ts` plus der E2E, der sie prüft, B-02; hier drei Doku-Stellen von einigen Zeilen, ohne Test
und ohne Code). Nicht kleiner: das Tutorial verlangt, jede Aussage gegen den Endpunkt zu halten.

- **`wo: doku`.** Obsidian-Konventionen aus `docs/obsidian.md`; `markdownlint-cli2` muss für die geänderten Dateien grün sein; kein Reviewer-Agent.
- **`migration: nein`, `vertragsbruch: nein`.** Es ändert sich kein Code, keine Datei unter `backend/` außer der Markdown-Datei `backend/Pugling.Api/CLAUDE.md`.

### Risiken

1. **Anker:** nachgesehen am 2026-12-01: kein Link auf den Anker der Überschrift „Verschenken" (Suche über `*.md`, `*.ts`, `*.tsx`, `*.cs`); die einzigen
   Querverweise ins Wiki laufen über Paragraphen („§7", `wiki:38`, `wiki:107`), nicht über den Überschriftentext. Das Umbenennen bricht nichts.
2. **Die Tabelle der Buchungsarten im Wiki nennt `ManualGems` ein „Gem-Geschenk"** (`wiki/05-punkte-und-bonus.md:38`). Seit B-1302 kann derselbe Eintrag auch ein
   Abzug sein; die Zeile gehört mit in den Umfang (Entscheidung 2 deckt den Abschnitt, nicht die Tabelle). Die Zeile `Manual` (`:27`, „manuelle Vater-Buchung") ist neutral und bleibt.
3. **Das Tutorial** darf keine Meldung zitieren, die der Endpunkt nicht ausgibt. Maßgeblich sind die Texte in `ChildrenController.cs` (`ManualAmountMessage`,
   „A deduction needs a reason: …") und die Statuscodes `400`/`409`; beide englisch, das Tutorial erklärt sie auf Deutsch.
4. **Zeilenenden:** Dateien mit CRLF nicht mit LF vermischen (`git diff --check`).

### Angriffsplan

1. Wiki: Überschrift umbenennen; Abschnitt um Einzug, Grenze, Pflicht-Grund, Schuld erlaubt ergänzen; Merksatz auf drei Bewegungen; die Tabellenzeile `ManualGems` anpassen.
2. Tutorial: Abschnitt „Manuelle Punkte & Verschenken" um ein Einzug-Beispiel mit Grund und die Grenze ergänzen; Formular heißt „Verschenken / Einziehen".
3. `backend/Pugling.Api/CLAUDE.md:169-171`: ein Satz zum Einzug.
4. `grep` nach „Verschenken gibt dazu" und der alten Überschrift; Funde nachziehen.

### Testweg

Kein Code, kein Integrationstest. Gelesen gegen `ChildrenController.cs:375-413` und `ManuelleBuchungTests.cs`; `markdownlint-cli2` auf die drei Dateien
(die zwei alten Fehler in `docs/pm-sitzung-2026-11-30.md` gehören nicht dazu); `git diff --check`; `grep` wie in Schritt 4. Eine Mutantenprobe gibt es hier nicht: das Tor
fehlt (Entscheidung 3), und das ist in der Abnahme zu benennen.

## Verlauf

- 2026-12-01 · angelegt aus der Nachschau zu B-1302 (Fund 1), Stellen mit Zeile belegt.
- 2026-12-01 · `ausformuliert`: die vier gemeldeten Stellen noch einmal gelesen; SKILL.md und `Supervisor.http` sind gültig und fallen aus dem Umfang, die Aussage über das Tutorial berichtigt. Drei offene Punkte mit Empfehlung.
- 2026-12-01 · `gegrillt`: drei Entscheidungen im Dialog mit dem Vater (Tutorial von Hand, Wiki-Überschrift umbenennen, kein Tor); Kosten je Entscheidung festgehalten.
- 2026-12-01 · `geschaetzt`: XS, `wo: doku`, `migration: nein`, `vertragsbruch: nein`; Anker-Suche ohne Fund; die Tabellenzeile `ManualGems` kam als Umfang dazu; Testweg: Lesen gegen den Endpunkt, `markdownlint`, `grep`.
- 2026-12-01 · `in-arbeit` (Nachtlauf Abend, [Protokoll](../pm-sitzung-2026-12-01-nachtlauf-abend.md)): drei Stellen nachgezogen.
  AK 1 → `wiki/05-punkte-und-bonus.md`: Überschrift „Verschenken und Einziehen …“, Einzug-Beispiel `amount: -30` mit Grund, Absatz zu
  Grenze −1000…1000/nie 0, Pflicht-Grund, `400 validation_error`, Schuld erlaubt, Stamp-Bump und `409`; Merksatz nennt drei Bewegungen;
  Tabellenzeile `ManualGems` „Geschenk oder Einzug“ (Risiko 2). AK 2 → `docs/tutorial-supervisor.md`: Einzug-Beispiel mit Grund und
  Antwort (`kind: Manual`, `amount: -30`), beide Meldungen wörtlich aus `ChildrenController.cs:45` und `:391`, Formular „Verschenken oder
  einziehen“ mit Umschalter „Verschenken / Einziehen“ (gelesen gegen `VaterKonto.tsx:145-157`). AK 3 → `backend/Pugling.Api/CLAUDE.md:169-171`
  ein Satz zur dritten Bewegung. AK 4 → `grep` über `*.md` (ohne Backlog und Protokolle) nach „Verschenken** gibt dazu“, „### Verschenken
  (Vater“, „zwei vater-getriebene“, „„Verschenken"-Dialog“, „Gem-Geschenk“: einziger Treffer ist der neue Satz in `CLAUDE.md:170`
  („gibt dazu, das **Einziehen** …“). Geprüft gegen den Endpunkt: Grenze und 0-Sperre `ChildrenController.cs:387`, Grund-Sperre `:390`,
  Stamp-Bump `:403`, `409` bei `DbUpdateConcurrencyException` `:408-411`, Kind `Manual`/`ManualGems` nach `currency` `:398`. AK 5 →
  `markdownlint-cli2` über die drei Dateien: 0 neue Funde (die zwei alten MD024 in `docs/pm-sitzung-2026-11-30.md` gehören nicht dazu);
  `git diff --check` ohne Fund. Kein Tor, keine Mutantenprobe (Entscheidung 3) – das ist hier der benannte Ausfall der Messung.
- 2026-12-01 · `abgenommen` (Sprint C des Nachtlaufs am Abend): kein Reviewer-Agent laut Schätzung (`wo: doku`), Rollengang entfällt (keine Oberfläche, kein Verhalten); Beleg ist das Lesen gegen den Endpunkt (Zeilen oben), `markdownlint-cli2` und `git diff --check`. Commit: der Commit dieser Zeile („B-1303: …“).
- **2026-12-02** — Nachschau im Nachtlauf 2026-12-02: **Entgleitung** bei AK 3 – `e68e863c` hat in `backend/Pugling.Api/CLAUDE.md:170` die Grenze −1000…1000 gestrichen, der AK verlangt sie; als B-1320 angelegt. AK 1, 2, 4 gegen Wiki, Tutorial und `ChildrenController.cs:387/390/398/403/408` nachgelesen: stimmen.
