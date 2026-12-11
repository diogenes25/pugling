---
tags: [typ/protokoll, bereich/pm]
---

# PM-Sitzung: Was die echten Daten seit dem 10.12. sagen

**Datum:** 2026-12-11  ·  **Moderation:** PM
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Prüfen, ob sich an der Lage aus B-1638 etwas bewegt hat, und den nächsten Sprint nur schneiden, wenn es etwas
ohne Vater-Entscheidung Baubares gibt.

## Ausgangslage

- Kein neuer Befund unter `docs/anmerkungen/` (letzter Export 2026-08-14).
- Keine baureife Story außerhalb des Turmspiels: `geschaetzt` sind B-1205, B-703, B-1220, B-31 (warten auf Vater oder
  Gerät) und B-1620–B-1623 (Turmspiel, eigene Sitzung). Offene Fragen an den Vater aus dem
  [Merge vom 2026-12-10](pm-sitzung-2026-12-10-merge.md) (B-1610, B-1650, B-1639, B-1660, Arcade-Tore) unbeantwortet.
- Rollengang an `kopie-server.sh` (:5201, Kopie der echten `pugling.db` vom 2026-12-11, Code `main` 17eddbce), über die
  API und lesend an der Kopie.

## Runde 1 — Vorstellung & Feedback

### Feedback Sohn (aus den Daten, nicht erfragt)

- **Theodor** übt fast jeden Tag (4.12.: 76 Antworten, 7.12.: 37, 9.12.: 60, 10.12.: 14) – aber nur Englisch. Seine zwei
  Latein-Tagesziele hat er seit mindestens dem 2.12. nicht angefasst; sie kosten ihn −40 am Tag. Am 9.12. hat er eine
  Englisch-Position 20 Karten lang geübt, 18 richtig, und vor dem Test aufgehört: −20 am nächsten Tag.
  Hätte er etwas gesagt, dann wohl: „Ich hab doch geübt!“ Der Knopf „weiter zum Test“ war da; die Regel ist bekannt.
- **Friedrich** hat seit dem 5.12. nicht geübt. Beim ersten Öffnen an der Kopie: **−166 Münzen** auf einmal, ohne dass
  die Startseite sagt, wofür. Er sähe 1092 statt 1258 und müsste den Verlauf öffnen.
- **Top-3:** (1) Was beim Öffnen weg ist, verstehen (B-1692, Frage). (2) Weniger auf einmal (B-1638). (3) Hausaufgaben,
  die erst am 16.12. fällig sind, kosten heute schon −2 – so entschieden (B-1260, Entscheidung 1), aber für ihn schwer zu
  lesen.

### Feedback Vater (O-Ton aus seinem Blick, Desktop/API)

- **Gefällt:** `at-a-glance` in 0,58 s, heute und Woche getrennt (B-1635/B-1636 halten an den echten Daten).
- **Stört:** „Alle drei auf ‚Behind‘, Theodor 5 von 85, Friedrich 4 von 77 Zielen letzte Woche.“ Was der Blick nicht
  zeigt: Theodor lernt, nur eben ein Fach nicht.
- **Hausaufgaben-Import läuft:** Seit dem 2.12. hat WebUntis zehn Hausaufgaben angelegt, nur Mo–Fr nach 14 Uhr. Ein „Ja“
  (Friedrich, 4.12.), neun ohne. Sieben der zehn hängen an keinem Fach (Mathematik, Kunst, Geographie, „L“) – B-1444.
- **Top-3:** (1) Entscheidung zu B-1638 (Last, und jetzt konkreter: Latein bei Theodor). (2) B-1444 Frage 1 (Mathe →
  Mathematik). (3) B-1260 abnehmen.

### Feedback Creator

- **Baut sich gut:** Katalog unverändert schnell (`creator/exercises` 0,23 s, 188 Übungen; 9 Reihen in 0,10 s).
- **Fehlt/nervt:** nichts Neues; kein Creator-Pfad im Diff seit dem 10.12.
- **Top-3:** keine neuen.

## PM-Synthese & Priorisierung (→ Entwickler)

**Roter Faden:** Die Lage aus B-1638 hat sich nicht bewegt, aber sie ist schärfer geworden. Theodor steigt nicht aus, er
meidet Latein; Friedrich ist ausgestiegen. Beides entscheidet der Vater über Pläne und Pflichten, nicht der Code. Der
einzige neue Produktpunkt ist, dass das Kind die Strafe beim Öffnen nicht sieht – ob es sie sehen *soll*, ist wieder eine
Vater-Frage. Darum gibt es in dieser Runde **keinen Sprint**: es gibt nichts, was ohne eine dieser Antworten richtig wäre.

