---
tags: [typ/story, status/abgenommen, bereich/training, bereich/belohnung, rolle/student, rolle/supervisor, bereich/medien]
aliases: [Foto-Ablage Hausaufgabe]
status: abgenommen
prio: P2
art: Wunsch
groesse: M
wo: backend
migration: ja
vertragsbruch: nein
quelle: "B-687"
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: "2026-12-11"
wartet_auf: ""
---

# B-761 · Hausaufgaben-Foto: authentifizierte Ablage, Upload des Kindes und Löschfrist (Backend)

Der zweite Backend-Teil von [B-687](B-687-hausaufgabe-mit-foto-nachweis.md): das Foto vom Heft eines Kindes, nie öffentlich, nur für das Kind und
berechtigte Supervisor lesbar, mit Löschfrist. **Hängt am Ablageweg**, den B-684 (`idee`) und diese Story gleich lösen sollen.

## User Story

Als **Supervisor** möchte ich, dass das Foto der Hausaufgabe meines Kindes nur ich und mein Kind sehen und dass es nach einer Frist verschwindet,
damit ein Kinderfoto nicht öffentlich im Netz liegt.

## Ist-Stand am Code

Pfade relativ zu `backend/Pugling.Api/`; gemessen am 2026-11-20.

- Mediendateien werden **öffentlich und ohne Anmeldung** ausgeliefert (`Program.cs:598-607`, `UseStaticFiles` mit `RequestPath = media.PublicPath`).
- Upload gibt es nur für den Creator: `MediaAssetsController` mit `[Authorize(Roles = Roles.Creator)]` (`Controllers/Creator/MediaAssetsController.cs:25`),
  `POST creator/media/upload` (`:214`), Größengrenze `MediaOptions.MaxUploadBytes` = 10 MB (`Services/Shared/MediaStorage.cs:19`), dekodieren und neu
  kodieren über `images.Process` (`:244`).
- Ein Student-Upload und eine geschützte Auslieferung: **nicht gefunden**.

## Die echte Lücke

Ein eigener Ablageweg: geschützte Auslieferung, Student-Upload, Löschfrist und die Anbindung an die Abgabe aus B-760. Die Entscheidung dazu fehlt.

## Entscheidungen

*Entscheidungen stammen aus [B-687](B-687-hausaufgabe-mit-foto-nachweis.md): stellvertretend entschieden im Vorbereitungslauf 2026-11-20 (Sonnet), unbestätigt. Die Nummern der Entscheidungen verweisen dorthin.*

1. **Untergrenze (B-687 Entscheidung 5), festgeschrieben:** nie öffentlich; lesen darf nur ein berechtigter Supervisor des Kindes und das Kind selbst;
   dekodieren und neu kodieren wie `images.Process`; Größenlimit mit `400`; eine **Löschfrist**.
2. **Anti-Cheat ist die Abnahme des Vaters** (B-687 Entscheidung 4): der Server speichert die Zeit des Hochladens (`UploadedAt`, Serverzeit), keine
   EXIF-Auswertung.
3. **Ort: ein eigener Ordner neben der DB** (wie der Schlüsselbund aus B-654), außerhalb der öffentlichen Medien und nicht im Repo;
   `scripts/heimnetz.ps1` sichert ihn mit. Vom Vater entschieden am 2026-12-01. Verworfen: Foto als Blob in der DB (DB wächst je Foto um 0,5–2 MB).
4. **Auslieferung als Blob:** ein geschützter Endpunkt; das Frontend holt das Bild per `fetch` mit Token und zeigt es als Object-URL.
   Verworfen: kurzlebiger signierter Link (in seiner Laufzeit für jeden mit dem Link lesbar). Vater, 2026-12-01.
5. **Löschfrist: 30 Tage nach der Annahme durch den Vater**, gelöscht lazy beim nächsten Zugriff bzw. Login, kein Hintergrunddienst.
   Die Abgabezeile bleibt und zählt weiter. Verworfen: 14 Tage, bis Schuljahresende. Vater, 2026-12-01.
6. **Eine Abgabe zählt erst mit mindestens einem Foto** (AK 5 bestätigt), und **B-684 nutzt denselben Ablageweg** (Ordner und
   Auslieferung) für Klausur-Scans. Vater, 2026-12-01.
