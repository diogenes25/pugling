---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/vater]
aliases: [Lesefehler Ternär-Form, ListenAusfall hinter Lade-Platzhalter]
status: abgenommen
prio: P3
art: Wunsch
groesse: L
wo: frontend
migration: nein
vertragsbruch: nein
quelle: Review zu B-183 in Lauf R, Teil 2 (docs/pm-sitzung-2026-11-03-nacht.md)
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
nachgeschaut: "2026-12-13"
---

# B-369 · Lesefehler in Ternär-Form und unter nacktem Namen bieten noch keinen erneuten Versuch

Abgeteilt von [B-183](B-183-gescheitertes-lesen-ohne-erneuten-versuch.md) in Lauf R, Teil 2. B-183 hat die 29 Lesefehler in der
`&&`-Form auf `ListenAusfall` umgestellt; der `frontend-reviewer` fand **weitere** in einer Form, die die Zählung nicht sah:

- **22 Stellen im Vater-Web in Ternär-Form** `x.loading && x.data === null ? „Lade…" : x.error ? <div className="banner err">` –
  `VaterClassTests.tsx:30/116/194/256`, `VaterShop.tsx:97/255/355/399/425/445`, `VaterRewards.tsx:45/118/203`,
  `VaterDashboard.tsx:51/76`, `VaterKonto.tsx:24/64`, `VaterPlaene.tsx:74`, `VaterVocab.tsx:305`, `VaterZiele.tsx:216`,
  `VaterAnmerkungen.tsx:147`, `PlanPositions.tsx:53` (dort steht das Banner eine Zeile unter `positions.error ? (` – die
  zeilenweise Regex sah es nicht; mehrzeilig nachgezählt in der Nachschau von Lauf S).
- **Frühe Rückgabe mit Banner** (acht, gezählt per `return .*banner err`): `PlanPositions.tsx:738`, `VaterPlanDetail.tsx:32`,
  `VaterKind.tsx:46`, `VaterLernstand.tsx:165/216/280/312/346`.
- **Ein Suchfehler über `StatusBanner`, ohne `reload`:** `MediaPickers.tsx:139` (keine frühe Rückgabe).
- **Drei Stellen unter nacktem Namen:** `CatalogAdmin.tsx:179` (`categories.error` als Prop, ohne `reload`/`loading`),
  `ExercisePreviewModal.tsx:116`, `VaterProfil.tsx:56`.
- **Die Sohn-Arcade** (mindestens acht): `SohnKonto.tsx:29`, `SohnShop.tsx:188`, die `error-box` in `SohnHome.tsx:30/64`,
  `SohnProgress.tsx:16/30`, `SohnInterests.tsx:145` und `SohnSkins.tsx:64` (`banner err` unter `loadError`) – `ListenAusfall` ist
  fest deutsch, die Arcade läuft zweisprachig. Nicht gezählt, weil kein reines Lesen und schon mit Ausweg: die `error-box` beim
  gescheiterten Start in `SohnPractice.tsx:212` (Knopf „zur Startseite“) und `SohnTest.tsx:170` (Knopf „fortsetzen“) – beim Bau zu
  entscheiden, ob sie dazugehören (Nachschau Lauf S, Teil 2).
- **Lücken des Wächters** (`src/lesefehler.test.ts`, Nachschau Lauf S, 🟢): er sieht nur `{x.error && …`; durch rutschen dagegen
  `{!x.loading && x.error && …}`, `{x.error != null && …}`, `<span className="banner err">` und `className="err banner"`.

**Warum nicht mechanisch in B-183:** In der Ternär-Form steht der Platzhalter **vor** dem Ausfall. Nach einer gescheiterten
ersten Ladung würde „Erneut laden" `loading` setzen und den Kasten samt Knopf gegen „Lade…" tauschen – der Fokus fiele unter dem
Finger weg (B-216, im Browser gemessen). Wie Platzhalter und Ausfall dort zusammenspielen (Kasten über den Platzhalter ziehen?
Platzhalter an `showPlaceholder` statt `data === null`?), ist eine Gestaltungsfrage. Dazu: ob der Wächter die nackten Namen
sehen soll – `error` heißt auch der Anmeldefehler (`VaterLogin.tsx:99/185`), ein Wächter darauf meldete falsch.

## Ist-Stand am Code (nachgemessen 2026-11-14)

Die Liste oben ist im Kern gültig, die Zeilen sind gewandert:

- **Ternär-Form im Vater-Web, 21 Stellen:** `VaterClassTests.tsx:31/117/195/257`, `VaterShop.tsx:98/256/356/412/438/458`,
  `VaterRewards.tsx:45/118/203`, `VaterDashboard.tsx:53/78`, `VaterKonto.tsx:25/65`, `VaterPlaene.tsx:75`,
  `VaterVocab.tsx:305`, `VaterZiele.tsx:221`, `VaterAnmerkungen.tsx:148`. **Erledigt:** `PlanPositions.tsx` zeigt den
  Positionsfehler inzwischen über `ListenAusfall` (`PlanPositions.tsx:64`).
- **Frühe Rückgabe mit Banner:** `PlanPositions.tsx:811`, `VaterPlanDetail.tsx:33`, `VaterKind.tsx:60/63`,
  `VaterLernstand.tsx:202/253/317/349/383`.
- **Suchfehler über `StatusBanner`:** `vater/MediaPickers.tsx:139` (Pfad unter `vater/`, nicht `components/`).
- **Arcade:** `SohnKonto.tsx:30`, `SohnShop.tsx:190`, `SohnHome.tsx:39/73`, `SohnProgress.tsx:17/49`,
  `SohnInterests.tsx:145`, `SohnSkins.tsx:64`; neu dazu `SohnBonus.tsx:70` (`error-box` beim Laden der Übersicht).
- **Wächter:** `lesefehler.test.ts:20` (`NACKTES_BANNER`) sieht weiter nur `{x.error && <… banner err`.

## Ist-Stand am Code (nachgemessen 2026-12-12, Spur b, Stand `f71344f6`)

Gezählt mehrzeilig (Kopfzeile `x.loading && x.data === null ? … : x.error ?` und frühe Rückgaben):

- **Ternär-Form mit nacktem Banner, 21 Stellen:** `VaterAnmerkungen.tsx:147`, `VaterClassTests.tsx:31/129/331/401`,
  `VaterKinder.tsx:55` (neu), `VaterKonto.tsx:25/70`, `VaterPlaene.tsx:79`, `VaterRewards.tsx:45/121/206`,
  `VaterShop.tsx:99/395/533/595/621/662`, `VaterVocab.tsx:304`, `VaterZiele.tsx:219`, `VaterProfil.tsx:56` (nackter Name `error`).
- **Ternär-Form mit `ListenAusfall` hinter dem Platzhalter, 4 Stellen** – schon auf der Hausregel, aber mit genau der Falle aus
  der Story (der Kasten weicht bei „Erneut laden“ dem „Lade…“): `VaterHausaufgabenUebersicht.tsx:33/88`,
  `VaterRueckmeldungen.tsx:128`, `ExerciseFeedbackPanel.tsx:18` (frühe Rückgabe).
- **Frühe Rückgabe mit Banner, 8 Stellen:** `PlanPositions.tsx:1150`, `VaterPlanDetail.tsx:38`, `VaterKind.tsx:70`,
  `VaterLernstand.tsx:294/349/415/448/483`.
- **Suchfehler über `StatusBanner`:** `MediaPickers.tsx:139`. **Fehler als Prop:** `CatalogAdmin.tsx:107` (`categories.error`).
- **Nicht dabei, mit Grund:** `ExercisePreviewModal.tsx:150` – `error` sammelt Laden **und** Prüfen der Antwort (Hand-Lader,
  kein `useAsync`); ein „Erneut laden“ wäre nicht eindeutig (Hausregel B-183: nur „wo das `reload` eindeutig ist“).
- **Arcade:** abgeteilt nach [B-1740](B-1740-lesefehler-arcade-uebersetzt.md) (Entscheidung 4).

## Entscheidungen

1–4 stehen im Verlauf (2026-11-05, im Auftrag des Nutzers) und gelten. Zur Ausführung, ohne neue Produktfrage:

5. **Eine Senke: `LadenOderAusfall`** neben `ListenAusfall` (`components/ListenAusfall.tsx`). Sie zeigt den Ausfall (samt
   gemerktem Fehler während der Wiederholung, `useGemerkterFehler`), sonst den Platzhalter, sonst nichts; die Stelle zeigt
   ihren Inhalt unter `!x.error && !(x.loading && x.data === null)`. Begründung: Entscheidung 1 („Ausfall vor Platzhalter“)
   steht dann an einer Stelle statt an 34; die schließende Klammer jeder Stelle bleibt, wie sie ist (`: (` wird `&& (`).
   Kosten: eine Komponente mehr. Scheitert ein `reload` über schon geladenen Daten, steht der Kasten an Stelle der Zeilen
   (wie vorher das nackte Banner); während der Wiederholung kehren die alten Zeilen unter den stehenden Kasten zurück
   (vorher standen sie nach dem Klick ohne Kasten). Präzisiert nach Review-🟢 4.
