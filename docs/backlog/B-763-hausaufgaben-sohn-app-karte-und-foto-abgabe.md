---
tags: [typ/story, status/in-arbeit, bereich/training, bereich/belohnung, rolle/student, rolle/supervisor, bereich/frontend]
aliases: [Hausaufgabe Sohn-App]
status: in-arbeit
prio: P2
art: Wunsch
groesse: M
wo: frontend
migration: nein
vertragsbruch: nein
quelle: "B-687"
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: "Handy-Probe Kamera (Mensch)"
---

# B-763 · Hausaufgaben in der Sohn-App: Karte mit Frist, Foto aufnehmen und abgeben, Nacharbeit lesen

Die Kind-Seite von [B-687](B-687-hausaufgabe-mit-foto-nachweis.md): Hausaufgaben sehen, mit einem Handyfoto abgeben, die Nacharbeits-Notiz lesen.
**Baut nach B-760 und B-761.**

## User Story

Als **Student** möchte ich meine Hausaufgaben in der App sehen und mit einem Handyfoto abhaken, damit ich dafür Münzen bekomme und keinen Malus kassiere.

## Ist-Stand am Code

- In der Sohn-Arcade gibt es kein Datei-Eingabefeld und keine Kamera-Auswahl (`capture="environment"`: **nicht gefunden**); die Startseite ist `frontend/src/sohn/SohnHome.tsx`.
- `capture` ist nur ein Hinweis an den Browser; manche Geräte öffnen die Galerie (B-687 Entscheidung 4).
- **Fremde, ungecommittete Arbeit am 2026-11-20:** `frontend/src/sohn/SohnApp.tsx` und mehrere Dateien unter `frontend/src/sohn/` (LearningDad) – die Route und die Karte
  hängen an `SohnApp.tsx`; erst bauen, wenn diese Arbeit committet ist.

## Die echte Lücke

Die gesamte Kind-Oberfläche; das Backend liefert die Wege.

## Entscheidungen

*Entscheidungen stammen aus [B-687](B-687-hausaufgabe-mit-foto-nachweis.md): stellvertretend entschieden im Vorbereitungslauf 2026-11-20 (Sonnet), unbestätigt. Die Nummern der Entscheidungen verweisen dorthin.*

1. **Die Kamera wird angeboten, nicht erzwungen** (B-687 Entscheidung 4): `<input type="file" accept="image/*" capture="environment">`; kein EXIF.
2. **Die Hausaufgabe ist keine Pflicht des Tages:** sie erscheint als eigene Karte, nicht im Pfad, und ändert Serie und Kiste nicht (B-687 Entscheidung 1).
3. **Nacharbeit zeigt die Notiz an der Karte**, die Frist verschiebt sich nicht (B-687 Entscheidung 6).
4. **WebUntis-Hausaufgaben zeigen nur „Ja, erledigt“** (B-761 Entscheidung 9): kein Foto-Knopf; ein Tipp erledigt sie sofort.
   Vom Vater angelegte Hausaufgaben zeigen nur die Foto-Abgabe. Vater, 2026-12-02.
5. **In einer Pause droht die Karte keinen Malus** (B-1023): vor der Abnahme gebaut, über ein Feld `PenaltyWaived` am
   `HomeworkResponse` (Pause am Fälligkeitstag). Verworfen: als eigene Story nach der Abnahme. Vater, 2026-12-02.

## Akzeptanzkriterien

1. Die Startseite zeigt offene Hausaufgaben mit Fach, Text und Frist; ohne offene Hausaufgabe keine Karte. *Rot, wenn die Karte ohne Hausaufgabe erscheint (Vitest an `SohnHome`).*
2. „Abgeben“ lädt ein oder mehrere Fotos hoch und ist beim Senden gesperrt (zweimal tippen sendet einmal). *Rot, wenn `disabled={busy}` fehlt.*
3. Ein Upload, den der Server mit `400` ablehnt, zeigt die Meldung und lässt die Karte offen. *Rot, wenn der Fehler verschluckt wird.*
4. Eine Nacharbeits-Notiz steht an der Karte. *Rot, wenn die Notiz fehlt.*

## Schätzung

**Größe: M** – eine Karte, ein Upload-Feld, drei Zustände.

- **`wo: frontend`, `migration: nein`, `vertragsbruch: nein`.**
- **Risiken:** (1) Handy-Browser öffnen bei `capture` teils die Galerie, teils die Kamera – am echten Gerät prüfen (der Fall von B-31, nicht in der E2E); (2) große Fotos (bis 10 MB) auf dem
  Heimnetz; (3) die Karte teilt `SohnHome.tsx` mit anderer Arbeit.

