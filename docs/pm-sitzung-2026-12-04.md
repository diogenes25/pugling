---
tags: [typ/protokoll, bereich/pm]
---

# PM-Sitzung: Rollengang an der echten DB nach dem Merge i–l

**Datum:** 2026-12-04  ·  **Moderation:** PM
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** An der Kopie der echten DB (`main` d1a29a15) sehen, wo die drei Rollen heute hängen, und den nächsten Sprint
schneiden.

Gelaufen an `kopie-server.sh` (:5201, Migrationen sauber eingespielt) und `kopie-web` (:5197), Vater am Desktop, Sohn
(Friedrich) bei 375 px. Befunde unter `docs/anmerkungen/` sind vom 2026-08-14 und erledigt; als **beobachtet** gelten
hier die 10 offenen Rückmeldungen Theodors in der echten DB.

## Runde 1 — Vorstellung & Feedback

### Feedback Vater (O-Ton)

- **Gefällt:** „Die Startseite sagt mir je Kind in einer Zeile, ob es dran ist, die Hausaufgaben und die nächste
  Klassenarbeit. Die Auswertung je Fach ist ehrlich – ich sehe die verpassten Tage.“
- **Stört:** „Alle drei: ‚6 von 6 Tagen verpasst‘. Friedrich schreibt heute Englisch, hat 19 von 209 Wörtern sicher, und
  die Englisch-Pflicht ist seit dem 23.11. jeden Tag verpasst. Die App hat das gewusst und mir nichts gesagt, was ich
  tun soll.“ – „Theodor hat zehn Meldungen offen, die älteste vom 19.11. Ich habe sie nicht gesehen.“ – „Klicke ich
  auf ein Kind, lande ich in den Stammdaten, nicht bei dem, was los ist.“
- **Top-3:** (1) Der Planer läuft in der echten DB nicht – Entscheidung offen in B-1202. (2) Morgenübersicht mit
  Klausurchance (B-748). (3) Offene Meldungen veralten unbemerkt.

### Feedback Sohn (O-Ton, Friedrich, 375 px; Theodor aus seinen Meldungen)

- **Mega:** „Münzen, Gems, die Truhe – ich sehe sofort, was ich habe.“
- **Nervt:** „Oben stehen drei Französisch-Stapel unter ‚Überfällig‘, aber da steht ‚freiwillig‘. Muss ich jetzt oder
  nicht? Englisch kommt erst ganz unten, und heute ist die Arbeit.“ – „Bei Mathe steht ‚fällig 09.12.‘ und gleich daneben
  ‚fällig 4.12.‘.“ – Theodor, **beobachtet** am 28.11.: „Richtig abgeschrieben. trotzdem kann ich nicht OK drücken.“
- **Top-3:** (1) Sackgasse beim Abschreiben (B-1544). (2) Am Arbeitstag das richtige Fach vorn (B-1545). (3) Zwei
  Fälligkeiten auf einer Karte (B-1547).

### Feedback Creator (O-Ton)

- **Baut sich gut:** „Katalog und Übungen sind da, die Kinder melden Fehler direkt an der Karte.“
- **Fehlt:** „Eine Meldung ‚falsch übersetzt‘ zu ‚sich drehen → (to) turn‘ liegt seit dem 19.11. – ich hätte sie nur
  gefunden, wenn ich genau diese Übung aufgemacht hätte.“ – Theodors „zu streng“ bei `smb`/`smt` statt `sb.`/`sth.`
  berührt die Platzhalter-Frage (B-784, B-991).
- **Top-3:** (1) Sammelsicht offener Meldungen (B-1546). (2) B-784 entscheiden. (3) –

## PM-Synthese & Priorisierung (→ Entwickler)

**Beobachtung.** Der Kern des Grundprinzips – „ein Planer legt täglich je Kind und Fach fest, was dran ist“ – ist gebaut
(B-734, B-737), aber in der echten DB für **kein** Kind eingeschaltet (`PlannerMode = Off`, null `DailyPlans`). Was der
Vater und Friedrich heute erleben (sechs von sechs Tagen verpasst, am Arbeitstag Französisch vorn), ist genau die Lücke,
die der Planer schließen soll. Daneben ein echter Defekt im Kernkreis: eine Lernkarte, die sich nicht abschreiben lässt.

