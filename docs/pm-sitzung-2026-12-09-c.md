# PM-Sitzung: Nachtlauf c – Hausaufgaben-Fotos zu Ende bringen

**Datum:** 2026-12-09  ·  **Moderation:** PM (autonomer Backlog-Lauf, Spur c von vier parallelen Spuren)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** B-761 schließen und abnehmen, bei B-763 das Maschinelle nachziehen, danach die Aufräumer B-1321 und B-1323.

Branch `claude/nachtlauf-2026-12-09-c-f079be`, Basis `cefb46a4`. Reviere der anderen Spuren: a (B-1562/1563/1567/1568,
Sohn-Übungsseite, Tagesliste, Truhe), b (B-586, Kind fragt Betreuer, Migration), d (Tipp/Formel/Lückentext). Neue
Story-Ids dieser Spur: B-1590 bis B-1599.

## Runde 1 — Prüfung der offen gelassenen Punkte

Kein Rollengang vorab: der Auftrag nennt die Arbeit; geprüft wird am Code und an einer Kopie der echten DB.

**B-761, drei offen gelassene Punkte aus dem Verlauf vom 2026-12-03:**

1. **Alt-Zeilen einer Schul-Hausaufgabe mit Fotos oder in `Submitted`.** Kopie der echten DB (SQLite-Backup, Quelle nur
   lesend, `scratchpad/lauf-c/zaehle.py`): 10 Hausaufgaben, alle aus der Schule (9 `Open`, 1 `Done`), **0 Fotos**, keine in
   `Submitted`. Am Code: `SchoolHomeworkImportService.ImportAsync` legt Hausaufgabe und Import-Zeile in **einem**
   `SaveChanges` an, eine Schul-Hausaufgabe ist also von Geburt an `fromSchool`; `SubmitAsync` weist sie ab
   (`HomeworkService.cs:99`). Kein Codepfad erzeugt den Zustand, die echte DB hat ihn nicht. **Geschlossen ohne Code.**
   Ein Test dafür müsste den Zustand per SQL herstellen und prüfte dann eine Regel, die kein Weg erreicht.
2. **Kein E2E für den Bestätigungs-Weg.** Trifft zu. Eine Schul-Hausaufgabe entsteht nur über den WebUntis-Abruf des
   Servers, den der Browser nicht stubben kann → Seed-Naht wie `PlannerChildSeed` (B-1301), eigener Schalter, eigene Familie.
3. **Gleichnamige Knöpfe bei zwei Fächern.** Trifft zu: `HausaufgabenKarte.tsx` gibt jeder Zeile „Abgeben“ bzw.
   „Ja, erledigt“ und „📷 Foto vom Heft“ ohne Unterscheidung. Das Vater-Web löst dasselbe über `aria-label` mit Fach und Frist
   (`VaterHausaufgaben.tsx:179`) – dasselbe Muster für das Kind.

**B-763, Maschinelles:** Entscheidung 5 (`PenaltyWaived`, keine Malus-Drohung bei Fälligkeit in einer Pause) ist entschieden
und nicht gebaut (`grep PenaltyWaived` leer). Die Kamera-Probe am Handy bleibt beim Menschen → B-763 wird nicht abgenommen.

## Refinement — B-1321 und B-1323 gegrillt (art `Aufräumen`, autonom)

- **B-1321:** Punkt 1 (Anfragegrenze fest auf 5 × 10 MB, Prüfung je Datei aus `Media:MaxUploadBytes`) → ein Ressourcen-Filter
  setzt beide Grenzen aus der Konfiguration. Punkt 2 (zwei gleichzeitige Abgaben schreiben zusammen bis zu zehn Fotos) → die
  Abgabe bumpt den Stempel des Kindes, die zweite verliert mit `409 concurrency_conflict` und räumt ihre Dateien weg. Keine
  Migration (der Stempel ist schon der Serialisierungspunkt des Kindes, `AcceptAsync` bumpt ihn aus demselben Grund).
