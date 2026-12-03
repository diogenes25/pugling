---
tags: [typ/protokoll, bereich/pm]
---

# PM-Sitzung: Nachtlauf 2026-12-02 – Hausaufgaben mit Foto, Klausur-Anker

**Datum:** 2026-12-02 (gestartet am Abend des 2026-12-01) · **Moderation:** PM (Opus 5.5, unbeaufsichtigt)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Die am 2026-12-01 mit dem Vater gegrillten Stories bauen: Hausaufgaben-Fotos (B-761 → B-762 → B-763), danach
den Klausur-Anker (B-745).

**Auftrag:** `docs/nachtlauf.md` → „Der Auftragstext", Freigaben 1–11 wörtlich, erteilt über die startende Sitzung.
**Branch:** `claude/nachtlauf-2026-12-02-fb51e8` im eigenen Worktree, Basis `main` `1b992f5b` (beim Start per
Fast-Forward von `7f15f72a` dorthin gezogen; der Worktree war auf einem älteren `main`-Stand angelegt). Nichts gepusht,
nichts nach `main` gemergt.

## Sprint A — Hausaufgaben mit Foto

**Sprint-Ziel:** Der Sohn gibt eine Hausaufgabe mit einem Handyfoto ab, und nur der Vater sieht das Foto – nach Anmeldung,
30 Tage nach der Annahme ist es weg.
**Umfang:** B-761 (Backend), B-762 (Vater-Web), B-763 (Sohn-App).

**Entwickler-Brief:**

- **Quelle der Wahrheit:** `HomeworkService` (B-760) – Abgabe, Annahme, Malus. Die Abgabe `POST student/homework/{id}/submissions`
  wird zum Multipart-Upload mit 1–5 Fotos; ohne Foto gibt es keine Abgabe (Entscheidung 6). Das ist der Senke-Punkt: jede
  Abgabe läuft durch `SubmitAsync`, jede Löschung durch `PurgeExpiredPhotosAsync`.
- **Ablage:** Ordner `pugling-homework-photos` neben der DB (Muster `pugling-keys`, B-654), ein Unterordner je Kind,
  Dateiname eine frische GUID. Nie unter `/media`.
- **Guards:** Eigentum am Upload (Kind nur eigene Hausaufgabe), Supervisor-Abruf über `ChildOwnershipFilter`, Größe
  (`Media:MaxUploadBytes`), Dekodieren und neu kodieren (`MediaImageProcessor.ProcessDocument`, 2048 px, WebP, ohne EXIF),
  höchstens fünf Fotos je Abgabe, Löschfrist lazy (Liste, Abruf, Login des Kindes).
- **Migration:** `HausaufgabenFotos` – rein additiv, neue Tabelle `HomeworkPhotos`.
- **Naht zu B-1260:** Die Sohn-Karte „Ja, erledigt" (B-1260, live auf der echten DB) ruft die Abgabe ohne Foto. Mit B-761
  allein liefe sie in `400`. **Sprint A darf darum nur als Ganzes nach `main`** – B-763 stellt die Karte auf die
  Foto-Abgabe um.
- **Reihenfolge:** B-761 → B-762 → B-763; ein gemeinsamer E2E `hausaufgabe.spec.ts` ist der Rollengang für Vater und Sohn.

## Iteration A — umgesetzt

### B-761 – Foto-Ablage (Backend)

- Abgabe als Multipart mit 1–5 Fotos, neu kodiert (WebP, 2048 px, EXIF-Drehung angewandt, Metadaten weg, höchstens 50 MP), Ablage
  im Ordner neben der DB, Abruf nur mit Token (Kind, Supervisor des Kindes), `no-store`; Löschfrist 30 Tage nach Annahme, lazy
  (Liste, Abruf, Login des Kindes); Dateien folgen dem Löschen von Hausaufgabe, Kind und verwaistem Kind.
- Migration `HausaufgabenFotos` (rein additiv: Tabelle `HomeworkPhotos`). Probe an der Kopie: siehe Rollengang.
- Lesart von Entscheidung 7 im Verlauf der Story (fünf je *Prüfrunde*); der Reviewer hat sie gegengeprüft.
- `HausaufgabenFotoTests` (15 Fälle), 22 Mutanten alle rot (Tabelle im Verlauf von B-761).
- Review `pugling-reviewer`: 0 🔴, 4 🟡 behoben, 🟢 teils behoben, Rest als B-1321.

**Fund-Zähler Sprint A (Freigaben 3, 10, 11):**

