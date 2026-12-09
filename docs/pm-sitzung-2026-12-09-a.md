---
tags: [typ/protokoll, bereich/pm, bereich/training, bereich/lernen]
---

# PM-Sitzung: Nachtlauf a – Friedrich-Sprint abschließen (B-1568, B-1562, B-1567, B-1563)

**Datum:** 2026-12-09/10 (Lauf „2026-12-09-a“)  ·  **Moderation:** PM
**Teilnehmer:** Vater (Supervisor) · Sohn (Friedrich, Student) · Entwickler
**Ziel:** Die vier am 2026-12-08 gebauten Stories gegen Code und Abnahmekriterien prüfen, das Fehlende (Rollengang an
einer Kopie der echten DB, Test-Tor über die ganze Suite, Review) nachholen und abnehmen – oder begründet anhalten.

Auftrag: Spur a von vier parallelen Nachtläufen (a–d) in eigenem Worktree, Branch `claude/nachtlauf-2026-12-09-a-a1db3e`
ab `cefb46a4`. Kein Push, kein Merge nach `main`. Neue Ids nur B-1570 bis B-1579. Reviere der anderen Spuren (B-586;
Hausaufgaben-Fotos B-761/B-1321/B-1323; Tipp/Formel/Lückentext B-1510/B-1542/B-1530/B-1543/B-1541) nicht berührt – kein
Zusammenstoß mit ihren Dateien.

Die vier Stories sind `art: Wunsch`, aber schon `in-arbeit`: gegrillt hat der Vater am 2026-12-08 (Entscheidungen in den
Stories). Dieser Lauf trifft keine neue Produktentscheidung. Ein Sitzungslog vom 2026-12-08 liegt nicht im Repo; die
Verläufe der Story-Dateien tragen den Stand.

## Runde 1 — Prüfung am Code

Stand am Code gegen die Verläufe gelesen:

- **B-1568** (Shop prüfen): kein Code, Befund vom 2026-12-08 belegt AK 1–2 am Produkt. Fehlte nur die Sprint-Abnahme.
- **B-1562** (Truhe ab 3 Tageszielen, mindestens eins je Plan): `PositionProgressService.RewardGoalsMissing`
  (`:537`), `RewardGoalsNeeded` (`:550`), `RewardsUnlockedBy` (`:559`) wie beschrieben. Fehlte: der Rollengang „drei
  Ziele erfüllen und die Truhe wirklich öffnen“.
- **B-1567** („noch N Karten“, Hinweis): `SohnPractice.tsx:599` (Zähler), `:291`/`:616` (Hinweis). Fehlte: der Hinweis an
  echten Daten (am 2026-12-08 auf der Kopie nicht gesehen), Frontend-Review.
- **B-1563** (Kappe 20, Vorbereitung oben): Teil 1 belegt; Teil 2 (`PreparationFirstAsync`) mit Review, aber ohne
  Rollengang und ohne Test-Tor über die ganze Suite.

Test-Tor am Ausgangsstand `cefb46a4`: `dotnet test Pugling.sln -c Release` **3442 grün, exit 0**; Vitest 1884 grün.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Friedrich öffnet an seinem echten Datenstand die Tagestruhe nach einem Ziel je Fach, sieht in der
Lernrunde, wie viele Karten noch kommen und warum es mehr werden, und die Vorbereitung seiner nächsten Klassenarbeit steht
oben in seinem Tag.

**Umfang:** B-1568, B-1562, B-1567, B-1563 (vier Stories, unter der Obergrenze sechs).

**Entwickler-Brief:** Kein Neubau. Rollengang an einer Kopie der echten DB (`.claude/scripts/kopie-server.sh`, API
`:5221`, Vite `:5191`, nie `:5200`); Funde der Reviews sofort beheben, sofern sie ohne Produktentscheidung gehen; jede
Behebung mit Test und Mutante.

## Rollengang an der Kopie (Friedrich, Kind 3)

- **B-1562:** 0 von 11 Belohnungszielen über Französisch (Plan 15), Englisch (16), Mathe (19); `rewardGoalsNeeded` 3.
  Zwei Englisch-Tests bestanden → `rewardGoalsNeeded` **4**; dazu Französisch Pos. 202 → 3 erfüllt, Truhe weiter zu;
  Mathe Pos. 211 → offen, gebucht. Im Browser „Deine Truhe wartet!“ → „Truhe öffnen“ → „+10 Münzen, +1 Gems – HEUTE
  GEÖFFNET“, Wallet 1068 → 1078 🪙 / 276 → 277 💎. Zweites Öffnen 409 `daily_box_none`.