- **B-1323:** Punkt 1 (Fokus nach dem letzten ✕) bauen; Punkt 2 (Meldung nach „Löschen“ auf Listenebene) bauen; Punkt 3
  (Fotos bei jedem Reiterwechsel neu) **streichen**: `no-store` ist Absicht (B-761), ein Speicher im Browser hielte
  Kinderfotos über die Ansicht hinaus; Punkt 4a (`AbgabeFoto` setzt beim Wechsel nicht zurück) und 4d (kein Retry) bauen;
  4b („10 MB“ fest) **streichen**: der Vertrag nennt die Grenze nicht, die Oberfläche spiegelt den Standard und sperrt
  höchstens früher als der Server (sichere Richtung); 4c (untypisierte Payloads) gehört zu B-24.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Sohn erledigt jede Hausaufgabe auf seiner Karte eindeutig – die aus der Schule mit „Ja, erledigt“, die
vom Vater mit Foto –, ohne dass ihm in einer Pause ein Malus gedroht wird, und der Vater sieht das Ergebnis.

**Umfang:** B-761 (Abschluss), B-763 (nur `PenaltyWaived` und Knopfnamen, keine Abnahme), B-1321, B-1323.

**Entwickler-Brief:**

- *Quelle der Wahrheit:* `HomeworkService` (Status, Herkunft, Pause über `DutyCalendar`); das Frontend zeigt nur.
- *Reihenfolge:* Backend zuerst (`PenaltyWaived` am `HomeworkResponse`, B-1321 Filter und Stempel, Seed-Naht), dann Vertrag
  erzeugen, dann Karte (Knopfnamen, `penaltyWaived`, Fokus) und Vater-Liste (Lösch-Meldung, `AbgabeFoto`), zuletzt E2E.
- *Drei Nachbarn je neuer Senke / neuem Feld:*
  - `PenaltyWaived`: Schreiber der Pausen sind `DutyCalendar`/Pausen-Endpunkte (gelesen, nicht geschrieben); die Regel, die
    denselben Malus schon zurückhält, ist `IsMissed` → `dutyDays.InPause` – **dieselbe** Bedingung wiederverwenden, nicht neu
    formulieren; eine Pause, die nach dem Anlegen eingetragen wird, ändert die Antwort beim nächsten Lesen (lazy, kein Schnappschuss).
  - Stempel in `SubmitAsync`: weitere Schreiber des Stempels sind Shop, Skins, Interessen-Wunsch, `AcceptAsync`, `SettleAsync`
    – eine Abgabe parallel zu einem Kauf verliert jetzt ebenfalls („bitte nochmal“); die Dateien der Verliererin werden gelöscht.
  - Seed-Naht: läuft nur mit `Seed:Enabled` **und** dem eigenen Schalter; der Heimnetz- und der Kopie-Server seeden nie.
- *Tor-Checkliste:* kein neuer Fehlercode, keine neue Route (Ratsche `EndpointCoverageGuard` bleibt), kein neuer
  Routen-Parametertyp, kein Datum in einer Meldung. Vertragsfeld additiv → `docs/openapi/v1.json` und ggf.
  `docs/api-examples` ändern sich mit dem Testlauf (vorhergesagt, zählt nicht). Keine Migration.
- *Testweg:* `HausaufgabenTests`/`HausaufgabenFotoTests` (Backend), `HausaufgabenKarte.test.tsx`, `VaterHausaufgaben.test.tsx`,
  neue E2E `schul-hausaufgabe.spec.ts`, dazu `hausaufgabe.spec.ts` als Nachbar.

## Iteration 1 — umgesetzt

**Backend (API-First):**

- `HomeworkResponse.PenaltyWaived` (B-763 E 5): dieselbe Pausen-Bedingung wie `IsMissed` (`dutyDays.InPause(DueOn)`), nie
  zusammen mit `PenaltyCharged`; beim Lesen berechnet, eine später eingetragene Pause zählt.
