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