- **B-1568:** Kopfzeile = `student/me/points` vor und nach der Truhe.
- **B-1567:** Runde „Unité 6 · Wörter Découvertes“: „noch 10“ → „noch 9“ → falsch aus dem Kopf → Hinweis „Karten, die noch
  nicht sitzen, kommen am Ende der Runde noch einmal – darum wird die Runde länger.“, „noch 10“ → „Weiter“ „noch 9“ =
  Sitzung 385 `Order` 11, `Cursor` 2.
- **B-1563:** Auf der Kopie gibt es eine **echte** geplante Klassenarbeit: Mathe, 16.12., Bündel 142–145, Vorbereitung am
  9.12. gestartet. Alle vier Übungen standen schon im Plan 19 → B-752 legt keine Position an → **nichts stieg nach oben**
  (Französisch führte den Tag). Gegenprobe mit einer neuen Arbeit (Vater: „Rollengang: Petit contrôle Unité 6“, 12.12.,
  Fenster 3, Übung 132 nicht im Plan): Position 270 entsteht, steht vorn, „als Nächstes dran“.

Nebenbefund: Mein API-Spielskript hat in einer ersten Fassung Lernkarten falsch bedient (200 Fehlantworten auf Pos. 255 der
Kopie) – nur die Kopie, für die Probe ohne Belang.

## Reviews

- `pugling-reviewer` (Backend, `d0908fc0..HEAD`): kein Defekt in B-1562. **Ein „sollte“ für B-1563** = der Befund oben:
  zwei Lesarten von „Klausurstoff“ (die Kappe liest Bündel + Fenster, die Sortierung nur `SourceKlassenarbeitId`; B-752s
  eigene Zusammenfassung zählt Bündel-Übungen im Plan zur Vorbereitung). Zwei 🟢.
- `frontend-reviewer` (B-1567/B-1562): kein Defekt, kein „sollte“, sechs 🟢.

**Zähler (Freigabe 3): 1 gezählter Fund** in diesem Sprint, sofort behoben. Kein Halt.

## Iteration — umgesetzt

- `a1f3c5c0` **B-1563 Review-Nacharbeit:** angehoben wird zusätzlich eine Position mit heutiger Tagespflicht, deren Übung
  (oder die Ziel-Übung eines Aufbaupfads) im Bündel einer geplanten Arbeit ihres Fachs mit offenem Fenster liegt. Die
  Regel steht an einer Stelle (`PositionPlayService.ClassTestBundlesInWindowAsync`), Kappe und Sortierung lesen sie.
  Freie und wöchentliche Positionen bleiben unten (Friedrichs 210/212/213 sind frei). Vier Tests in
  `VorbereitungObenTests.cs`; die Klasse läuft jetzt auf `PuglingWebAppFactory` (die rohe Factory hält die Login-Bremse
  an, neun Tests rissen sie: 429). Doku `ChildDayRollup.Positions`. Nach Neustart der Kopie: Mathe Pos. 211 führt
  Friedrichs Tag, „Kapitel III · Scheitelpunktform …, als Nächstes dran“.
- `5e6c952d` **B-1567 Review-Nacharbeit:** leere Hinweis-Region `sr-only` (kostete jede Karte eine Spaltenlücke);
  Testfall „falsche Antwort ohne Wiederholung schweigt“; JSDoc in `e2e/helpers.ts`.
- Restliche 🟢 → **[B-1570](backlog/B-1570-friedrich-sprint-restpunkte-aus-den-reviews.md)** (Aufräumen, `idee`).

### Mutanten-Probe

Datei `nachtlauf-2026-12-09-a/mutanten.jsonl` (Scratchpad des Laufs), Debug, `.claude/scripts/mutant-probe.py`, gemessen an
`cefb46a4 + Arbeitsbaum geändert` (= Stand von `a1f3c5c0`/`5e6c952d`), 2026-12-09 23:57; Grundlinie danach grün.