- B-1321: `HomeworkUploadLimitAttribute` (Ressourcen-Filter) setzt Anfrage- und Multipart-Grenze aus `Media:MaxUploadBytes`
  statt fest 51 MB; `SubmitAsync` liest den Stempel des Kindes vor dem Zählen und bumpt ihn – die parallele Verliererin
  antwortet `409 concurrency_conflict` und löscht ihre Dateien.
- E2E-Naht `SchoolHomeworkSeed` (Schalter `Seed:SchoolHomeworkChild`, nur Playwright): Schul-Vater #5 mit Schul-Kind und je
  einer Schul-Hausaufgabe in Englisch und Mathe, Zeilen wie `ImportAsync` sie schreibt.

**Frontend:** Sohn-Karte mit Knopfnamen „<Text>: <Fach>, fällig <Datum>“ (Ja, erledigt / Abgeben / Foto-Feld), keine
Malus-Drohung bei `penaltyWaived`, Fokus nach ✕. Vater-Liste: „… gelöscht.“ über der Liste, `AbgabeFoto` mit Schlüssel je
Foto und Versuch, „Nochmal laden“.

**E2E:** neue `schul-hausaufgabe.spec.ts` (Sohn bestätigt Mathe, Englisch bleibt offen; Vater sieht „vom Kind erledigt“,
keinen Annehmen-Knopf) – mit `hausaufgabe.spec.ts` und `tagesplan-eingriff.spec.ts` (Nachbar der Seed-Naht): **3 passed**.

## Review — `pugling-reviewer` und `frontend-reviewer`

Kein Blocker. Behebbare Funde, gezählt nach Freigabe 3 (vorhergesagte Zeilen nach Freigabe 12 nicht mitgezählt):

1. 🟡 *frontend:* Die Python-Schreibweise im Textmodus erzeugte CRLF, und `de.ts`/`en.ts` zeigten dadurch rund 1500
   geänderte Zeilen. Alle berührten Dateien laufen jetzt byteweise mit LF.
2. 🟡 *backend:* Der Integrationstest zur Anfragegrenze erreichte den Fehler nicht. `MultipartBodyLengthLimit` gilt je
   Abschnitt, und der TestServer setzt keine Körpergrenze. Er ist ersetzt durch Unit-Tests am Filter (`HomeworkUploadLimitTests`).
3. 🟡 *backend:* Die Reihenfolge „Stempel lesen vor dem Zählen“ war ungeprüft. Der Interceptor bumpt jetzt nach dem Lesen der
   Hausaufgabe, und Mutante P3 (`ReloadAsync` vor dem Bump) wird rot.
4. *eigener Fund im Probelauf an der Kopie:* Jede importierte Schul-Hausaufgabe kommt ohne Fach, also hätten zwei Zeilen
   denselben Knopfnamen gehabt. Behoben mit `lib/hausaufgabe.ts` (`hausaufgabeName`: Fach, sonst die erste Textzeile).
   Mutanten H1, H2 und V5 sind rot.

**4 von höchstens 5** – die Nacht läuft nach Freigabe 3 weiter. Die 🟢-Hinweise sind nicht gezählt:

- Die Lösch-Meldung verschwindet bei der nächsten Änderung: gebaut.
- „Kein Malus (Pause)“ in der Vater-Liste ist eine Produktfrage → [B-1590](backlog/B-1590-vater-hausaufgaben-malus-in-der-pause.md).
- Ein `ForChildAsync` je `OneAsync`, die Seed-Id 5 fest in der Spec und das „, “ außerhalb von `t()`: notiert, nicht gebaut.

## Re-Review & Abnahme