7. **Höchstens fünf Fotos je Abgabe**; ein sechstes wird mit `400` abgelehnt (schließt den Review-Fund aus B-760: keine Obergrenze).
   Verworfen: genau eins mit Ersetzen, bis zu zehn. Vater, 2026-12-01.
8. **Die fünf Fotos gelten je Prüfrunde:** nach einer Rückgabe zur Nacharbeit zählt die Grenze wieder ab null; die Fotos der
   früheren Runde bleiben bis zur Löschfrist. Verworfen: fünf über alle Runden. Vater, 2026-12-02.
9. **Ausnahme von Entscheidung 6: Hausaufgaben aus WebUntis (B-1260) brauchen kein Foto.** Dort genügt „Ja, erledigt“, und die
   Hausaufgabe ist damit sofort erledigt, ohne Annahme durch den Vater; ein Foto wird dort nicht angeboten. Die Foto-Pflicht
   gilt nur für Hausaufgaben, die der Vater selbst anlegt. Verworfen: Foto-Pflicht für alle; Foto freiwillig; „Ja, erledigt“
   zur Annahme durch den Vater. Vater, 2026-12-02.
10. **Die erledigte Schul-Hausaufgabe bringt keine Münzen** (Folge von Entscheidung 9): „Ja, erledigt“ wendet nur den Malus ab,
    das Wallet bleibt unberührt – ein Tipp ohne Nachweis bucht nie Münzen. Verworfen: dieselben Münzen wie bei der Annahme.
    Vater, 2026-12-03.

## Akzeptanzkriterien

Nummerierung folgt B-687; die Entscheidung über den Ablageweg ist die Voraussetzung.

1. (B-687 AK 1) Ein Kind lädt ein Foto hoch; der Vater sieht es nur nach Anmeldung als berechtigter Supervisor des Kindes. *Rot, wenn das Foto unter einer
   öffentlichen Medien-URL (`Program.cs:598-607`) erreichbar ist oder ein fremder Supervisor es abrufen kann.*
2. (B-687 AK 2, Datei-Hälfte) Ein Student lädt nur für **seine** Hausaufgabe hoch. *Rot, wenn die Eigentumsprüfung am Upload fehlt.*
3. (B-687 AK 3) Ein Upload über dem Limit oder ein Nicht-Bild wird mit `400` abgelehnt. *Rot, wenn die Prüfung aus `MediaAssetsController.cs:224` und `:244` beim
   Nachbau fehlt.*
4. (**neu, aus Entscheidung 1**) Nach Ablauf der Löschfrist ist die Datei weg und die Zeile benennt das („Foto gelöscht“); die Abgabe zählt für den Malus weiter.
   *Rot, wenn die Löschung die Abgabezeile entfernt (dann kostet die Hausaufgabe nachträglich einen Malus) oder die Datei liegen bleibt.*
5. (**neu, aus B-687 Entscheidung 2**) Eine Abgabe **zählt erst mit mindestens einem Foto**, sobald dieser Teil gebaut ist – für
   Hausaufgaben, die der Vater anlegt (Entscheidung 9). *Rot, wenn ein leerer Abgabe-Aufruf den Malus abwendet.*
6. (**neu, aus Entscheidung 9 und 10**) Eine Hausaufgabe aus der Schule bestätigt das Kind ohne Foto
   (`POST student/homework/{id}/confirmation`); sie ist danach `Done`: endgültig, ohne Annahme, ohne Münzen, und rechtzeitig
   bestätigt wendet sie den Malus ab. Die Foto-Abgabe lehnt sie ab, die Bestätigung lehnt eine Hausaufgabe vom Vater ab (`400`);
   Annehmen, Nacharbeit und ein zweites Bestätigen antworten `409 homework_done`. *Rot, wenn die Bestätigung ein Foto verlangt,
   beim Vater zur Annahme landet, Münzen bucht oder eine Hausaufgabe vom Vater ohne Foto erledigt.*

## Schätzung

**Größe: M** – wie der Batch-Pfad im `MediaSelector` (B-03): ein neuer, abgesicherter Pfad neben dem vorhandenen, Bildverarbeitung wird wiederverwendet.
Wächst auf L, falls die Löschfrist einen Hintergrunddienst braucht (heute gibt es keinen Zeitgeber).