| Prio | Story | Rolle | Art | Größe | Wo |
|---|---|---|---|---|---|
| P1 | [B-1544](backlog/B-1544-lernkarte-abschreiben-auslassungszeichen.md) Abschreiben mit „…“ ist eine Sackgasse | Sohn | Defekt | S | frontend |
| P1 | [B-1202](backlog/B-1202-planer-nach-dem-stichtag-ausschalten.md) Planer nach dem Stichtag ausschalten? (Voraussetzung fürs Einschalten) | Vater | Frage | — | beides |
| P1 | [B-748](backlog/B-748-vater-morgenuebersicht-tagesmission-lernstand-klausurchance.md) Morgenübersicht mit Klausurchance | Vater | Wunsch | — | — |
| P2 | [B-1545](backlog/B-1545-klassenarbeitstag-ohne-planer.md) Arbeitstag ohne Planer | Sohn/Vater | Frage | — | beides |
| P2 | [B-1546](backlog/B-1546-creator-sammelsicht-offener-rueckmeldungen.md) Sammelsicht offener Meldungen | Creator | Wunsch | — | beides |
| P3 | [B-1547](backlog/B-1547-hausaufgabenkarte-zwei-faelligkeiten.md) Zwei Fälligkeiten auf einer Karte | Sohn | Wunsch | XS | frontend |
| P3 | [B-784](backlog/B-784-tippfehler-im-ueben-bei-theodor.md) „zu streng“ bei Theodor (zitiert, unverändert) | Sohn/Creator | Frage | — | — |

**Roter Faden:** *Was das Kind heute tun soll, muss stimmen und erreichbar sein* – erst die Sackgasse weg (B-1544), dann
die Entscheidung, die den Planer in der echten DB möglich macht (B-1202 → B-1545).

## Offene Roadmap

Siehe [docs/backlog/](backlog/README.md). Reihenfolge: B-1544 (Defekt im Kernkreis, beobachtet) vor allem anderen; B-1202
ist eine Vater-Entscheidung und blockiert das Einschalten des Planers, auf dem B-1545 und B-748 aufsetzen.

## Refinement B-1544

`idee` → `ausformuliert` (Server am Wegwerf-Test gemessen: auch er wertet `non solum, sed etiam` falsch, obwohl seine
eigene `CopyForm` genau das vorgibt) → `gegrillt` im Chat (fünf Entscheidungen, darunter gegen den Vorschlag: auch das
Komma am `…` ist frei; der Abschreib-Schritt bekommt einen Ausweg mit Pflicht-Grund) → `geschaetzt` (S, beides). Details
in der [Story](backlog/B-1544-lernkarte-abschreiben-auslassungszeichen.md).

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Theodor kommt über jede Lernkarte hinweg – ein Wort mit „…“ lässt sich abschreiben, wie man es am Handy
tippt, und wo das Abschreiben trotzdem klemmt, geht es mit einem Grund weiter, den der Vater liest.
**Umfang:** B-1544.

**Entwickler-Brief:**

- **Quelle der Wahrheit:** `StageMechanics.Normalize` (Gleichheit) und `AnswerVariants.Of`/`WholeForms` (zulässige
  Formen). Client (`answerNormalize.ts`, `Lernkarte.abgeschrieben`) und Lader (`laden.py graded`) spiegeln, gehalten von
  `docs/fallliste-antwortvergleich.json`.
- **Drei Nachbarn der Senke:** (a) weitere **Schreiber** derselben Formen: `CopyForm` (räumt `" ,"` schon auf – muss
  Variante von `Of` bleiben), `WholeForms` (gleiche Lücke wie `Of`); (b) Regeln, die an derselben Ausgabe **zurückhalten**:
  B-462 Slot-Muster („Es war schade, dass ...“ ≠ „es war schade“), Wortkasten-Dubletten (`BuiltInExerciseTypes.cs:331`,
  `:703`), `SameMeaning` im Vokabelspeicher (`ExerciseControllers.cs:638`) – alle Gleichheits-Semantik, die neue Faltung
  ist dort gewollt; (c) kein lazy aufgebauter Zustand betroffen (reine Funktion, nichts gespeichert).
- **Ausweg:** nur der bestehende `POST …/positions/{positionId}/feedback` mit `text` (Server erlaubt Text ohne Grund,
  `ExerciseFeedbackController.cs:53-55`); kein neuer Vertrag. Ansicht als Kind sendet nichts.
- **Guard-Checkliste:** kein neuer Fehlercode, keine neue Route, kein neuer Routenparameter, kein Datum in einer Meldung.
- **Migration:** keine. **Testweg:** siehe Story → Schätzung; danach volle Suite, E2E, Mutanten, `pugling-reviewer` +
  `frontend-reviewer`, Rollengang Sohn an der Kopie.

## Iteration 1 — umgesetzt

- **Backend (Senke):** `StageMechanics.FoldEllipsis` fasst zuerst Leerraum zusammen und faltet dann `...`/`…` samt
  anliegendem Leerraum und Komma zu einem `…`; `AnswerVariants.Of`/`WholeForms` bieten je Form zusätzlich die Fassung
  ohne `…` (mit und ohne anliegendes Komma) an, `CopyForm` nimmt deren erste. Kein Vertrag, keine Migration.