- **Suite** (`dotnet test Pugling.sln -c Release`, nach der letzten Änderung): **3448/3448**, exit 0. Das ist der zweite Lauf: Der erste lief über UTC-Mitternacht und hatte 3447/3448, siehe Retrospektive. `dotnet format --verify-no-changes` meldet unter Windows nur CRLF-Whitespace, und zwar auch an unberührten Zeilen (`Program.cs:101`). Dazu kommt `VorbereitungObenTests.cs` (Import-Reihenfolge) aus der Basis von Spur a. CI prüft unter Linux.
- **Vitest** (voll, `./node_modules/.bin/vitest run`): **1895/1895**, 167 Dateien; `tsc -b` sauber.
- **E2E** (Ports 5233/5183, nach Namen gezählt): `hausaufgabe.spec.ts`, `schul-hausaufgabe.spec.ts`,
  `tagesplan-eingriff.spec.ts` – **3 passed**, je mit „ok“ und Titel im Log.
- **Mutanten** (`mutant-probe.py`, Datei `scratchpad/lauf-c/mutanten2.jsonl`), gemessen an `cefb46a4 + Arbeitsbaum
  geändert`, 2026-12-10 00:41, Grundlinie davor und danach grün:

| Mutante | Stelle | erwartet | gemessen |
|---|---|---|---|
| W1 PenaltyWaived ohne Pause | HomeworkService.cs:426 | red | red |
| W2 PenaltyWaived immer | HomeworkService.cs:426 | red | red |
| W3 PenaltyWaived trotz Buchung | HomeworkService.cs:426 | red | red |
| P1 Abgabe ohne Stempel | HomeworkService.cs:130 | red | red |
| P3 Stempel erst nach dem Zählen gelesen | HomeworkService.cs:130 | red | red |
| P2 Verliererin räumt nicht auf | HomeworkService.cs:135 | red | red |
| G1 Grenze fest (Formular) | HomeworkUploadLimitAttribute.cs:23 | red | red |
| G3 Grenze trotz fester Servergrenze | HomeworkUploadLimitAttribute.cs:31 | red | red |
| G2 Formular-Grenze nicht gesetzt | HomeworkUploadLimitAttribute.cs:33 | red | red |
| K1 Ja-erledigt ohne Zeilenname | HausaufgabenKarte.tsx:118 | red | red |
| K2 Abgeben ohne Zeilenname | HausaufgabenKarte.tsx:186 | red | red |
| K3 Foto-Feld ohne Zeilenname | HausaufgabenKarte.tsx:175 | red | red |
| K4 Malus trotz Pause | HausaufgabenKarte.tsx:89 | red | red |
| K5 Fokus nach letztem Foto fehlt | HausaufgabenKarte.tsx:150 | red | red |
| K6 Fokus beim Nachbarn fehlt | HausaufgabenKarte.tsx:200 | red | red |
| V1 Löschmeldung an der Zeile | VaterHausaufgaben.tsx:156 | red | red |
| V2 Foto-Ergebnis ohne Schlüssel | VaterHausaufgaben.tsx:250 | red | red |
| V3 Nochmal laden ohne neuen Versuch | VaterHausaufgaben.tsx:257 | red | red |
| V4 Löschmeldung bleibt stehen | VaterHausaufgaben.tsx:75 | red | red |
| V5 Vater-Name ohne Ersatz | VaterHausaufgaben.tsx:137 | red | red |
| H1 ohne Fach kein Ersatz aus dem Text | lib/hausaufgabe.ts:14 | red | red |
| H2 Doppelpunkt bleibt im Namen | lib/hausaufgabe.ts:13 | red | red |

**Rollengang** (maschinell, Server von Playwright nach der letzten Änderung gestartet):

- **Sohn** — *abgenommen* (maschinell, kein O-Ton): Er bestätigt Mathe, Englisch bleibt offen. Jeder Knopf nennt Fach und
  Frist. Gefahren durch `schul-hausaufgabe.spec.ts` und `hausaufgabe.spec.ts`.
