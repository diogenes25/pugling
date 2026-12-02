---
tags: [typ/story, status/ausformuliert, bereich/punkte, rolle/supervisor, rolle/student]
aliases: [Münzen heute im Kind-Hub, Zielbonus in der Sohn-App]
status: ausformuliert
prio: P3
art: Aufräumen
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-11-24.md#runde-140--re-review--abnahme
grund: ""
ersetzt_durch: []
wartet_auf: "Vater: Begriffe (Offene Punkte 1–3)"
---

# B-955 · Dieselben Worte für verschiedene Zahlen: „Münzen heute“ im Kind-Hub, 🏆 in der Sohn-App

Aus dem Review zu B-954, dort bewusst nicht gebaut (das Sprint-Ziel war ohne sie erreicht).

- Die Vater-Startseite sagt seit B-954 „Münzen heute“ und meint alle verdienten Münzen des Tages. Der Kind-Hub sagt
  „Münzen heute: N von Deckel“ (`frontend/src/vater/VaterKind.tsx`, um Zeile 442) und meint nur die Münzen aus
  Extra-Übungen gegen den Deckel. Für dasselbe Kind stehen dieselben zwei Worte auf zwei Seiten für zwei Zahlen.
- Die Sohn-App zeigt in „Fortschritt“ `totalPoints` als 🏆 ohne Wort (`frontend/src/sohn/SohnProgress.tsx:82`). Die Zahl ist
  die Summe der Zielboni des Plans, nicht die verdienten Münzen.
- Ein nachgetragener Test bucht seinen Zielbonus am Tag des Nachtrags (B-954, Entscheidung 6): Die Zeitleiste zeigt für den
  nachgetragenen Tag „1 von 1 Zielen, 0 Münzen“.

## User Story

Als Vater und als Sohn möchte ich, dass eine Zahl überall dasselbe heißt, damit ich zwei Seiten nicht gegeneinander lese.

## Ist-Stand am Code (2026-12-02, Nachtlauf h)

Die Fundorte haben sich seit dem Anlegen verschoben; nachgemessen:

| Fläche | Text | Zahl dahinter |
| --- | --- | --- |
| Vater-Startseite, Karte je Kind (`frontend/src/vater/VaterDashboard.tsx:151`) | „Münzen heute“ | `ChildDay.CoinsToday`: alle positiven Ledger-Buchungen des Lerntags (`backend/Pugling.Contracts/Supervisor/GoalDtos.cs:38-44`) |
| Kind-Hub, Abschnitt Bonus-Training (`frontend/src/vater/VaterKind.tsx:399`) | „Heute verdient: N von Deckel 🪙“ | Bonus-Münzen (Extra-Runden + Mischrunden) gegen den Bonus-Deckel (`backend/Pugling.Contracts/Student/ExtraTrainingDtos.cs:26-30`) |
| Kind-Hub, Abschnitt Vokabel-Türme (`frontend/src/vater/VaterKind.tsx:459`) | „Münzen heute: N von Deckel 🪙“ | nur Turmspiel-Münzen gegen den Spiel-Deckel (`backend/Pugling.Contracts/Student/TowerGameDtos.cs:13`) |
| Sohn-App, Bonus (`frontend/src/i18n/de.ts:260-261`) | „Heute verdient: N / Deckel 🪙“ | Bonus-Münzen wie oben |
| Sohn-App, Erfolge (`frontend/src/sohn/SohnProgress.tsx:125`) | „🏆 N“ ohne Wort | `ProgressView.TotalPoints`: Punkte der Positionen des Plans über die Laufzeit (`backend/Pugling.Contracts/Shared/ProgressDtos.cs:99`) |
| Vater-Zeitleiste (`frontend/src/vater/ChildrenTimeline.tsx:39`) | „x von y Zielen, N Münzen“ | Münzen der Periode; ein Nachtrag bucht am Nachtragstag (B-954 Entsch. 6) |

Damit tragen **drei** Zahlen die Worte „Münzen heute“/„Heute verdient“ (alle Münzen, Bonus-Münzen, Spiel-Münzen) – eine mehr als beim Anlegen.

## Die echte Lücke

Jede Zahl braucht einen Namen, der sie von ihren Nachbarn trennt. Welcher Name das ist, sieht der Vater (und bei 🏆 der Sohn) – das ist eine
Wortwahl am Produkt, kein Handwerk.

## Entwurf der Akzeptanzkriterien

1. Auf Vater-Startseite und Kind-Hub steht kein Begriff für zwei verschiedene Zahlen desselben Kindes.
2. Die 🏆-Zahl der Sohn-App trägt ein Wort, das sie von den Münzen 🪙 unterscheidet (oder entfällt).
3. Die Zeitleiste erklärt den Nachtragsfall („1 von 1 Zielen, 0 Münzen“) oder die Buchung wandert – je nach Entscheidung 3.

## Offene Punkte (Fragen an den Vater)

1. **Kind-Hub:** Sollen die Abschnitts-Zahlen „Bonus-Münzen heute“ und „Spiel-Münzen heute“ heißen (und „Münzen heute“ bleibt der Startseite für
   alle Münzen vorbehalten)? Oder soll der Kind-Hub zusätzlich die Gesamtzahl zeigen?
2. **Sohn-App 🏆:** Wie heißt die Zahl für den Sohn – „Zielpunkte“, „Punkte im Plan“, oder soll der Chip ganz weg? Sie ist keine Münzzahl, wirkt
   neben 🪙 aber wie eine.
3. **Nachtrag in der Zeitleiste:** Reicht ein Hinweis („Bonus am Nachtragstag gebucht“), oder soll die Zeitleiste den Bonus dem nachgetragenen Tag
   zuordnen (dann wäre B-954 Entscheidung 6 neu zu fassen)?

## Verlauf

- **2026-11-24** — angelegt (Quelle: `frontend-reviewer` und `pugling-reviewer` zu B-954; Fundorte ungeprüft übernommen).
- **2026-12-02** — Nachtlauf h: gegen den Code geprüft, Fundorte korrigiert (siehe Tabelle; es sind inzwischen drei Zahlen unter fast gleichem Namen),
  ausformuliert. **Halt vor dem Grillen:** jede Behebung legt neue sichtbare Begriffe für Vater und Sohn fest – eine Produktentscheidung, die der
  Auftrag dem Menschen lässt. Fragen oben unter „Offene Punkte“. Protokoll [pm-sitzung-2026-12-03-h](../pm-sitzung-2026-12-03-h.md).