6. **Frühe Rückgaben mit blankem `x.loading`** (`VaterLernstand`) werden auf `x.loading && x.data === null` gestellt.
   Begründung: die Platzhalter-Regel (B-184) – sonst hinge jedes `reload` die Fläche aus, und der Kasten ginge mit.
   Kosten: während eines `reload` stehen die alten Zeilen statt „Lade…“.
7. **Der Wächter** (`src/lesefehler.test.ts`) lernt die Ternär-Form, die frühe Rückgabe und die vier gelisteten Varianten
   (Entscheidung 2); Fundstellen der Arcade stehen bis B-1740 in einer benannten Ausnahmeliste. Keine nackten Namen
   (Entscheidung 2).

## Akzeptanzkriterien

1. Scheitert eine erste Ladung, steht der Ausfall mit „Erneut laden“; drückt der Vater ihn, bleibt der Kasten mit „Lädt…“
   stehen, der Fokus liegt auf dem Kasten, kein „Lade…“ ersetzt ihn. *Rot, wenn:* der Platzhalter wieder vor dem Ausfall steht.
2. Gelingt die Wiederholung, steht der Inhalt; scheitert sie, steht der Kasten mit dem neuen Fehler. *Rot, wenn:* der Kasten
   bleibt oder der Inhalt neben dem Fehler einer ersten Ladung erscheint.
3. Ohne Fehler zeigt die erste Ladung „Lade…“ (bzw. den Platzhaltertext der Stelle). *Rot, wenn:* der Platzhalter fehlt.
4. Jede Stelle der Liste oben nutzt die Senke (bzw. `ListenAusfall`); der Wächter meldet die Ternär-Form, die frühe Rückgabe und
   die vier Varianten. *Rot, wenn:* eine Stelle in alter Form zurückkehrt.

## Schätzung

- **Größe L**, `wo: frontend`, keine Migration, kein Vertragsbruch. Unter der Teilungsgrenze von Entscheidung 4, weil die
  Arcade (zweisprachig, eigene Fassung) abgeteilt ist.
- **Testweg:** Vitest für `LadenOderAusfall` (AK 1–3) und den Wächter samt Selbsttest (AK 4); je Stelle der Wächter, nicht ein
  Einzeltest. Rollengang: E2E im echten Browser – eine Vater-Seite, deren erste Ladung per `page.route` scheitert.
- **Angriffsplan:** Senke + Tests → Wächter rot gegen den Bestand (Zahl im Verlauf) → Stellen umstellen → Wächter grün.

## Verlauf