Nachgesehen am 2026-11-20:

- **`wo: backend`.** Kein Frontend in diesem Teil.
- **`migration: ja`.** Mindestens eine Dateizeile je Abgabe (`HomeworkSubmission` aus B-760 bekommt die Datei-Referenz oder eine Kindtabelle) und ein Löschzeitpunkt.
- **`vertragsbruch: nein`.** Neue Route und neue Antwort.
- **Bau-Sperre:** Der Ablageweg ist zurückgestellt, B-684 ist `idee`. Erst bauen, wenn der Nutzer ihn entschieden hat. Das ist der Grund für `wartet_auf`.
- **Wallet:** berührt das Konto nicht.

### Risiken

1. **Löschfrist ohne Zeitgeber.** Es gibt keinen Hintergrunddienst (`SettleClosedPeriodsAsync` läuft lazy beim Login); eine Frist muss lazy oder mit einem Dienst laufen.
2. **Auslieferung hinter der Anmeldung.** Ein `<img src>` im Browser sendet keinen `Authorization`-Header; die Auslieferung muss eine Form haben, die der Browser
   laden kann (kurzlebiger Link oder Abruf als Blob). Das ist der eigentliche Entscheidungsgrund.
3. **Dateisystem.** Wo die Dateien liegen, muss die Sicherung des Heimnetzes (`scripts/heimnetz.ps1`) kennen, sonst gehen sie beim Umzug verloren oder
   landen im Repo.
4. **Datenschutz:** ein Kinderfoto; Frist und Zugriff gehören in die Doku.

### Angriffsplan

1. Entscheidung über den Ablageweg mit B-684 einholen (kein Code).
2. Speicher und geschützte Auslieferung, Upload mit den Prüfungen aus `MediaAssetsController`, Löschfrist.
3. Anbindung an `HomeworkSubmission` und an die Abrechnung (AK 5).

### Testweg

- Neue Klasse `HausaufgabenFotoTests` (Vorbild `MediaUploadTests`): AK 1 bis 5; zusätzlich ein Test, der die öffentliche Medien-URL abfragt und `404` erwartet.
- `OwnershipMatrixTests` für die neuen Routen.
- Vor der Abnahme: `pugling-reviewer`.

## Verlauf

- 2026-11-20 · aus B-687 geteilt und geschaetzt (Vorbereitungslauf, Sonnet): M (L mit Dienst), backend, Migration ja, kein Vertragsbruch. **Bau-Sperre:** Ablageweg mit B-684 (`idee`) offen, deshalb `wartet_auf`.
- **2026-11-24** — geprüft im Nachtlauf J, **nicht gebaut**: `wartet_auf` gilt weiter, B-684 steht auf `idee`, der Ablageweg
  (Ort, Auslieferung hinter der Anmeldung, Mechanik und Länge der Löschfrist) ist nirgends entschieden. B-760 liefert die Naht:
  `HomeworkSubmission` (eine Zeile je Abgabe mit `SubmittedAt`) bekommt hier die Datei-Referenz, AK 5 („zählt erst mit Foto“)
  setzt an `HomeworkService.SettleAsync`/`InTime` an. Aus dem Review von B-760 (🟢, hierher verschoben): die Abgabe-Route kennt
  keine Obergrenze je Hausaufgabe – mit Dateien braucht sie eine (oder „letzte ersetzen“).