### Angriffsplan

1. Client-Methoden, Typen, i18n Deutsch und Englisch.
2. Karte und Abgabe-Dialog in der Arcade-Gestaltung (`frontend/CLAUDE.md`), Datei-Feld, Fortschritt, Fehler am Platz.
3. Vitest, E2E, `frontend-reviewer`.

### Testweg

- `SohnHome.test.tsx`: AK 1; neuer Test `SohnHausaufgabe.test.tsx` für AK 2 bis 4.
- E2E `frontend/e2e/hausaufgabe.spec.ts` (gemeinsam mit B-762): als Kind ein Foto hochladen (Playwright `setInputFiles`), als Vater annehmen; das ist der Rollengang als Sohn.
- Das sinnliche Urteil „öffnet die Kamera“ bleibt beim Menschen (Handy), ausdrücklich benannt statt weggelassen.
- Vor der Abnahme: `frontend-reviewer`.

## Verlauf

- 2026-11-20 · aus B-687 geteilt und geschaetzt (Vorbereitungslauf, Sonnet): M, frontend, keine Migration, kein Vertragsbruch. Baut nach B-760 und B-761; fremde Arbeit an `SohnApp.tsx` abwarten.
- **2026-11-24** — geprüft im Nachtlauf J, **angehalten**: Die Abgabe ist laut Entscheidung 1 ein Foto-Upload (B-761,
  `wartet_auf`). Eine Zwischenlösung „Abgeben ohne Foto“ (die Route aus B-760, `POST student/homework/{id}/submissions`) wäre
  eine Produktentscheidung, die die `## Entscheidungen` nicht hergeben: Sie ließe das Kind den Malus mit einem Tipp abwenden,
  B-761 AK 5 sieht genau das erst mit Foto vor. Die fremde Arbeit an `SohnApp.tsx` ist inzwischen committet (Arbeitsbaum an
  `5993c86b` sauber). Offene Entscheidung im Protokoll `pm-sitzung-2026-11-24-j.md`.
- **2026-11-26** — Hinweis aus B-1023: eine Hausaufgabe mit Fälligkeit in einer Pause kostet nichts, `HomeworkResponse.PenaltyCoins`
  trägt aber weiter den Betrag des Kindes (`penaltyCharged: false`). Die Karte darf für sie keine Malus-Drohung zeigen.
- **2026-11-29** — geprüft im Nachtlauf b, **nicht gebaut**: der Ablageweg der Fotos (B-684 weiter `idee`) und die Frage „Abgabe vorerst ohne Foto?“ sind unverändert offen (Protokoll `pm-sitzung-2026-11-29-b.md`, offene Fragen an den Vater).
- **2026-12-02** — gebaut im Nachtlauf (Sprint A), **nicht abgenommen**: der Lauf endete vor dem Review (sechster zählender Fund
  in Sprint A, Protokoll `pm-sitzung-2026-12-02-nachtlauf.md`).
  - **Bau:** die Karte aus B-1260 (`frontend/src/sohn/HausaufgabenKarte.tsx`) gibt jetzt mit Foto ab: je offener Aufgabe ein
    Datei-Feld (`accept="image/*" capture="environment" multiple`), „Abgeben“ gesperrt ohne Foto, beim Senden und bei mehr als fünf
    Fotos (mit Hinweis), Serverfehler bleiben an der Karte (eigene Kind-Texte für `media_not_an_image`, `media_upload_too_large`,
    `homework_photo_limit`, `homework_accepted`, wortgleich mit dem Vater-Web), Nacharbeits-Notiz wie bisher. „Ja, erledigt“ ist weg –
    seit B-761 zählt eine Abgabe nur mit Foto. Client `submitMyHomework(id, photos)` als `FormData`.
  - **AK → Test** (`HausaufgabenKarte.test.tsx`): AK 1 keine Karte ohne Aufgabe, Feld nur bei Offenem; AK 2 schickt die gewählten
    Fotos der Zeile, zweimal tippen sendet einmal, sechs Fotos gesperrt; AK 3 Ablehnung bleibt an der Karte; AK 4 Notiz. Mutanten:
    **nicht gemessen**.
  - **Nicht gebaut:** der Hinweis aus B-1023 (keine Malus-Drohung, wenn die Fälligkeit in einer Pause liegt) braucht ein Feld
    `PenaltyWaived` am `HomeworkResponse` (Backend, `DutyCalendar.InPause`); angefangen, wegen des Abbruchs zurückgenommen. Die Karte
    droht in einer Pause also weiter (wie vor B-763).
  - **Offen bis zur Abnahme:** `frontend-reviewer`, Mutanten, E2E `hausaufgabe.spec.ts` (Rollengang Sohn), Handy-Prüfung „öffnet die
    Kamera“ (Mensch).