| # | Fund | Quelle | Einstufung | Behebung ändert | zählt |
|---|---|---|---|---|---|
| 1 | Fremdschlüssel-Liste verlangt `HomeworkPhoto.SubmissionId` | roter Wächter `SchemaGuardTests` | ohne (gilt 🟡) | Test | ja |
| 2 | Marke trotz gescheitertem Löschen | Review | 🟡 | Code | ja |
| 3 | Ausnahme beim Löschen bricht den Kinder-Login | Review | 🟡 | Code | ja |
| 4 | EXIF-Drehung geht verloren | Review | 🟡 | Code | ja |
| 5 | keine Pixelgrenze vor dem Dekodieren | Review | 🟡 | Code | ja |
| – | Text für fehlende Datei, Abruf-Test, Code-Prüfung, Beschriftung, Hinweis | Review | 🟢 | – | ohne Zählung |
| – | Anfragegrenze aus Konfiguration, parallele Abgabe | Review | 🟢 | – | ohne Zählung, als B-1321 zurückgestellt |
| 6 | Abdeckungs-Ratsche verlangt 351 statt 349 (zwei neue Foto-Routen) | roter Wächter `EndpointCoverageGuard` (volle Suite 3066/3066 bestanden, Exit 1 durch `Test Assembly Cleanup Failure`) | ohne (gilt 🟡) | Test | **ja** |

Stand nach B-761 (Funde 1–5): **5**; Fund 6 kam mit der vollen Suite vor dem Commit.

**Zähler Sprint A: 6 > 5 – der gesamte Lauf endet hier (Freigabe 3).** Danach nur noch: Ratsche auf 351 (sonst wäre kein Stand
grün committbar), volle Suite, die gebaute Arbeit sichern, Migrationsprobe, Nachschau, Protokoll. Nicht mehr: Feld
`PenaltyWaived` für B-763 (angefangen, zurückgenommen), `frontend-reviewer`, Mutanten im Frontend, E2E, Rollengang, B-745.

Ehrlich dazu: Fund 1 und Fund 6 sind keine Fehler im Sinn von „etwas war falsch“, sondern die vorgesehenen Pflichtschritte zweier
Tore (eine neue Beziehung verlangt ihre Zeile, eine neue Route hebt die Ratsche). Ich habe sie nach der strengen Lesart von Freigabe 11
gezählt, weil ihre Behebung Tests ändert und sie nicht 🟢-artig (Kommentar, Doku, Kosmetik) sind. Ohne sie stünde der Zähler bei 4 und
der Lauf liefe weiter. Das ist die erste Frage an den Vater (unten) und der Retro-Vorschlag.

### B-762 / B-763 – Oberfläche (gebaut, nicht geprüft)

- Vater: Reiter „📚 Hausaufgaben“ im Kind-Hub (anlegen, Fotos per Token, annehmen, Nacharbeit mit Notiz); „Schule“ behält nur den
  WebUntis-Import. Sohn: Foto-Abgabe an der Karte aus B-1260 (1–5 Fotos, Kamera angeboten), Fehler an der Karte.
- Vitest gesamt **1637/1637**, `tsc -b` sauber. `frontend/e2e/hausaufgabe.spec.ts` geschrieben, **nicht gelaufen**.

## Runde A — Re-Review / Abnahme

**Rollengang nicht gelaufen** – der Lauf endete vorher (Zähler). Darum keine Story abgenommen; B-761, B-762, B-763 stehen auf
`in-arbeit` mit `wartet_auf`.

- **Vater:** nicht abgenommen. Gebaut und per Vitest belegt; was er noch klicken muss: E2E `hausaufgabe.spec.ts` laufen lassen oder
  im Kind-Hub eine Hausaufgabe anlegen, als Kind mit Foto abgeben, Foto ansehen, zurückgeben, annehmen.
- **Sohn:** nicht abgenommen. Zusätzlich die Handy-Probe „öffnet ‚Foto vom Heft‘ die Kamera?“ (nur am Gerät, B-31-Fall).
- **Creator:** Regressionszeuge – keine Creator-Route im Diff; `MediaImageProcessor.Process` (Creator-Upload) unverändert, nur eine
  neue Methode daneben; Backend-Suite 3066/3066, Exit 0.
- **Migration `HausaufgabenFotos`** an einer Kopie der echten DB geprobt (`kopie-server.sh … 5207`, Kopie vom 2026-12-01 16:36):
  läuft ein, Tabelle `HomeworkPhotos` da, `__EFMigrationsHistory` 50 → 51. Gezählt vorher/nachher gleich: Children 4/4,
  ChildPointsEntries 1592/1592, ItemProgress 295/295, Homeworks 0/0, HomeworkSubmissions 0/0, Klassenarbeiten 6/6,
  ChildSubjectLevels 6/6.