- **2026-11-29** — geprüft im Nachtlauf b, **nicht gebaut**: der Ablageweg der Fotos (B-684 weiter `idee`) und die Frage „Abgabe vorerst ohne Foto?“ sind unverändert offen (Protokoll `pm-sitzung-2026-11-29-b.md`, offene Fragen an den Vater).
- **2026-12-01** — Ablageweg im Dialog mit dem Vater gegrillt (Entscheidungen 3–7): Ordner neben der DB, Abruf als Blob, 30 Tage nach Annahme lazy, Foto Pflicht, B-684 teilt den Weg, höchstens fünf Fotos je Abgabe. `wartet_auf` aufgehoben; Entscheidungen 1–2 damit ebenfalls bestätigt.
- **2026-12-02** — gebaut im Nachtlauf (Sprint A, Protokoll `pm-sitzung-2026-12-02-nachtlauf.md`). Nachprüfung vor dem Bau: keine
  „Nachprüfung"-Zeile; die echte DB hat **0** Hausaufgaben (Kopie gezählt), die Foto-Pflicht trifft also keine Altzeile.
  - **Bau:** Tabelle `HomeworkPhotos` (Migration `HausaufgabenFotos`, rein additiv), Ordner `pugling-homework-photos` neben der DB
    (`HomeworkPhotoStore`, `HomeworkPhotos:Path`, ein Unterordner je Kind, GUID-Namen), `heimnetz.ps1` **spiegelt** ihn (`robocopy /MIR`,
    damit die Löschfrist auch in der Sicherung greift), `.gitignore`. Die Abgabe `POST student/homework/{id}/submissions` ist jetzt
    Multipart mit 1–5 Fotos (Feld `photos`) – **Vertragsbruch** gegenüber B-760 (Abgabe ohne Rumpf), daher `vertragsbruch: ja`; einziger
    Verbraucher außer Tests: die Sohn-Karte aus B-1260, die B-763 umstellt. Abruf `GET student/homework/{hid}/photos/{pid}` und
    `GET supervisor/children/{cid}/homework/{hid}/photos/{pid}` (`image/webp`, `no-store`), `410 homework_photo_deleted`,
    `400 homework_photo_limit`. Neu kodiert über `MediaImageProcessor.ProcessDocument` (2048 px, WebP, EXIF-Drehung angewandt, Metadaten
    verworfen, höchstens 50 MP vor dem Dekodieren). Client: `SubmitHomeworkAsync(photos)`, `GetMyHomeworkPhotoAsync`, `GetHomeworkPhotoAsync`.
  - **Lesart von Entscheidung 7 („höchstens fünf Fotos je Abgabe“):** gezählt wird je *Prüfrunde* – alle Fotos seit der letzten Durchsicht
    des Vaters (`ReviewedAt`); mehrere Aufrufe heben die Grenze nicht, eine Nacharbeit öffnet fünf neue. So schließt sie den B-760-Fund
    (keine Obergrenze), ohne die Nacharbeit zu blockieren. Der Reviewer hat die Lesart gegengeprüft.
  - **Löschfrist:** 30 Tage nach der Annahme, lazy in `PurgeExpiredPhotosAsync` (Liste beider Seiten, Abruf, Login des Kindes). Datei
    zuerst, Marke nur, wenn die Datei weg ist; ein gescheitertes Löschen wirft nie und bleibt für den nächsten Lauf offen.
  - **AK → Test** (`backend/Pugling.Api.Tests/HausaufgabenFotoTests.cs`):
    - AK 1 Foto nur Kind + eigener Supervisor, nicht unter `/media`, nicht anonym, `no-store`, neu kodiert → `:71`
      (Mutanten M5, M16); fremder Supervisor zusätzlich über `OwnershipMatrixTests` (neue Route unter `{childId}`).
    - AK 2 fremde Hausaufgabe bekommt kein Foto, keine Datei → `:124` (Eigentumsfilter von B-760 in `SubmitAsync`).
    - AK 3 zu groß / kein Bild → `:144` (M15b); Riesenbild vor dem Dekodieren → `:167` (M20); Hochkant bleibt hochkant → `:186` (M21).
    - AK 4 nach 30 Tagen Datei weg, Zeile sagt „gelöscht“, Abgabe zählt (angenommen, rechtzeitig, kein Malus); 29 Tage bleibt → `:280`
      (M6, M8b, M9b, M10); Frist zählt ab Annahme, nicht ab Nacharbeit → `:311` (M7); Marke gewinnt → `:329` (M17b); Abruf löscht
      ohne Liste → `:346` (M22); gescheitertes Löschen bleibt offen, Login geht → `:365` (M18, M19); Login löscht → `:390` (M11).
    - AK 5 Abgabe ohne Foto → `400 validation_error`, kein Eintrag, Malus kommt → `:409` (M1).
    - E 7 fünf je Runde: 6 auf einmal, 3+3, nach Nacharbeit wieder 5 → `:252` (M2b, M3, M4).
    - Dateien folgen den Zeilen: Hausaufgabe/Kind löschen → `:432` (M12b, M13b), verwaistes Kind beim Löschen des Erwachsenen → `:453` (M14b).
  - **Review** (`pugling-reviewer`): kein 🔴; vier 🟡 behoben und gezählt (Marke trotz gescheitertem Löschen; andere Ausnahmen als
    `IOException` brechen den Login; EXIF-Drehung fiel weg; keine Pixelgrenze vor dem Dekodieren, jetzt kindseitig erreichbar).
    🟢 ohne Zählung behoben: eigener Text für eine fehlende Datei, Test für den Abruf ohne Liste, Code-Prüfung im Leer-Test,
    Absichts-Beschriftung der `/media`-Probe, Hinweis in `appsettings.json`. 🟢 zurückgestellt als B-1321: Anfragegrenze aus der
    Konfiguration, parallele Abgabe über fünf Fotos.
  - **Rote Wächter:** `SchemaGuardTests.Jeder_Fremdschluessel_Hat_Ein_Abgenommenes_Loeschverhalten` verlangte die Zeile
    `HomeworkPhoto.SubmissionId = Cascade` (erwartet rot beim ersten Lauf: 1 von 3059 gefallen, nach der Zeile grün) – gezählt (Freigabe 11).
  - **Mutanten** (nach der letzten Änderung, Debug, Filter `HausaufgabenFotoTests|HausaufgabenTests`):

    Gemessen an `1b992f5b + Arbeitsbaum geändert`, 2026-12-01 16:15.

    | Mutante | Stelle | erwartet | gemessen | Anmerkung |
    |---|---|---|---|---|
    |---|---|---|---|---|
    | M1 AK5 leere Abgabe | backend/Pugling.Api/Services/Shared/HomeworkService.cs:91 | red | red |  |
    | M3 E7 nur je Aufruf | backend/Pugling.Api/Services/Shared/HomeworkService.cs:98 | red | red |  |
    | M4 E7 je Hausaufgabe statt je Runde | backend/Pugling.Api/Services/Shared/HomeworkService.cs:96 | red | red |  |
    | M5 AK1 Kind liest fremdes Foto | backend/Pugling.Api/Services/Shared/HomeworkService.cs:138 | red | red |  |
    | M6 AK4 Frist fehlt (sofort) | backend/Pugling.Api/Services/Shared/HomeworkService.cs:161 | red | red |  |
    | M7 AK4 ohne Annahme-Bedingung | backend/Pugling.Api/Services/Shared/HomeworkService.cs:161 | red | red |  |
    | M10 AK4 Liste löscht nicht | backend/Pugling.Api/Services/Shared/HomeworkService.cs:60 | red | red |  |
    | M11 AK4 Login löscht nicht | backend/Pugling.Api/Controllers/AuthController.cs:94 | red | red |  |
    | M16 no-store fehlt | backend/Pugling.Api/Controllers/HomeworkPhotoResult.cs:16 | red | red |  |
    | M2b E7 Grenze fehlt | backend/Pugling.Api/Services/Shared/HomeworkService.cs:98 | red | red |  |
    | M13b Löschen Kind lässt Ordner | backend/Pugling.Api/Controllers/Supervisor/ChildrenController.cs:287 | red | red |  |
    | M14b Löschen Erwachsener lässt Ordner | backend/Pugling.Api/Controllers/Supervisor/AdultsController.cs:161 | red | red |  |
    | M15b AK3 Größe ungeprüft | backend/Pugling.Api/Controllers/Student/MyHomeworkController.cs:63 | red | red |  |
    | M8b AK4 Datei bleibt liegen | backend/Pugling.Api/Services/Shared/HomeworkService.cs:168 | red | red |  |
    | M9b AK4 Zeile nennt es nicht | backend/Pugling.Api/Services/Shared/HomeworkService.cs:170 | red | red |  |
    | M12b Löschen Hausaufgabe lässt Datei | backend/Pugling.Api/Services/Shared/HomeworkService.cs:248 | red | red |  |
    | M17b AK4 gelöscht wird ausgeliefert | backend/Pugling.Api/Services/Shared/HomeworkService.cs:140 | red | red |  |
    | M18 R1 Marke trotz gescheitertem Löschen | backend/Pugling.Api/Services/Shared/HomeworkService.cs:168 | red | red |  |
    | M19 R2 nur IOException gefangen | backend/Pugling.Api/Services/Shared/HomeworkPhotoStore.cs:79 | red | red |  |
    | M20 R4 Pixelgrenze fehlt | backend/Pugling.Api/Services/Shared/MediaImageProcessor.cs:89 | red | red |  |
    | M21 R3 Drehung fällt weg | backend/Pugling.Api/Services/Shared/MediaImageProcessor.cs:92 | red | red |  |
    | M22 R8 Abruf löscht nicht | backend/Pugling.Api/Services/Shared/HomeworkService.cs:135 | red | red |  |

    Grundlinie nach dem Zurückspielen: green.

    M19 ist unter Windows gemessen (dort wirft `File.Delete` auf einem Ordner `UnauthorizedAccessException`); auf Linux (CI) kann die
    Ausnahme eine andere sein – der Test bleibt dort grün mit dem Fix, ob M19 auch dort rot würde, ist ungemessen.
  - **Stand bei Lauf-Ende:** gebaut, getestet, reviewt, **nicht abgenommen** – der Rollengang von Sprint A lief nicht mehr (der Lauf endete
    am sechsten zählenden Fund: die Abdeckungs-Ratsche verlangte 351 statt 349 für die zwei neuen Foto-Routen). Volle Suite nach dem
    Nachziehen: siehe Protokoll.