- **2026-12-02 (Fortsetzung nach Freigabe 12)** — E2E `hausaufgabe.spec.ts` lief zuerst rot: Klappknopf „Hausaufgabe anlegen“ und Absende-Knopf „Anlegen“ trafen denselben Namen (Fund 5, rote Probe in `VaterHausaufgaben.test.tsx`, Klappknopf heißt jetzt „Neue Hausaufgabe“). Danach **1 passed**. `frontend-reviewer`: 8 🟡 / 5 🟢 → [B-1322](B-1322-hausaufgaben-frontend-review-funde.md); nicht gebaut, weil der erste Fix Fund 6 gewesen wäre. Mutanten (29 vorbereitet) nicht gelaufen. Bleibt `in-arbeit`.
- **2026-12-02** — Die Review-Funde sind behoben ([B-1322](B-1322-hausaufgaben-frontend-review-funde.md)):
  - die Karte zeigt die Frist;
  - jede Foto-Auswahl hängt an, ✕ je Foto;
  - der Foto-Knopf hat einen sichtbaren Tastaturfokus;
  - ein Foto über 10 MB sperrt die Abgabe und ist markiert.

  E2E **1 passed**. **Nicht abgenommen**: Die Karte bietet nur die Foto-Abgabe, und ob das auch für WebUntis-Aufgaben gilt, ist
  Vater-Frage 3. Der Malus-Hinweis in einer Pause ist Frage 5. Beide entscheide ich nicht selbst. Dazu fehlt die Kamera-Probe am Handy.
- **2026-12-02** — Vater-Fragen gegrillt: Frage 3 → Entscheidung 4 (WebUntis: nur „Ja, erledigt“, sofort erledigt), Frage 5 →
  Entscheidung 5 (`PenaltyWaived` vor der Abnahme). Beides ist neue Arbeit vor der Abnahme; offen bleibt die Kamera-Probe am Handy.
- **2026-12-03** — Entscheidung 4 gebaut: die Karte zeigt bei `fromSchool` nur „Ja, erledigt“ (Komponente `JaErledigt`, eigene
  Sperre, in der Ansicht als Kind gesperrt, „Sende…“ beim Warten), danach „✓ erledigt“; die Vater-Sicht nennt `Done` „vom Kind
  erledigt (aus der Schule, ohne Münzen)“. Tests `HausaufgabenKarte.test.tsx` (drei neue Fälle) und `VaterHausaufgaben.test.tsx`;
  Mutanten F1–F4 rot (Zweig `Done`, Zweig `fromSchool`, Vater-Text, Sperre der Ansicht). Offen wie zuvor: `PenaltyWaived`
  (Entscheidung 5) und die Kamera-Probe am Handy; dazu kein E2E für den Bestätigungs-Weg.
- **2026-12-10** — Nachtlauf c, Commit `8ee9d15a`. Entscheidung 5 ist gebaut: `HomeworkResponse.penaltyWaived` verwendet dieselbe
  Pausen-Bedingung wie `IsMissed` (`InPause(DueOn)`) und ist nie zusammen mit `penaltyCharged` gesetzt. Die Karte droht dann
  keinen Malus. Die Knöpfe der Karte tragen Fach und Frist im Namen, und der Fokus bleibt nach ✕ an einem Foto oder am
  Foto-Feld. Der E2E für die Bestätigung steht jetzt (`schul-hausaufgabe.spec.ts`). **Nicht abgenommen:** Die Kamera-Probe
  am Handy fehlt noch (`wartet_auf`).
  Mutanten (`mutant-probe.py`, gemessen an `cefb46a4 + Arbeitsbaum geändert`, 2026-12-10 00:41): **22 von 22 rot**, Grundlinie
  davor und danach grün. Tabelle im Protokoll `pm-sitzung-2026-12-09-c.md`.
- **2026-12-14** — Nachtlauf 2/C: gegen den Code nachgeprüft (Karte, Foto-Abgabe, „Ja, erledigt“, `penaltyWaived`, Tests und E2E stehen). Ohne Kamera-Handy bleibt nichts zu bauen; `in-arbeit` mit `wartet_auf` (Handy-Probe, Mensch).