| Mutante | Stelle | erwartet | gemessen | Anmerkung |
|---|---|---|---|---|
| S1 | backend/Pugling.Api/Services/Shared/PositionProgressService.cs:523 (Schwelle 3→4) | red | red |  |
| S2 | PositionProgressService.cs:542 (Je-Plan-Anteil weg) | red | red |  |
| M1 | PositionProgressService.cs:628 (Sortierschlüssel konstant) | red | red |  |
| M3 | PositionProgressService.cs:618 (auch ohne Tagespflicht anheben) | red | red |  |
| M4 | PositionProgressService.cs:624 (Fach egal) | red | red |  |
| M5 | backend/Pugling.Api/Services/Shared/PositionPlayService.cs:815 (Fenster +30 Tage) | red | red | erste Fassung `k.Id != 0` kompilierte nicht (ungemessen), einzeln neu gemessen |
| K1 | PositionPlayService.cs:26 (Kappe 20→45) | red | red |  |
| Z1 | frontend/src/sohn/SohnPractice.tsx:599 (Zähler ohne `- idx`) | red | red |  |
| Z2 | SohnPractice.tsx:291 (Hinweis nie gesetzt) | red | red |  |
| Z3 | SohnPractice.tsx:289 (Hinweis an jeder falschen Antwort) | red | red | vor dem neuen Testfall grün (Review-Hinweis) |

### Test-Tor

- `dotnet test Pugling.sln -c Release` an `5e6c952d`-Stand: **3446 grün, exit 0** (11 min 40 s; +4 Tests).
- Vitest **1885 grün** (166 Dateien); `tsc -b` exit 0 (mit erzeugtem `contract.ts`); `dotnet format --verify-no-changes`
  über die geänderten C#-Dateien sauber.
- E2E (`PUGLING_E2E_API_PORT=5231`, `PUGLING_E2E_WEB_PORT=5181`): `lernkarte-leichter`, `truhe`, `zwei-faecher` **3 passed**.

## Runde 2 — Abnahme

| Story | Ausgang | Commits |
|---|---|---|
| B-1568 | **abgenommen** (Prüf-Story, kein Code) | Doku-Commit dieses Laufs |
| B-1562 | **abgenommen** | `e6526b9a`, `59724238`, `f7c5b5b9` |
| B-1567 | **abgenommen** | `e6526b9a`, `5e6c952d` |
| B-1563 | **abgenommen** | `f002c9c9`, `f7c5b5b9`, `cefb46a4`, `a1f3c5c0` |

Keine Migration in diesem Sprint, kein Vertragsbruch.

## Retrospektive

**Nachschau:** B-1551 (zuletzt abgenommene Story dieser Spur, ohne `nachgeschaut`) an der Kopie angesehen: Übungen 142–145
tragen 50 von 50 Rechenwegen (Datenlauf angekommen), der Abschlusstest Pos. 211 lief ohne Rechenweg und bestand. Eine
Einführungskarte habe ich nicht im Browser geöffnet. Kein Fund; `nachgeschaut: 2026-12-09`.

- **Gut:** Der Rollengang an der Kopie hat genau den Fall gefunden, den fünf grüne Integrationstests nicht sahen – die
  Tests setzten `SourceKlassenarbeitId` von Hand und bildeten damit die Annahme der Story nach, nicht Friedrichs Daten.
  Dass auf der Kopie zufällig eine echte geplante Arbeit lag, war Glück; die Gegenprobe mit einer selbst angelegten
  Arbeit hätte den Befund allein nicht geliefert.
- **Gelernt:** Übernimmt eine Story einen Begriff einer älteren („die B-752-Vorbereitungspositionen“), erst nachlesen, wie
  die ältere ihn selbst zählt (`SummaryAsync` zählt Bündel-Übungen im Plan mit) – sonst entstehen zwei Lesarten.
- **Werkzeug:** Git Bash übersetzt `/student/…` in einem Python-Argument zu einem Windows-Pfad (`MSYS_NO_PATHCONV=1`);
  `python -I` ignoriert `PYTHONIOENCODING` (Ausgabe im Skript umstellen). Abschreibkarten lassen OK erst bei richtiger
  Abschrift zu – ein Fehler gelingt nur auf der Abrufkarte. Eine Test-Klasse auf der rohen `WebApplicationFactory` reißt
  ab ~9 Logins die Login-Bremse (429).
- **Neues Tor:** keins. Vorschlag ohne Tor (für den Menschen): ein Test, der eine Vorbereitungs-Position „von Hand“
  baut, prüft nur die halbe Regel – Integrationstests für Vorbereitung über `ClassTestPrepService.ReconcileAsync`
  anlegen lassen statt Felder zu setzen. (Nicht eingeführt: erst messen.)