- **2026-12-02 (Fortsetzung)** — Rollengang an der Kopie der echten DB (:5207, Migration lief ein), über die API als Vater und Sohn (Testjunge): anlegen 201; Abgabe ohne Foto → 400 `validation_error`; kein Bild → 400 `media_not_an_image`; **sechs Fotos → 400 `homework_photo_limit`**; zwei Fotos → `Submitted`, beide 300×400 neu kodiert. Annehmen/Nacharbeit nur in der E2E (grün), an der Kopie wegen des Halts nicht mehr gefahren. Bleibt `in-arbeit`: Sprint A geht nur als Ganzes, B-762/B-763 warten auf B-1322.
- **2026-12-02** — Rollengang erledigt: E2E `hausaufgabe.spec.ts` **1 passed** nach B-1322, dazu der API-Gang an der Kopie (sechstes
  Foto → `homework_photo_limit`). **Nicht abgenommen**, weil die Lesart der Grenze (je Prüfrunde) Vater-Frage 4 ist.
- **2026-12-02** — Vater-Fragen gegrillt: Frage 4 → Entscheidung 8 (je Prüfrunde, wie gebaut). Frage 3 → Entscheidung 9:
  WebUntis-Hausaufgaben ohne Foto, „Ja, erledigt“ erledigt sofort. **Neue Arbeit:** AK 5 gilt nur noch für vom Vater angelegte
  Hausaufgaben; der Server muss die Abgabe ohne Foto für WebUntis-Aufgaben wieder zulassen (heute `400`). `wartet_auf` aufgehoben.