## Retrospektive

**Nachschau:** B-1303, B-681, B-1310, B-1311 (die vier noch ungesehenen Abnahmen des Vorlaufs; B-656/B-604 trugen schon
`nachgeschaut`) – ausgeführt von einem Lese-Agenten, Ergebnis gegengelesen. **B-1303: Entgleitung** bei AK 3 – `e68e863c` kürzte in
`backend/Pugling.Api/CLAUDE.md:170` die Grenze −1000…1000 weg, die der AK verlangt → **B-1320** (`entgangen_bei: [B-1303]`). B-681,
B-1310, B-1311 sauber, je mit benanntem Prüfpunkt im Verlauf der Story. `nachgeschaut: 2026-12-02` an allen vier gesetzt.
Index: **Nachgeschaut 620 von 679** (vorher 616).

**Was die eigenen Tore durchgelassen haben:** Die vier 🟡 des Reviews (Löschmarke trotz gescheitertem Löschen, Ausnahme im Login,
EXIF-Drehung, Pixelgrenze) fand kein Test und keine Mutante, weil die Tests nur den bedachten Fall beschrieben – „Datei lässt sich
löschen“, „PNG ohne EXIF“. Das ist das bekannte Profil „enger Betrachtungsraum“ (`docs/nachtlauf.md`); hier hat der Reviewer es
gefangen, wie vorgesehen. Von außen kam nichts.

**Mechanismus (nur VORSCHLAG, Freigabe 3 – nichts gelandet):**

- **(DA) Vorhergesagte Pflichtzeilen zählen nicht.** Ein roter Wächter, dessen Behebung genau eine Zeile in einer gepinnten Liste bzw.
  einen Zählwert nachzieht (`SchemaGuardTests`-Listen, `EndpointCoverageGuard.FullRunTouchedActions`), zählt **nicht** auf den
  Fünfer-Zähler, *wenn* der Entwickler-Brief des Sprints ihn vorher benannt hat („neue FK → Zeile in G…; zwei neue Routen → Ratsche
  +2“). Was der Brief nicht vorhersagt, zählt weiter (Freigabe 11). Grund: diese Läufe enden sonst an der eigenen Buchhaltung –
  heute zwei von sechs Zählern, beide ohne Fehler. Ort: Freigabe 11 in `docs/nachtlauf.md`. Ablehnbar, wenn der Vater die strenge
  Lesart gerade so will.

**Bewusst ungedeckt:** Die Frontend-Hälfte von Sprint A hat keinen Reviewer und keine Mutanten gesehen.

## Fortsetzung — Sprint A fertig prüfen (Freigabe 12)

Der Vater hat Frage 1 mit „nein“ beantwortet (Freigabe 12, `main` `46ae88ad`, per Merge geholt). Damit stand der Zähler von
Sprint A rückwirkend bei **4**: Fund 1 (FK-Liste) und Fund 6 (Ratsche) laufen als „vorhergesagt, ohne Zählung“.

| # | Fund | Quelle | Behebung | Zählt |
|---|---|---|---|---|
| 5 | Klappknopf „Hausaufgabe anlegen“ und Absende-Knopf „Anlegen“ treffen denselben Namen (Regel `AddPanel` in `frontend/CLAUDE.md`) | E2E `hausaufgabe.spec.ts`, erster Lauf rot (strict mode violation) | rote Probe in `VaterHausaufgaben.test.tsx`, Klappknopf heißt „Neue Hausaufgabe“ | ja |
| 6–13 | 8 🟡 des `frontend-reviewer` über `c462f9fb` | Review | **nicht gebaut** → [B-1322](backlog/B-1322-hausaufgaben-frontend-review-funde.md) | ja |

- **E2E** `hausaufgabe.spec.ts` (eigene Temp-DB, API :5207, Web :5177): nach Fund 5 **1 passed**, an der Ausgabe gelesen.
- **Rollengang** an der Kopie der echten DB (:5207), über die API, weil das Browser-Fenster ausgeblendet war: Vater legt an, der
  Sohn scheitert ohne Foto (`validation_error`), mit einer Nicht-Bild-Datei (`media_not_an_image`) und mit **sechs Fotos
  (`homework_photo_limit`)**, zwei Fotos gehen durch. Annehmen und Nacharbeit trägt nur die E2E, an der Kopie nicht mehr gefahren.
