---
tags: [typ/story, status/ausformuliert, bereich/klassenarbeit]
aliases: []
status: ausformuliert
prio: P3
art: Defekt
groesse: ""
wo: "backend"
migration: ""
vertragsbruch: ""
quelle: "B-944 (geteilt im Nachtlauf a 2026-12-09, Befunde am Code geprüft)"
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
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

## Verlauf

- **2026-12-09** — aus [B-944](B-944-vorbereitungs-pflicht-restpunkte.md) herausgelöst (Nachtlauf a, Protokoll [pm-sitzung-2026-12-09-a.md](../pm-sitzung-2026-12-09-a.md)); Ist-Stand am Code des Branches `claude/nachtlauf-2026-12-09-a-a1db3e` geprüft.