- **2026-12-03** — Entscheidung 9 gebaut (Nutzer: „bau die Ausnahme ohne Foto gleich ein“), Entscheidung 10 (keine Münzen) im
  Dialog entschieden. Anlass: nach dem Merge des Nachtlaufs 2026-12-02 nach `main` verlangte die Abgabe für jede Hausaufgabe ein
  Foto – die WebUntis-Hausaufgaben aus B-1260 (in der echten DB 6 offene) hätten „Ja, erledigt“ verloren. Gebaut: neuer Status
  `Done`, Feld `fromSchool` (Herkunft über `SchoolHomeworkImport`, keine Migration), eigener Endpunkt `…/confirmation` (ein leeres
  Multipart-Formular weist ASP.NET schon vor der Action ab), Code `homework_done`, `rewardCoins` 0 für Schul-Hausaufgaben.
  AK 6 → `SchoolHomeworkImportTests` (`Das_Kind_Bestaetigt_Ohne_Foto_Und_Ist_Fertig`, `Fertige_Schul_Hausaufgabe_Bleibt_Fertig`,
  `Hausaufgabe_Vom_Vater_Laesst_Sich_Nicht_Ohne_Foto_Bestaetigen`, `Nur_Das_Eigene_Kind_Bestaetigt`); AK 5 hält weiter
  `HausaufgabenFotoTests`. Mutantenprobe nach dem letzten Edit (`mutant-probe.py`, Debug):

  | Mutante | Stelle | erwartet | gemessen |
  |---|---|---|---|
  | B1 Herkunftsprüfung Foto-Abgabe | HomeworkService.cs:99 | red | red |
  | B2 Herkunftsprüfung Bestätigung | HomeworkService.cs:146 | red | red |
  | B3 Status `Done` | HomeworkService.cs:149 | red | red |
  | B5 zweites Bestätigen | HomeworkService.cs:145 | red | red |
  | B6 Annehmen auf `Done` | HomeworkService.cs:219 | red | red |
  | B7 Nacharbeit auf `Done` | HomeworkService.cs:262 | red | red |
  | B8 `fromSchool` in der Antwort | HomeworkService.cs:398 | red | red |
  | B9 Kind-Filter der Bestätigung | HomeworkService.cs:142 | red | red |
  | B11 `rewardCoins` 0 | HomeworkService.cs:393 | red | red |
  | B12 Code `homework_done` | HomeworkService.cs:407 | red | red |

  (B4 maß `AwardedCoins = 0`, das nach dem Review entfiel; die Rollenprüfung des Controllers ist mit der Kind-Id doppelt, eine
  Mutante allein bliebe grün – der 403-Fall prüft beide zusammen.) Reviewer `pugling-reviewer` und `frontend-reviewer`: kein
  Blocker; eingearbeitet eigener Code statt `homework_accepted` (dessen Text nannte gebuchte Münzen), `rewardCoins` 0,
  Ownership-/Rollen-Test, Vater-Texte, „Sende…“, Notiz bei `Done` ausgeblendet. Offen gelassen: Alt-Zeilen einer
  Schul-Hausaufgabe mit Fotos oder in `Submitted` (Löschfrist, Wettlauf mit der Annahme) – die echte DB hat keine (6 Importe, alle
  `Open`, keine Abgabe); kein E2E für den Bestätigungs-Weg; gleichnamige Knöpfe bei zwei Fächern (wie „Abgeben“).