- **2026-11-03** — angelegt in Lauf R, Teil 2 (Teilen von B-183). Die **Entscheidung des Nutzers vom 2026-10-23** zu B-183 („`ListenAusfall`
  ist Hausregel für jeden Lesefehler, wo das `reload` eindeutig ist") gilt für diese Stellen ebenso; eine Freigabe für den
  autonomen Bau dieser Story ist damit **nicht** erteilt (Freigabe 9 gilt nur für die Story, in der sie steht) – offen sind die
  zwei Gestaltungsfragen oben.
- **2026-11-05** — **Entscheidung im Auftrag des Nutzers** (getroffen von Claude; Delegation im Dialog am 2026-11-05: „Wenn es etwas zu entscheiden gibt, übernimm meine Position und entscheide nach bestem Wissen und Gewissen“; [Protokoll](../pm-sitzung-2026-11-05-delegation.md)): (1) der Ausfall hat Vorrang vor dem Platzhalter, „Erneut laden“ sperrt nur den Knopf und lässt den Kasten stehen; (2) der Wächter sieht keine nackten Namen, lernt aber die gelisteten Varianten; (3) die Arcade bekommt eine übersetzte Fassung, `SohnPractice`/`SohnTest` bleiben draußen; (4) größer als L heißt teilen in Vater-Web und Arcade. **Freigabe des Nutzers (Autonomer Modus, Opt-in, erteilt im Dialog am 2026-11-05 mit derselben Delegation):** ein Lauf darf diese Story auf Grundlage der Entscheidungen selbst ausformulieren, schätzen und bauen; trifft er auf eine Produktfrage, die sie nicht hergeben, hält er an.
- **2026-11-14** — Abgleich Backlog-Lauf: veraltet, Kern gilt. Zeilen nachgemessen (Abschnitt „Ist-Stand am Code"); `PlanPositions` (Positionsfehler) ist schon auf `ListenAusfall` (`PlanPositions.tsx:64`), neu gezählt `SohnBonus.tsx:70`. Vater-Web 21 Ternär-Stellen + 9 frühe Rückgaben, Arcade 9.
- **2026-12-12** — Nachtlauf Spur b ([Protokoll](../pm-sitzung-2026-12-12-b.md)): Verlauf und Nachprüfung 2026-11-14 gelesen,
  am Code nachgemessen (Abschnitt „Ist-Stand“). **Geteilt nach Entscheidung 4:** die Arcade ist [B-1740](B-1740-lesefehler-arcade-uebersetzt.md).
  Abweichend von „alte Id auf `verworfen`“ (README → Teilen) bleibt B-369 als Vater-Web-Teil bestehen: Freigabe 9 gilt nur für
  die Story, in der sie steht – eine neue Id für das Vater-Web hätte sie verloren. Ausformuliert (Entscheidungen 5–7 zur
  Ausführung) und geschätzt L auf Grundlage der Freigabe vom 2026-11-05.
- **2026-12-12** — in Arbeit und gebaut (Spur b, Sprint 2, [Protokoll](../pm-sitzung-2026-12-12-b.md)). Senke `components/LadenOderAusfall.tsx`
  (`LadenOderAusfall` + `inhaltBereit`), alle Stellen der Liste „Ist-Stand“ umgestellt; `CategorySection` bekommt `laedt`/`onRetry`
  und hält „Arten werden geladen…“ hinter dem gemerkten Fehler zurück; die Bildsuche (`MediaPickers`) nimmt `ListenAusfall`
  statt `StatusBanner`. **Wächter rot gegen den Bestand:** 46 Funde (40 Vater-Web, 6 Arcade) – danach 0, die 6 Arcade-Stellen
  in `ARCADE_BIS_B1740` mit Ratsche.
  - AK 1 → `LadenOderAusfall.test.tsx` „lässt den Ausfall stehen, während die Wiederholung lädt – ohne Platzhalter“ (Fokus im
    Kasten), Mutanten O3 (Ausfall nur ohne `loading`) und O4 (gemerkter Fehler weg) rot; `CatalogAdmin.test.tsx` „hält den Kasten
    während der Wiederholung …“, O6 rot.
  - AK 2 → „zeigt nach geglückter Wiederholung den Inhalt“ / „zeigt nach erneutem Fehlschlag den neuen Fehler“, O1 (`inhaltBereit`
    ohne `!error`) rot; „lässt geladene Zeilen während einer Wiederholung stehen“, O2 rot.
  - AK 3 → „zeigt bei der ersten Ladung den Platzhalter …“ / „nimmt den Platzhaltertext der Stelle“, O5 rot.
  - AK 4 → `lesefehler.test.ts` (20 Selbsttest-Fälle je Form), O7 (VaterExercises zurück in die Ternär-Form) rot.
  - Mutanten-Probe `mutant-probe.py` (tsc -b), O1–O7 rot, Grundlinie nach dem Zurückspielen grün.
  - `frontend-reviewer`: 🔴 1 `e2e/ausfall-wird-genannt.spec.ts` erwartete noch „Arten:“ → nachgezogen; 🟡 1 `VaterExercises`
    ohne `skip` im Schlüssel (eine Blätter-Bewegung sähe aus wie eine Wiederholung, B-227) → `${filterKey}|${skip}`; 🟢 4
    Entscheidung 5 präzisiert, 🟢 5 toter Zweig in `VaterKind` entfernt; 🟢 3 → [B-1745](B-1745-fruehe-rueckgabe-kasten-faellt-bei-wiederholung.md),
    🟢 6 → [B-1744](B-1744-listenausfall-mit-platzhalter-daneben.md); 🟢 7 (Verdrahtung `laedt` an `CatalogAdmin` und die Bildsuche
    ohne eigenen Test) bewusst offen: die Senke selbst ist belegt, die Verdrahtung trägt der Rollengang nicht.
  - `web-design-guidelines`: keine neuen Funde; die Bildsuche sagt jetzt über `role="alert"` an statt über die höfliche
    Live-Region – das Muster aller `ListenAusfall`-Stellen, hingenommen.
- **2026-12-12** — **abgenommen** (Spur b, Sprint 2, [Protokoll](../pm-sitzung-2026-12-12-b.md)). Rollengang Vater maschinell im echten Chromium gegen den
  Kopie-Server (5202/5302, nach der letzten Änderung): neue Spec `e2e/erste-ladung-scheitert.spec.ts` – erste Ladung der Kinder
  scheitert (`page.route` 503), „Erneut laden“ mit festgehaltener Antwort: Kasten mit „Lädt…“, Fokus im Kasten, kein `.loading`;
  erneuter Fehlschlag lässt den Kasten stehen, die nächste Wiederholung bringt die Tabelle. Dazu Bestand
  `lesefehler-erneut-laden`, `ausfall-wird-genannt`, `katalog-arten`, `bilder`, `lehrer-konto`, `konto-waehrung-und-datum`,
  `shop-verlauf` passed (gezählt an den Titeln).