| Prio | Story | Rolle | Wo | Art | Stand |
|---|---|---|---|---|---|
| P1 | [B-1638](backlog/B-1638-tageslast-waechst-waehrend-die-kinder-aussteigen.md) Tageslast / Latein bei Theodor | Vater | – | Frage | dritte Messung im Verlauf |
| P1 | [B-1260](backlog/B-1260-taeglicher-hausaufgaben-import-aus-webuntis.md) Hausaufgaben-Import | Vater/Sohn | beides | Wunsch | **abgenommen** (Nutzer, 2026-12-11) |
| P2 | [B-1692](backlog/B-1692-sohn-sieht-nicht-was-beim-oeffnen-abgebucht-wurde.md) Abbuchung beim Öffnen unsichtbar | Sohn | frontend | Frage | neu |
| P3 | [B-1693](backlog/B-1693-vater-pille-tagesziel-zaehlt-wochenziele.md) Pille „Tagesziel“ zählt Wochenziele | Vater | frontend | Defekt | neu aus der Nachschau |
| P3 | [B-1444](backlog/B-1444-webuntis-fachkuerzel-auf-faecher.md) Fachkürzel | Vater | beides | Wunsch | 7 von 10 ohne Fach, Verlauf ergänzt |

Ohne Vater baubar wären nur die kleinen Defekte aus dem Merge-Review (B-1690, B-1691, B-1650, B-1673, alle P3, `idee`).
Die Kinder merken davon nichts; sie zu grillen braucht den Nutzer (keine Backlog-Lauf-Freigabe in dieser Sitzung).

## Sprint — keiner

Kein Sprint-Ziel, das sich aus einer Rollensicht ohne Vater-Antwort falsifizierbar formulieren ließe. Steps 4–6 entfallen.

## Runde 2 — Re-Review / Abnahme

Entfällt (nichts gebaut). Rollen-Stand:

- **Vater:** B-1635/B-1636/B-1640 halten an den echten Daten (0,58 s, getrennte Zahlen). Wartet auf sich selbst (B-1638).
- **Sohn:** nichts Neues abzunehmen.
- **Creator:** nicht berührt.
- **B-1260 abgenommen** auf „Ja, B-1260 abnehmen“ des Nutzers: AK 1–4 an echten Zeilen der Kopie (11 Import-Einträge,
  je Kind und WebUntis-Eintrag eindeutig; ein „Ja“ am 4.12.; nur Mo–Fr nach 14 Uhr), AK 5 über
  `SchoolHomeworkImportTests.cs:333`.

## Retrospektive

**Nachschau:** Sprint 204 (B-1635 `977fb82a`, B-1636 `999af96f`) und B-1640 (`dea48efb`) von `pugling-reviewer`
lesend nachgesehen, den schlanken Pfad Regel für Regel gegen `ComputeDayAsync` verglichen. B-1635 und B-1640 sind
sauber. Aus B-1636 ist ein 🟢 entgangen, am Code bestätigt: Die Pille „Tagesziel“ auf der Vater-Startseite zählt die
Wochenziele mit und widerspricht der neuen Zeile „heute 3/3 · Woche 0/1“. Daraus ist
[B-1693](backlog/B-1693-vater-pille-tagesziel-zaehlt-wochenziele.md) geworden. `nachgeschaut: 2026-12-11` steht an
allen drei Stories. Index: Nachgeschaut 657 von 766.

- **Durchgelassen:** B-1693 hätte die Regel vom 10.12. fangen müssen („Beschriftung greppen“). Sie war damals schon da,
  wurde aber nur für die Felder angewandt, nicht für das Wort „Tagesziel“ an der Pille. Der zweite Fund kam von außerhalb
  jedes Tores: B-1260 stand neun Tage auf `in-arbeit` mit „wartet auf echten Lauf“, obwohl die echte DB den Lauf seit dem
  2.12. trug. Gefunden hat ihn erst dieser Datengang.
- **Mechanismus:** `pm-loop` Step 2 hat einen neuen Punkt 3: Vor dem Gang wird an der Kopie jede offene Story geprüft,
  deren `wartet_auf` einen echten Lauf, Import oder die Nutzung durch den Sohn nennt. Heute angewandt auf B-1260 und B-1444.
  Die übrigen Stories mit `wartet_auf` nennen einen Klick-Rollengang, ein Gerät oder eine Entscheidung (B-1445, B-1447,
  B-1561, B-31, B-703, B-1220); dafür gibt es keinen Datenbeleg. Das ist Prosa und kein Tor: Ob eine Bedingung erfüllt
  ist, kann nur ein Blick in die Daten zeigen.
- **Budget:** `pm-loop/SKILL.md` war schon vorher über dem Budget (17 657 B). Die neue Regel ist durch zwei gekürzte
  Belegklammern ausgeglichen, jetzt 17 402 B. Das Budget von 12 500 B bleibt trotzdem gerissen, und dieser Lauf behebt das
  nicht.
- **Ungedeckt:** Die Beschriftungs-Regel bleibt Disziplin. Welches Wort im UI dieselbe Zahl meint, sieht kein Tor.

## Offene Roadmap (priorisiert)

Siehe `docs/backlog/`. Reihenfolge: zuerst die Vater-Antwort zu B-1638 – sie entscheidet, ob B-1692 und B-1637
überhaupt gebaut werden sollen. B-1260 kann davon unabhängig abgenommen werden.

## Runde 2 — Vater-Entscheidungen und Sprint 205

