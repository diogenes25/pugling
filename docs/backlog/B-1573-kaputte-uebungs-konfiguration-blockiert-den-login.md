---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit]
aliases: []
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: "backend"
migration: nein
vertragsbruch: nein
quelle: "B-944 (geteilt im Nachtlauf a 2026-12-09, Befunde am Code geprüft)"
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
nachgeschaut: 2026-12-11
---

# B-1573 · Eine kaputte Übungs-Konfiguration im Bündel blockiert den Login des Kindes

**User Story.** Als Kind möchte ich mich immer anmelden können, auch wenn eine Übung im Bündel einer Klassenarbeit fehlerhaft
gespeichert ist, damit ein Datenfehler nicht meinen Lerntag kostet.

**Ist-Stand.** `ExerciseContentResolver` deserialisiert `ConfigJson` ohne Abfangen (`Services/Shared/ExerciseContentResolver.cs:36-45`).
Der Aufruf kommt über `ClassTestPrepService.cs:98` und `:158`. Der Login ruft `ReconcileAsync` ungeschützt auf
(`Controllers/AuthController.cs:89`), der Shop-Kauf ebenso (`MeController.cs:379`). Nur der Tagesplan-Timer fängt den Fehler ab
(`DailyPlanTimer.cs:61-68`).

**Die echte Lücke.** Die Vorbereitung ist ein Nebenweg des Logins. Fällt sie, fällt der ganze Login mit.

**Akzeptanzkriterien (Entwurf).**

1. Eine Bündel-Übung mit ungültigem `ConfigJson` führt zu einem Login mit `200` und einem Log-Eintrag. Die übrigen Arbeiten werden weiter abgeglichen.
2. Regressionstest mit absichtlich kaputter Konfiguration.

**Offene Punkte.**

- Den Fehler je Arbeit abfangen (im Abgleich) oder im Login um den ganzen Abgleich (wie im Timer)? Vorschlag: je Arbeit, damit eine kaputte Arbeit die anderen nicht mitnimmt.
- Wie leicht kommt so eine Konfiguration überhaupt in die DB? Die Creator-API validiert beim Schreiben. Zu prüfen sind Altbestand und direkte Seeds.

## Entscheidungen

1. **Abgefangen wird je Übung, nicht je Arbeit und nicht um den ganzen Abgleich.** Eine Übung, deren Konfiguration sich
   nicht lesen lässt, gilt für die Vorbereitung als leer (wie B-752 „leere Übung wird keine Pflicht“) und wird mit Warnung
   geloggt. Begründung: Je Übung lässt die übrigen Übungen derselben Arbeit zur Pflicht werden; je Arbeit verlöre das Kind
   deren ganze Vorbereitung, um den Abgleich alle Arbeiten. Kosten: Die kaputte Übung wird beim Start nicht Teil der
   Pflicht und später nicht nachgezogen, auch wenn jemand sie repariert (sie steht nicht im Schnappschuss der
   ausgelassenen) – der Vater kann sie von Hand in den Plan nehmen.
2. **Gefangen wird nur `JsonException`.** Begründung: ein anderer Fehler ist kein Datenfehler der Übung und soll laut
   bleiben. Kosten: keine.
3. **Wie kommt so eine Konfiguration in die DB?** Die Creator-API validiert beim Schreiben; offen sind Altbestand und
   direkte Seeds. Nicht weiter verfolgt – der Schutz gilt unabhängig von der Quelle.

## Akzeptanzkriterien

1. Eine Bündel-Übung mit ungültigem `ConfigJson` → Login `200`, die andere Übung derselben Arbeit wird Pflicht, ein
   Warn-Eintrag nennt die Übung. *Rot, wenn* der Login 500 liefert oder die gesunde Übung fehlt.
2. Die Vorschau der Liste übersteht dieselbe Übung. *Rot, wenn* die Liste 500 liefert.

## Schätzung

**Größe: S**, keine Migration, kein Vertragsbruch. `ClassTestPrepService.CandidateOfAsync` plus Test.

## Verlauf

- **2026-12-09** — aus [B-944](B-944-vorbereitungs-pflicht-restpunkte.md) herausgelöst (Nachtlauf a, Protokoll [pm-sitzung-2026-12-09-a.md](../pm-sitzung-2026-12-09-a.md)); Ist-Stand am Code des Branches `claude/nachtlauf-2026-12-09-a-a1db3e` geprüft.
- **2026-12-10** — gegrillt (autonom, Freigabe 1: `art` Defekt) und geschätzt im Nachtlauf a ([pm-sitzung-2026-12-10-a](../pm-sitzung-2026-12-10-a.md)); Ist-Stand am Code von `dea48efb` nachgeprüft.
- **2026-12-11** — rote Probe: `VorbereitungsRaenderTests.cs:245` **erwartet Liste 200, gemessen 500** (`internal_error`, JsonException aus `ExerciseContentResolver`).
- **2026-12-11** — gebaut: `CandidateOfAsync` fängt `JsonException`, loggt eine Warnung mit der Übungs-Id und zählt die Übung als leer. AK 1+2 → `VorbereitungsRaenderTests.cs:245`; Mutante `B-1573` (`catch … when (e.Path == "kein-pfad")`) → rot. Der erste Mutant (`InvalidCastException`) kompilierte nicht (`ungemessen`) und wurde neu gefasst. Die Warnung selbst prüft kein Test (Review-🟢 4, ohne Zählung): AK 1 „ein Log-Eintrag“ ist nur am Code belegt.
- **2026-12-11** — Rollengang Kopie `:5201`: Übung 188 im Bündel auf `{kaputt` gesetzt → Liste 200, PATCH ins Fenster 200, Login Testjunge 200, keine Position für die kaputte Übung; Konfiguration danach zurückgeschrieben.
- **2026-12-11** — **abgenommen** (Sprint 1 Nachtlauf a): Commit `9fc932be`; Rollengang an der Kopie `:5201` (Vater + Sohn abgenommen, Creator Regressionszeuge), `pugling-reviewer` ohne Blocker (1 🟡 behoben), Mutanten nach der letzten Änderung alle belegt; volle Suite 3495 von 3496 grün – der eine rote Test (`DayPreviewTests`, UTC-Fenster, allein 5/5 grün) liegt außerhalb des Diffs → [B-1651](B-1651-tagesvorschau-test-kippt-um-utc-mitternacht.md).
- **2026-12-11** — Rest aus dem Merge-Review (`pugling-reviewer`, 🟢): geschützt ist nur `JsonException` beim Start; eine Config `"null"` oder ein unbekannter Typschlüssel wirft womöglich anderes, und `SummaryAsync`/der B-848-Abschluss lesen die Config ohne diesen Schutz, wenn die Übung erst nach dem Start kaputtgeht. Für die AK genügt es; Warnung jetzt deutsch (Laufzeit-Diagnose).
- **2026-12-11** — Nachschau (Nachtlauf a, [Protokoll](../pm-sitzung-2026-12-11-a.md)): `CandidateOfAsync` (`:123-139`) fängt `JsonException` und liefert 0 Karten; `NewCandidatesAsync` nimmt nur `Cards: > 0` (`:263`) – die kaputte Übung wird also keine Pflicht, die gesunde schon. Nicht abgedeckt (außerhalb der AKs, kein Fund): eine Übung, deren Konfiguration erst NACH dem Start bricht, liest die Vorschau über `play.ItemsOfAsync` der laufenden Position. Kein Befund.