- **Mutanten Frontend:** 29 vorbereitet (`HausaufgabenKarte`, `VaterHausaufgaben`), **nicht gelaufen**. Der Reviewer meldet V14
  (`revokeObjectURL`) als ungedeckt.
- **Halt:** Der Reviewer meldete 8 🟡, der Zähler stand bei 5. Schon der erste Fix wäre Fund 6 gewesen, also endet der Lauf nach
  Freigabe 3. Nichts davon ist gebaut.
- **Tests am Stand:** Vitest **1638/1638**, `tsc -b` Exit 0. Backend unverändert seit dem grünen Lauf (3066/3066).
- **Abgenommen:** keine. B-761, B-762 und B-763 bleiben `in-arbeit`.
- **Fragen 3–5** sind unentschieden, der gebaute Stand bleibt wie beschrieben: keine Foto-Ausnahme für B-1260, fünf Fotos je
  Prüfrunde, kein `PenaltyWaived`. Keine Abnahme hing in diesem Zug an ihnen, weil schon B-1322 sie blockiert.

### Retro Sprint A

- **Nachschau:** Die E2E fand, was 1637 Vitest-Fälle nicht fanden. RTL vergleicht Namen exakt, Playwright als Teilstring. Die
  Regel steht in `frontend/CLAUDE.md`, aber kein Tor hält sie. Vorschlag **(DB)**: ein Vitest-Wächter über alle `AddPanel`-Labels
  gegen die Absende-Knöpfe darin, oder die E2E einer neuen Fläche vor dem Review laufen lassen.
- **Vorschlag (DC):** Den `frontend-reviewer` im selben Sprint laufen lassen, in dem die Oberfläche gebaut wird, nicht erst nach
  einem Halt. Acht 🟡 auf einmal sprengen den Zähler, verteilt auf zwei Iterationen hätten sie es vielleicht nicht getan.
  Entscheidung beim Vater.

## Sprint B-1322 — die Review-Funde (eigener Zähler)

Der Nutzer hat auf die Frage „Darf B-1322 den Zähler in einem eigenen Sprint neu beginnen?“ mit **„Ja, eigener Sprint“** geantwortet.
Sprint-Ziel aus Rollensicht: Der Vater sieht nach einem WebUntis-Import die neuen Aufgaben und kann eine vertippte löschen. Der
Sohn sieht die Frist und gibt auch mit der Kamera mehrere Fotos ab.

| # | Fund | Quelle | Behebung | Zählt |
|---|---|---|---|---|
| 1 | `tsc` TS6133: unbenutzte Variable im neuen ✕-Knopf | eigener Fund beim Bauen | `(_, i)` | ja (Freigabe 11) |
| 2 | Wächter B-447 rot: `formatDate` in der Arcade statt `arcadeDatum` | `datum.test.ts` | `arcadeDatum(h.dueOn, i18n.language)` | ja |
| 3 | 🟡 Re-Review: die Meldung „zu groß“ sagt nicht, welches Foto | `frontend-reviewer` | Knopf „Foto n – zu groß ✕“ samt `aria-label`, Test erweitert | ja |
| – | 🟢 `aria-live` an der Foto-Anzahl | Re-Review | sofort behoben | ohne Zählung |
| – | 🟢 Fokus nach ✕, keine Meldung nach dem Löschen, Fotos neu geholt beim Reiterwechsel | Re-Review | → [B-1323](backlog/B-1323-hausaufgaben-frontend-feinschliff.md) | ohne Zählung |

- **Gebaut:** die acht Punkte aus [B-1322](backlog/B-1322-hausaufgaben-frontend-review-funde.md), je mit einem Test. **12 rote Proben**,
  jede rot genau im Test ihres Funds (Fund 4 nach dem Wechsel auf `arcadeDatum` noch einmal geprobt).
- **E2E** `hausaufgabe.spec.ts` (Temp-DB, :5207/:5177): **1 passed**, an der Ausgabe gelesen.
- **Tests:** Vitest **1646/1646**, `tsc -b` Exit 0. Kein `.cs` geändert, das Backend bleibt bei 3066/3066.
- **Abgenommen:** **B-1322** und **B-762**.
- **Nicht abgenommen:**
  - **B-761** wartet auf Frage 4.
  - **B-763** wartet auf die Fragen 3 und 5 sowie die Handy-Probe der Kamera. Beides entscheide ich nicht selbst.
- **Zähler:** 3, der Sprint endete regulär.

### Retro Sprint B-1322

- **Nachschau:** Der Datums-Wächter (B-447) fing, was ich beim Bauen übersah: In der Arcade nahm ich `formatDate` aus der
  Vater-Seite. Das Tor tut, wofür es da ist, eine neue Regel braucht es nicht.