- **Frontend:** `answerNormalize.ts` und `Lernkarte.abgeschrieben` spiegeln; „Klappt nicht?“ im Abschreib-Schritt mit
  Pflicht-Grund, gesendet als Rückmeldung zur Karte (`reportFeedback`), danach das Erinnern; Ansicht als Kind sendet
  nichts. Lader `laden.py graded()` spiegelt.
- **Verifikation:** `dotnet test Pugling.sln -c Release` 3376/3376, `dotnet format --verify-no-changes` sauber, Vitest
  1850/1850, `npm run build` grün, Python 26/26, E2E 225 grün + 1 übersprungen (`tagesplan-schatten`, vor 6 Uhr
  deutscher Zeit gewollt), neue Spec `lernkarte-auslassung.spec.ts` grün. Mutanten M1–M21: 20 rot, M3 erwartet grün
  (Tabelle in der Story).
- **Review:** `pugling-reviewer` 🟡 kubisches Backtracking, `frontend-reviewer` 🟡 CSS des Grund-Felds plus vier 🟢 –
  alle eingearbeitet. Nachgemessen trifft das Backtracking Python und den Browser, nicht .NET; der Server-Zeittest ist
  darum als Absichtserklärung beschriftet.

## Runde 2 — Re-Review / Abnahme

- **Sohn — abgenommen.** Maschinengang: `lernkarte-auslassung.spec.ts` gegen frisch gestarteten Server – „non
  solum..., sed etiam“ abgeschrieben, OK frei, „non solum, sed etiam“ aus dem Kopf richtig, zweite Karte über „Klappt
  nicht?“ mit Grund weiter, der Grund steht beim Vater. Klick-Gang an der Kopie (Server nach der letzten Änderung
  gestartet, Theodor, Plan 14, Position 195): OK und „Senden und weiter“ ohne Grund gesperrt, Fokus im Grund-Feld,
  nach dem Senden das Erinnern; `supervisor/feedback?childId=1` zeigt den Grund mit dem Wort der Karte. Sein echter
  Eintrag lautet genau „non solum …, sed etiam“ – die Form der Tests. Die Karte selbst kam im Klick-Gang nicht dran
  (Karte 1 von 27); was das Tippen am echten Handy angeht, bleibt Theodors nächste Runde der Beleg.
- **Vater — Regressionszeuge:** sieht die Rückmeldung in `supervisor/feedback` (Kopie); seine Specs in der vollen
  E2E-Suite grün, kein Pfad seiner Oberfläche im Diff.
- **Creator — Regressionszeuge:** volle Suite grün; `AnswerVariants`/`Normalize` gelten auch für seine Vorschau, die
  Fallliste hält Server, Vater-Web und Lader gleich.

## Retrospektive

**Nachschau:** B-1454 (Nachtlauf l, Sprint 3, `1cf1db5b`) gelesen – Produktionspfad verliert nur den Schalter, kein
Fund; `nachgeschaut: 2026-12-05` gesetzt. Index: 633 von 728 (vor dem Eintrag).

- **Was die eigenen Tore durchgelassen hätten:** (1) Ein Zeittest am Server, der nie fallen konnte – die Zahl des
  Reviewers stammte aus einer anderen Engine; erst die Mutantenprobe zeigte M3 grün. (2) Eine Fokus-Zusicherung, die
  der verspätete `requestAnimationFrame` des Öffnens erfüllte – M18 grün in zwei Messungen, bis der Test den
  Öffnungs-Fokus abwartete. Beides fing das eigene Tor (Mutantenprobe), nicht erst ein Mensch.
- **Von außerhalb der Schleife:** nichts. Aber fast: Auf :5201 lief noch die Kopie-API von 17:08 mit dem Stand vor den
  Review-Fixes. Der Neustart scheiterte am gesperrten Build, und die Warteschleife bekam trotzdem `200` – von der
  alten API. Erst die Fehlermeldung des Hintergrundlaufs fiel auf.
- **Der eine Mechanismus:** `kopie-server.sh` bricht ab, bevor gebaut wird, wenn der Port belegt ist, und nennt die
  PID (geprobt gegen einen belegten Port und einen freien). Das ist eine Abbruchbedingung im Skript, kein neues Tor
  der Suite; der Lauf endet ohnehin mit diesem Sprint.
- **Bewusst ungedeckt:** Ein Zeittest, der auf einer Engine nicht fallen kann, bleibt Absichtserklärung; die Schwesterumsetzungen
  (Browser, Python) tragen die rote Probe.
