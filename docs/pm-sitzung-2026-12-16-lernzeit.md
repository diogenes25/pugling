# PM-Sitzung 2026-12-16, Spur C (Lernzeit)

Branch `nachtlauf/2026-12-16-lernzeit`, Port 5203, Story-Ids 5320–5329 (keine vergeben). Nicht gepusht, nicht gemergt.

## B-5212 Mindestlernzeit als Pflicht – Frontend

- **Gebaut:** `sohn/MindestzeitKarte.tsx` (Restzeit über `GET student/me/study-time`, in `SohnHome` über der Warteschlange, in
  beiden Zweigen mit und ohne Position); `StudyTimeSection` in `vater/VaterKind.tsx` (Reiter Einstellungen, `PUT
  supervisor/children/{id}/study-time`, beide Werte als Ganzes, „Auf Vorgabe zurück“ = zweimal `null`); API-Methoden, Typen,
  Hilfetext `studyMinimum`, i18n de/en. `SohnPractice.tsx`/`SohnApp.tsx` unberührt. Keine Migration.
- **Offene Auslegung (AK 3):** „Aufgabenliste“ ist die Warteschlange der Startseite; die Karte steht direkt darüber. Eine eigene
  Aufgabenliste gibt es nicht.
- **Bewusst still:** bei Abruffehler und in der Vater-Vorschau „Ansicht als Kind“ (403) erscheint keine Karte.
- **Proben:** Mutanten (floor statt ceil, round, Untergrenze 0=aus, `met`, 0→null, Reset, Obergrenze 600) je von einem Test erkannt;
  zwei überlebende Mutanten (Math.max redundant, wartender Test) behoben.
- **Review (frontend-reviewer):** keine Blocker; Kommentar-Platz in `api.ts`, doppelte Leerzeile, fehlende Tests für Münzgrenze behoben.