## Offene Fragen an den Vater

1. **Friedrichs Mathe-Arbeit am 16.12.:** Von den vier Bündel-Übungen ist nur 211 eine Tagespflicht; 210, 212, 213 stehen frei
   im Plan, und B-752 macht Bündel-Übungen, die schon im Plan stehen, mit Absicht nicht zur Pflicht. Sollen sie im
   Fenster Pflicht werden? (Dann eigene Story; heute steigen sie bewusst nicht nach oben.)
2. **Vorlauf 3 statt 7 Tage** (Entscheidung 2 von B-1563): ist Daten, nicht Code – `PrepWindowDays` der Arbeit auf 3 setzen,
   falls gewünscht. Heute läuft die Mathe-Vorbereitung seit 9.12. (Vorgabe 7).
3. Noch offen aus B-1563 (vom 2026-12-08, „vom Nutzer zu bestätigen“): `dueCount` nennt nur die heutigen 20, den Rückstau
   darüber sieht der Vater nicht als Zahl; der Tagestest fragt bekannte fällige Karten ungekappt ab.
4. **B-1572 (Fachwechsel einer Klassenarbeit):** soll die Vorbereitung im neuen Fach neu starten oder nur die alte Pflicht
   enden? Und **B-1577** (zwei Wünsche zur Klassenarbeits-Seite) braucht eine Entscheidung im Dialog.

## Runde 3 — B-944 (Aufräumen) geteilt

Ein Explore-Agent hat alle Punkte (1)–(10) und (a)–(c) am Code des Branches geprüft; Stichproben an
`ClassTestPrepService.cs:150-162`, `:310-322`, `:352-375` selbst nachgelesen. (1) ist durch B-946 erledigt, alles andere
trifft zu – B-947 bis B-949 haben die Restpunkte nicht berührt. Autonom gegrillt (`art: Aufräumen`) und **geteilt**, weil
der Sammelzettel Defekte, Testlücken, Leistung, Frontend und Wünsche mischt:

| Neu | Art | Inhalt | Stufe |
| --- | --- | --- | --- |
| B-1571 | Defekt | Vorschau teilt durchs Fenster, Start durch die Resttage (2) | ausformuliert |
| B-1572 | Defekt | Pflicht verwaist nach Löschen (5) oder Fachwechsel (6) der Arbeit | ausformuliert |
| B-1573 | Defekt | kaputte Übungs-Konfiguration im Bündel lässt den Login scheitern (7) | ausformuliert |
| B-1574 | Aufräumen | Testlücken: Grenze 61, PATCH, Kind-Rolle, gleichzeitiger Abgleich (8)+(9) | ausformuliert |
| B-1575 | Aufräumen | Abfragen der Liste und des Login-Abgleichs (3)+(4)+(c), Klassenkommentar | ausformuliert |
| B-1576 | Aufräumen | Oberfläche/E2E der Vorbereitung (10 ohne „0 Karten“, b) | ausformuliert |
| B-1577 | Wunsch | Grund statt „etwa 0 Karten“; Fenster-Wert live (a) | idee (Dialog) |

B-944 steht auf `verworfen`, `grund: geteilt`. Gebaut wurde in dieser Runde nichts: drei Defekte hätten einen zweiten
Sprint mit Rollengang gebraucht, und B-1572 hängt an einer Produktfrage (Frage 4).

## Abschlussbericht

- **Abgenommen:** B-1568, B-1562, B-1567, B-1563 (Friedrich-Sprint). **Geteilt:** B-944 → B-1571..B-1577. **Neu:** B-1570
  (Review-Restpunkte). Nachschau: B-1551.
- **Branch:** `claude/nachtlauf-2026-12-09-a-a1db3e` – ungepusht, nicht nach `main` gemergt.
- **Commits:** `a1f3c5c0` (B-1563 Nacharbeit), `5e6c952d` (B-1567 Nacharbeit), `86b7edca` (Abnahmen + Protokoll), dazu der
  Commit dieser Runde (B-944 geteilt).
- **Tests:** Suite 3446 grün (Release, Exit 0, vorher 3442); Vitest 1885 grün; `tsc -b` 0; E2E lernkarte-leichter, truhe,
  zwei-faecher: 3 passed (gezählt, nicht am Exit-Code).
- **Migrationen:** keine.
- **Offene Fragen an den Vater:** oben, Punkte 1–4.
