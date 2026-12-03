---
tags: [typ/story, status/abgenommen, bereich/punkte, rolle/supervisor, rolle/student]
aliases: [Münzen heute im Kind-Hub, Zielbonus in der Sohn-App]
status: abgenommen
prio: P3
art: Aufräumen
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-11-24.md#runde-140--re-review--abnahme
grund: ""
ersetzt_durch: []
wartet_auf: ""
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

## Offene Punkte (Fragen an den Vater) – erledigt, siehe Entscheidungen

1. ~~**Kind-Hub:**~~ (→ Entscheidung 1) Sollen die Abschnitts-Zahlen „Bonus-Münzen heute“ und „Spiel-Münzen heute“ heißen (und „Münzen heute“ bleibt der Startseite für
   alle Münzen vorbehalten)? Oder soll der Kind-Hub zusätzlich die Gesamtzahl zeigen?
2. ~~**Sohn-App 🏆:**~~ (→ Entscheidung 2) Wie heißt die Zahl für den Sohn – „Zielpunkte“, „Punkte im Plan“, oder soll der Chip ganz weg? Sie ist keine Münzzahl, wirkt
   neben 🪙 aber wie eine.
3. ~~**Nachtrag in der Zeitleiste:**~~ (→ Entscheidung 3) Reicht ein Hinweis („Bonus am Nachtragstag gebucht“), oder soll die Zeitleiste den Bonus dem nachgetragenen Tag
   zuordnen (dann wäre B-954 Entscheidung 6 neu zu fassen)?

## Akzeptanzkriterien (final)

1. Kind-Hub, Kopfzeile: neben Kontostand und Gems steht „Münzen heute: N“ – dieselbe Zahl aus derselben Quelle wie auf der Vater-Startseite
   (`ChildDay.CoinsToday` aus `GET supervisor/children/daily-overview`).
2. Kind-Hub, Bonus-Training: „Bonus-Münzen heute: N von Deckel 🪙“ (statt „Heute verdient“); Türme: „Spiel-Münzen heute: N von Deckel 🪙“ (statt
   „Münzen heute“). Im ganzen Vater-Web steht „Münzen heute“ danach nur noch für die Summe.
3. Sohn-App, Erfolge: der Chip zeigt „🏆 Punkte im Plan N“; sichtbarer Text und Vorlesename sind gleich (das Emoji ist `aria-hidden`).
4. Vater-Zeitleiste: ein Hinweis „Bonus am Nachtragstag gebucht“ erklärt, dass ein nachgetragener Test seine Münzen am Tag des Nachtrags zeigt.
5. E2E-Specs, die die alten Worte suchen, ziehen mit; wo ein Name geprüft wird, mit `exact: true`.

## Entscheidungen

Stellvertretend beantwortet von der Orchestrierungs-Sitzung („4 Nachtläufe starten“) auf Anweisung des Nutzers („Ja, wie zuvor“ = Fragen nach
Empfehlung der Orchestrierung beantworten), übermittelt am 2026-12-03 an Spur h. Begründung und Kosten ergänzt beim Grillen (Nachtlauf h).

1. **Kind-Hub:** Die Abschnitte heißen „Bonus-Münzen heute“ und „Spiel-Münzen heute“. „Münzen heute“ bleibt auf der Startseite die Summe aller
   Münzen, und der Kind-Hub zeigt dieselbe Summe mit demselben Wort als Kopfzahl – ein Wort, eine Zahl, überall. *Begründung:* drei Zahlen hießen
   fast gleich. *Kosten:* ein zusätzlicher Abruf des Tagesüberblicks im Kind-Hub; die Bonus-Zeile spiegelt nicht mehr wörtlich die Sohn-Zeile
   „Heute verdient: N / Deckel“ (B-533 wollte denselben Wortlaut) – die Zahl bleibt dieselbe, das Wort im Vater-Web ist jetzt genauer.
2. **🏆-Chip der Sohn-App:** heißt „Punkte im Plan“ (Vorlesename und sichtbarer Text gleich), bleibt bestehen. *Kosten:* der Chip wird breiter; die
   Vater-Plan-Seite nennt dieselbe Zahl weiter „Zielbonus gesamt“ (`VaterPlanDetail.tsx:93`) – nicht Teil dieser Entscheidung, als Frage B-1481 notiert.
3. **Nachtrag in der Zeitleiste:** Hinweis „Bonus am Nachtragstag gebucht“ genügt; B-954 Entscheidung 6 bleibt. *Kosten:* der Hinweis steht als
   Erklärzeile über allen Balken, nicht am einzelnen Nachtragstag – die Zeitleiste kennt keinen Nachtrag je Periode (`ChildPeriod` hat kein Feld dafür).

## Schätzung

- **Größe S**, `wo: frontend`, keine Migration, kein Vertragsbruch (vorhandener Endpunkt `daily-overview`).
- **Risiken:** Specs und Tests mit den alten Worten (`e2e/bonus-deckel.spec.ts:22,35,43` – vorhergesagt); die Sohn-Zeile „Heute verdient“ (SohnBonus,
  Mischrunde) bleibt bewusst unverändert. Chip-Breite bei 375 px.
- **Angriffsplan:** 1. Kind-Hub-Kopfzahl (`MuenzenHeuteKopf`, Quelle `childrenDaily`); 2. Bonus-/Türme-Zeile umbenennen; 3. Chip mit `t("progress.planPoints")`
  (de/en); 4. Erklärzeile in `ChildrenTimeline`; 5. Vitest je AK; 6. E2E `bonus-deckel.spec.ts` nachziehen + Rollengang; 7. Mutanten.