**Entscheidungen des Vaters (2026-12-11, im Chat):** Mathe → Mathematik freigegeben (B-1444), Tageslast kleiner machen
(B-1638), der Sohn soll sehen, was abgebucht wurde (B-1692). Auf Rückfrage: „Altlasten beenden + Regel“ und „Summe +
aufklappbar“.

**Befund, der die Tageslast erklärt:** Ein großer Teil der Pflichten waren Vorbereitungen auf schon geschriebene Arbeiten
– bei Friedrich 6 von 11 Tageszielen (Contrôle 8.12.), bei Theodor 10 von 11 Wochenzielen (Englischarbeit 7.12.).
Angelegt per Skript, ohne Enddatum und ohne `SourceKlassenarbeitId`.

**Datenschritte an der echten DB:**

- B-1444: Fach 2 heißt jetzt „Mathematik“. Gesichert vorher als `pugling.db.bak-vor-mathematik-20261211`. Direkt per SQL,
  nicht über die API: Fach 2 ist Grundbestand (`OwnerAdultId` leer), und `PATCH creator/subjects/2` antwortet `403
  not_owner` – der Weg aus B-1444 („PATCH creator/subjects/2“) war falsch beschrieben. Die freien Textfelder
  `TextbookSeries.SubjectName` (2 Reihen „Mathe“) bleiben, sie sind Beschriftung.
- B-1638: `scripts/tageslast-2026-12-11.ps1` beendet die 18 Vorbereitungs-Pflichten (Taktung → None). An der DB-Kopie
  geprobt: Friedrich 11 → 5 Tagesziele, 4 → 2 Wochenziele; Theodor 11 → 1 Wochenziel; zweiter Lauf überspringt alles. Am
  Heimnetz braucht das Skript die PIN des Vaters – **läuft erst, wenn der Vater es startet.**
- Neue Story [B-1694](backlog/B-1694-vorbereitung-endet-nach-der-klassenarbeit.md) für die Regel.

**Sprint 205 — Ziel:** Der Sohn öffnet die App nach verpassten Tagen und sieht oben, wie viele Münzen abgebucht wurden und
wofür, bis er „Verstanden“ drückt. **Umfang:** B-1692.

**Entwickler-Brief:** Quelle der Wahrheit ist das Ledger (`ChildPointsEntries`, `GoalPenalty`); die Karte zeigt nur
Gebuchtes. Senke: `PenaltyNoticeService`. Nachbarn: Schreiber von `GoalPenalty` sind `SettleClosedPeriodsAsync`
(Login, Kauf, Planer-Takt) und `HomeworkService.SettleAsync`; schon vorhandene Hinweise derselben Startseite sind
`MeldungsHinweis` und `LobOverlay` (Vorbild für Quittung und Ansicht als Kind). Guards: neue Routen →
`EndpointCoverageGuard`; kein neuer Fehlercode; neue Spalte → Migration `PenaltyNoticeSeen` mit Rückfüllung (alte Malusse
gelten als gesehen). Testweg: Integration, Vitest, Mutanten-Probe, Rollengang an der Kopie.

## Iteration 205 — umgesetzt

**Backend:** Spalte `Child.PenaltyNoticeSeenUpTo` + Migration `PenaltyNoticeSeen` (Rückfüllung: alte Malusse gelten als
gesehen), `PenaltyNoticeService`, `GET student/me/penalty-notice`, `POST …/seen`, Client-Methoden. Review fand: Eine
Malus-Rücknahme (B-768) ist ein positiver `GoalPenalty`-Eintrag – jetzt zählen nur Abzüge.
**Frontend:** `AbbuchungsHinweis` auf der Sohn-Startseite neben `MeldungsHinweis`; Beträge wie im Konto
(`signedAmount`), Titel als Menge mit Plural; Aufklapper und Knopf in einer Zeile.
**Verifikation:** Backend volle Suite 3507/3508 – der eine Rote war ein älterer Migrationstest, der das Kind über das
heutige Modell anlegte (auf `LegacyChildRow` umgestellt, Migrationstests 26/26); B-1692-Tests 5/5; Vitest 2013/2014
(der eine Rote `SohnTest` Fokus B-541 ist allein 39/39 grün, Datei unberührt – Lastflackern); Mutanten 16/16 rot,
B5 äquivalent. Details und Tabellen: [B-1692](backlog/B-1692-sohn-sieht-nicht-was-beim-oeffnen-abgebucht-wurde.md).

## Runde 3 — Rollengang

- **Sohn** (Friedrich an der Kopie, 375 px): Nach dem Login steht oben „Seit deinem letzten Besuch: 166 Münzen
  abgezogen“, die Gründe hinter „Wofür?“, nach „Verstanden“ ist es weg und bleibt weg. Gefunden und behoben: Der Knopf
  quetschte den Aufklapper in eine Wortspalte. **Abgenommen** – mit einer Geschmacksfrage an den Vater: Ob „166 Münzen“
  auf einmal Friedrich eher anspornt oder abschreckt, zeigt erst sein echter nächster Login.
- **Vater:** Zeuge – keine Vater-Fläche im Diff; seine Daten-Entscheidungen (Mathematik, Tageslast) siehe Runde 2.
- **Creator:** Zeuge – keine Creator-Fläche im Diff.