- **2026-12-10** — Nachtlauf c (`pm-sitzung-2026-12-09-c.md`), Commit `8ee9d15a`. **Abgenommen.** Die drei offen gelassenen Punkte:
  1. *Alt-Zeilen mit Fotos oder in `Submitted`:* ohne Code geschlossen. Die Kopie der echten DB hat 10 Schul-Hausaufgaben,
     0 Fotos und keine in `Submitted`. `ImportAsync` schreibt Hausaufgabe und Import in einem `SaveChanges`, und `SubmitAsync`
     weist eine Schul-Hausaufgabe ab. Kein Weg erzeugt den Zustand.
  2. *E2E für den Bestätigungs-Weg:* Seed-Naht `SchoolHomeworkSeed` (Schalter `Seed:SchoolHomeworkChild`, nur Playwright) und
     die neue `e2e/schul-hausaufgabe.spec.ts`: Das Kind bestätigt Mathe, Englisch bleibt offen. Der Vater sieht „vom Kind
     erledigt“ und keinen Annehmen-Knopf.
  3. *Gleichnamige Knöpfe:* Jeder Knopf heißt jetzt „<Text>: <Fach>, fällig <Datum>“. Die Kopie zeigte, dass jede importierte
     Schul-Hausaufgabe ohne Fach kommt, darum nimmt `hausaufgabeName` ersatzweise die erste Textzeile.

  Rollengang: Die E2E fährt den Weg des Sohns und des Vaters (3 passed, mit `hausaufgabe.spec.ts` und
  `tagesplan-eingriff.spec.ts`). Der Creator ist Regressionszeuge: kein Pfad von ihm im Diff, Suite grün.
  Mutanten (`mutant-probe.py`, gemessen an `cefb46a4 + Arbeitsbaum geändert`, 2026-12-10 00:41): **22 von 22 rot**, Grundlinie
  davor und danach grün. Tabelle im Protokoll `pm-sitzung-2026-12-09-c.md`.
