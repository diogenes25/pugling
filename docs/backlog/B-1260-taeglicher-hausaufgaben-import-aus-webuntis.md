---
tags: [typ/story, status/abgenommen, bereich/backend, bereich/frontend, bereich/hausaufgaben, rolle/supervisor, rolle/student]
aliases: [Hausaufgaben-Import, Hausaufgabenkontrolle, WebUntis-Scheduler]
status: abgenommen
prio: P1
art: Wunsch
groesse: "M"
wo: "beides"
migration: "ja"
vertragsbruch: "nein"
quelle: "Chat mit dem Vater, 2026-11-30"
unverifiziert: false
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: "2026-11-30"
wartet_auf: ""
---

# B-1260 · Werktags um 14 Uhr die WebUntis-Hausaufgaben je Fach als Tagesaufgabe übernehmen, das Kind bestätigt mit „Ja“

## User Story

Als **Supervisor** möchte ich, dass Pugling jeden Schultag um 14 Uhr die WebUntis-Seite meiner Kinder liest und je Fach eine
Hausaufgabe anlegt. Das Kind soll sie fürs Erste nur mit „Ja“ bestätigen. So habe ich über Pugling eine einfache
Hausaufgabenkontrolle.

## Ist-Stand am Code

- Abruf je Kind aus WebUntis: `SchoolHomeworkService.FetchAsync` (B-654), nur live, gespeichert wird nichts.
- Hausaufgabe am Kind mit Abgabe, Annahme, Münzen und Malus: `HomeworkService` (B-760). Die Abgabe des Kindes
  (`POST student/homework/{id}/submissions`) ist schon ein „Ja“ ohne weiteren Inhalt.
- Einziger Hintergrund-Timer bisher: `DailyPlanTimer` (B-734). Er tickt alle 15 Minuten und ist im Test-Host abgeschaltet.
- Oberfläche für Hausaufgaben: keine. B-762 (Vater-Web) und B-763 (Sohn-App) sind nur geschätzt.

## Entscheidungen (Vater, 2026-11-30)

1. **Malus wie üblich.** Gibt das Kind bis zum Ende des Tages kein „Ja“, kostet das den Hausaufgaben-Malus (Vorgabe 2,
   je Kind einstellbar). Fällt der Tag in eine Pause, entfällt der Malus (B-1023).
2. **Neu seit dem letzten Lauf.** Übernommen wird jede WebUntis-Aufgabe genau einmal. Bedingungen: nicht erledigt, bis
   heute gestellt, Fälligkeit nach heute. Was die Lehrkraft spät einträgt, kommt am nächsten Schultag mit.
3. **Der Vater nimmt an.** „Ja“ ist die Abgabe; die Münzen bringt die Annahme des Vaters.

Dazu stellvertretend entschieden:

- Je Fach **eine** Hausaufgabe, fällig heute. Ihr Text hat eine Zeile je WebUntis-Aufgabe, jeweils mit Fälligkeit.
  Fehlt das passende Pugling-Fach, steht der WebUntis-Fachname vorn im Text.
- Was heute fällig ist, wird nicht übernommen: es ist schon in der Schule abgegeben.
- Hat der Vater eine übernommene Hausaufgabe gelöscht, kommt sie nicht zurück. Der Import-Eintrag bleibt dafür stehen.
- Ist die Schule nicht erreichbar, versucht es der nächste Takt erneut. Eine abgelehnte Anmeldung wird nicht wiederholt,
  damit WebUntis das Eltern-Konto nicht sperrt.

## Akzeptanzkriterien

1. Je Fach entsteht eine Hausaufgabe, fällig heute, nur aus offenen Einträgen dieses Kindes. Ein Fach mit gleichem Namen
   wird zugeordnet. *Rot, wenn ein erledigter, heute fälliger, künftig gestellter oder fremder Eintrag übernommen wird.*