- **Testweg:** Vitest (`VaterKind.test.tsx`, `SohnProgress.test.tsx`, `ChildrenTimeline.test.tsx`), E2E `bonus-deckel.spec.ts` (Ports 5224/5194).

## Verlauf

- **2026-11-24** — angelegt (Quelle: `frontend-reviewer` und `pugling-reviewer` zu B-954; Fundorte ungeprüft übernommen).
- **2026-12-02** — Nachtlauf h: gegen den Code geprüft, Fundorte korrigiert (siehe Tabelle; es sind inzwischen drei Zahlen unter fast gleichem Namen),
  ausformuliert. **Halt vor dem Grillen:** jede Behebung legt neue sichtbare Begriffe für Vater und Sohn fest – eine Produktentscheidung, die der
  Auftrag dem Menschen lässt. Fragen oben unter „Offene Punkte“. Protokoll [pm-sitzung-2026-12-03-h](../pm-sitzung-2026-12-03-h.md).
- **2026-12-03** — Entscheidungen 1–3 stellvertretend von der Orchestrierung auf Anweisung des Nutzers übermittelt (siehe `## Entscheidungen`);
  Auftrag: Sprint 3 dieser Spur, Zähler ab 0. Gegrillt (Begründung/Kosten ergänzt, AKs final), geschätzt S.
- **2026-12-03** — gebaut (Sprint 3 des Nachtlaufs h):
  - AK 1 Kopfzahl → Hook `useMuenzenHeute` (`frontend/src/vater/VaterKind.tsx:649-660`), Pille in der Kopfzeile, Lesefehler darunter;
    `VaterKind.test.tsx` „zeigt die Tagessumme dieses Kindes…“ (zwei Kinder, 12 und 40), „meldet einen gescheiterten Abruf…“; Mutanten W1 (erste
    Zeile statt dieses Kindes), W2 (Fehler verschluckt) → **rot**. E2E `e2e/muenzen-heute.spec.ts` (neu): Zahl der Startseite (> 0, das Kind hat
    heute einen Test bestanden) steht im Kind-Hub exakt als „Münzen heute: N“.
  - AK 2 Abschnitte → `VaterKind.tsx:402` „Bonus-Münzen heute“, `:462` „Spiel-Münzen heute“; Tests „nennt die Bonus-Zahl…“, „nennt die Spiel-Zahl…“;
    Mutanten W3, W4 (altes Wort zurück) → **rot**. E2E `muenzen-heute.spec.ts` prüft, dass kein Abschnitt mehr „· Münzen heute:“/„Heute verdient:“ sagt.
  - AK 3 Chip → `frontend/src/sohn/SohnProgress.tsx:125-128`, `progress.planPoints` (de/en); Test „zeigt die Zahl mit dem Wort…“ (`textContent`
    „🏆 Punkte im Plan 42“, Emoji `aria-hidden`); Mutanten W5 (Emoji vorgelesen), W6 (Wort fehlt) → **rot**. E2E `wissensgrad.spec.ts` sieht den Chip.
  - AK 4 Hinweis → `frontend/src/vater/ChildrenTimeline.tsx:66-71`; Test „erklärt, dass ein Nachtrag…“; Mutante W7 → **rot**. E2E `vater-zeitachse.spec.ts`.
  - AK 5 → `e2e/bonus-deckel.spec.ts:22,35,43` auf „Bonus-Münzen heute“ (vorhergesagt, Freigabe 13, ohne Zählung); Sohn-Specs mit „Heute verdient“
    bleiben (Sohn-Zeile unverändert).
  - Mutanten (`mutant-probe.py`, Vitest) zuletzt nach den Review-Fixes (W1–W4 auf neuen Zeilen, W5–W7): alle erwartet rot, gemessen rot.
- **2026-12-03** — `tsc -b` sauber; Vitest voll **1685/1685** (149 Dateien, exit 0), nach den Fixes; `old-phrases.py` leer. E2E `muenzen-heute`,
  `bonus-deckel`, `wissensgrad`, `vater-zeitachse`: **4 passed, 4 gelaufen** (Ports 5224/5194), nach den Fixes.
- **2026-12-03** — `frontend-reviewer`: kein 🔴. 🟡1 Fehlerkasten riss die Kopfzeile → Hook mit zwei Teilen, Kasten unter der Zeile (Code, **Zähler 1**);
  🟡2/🟡3 verwaiste Kommentare → zurückgesetzt (nur Kommentar, ohne Zählung); 🟡4 „Bonus“ im Hinweis kollidiert mit „Bonus-Münzen“ → entschiedener
  Wortlaut bleibt, Frage **B-1482**; 🟢5 Stale-Wache entfernt (ohne Zählung); 🟢6 Hinweis in jedem Zustand → belassen. Re-Review über die Fixes:
  kein 🔴/🟡; zwei 🟢 (ein zusätzlicher Abruf bei gescheitertem Kind – belassen; Hook-Export und `react-refresh`-Lint – kein ESLint im Projekt).
- **2026-12-03** — **Rollengang (E2E):** Vater – `muenzen-heute.spec.ts` liest „Münzen heute“ auf der Startseite und dieselbe Zahl im Kind-Hub,
  `bonus-deckel.spec.ts` die umbenannte Bonus-Zeile, `vater-zeitachse.spec.ts` den Hinweis; Sohn – `wissensgrad.spec.ts` sieht „Punkte im Plan“ auf den
  Erfolgen. Server je Lauf frisch vom Spec gestartet. Offen für einen Menschen: wie sich die breitere Chip-Zeile auf dem Handy anfühlt. → **abgenommen**.