- Das Re-Review fand ein neues 🟡 in einem Fix: Eine Sperre mit Meldung ist erst fertig, wenn sie auch sagt, *woran* es liegt.
- **Vorschlag (DD):** Den Re-Review-Lauf in den Sprint einplanen, statt ihn als Abschluss zu sehen. Hier hätte ein viertes 🟡 den
  Lauf nicht beendet, ein sechster Fund schon. Entscheidung beim Vater.
- **Werkzeug:** Ein `cat > datei` ohne Heredoc wartet ewig auf Eingabe. Ein Python-`print` mit `✕`/`×` scheitert auf Windows ohne
  `PYTHONIOENCODING=utf-8`. Beides kostete einen Probenlauf, steht in der Memory.

## Offene Fragen an den Vater

1. **Zählen Pflichtzeilen der Tore (Fund 1 und 6)?** Nach meiner strengen Lesart ja – deshalb endete der Lauf. Wenn nein: Vorschlag (DA). **Antwort 2026-12-02: nein** – (DA) gelandet als Freigabe 12 in `docs/nachtlauf.md` (main `46ae88ad`).
2. **Sprint A nur als Ganzes nach `main`.** B-761 allein lässt die Sohn-Karte aus B-1260 („Ja, erledigt“ ohne Foto) in `400` laufen; erst
   mit `c462f9fb` (B-762/B-763) passt die Oberfläche. Vor dem Merge stehen aus: `frontend-reviewer`, E2E `hausaufgabe.spec.ts`,
   Rollengang.
3. **„Ja, erledigt“ ist weg.** Seit Entscheidung 6 (B-761) zählt nur eine Abgabe mit Foto; die Sohn-Karte bietet darum nur noch die
   Foto-Abgabe. Bestätigen, dass die WebUntis-Hausaufgaben (B-1260) damit ebenfalls ein Foto brauchen.
4. **Lesart „höchstens fünf Fotos je Abgabe“** als je *Prüfrunde* (seit deiner letzten Annahme/Rückgabe) – bestätigen.
5. **Pausen-Hinweis (B-1023 an B-763):** die Karte droht in einer Pause weiter mit dem Malus; das Feld `PenaltyWaived` ist nicht gebaut.

## Abschlussbericht

- **Abgenommen:** keine.
- **Gebaut, `in-arbeit`:** B-761 (`5d9e5ac1`, reviewt, 22 Mutanten rot), B-762 und B-763 (`c462f9fb`, ungeprüft).
- **Nicht begonnen:** B-745 (Größe neu geprüft: mit dem Anker weiter **M** – reine Funktion, Aufruf im `PATCH`, zwei Spalten am
  `ChildSubjectLevel`), B-596, B-650, B-625.
- **Angelegt:** B-1320 (Nachschau-Fund zu B-1303), B-1321 (🟢 aus dem Review von B-761).
- **Halt:** Fund-Zähler Sprint A bei 6 (Freigabe 3), siehe oben.
- **Branch:** `claude/nachtlauf-2026-12-02-fb51e8` (Basis `main` `1b992f5b`), ungepusht, nicht gemergt. Letzter Commit: siehe
  `git log` (Protokoll-Commit nach `c462f9fb`).
- **Tests:** Backend `dotnet test Pugling.sln -c Release` **3066/3066, Exit 0** (direkt gelesen, ohne Pipe), nach dem Nachziehen der
  Ratsche; davor 3066/3066 mit Exit 1 (Ratsche) und im ersten Lauf 3058/3059 (Fremdschlüssel-Liste). `dotnet format Pugling.sln
  --verify-no-changes` Exit 0. Frontend Vitest 1637/1637, `tsc -b` sauber. E2E: nicht gelaufen.
- **Migration:** `20261201142451_HausaufgabenFotos`, rein additiv, an der Kopie geprobt (Zahlen in Runde A).

### Antworten des Vaters auf die Fragen 3–5 (2026-12-02)

- **3:** nein – WebUntis-Hausaufgaben (B-1260) brauchen kein Foto; „Ja, erledigt“ erledigt sie sofort, ohne Annahme, ohne Foto-Knopf
  (B-761 Entscheidung 9, B-763 Entscheidung 4).
- **4:** ja – fünf Fotos je Prüfrunde, wie gebaut (B-761 Entscheidung 8).
- **5:** ja, vor der Abnahme – `PenaltyWaived` am `HomeworkResponse`, keine Malus-Drohung in der Pause (B-763 Entscheidung 5).