2. Jeder WebUntis-Eintrag kommt nur einmal, auch nach dem Löschen der Hausaufgabe. *Rot ohne den Import-Eintrag.*
3. Das Kind sieht die Aufgabe in `student/homework` und bestätigt sie mit der Abgabe. Die Abgabe gilt als rechtzeitig.
4. Der Timer läuft Mo–Fr ab 14 Uhr deutscher Zeit, einmal je Tag und Kind. *Rot ohne Wochentags-, Uhrzeit- oder Tagessperre.*
5. Ist die Schule nicht erreichbar, versucht der Timer es erneut. Eine abgelehnte Anmeldung versucht er nicht erneut.
6. Sohn-App: eine Karte „Hast du deine Hausaufgaben gemacht?“ mit „Ja, erledigt“ je offener Aufgabe.
   Vater-Web, Reiter „Schule“: die Kontroll-Liste mit Zustand, „Annehmen“ und „Jetzt übernehmen“.

## Bau

- Backend: `SchoolHomeworkImportService`, `SchoolHomeworkImportTimer` (`WebUntis:DailyImportEnabled`, `WebUntis:DailyImportAt`),
  `POST supervisor/children/{id}/school-homework/import`, Client `ImportSchoolHomeworkAsync`, `SchoolAccountResponse.LastImportOn`.
- Migration `HausaufgabenImport`, rein additiv: neue Tabelle `SchoolHomeworkImports` und die nullable Spalte
  `SchoolAccounts.LastImportOn`.
- Tests: `SchoolHomeworkImportTests`, mit roter Probe für den Fälligkeits-Filter und die 14-Uhr-Sperre.
  Frontend: `HausaufgabenKarte.test.tsx`.

## Verlauf

- **2026-11-30**: angelegt und gebaut nach dem Chat mit dem Vater (drei Entscheidungen oben). Branch `b-1260-hausaufgaben-import`.
- **2026-11-30**: auf `main` gesetzt (24c38062, nur dieser Commit, ohne die Turm-Commits von `turmspiel-gdscript`), Suite
  2974/2974 grün. Migrationsprobe an einer Kopie der echten DB (`kopie-server.sh`): `HausaufgabenImport` läuft ein,
  Kinder/Ledger/Lernstand unverändert gezählt. Die echte DB hat noch **keinen** Schulzugang, der Timer findet also erst
  etwas, wenn der Vater ihn im Reiter „Schule“ einrichtet.
- **2026-12-01**: `main` in `turmspiel-gdscript` gemergt (der Branch, aus dem `heimnetz.ps1` veröffentlicht), ohne Konflikte;
  Backend 2996/2996, Frontend 1605/1605 grün. Der nächste Heimnetz-Start spielt die Migration ein.
- **2026-12-11** — echter Lauf an der DB-Kopie nachgesehen (PM-Sitzung 2026-12-11): Der Schulzugang ist eingerichtet,
  der Timer hat seit dem 2.12. elf WebUntis-Einträge zu zehn Hausaufgaben gemacht (Mi 2.12. bis Mi 9.12., nur Mo–Fr, je
  zwischen 14:03 und 15:17 deutscher Zeit, je Kind und Tag ein Lauf). Fälligkeit jeweils der Importtag, die echte
  Fälligkeit steht im Text (AK 1, AK 4 an echten Zeilen). Ein „Ja“ in der Sohn-App: Friedrich am 4.12. (Hausaufgabe 7,
  Abgabe 1, AK 3). Die übrigen neun blieben ohne „Ja“ und kosteten je −2. AK 5 (Wiederholung bei Ausfall) lässt sich an
  den Zeilen nicht ablesen. Damit ist `wartet_auf` erfüllt bis auf die Abnahme selbst – Frage an den Nutzer im Protokoll.
- **2026-12-11** — **abgenommen** auf „Ja, B-1260 abnehmen“ des Nutzers (PM-Sitzung 2026-12-11). Belegt an echten Zeilen:
  AK 1 (je Fach eine Hausaufgabe, fällig am Importtag), AK 2 (je WebUntis-Eintrag ein Import-Eintrag, keine Dopplung),
  AK 3 (Friedrichs „Ja“ am 4.12.), AK 4 (nur Mo–Fr, nach 14 Uhr, einmal je Tag und Kind). AK 5 kam im echten Lauf nicht
  vor; dafür steht weiter der Integrationstest `SchoolHomeworkImportTests.cs:333`. Nicht Teil dieser Abnahme: die
  fehlenden Fächer (B-1444) und dass neun von zehn Hausaufgaben ohne „Ja“ blieben (B-1638).