- **Vater** — *abgenommen:* Die Schul-Hausaufgabe steht als „vom Kind erledigt (aus der Schule, ohne Münzen)“ ohne
  Annehmen-Knopf. Die eigene Hausaufgabe nimmt er mit Foto ab, und die Lösch-Meldung steht über der Liste.
  Offen ist [B-1590](backlog/B-1590-vater-hausaufgaben-malus-in-der-pause.md) als Frage an ihn.
- **Creator** — Regressionszeuge: kein Pfad von ihm im Diff, Suite grün.
- **Probelauf an der Kopie der echten DB** (`kopie-server.sh`, :5223): Die echten Kinder haben keine Pause, also ist
  `penaltyWaived` überall `false`, was stimmt. Die importierten Hausaufgaben haben kein Fach, daraus kam Fund 4.

**Abgenommen:** B-761, B-1321, B-1323 (Commit `8ee9d15a`). **Nicht abgenommen:** B-763, weil die Kamera-Probe am Handy fehlt.

## Retrospektive

**Nachschau:** B-762 und B-1322 (die Nachbarn dieses Sprints) habe ich nachgesehen und nichts gefunden; beide tragen
`nachgeschaut: 2026-12-10`. Index: 637 von 733.

**Was lief:** Die Entscheidungen aus der Vater-Runde vom 2026-12-02 trugen. Der Sprint brauchte keine Rückfrage.

**Was hakte:**

1. *Python im Textmodus schreibt unter Windows CRLF.* Das kostete einen Review-Fund. Abhilfe ohne Tor: Ich schreibe
   byteweise mit LF, und die Lehre steht unter den Werkzeug-Lehren.
2. *Ein hohler Test:* Die Multipart-Grenze gilt je Abschnitt, und der TestServer begrenzt nichts, also konnte der erste
   Test den Fehler nicht sehen. Gefunden hat es der Reviewer, nicht ich.
3. *Die Testfabriken füllen jedes Feld, die Import-Zeilen nicht.* Erst der Blick auf die Kopie fand die fachlosen Namen.

**Mechanik-Änderung (eine):** In der pm-loop-Skill, Step 6, steht jetzt eine Zeile: Zeigt die Änderung Zeilen, die ein
Import schreibt, gehört ein Blick auf genau diese Zeilen in der DB-Kopie zum Rollengang. Das ist eine Verfahrenszeile,
**kein neues Tor**.

**Nebenbefund:** In der ersten vollen Suite fiel `PflichtMalusTests.GerissenePflicht_…` (−90 statt −40), weil der Lauf über
UTC-Mitternacht ging. Allein wiederholt war er grün (23/23). Den Test hat diese Arbeit nicht berührt →
[B-1591](backlog/B-1591-pflichtmalus-test-kippt-um-utc-mitternacht.md).

## Abschlussbericht

- **Branch:** `claude/nachtlauf-2026-12-09-c-f079be` (Basis `cefb46a4`), nicht gepusht und nicht nach `main` gemergt.
  Code-Commit `8ee9d15a`, danach der Doku-Commit mit diesem Protokoll.
- **Abgenommen:** B-761, B-1321, B-1323. **In Arbeit, wartet auf einen Menschen:** B-763 (Kamera-Probe am Handy).
- **Neu:** B-1590 (Wunsch, Frage an den Vater), B-1591 (Defekt, Test-Flake um Mitternacht).
- **Tests:** Suite 3448/3448 · Vitest 1895/1895 · E2E 3 passed · Mutanten 22/22 rot.
- **Migrationen:** keine.
- **Fragen an den Vater:**
  1. B-763: Kamera-Probe am Handy, also ein Foto vom Heft über die Karte abgeben.
  2. B-1590: Soll die Vater-Liste in einer Pause „kein Malus (Pause)“ zeigen?
- **Halt:** Der Umfang der Spur ist abgearbeitet. Kein neues Tor, 4 Funde (≤ 5), darum endet die Spur hier, nicht wegen
  einer Halt-Regel. Die anderen Spuren habe ich nicht berührt.
