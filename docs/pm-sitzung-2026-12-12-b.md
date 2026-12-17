# PM-Sitzung: Nachtlauf b – nichts zuckt weg: Fokus, Formel, Ladefehler

**Datum:** 2026-12-12  ·  **Moderation:** PM (autonomer Backlog-Lauf, Spur b von vier parallelen Spuren)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** B-1720 und B-1721 (Defekte) grillen und bauen, danach B-369 (Wunsch mit Freigabe-Zeile vom 2026-11-05) im
Vater-Web-Teil.

Branch `claude/nachtlauf-2026-12-12-b-20928e`, Basis `main` `b38015cb` (Worktree sauber beim Start). Auftrag:
`docs/nachtlauf.md` → „Der Auftragstext“, Freigaben 1–13. Revier: nur `frontend/`. Neue Story-Ids dieser Spur: B-1740 bis
B-1749. Kopie-Server-Port 5202, Vite 5302. Der Notizordner der Lauf-Familie war beim Start leer.
`frontend/node_modules` als Junction auf den Haupt-Checkout, Vertrag per `npm run gen:contract` erzeugt.

## Runde 1 — Prüfung am Code

Kein Rollengang vorab: der Auftrag nennt die Arbeit, alle drei Stories tragen Fundstellen. Geprüft am Stand `b38015cb`.

- **B-1720** trifft zu (`SohnPractice.tsx:388-410`, Knöpfe `:729/:735`). Grep nach jedem Knopf, der während `action.busy`
  gesperrt ist und nach seinem Fehlschlag stehen bleibt: dazu kommen „Mach's mir leichter“ der Lernkarte
  (`Lernkarte.tsx:224/247`) und „🔄 anderes Bild“ (`CardImage`, `reshuffleImage`). Die `judge`-Knöpfe sind nicht betroffen
  (ein Fehlschlag ersetzt die Fläche durch „Noch einmal senden“, das den Fokus nimmt).
- **B-1721**: die Vermutung der Story (langsamer erster KaTeX-Import) ist **widerlegt** – gemessen ruhend 83/149/206 ms,
  neben einem vollen Vitest-Lauf 158/193/222/236 ms bis `.katex`. Die Ursache steht in `MathText.tsx:45-58`: KaTeX schreibt
  die Formel sofort in den Knoten, den Quelltext nimmt erst ein geplanter Render weg. Dazwischen stehen beide im DOM; die
  beiden Funde der Story sichern genau danach „kein `$`“ zu. Nachgemessen: im vollen Lauf neben der Messung fiel eine dritte
  Stelle derselben Form, `MathTextLaden.test.tsx:25` (1 rot von 2023).
- **B-369**: Verlauf und Nachprüfung vom 2026-11-14 gelesen. Entscheidungen 1–4 vom 2026-11-05 tragen; Entscheidung 4
  („größer als L heißt teilen“) wird angewandt (siehe Refinement).

## PM-Synthese & Priorisierung

| Sprint | Stories | Rolle | wo |
| --- | --- | --- | --- |
| 1 | B-1720, B-1721 | Sohn (Vater über die Formeln mit) | frontend |
| 2 | B-369 (Vater-Web) | Vater | frontend |

Roter Faden Sprint 1: in der Übungsrunde des Sohns springt nichts unter dem Finger weg – der Fokus nicht nach einem
Fehlschlag, die Formel nicht zwischen Quelltext und Satz.

## Refinement Sprint 1

Beide allein gegrillt (`Defekt`, Freigabe 1) und auf XS geschätzt; Entscheidungen in den Story-Dateien. B-1720 um Lernkarte und
„anderes Bild“ erweitert (Entscheidung 2: derselbe Defekt an derselben Senke). B-1721: Reparatur im Baustein, nicht in den
Tests (Entscheidung 1).

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Scheitert in der Übungsrunde des Sohns „Leichter“, „Schritt“, „Tipp“ oder „anderes Bild“, steht der Fokus
wieder auf dem Knopf; und eine Formel erscheint gesetzt, ohne dass Quelltext und Formel je zugleich dastehen.
**Umfang:** B-1720, B-1721.
**Entwickler-Brief:**

- *Quelle der Wahrheit:* keine Server-Änderung. B-1720 – die Fokus-Rückgabe von B-1600 (`fokusNachFehlschlag`, Effekt auf
  `action.busy`) wird die Senke für jeden Knopf. B-1721 – `Formel` in `MathText.tsx`.
- *Nachbarn (Brief-Regel):* B-1720 – jeder Schreiber von `fokusNachFehlschlag` (`holeTipp`, `easier`, `reshuffleImage`) und
  jede andere Fokus-Regel derselben Fläche (`fokusNachLeichter`, `fokusNachTipp`, `resendRef`), die nicht kollidieren darf.
  B-1721 – jeder Leser von `.formel-quelle`/`.katex` in Tests (17 Dateien) und `FormelEditor` (Vorschau).
- *Guards:* kein Fehlercode, keine Route, keine Migration, kein Vertrag. Vorhergesagte Bestandstests: keine.
- *Testweg:* Vitest; Mutanten mit `mutant-probe.py` (Build `tsc -b`); Rollengang als E2E gegen den Kopie-Server.

## Iteration 1 — umgesetzt

- **B-1720** (`f71344f6`): `fokusNachFehlschlag` ist die Senke für jeden Knopf, der während `action.busy` gesperrt ist –
  `easier` (Leichter, Schritt, Leichter der Lernkarte) und `reshuffleImage` tragen den gedrückten Knopf (`e.currentTarget`) im
  `catch` ein, jeder `run` räumt ihn vorher. `Lernkarte`/`CardImage` reichen den Knopf durch. Tests je AK in
  `SohnPractice.test.tsx`/`Lernkarte.test.tsx`; Mutanten L1–L9 rot (L1–L7 zuerst „ungemessen“, weil sie Bindungen unbenutzt
  ließen – umformuliert als `x && null`).
- **B-1721** (`6744bb31`): `Formel` hält KaTeX im State; ein Layout-Effekt setzt die Formel und schaltet den Quelltext im selben
  Commit weg. Neuer Test „zeigt nie Formel und Quelltext zugleich“ (MutationObserver, `<StrictMode>`). Mutanten K1/K2/K3/K5 rot.
  **K5 deckte eine Lücke auf:** AK 4 (schon geladenes KaTeX setzt sofort) hatte keinen Test – nachgezogen
  (`MathText.test.tsx`). Zähler Sprint 1: **1** (Freigabe 11).
- Volle Vitest-Suite zweimal 2025/2025 grün.

## Runde 1 — Re-Review / Abnahme

- `frontend-reviewer` zu beiden: keine 🔴/🟡; die 🟢 (StrictMode im neuen Formel-Test) eingearbeitet. Keine sichtbare UI-Änderung
  außer dem Fokus, darum kein `web-design-guidelines`.
- **Rollengang Sohn**, maschinell im echten Chromium gegen den Kopie-Server: neue Spec `e2e/fokus-nach-fehlschlag.spec.ts`
  („leichter“ mit `409 cannot_ease`, „Tipp“ mit `404` per `page.route`; Fokus zurück, Enter wiederholt) und Bestand
  `e2e/formel.spec.ts` – 6/6 passed, gezählt an den Testtiteln, nicht am Exit-Code. Erster Lauf scheiterte am `webServer`-Timeout
  (Migrationen unter Last), nach vorgebautem Backend grün.
- **Abnahme:** B-1720 und B-1721 **abgenommen**.

## Retrospektive Sprint 1

**Pflicht-Nachschau** (die vier zuletzt abgenommenen, noch nicht nachgeschauten Stories: B-1690, B-1691, B-1710, B-1711;
`pugling-reviewer`, nur gelesen – Backend liegt außerhalb dieses Reviers, darum nichts gebaut):

| Story | Ergebnis | Folge |
| --- | --- | --- |
| B-1691 | sauber | – |
| B-1690 | AKs gehalten; 🟢 Klassenarbeit/Ziel vor der Sperre gelesen (paralleles Löschen → 500) | [B-1742](backlog/B-1742-loeschen-waehrend-zuweisen-gibt-500.md) |
| B-1710 | 🟡 Lehrplan-Unit außerhalb der Sperre; 🟢 Übung in gelöschte Unit | [B-1741](backlog/B-1741-lehrplan-prueft-fach-und-unit-ausserhalb-der-sperre.md), [B-1743](backlog/B-1743-uebung-in-geloeschte-unit-gibt-500.md) |
| B-1711 | 🟡 Lehrplan und weitere Fach-Schreiber außerhalb der Sperre, Kommentar `SubjectsController.cs:160-162` zu weit | [B-1741](backlog/B-1741-lehrplan-prueft-fach-und-unit-ausserhalb-der-sperre.md) |

Alle vier tragen `nachgeschaut: "2026-12-12"`; die drei neuen Defekte stehen mit `entgangen_bei` auf `idee`.

**Was lief gut:** Die Messung vor der Reparatur bei B-1721 – die Ursache der Story (langsamer Import) war falsch, die Zeiten
widerlegten sie in Minuten, die Reparatur traf darum den Baustein statt die Wartezeit der Tests.

**Was lief schlecht:** Sieben Mutanten in Folge „ungemessen“, weil die Mutation eine Bindung unbenutzt ließ und `tsc -b`
(`noUnused…`) sie verwarf. Die Probe meldete es ehrlich, kostete aber zwei Läufe.

**Muster der Nachschau:** Alle vier Befunde sind dieselbe Lücke – die Sperre deckt die Schreiber, die das Sprint-Ziel nennt,
nicht alle Schreiber derselben Beziehung. Der Brief nannte „Nachbarn“, aber als Liste der bekannten, nicht als Grep.

**Vorschlag (nicht gelandet, Freigabe nötig):**

- (b1) `mutant-probe.py` meldet bei „ungemessen (kompiliert nicht)“ zusätzlich, ob die tsc-Meldung `TS6133`/`TS6196`
  (unbenutzt) ist, und schlägt die Form `x && null` vor.
- (b2) Für Sperr-Stories („X löschen gegen Y anlegen“) verlangt der Entwickler-Brief unter *Nachbarn* den Grep nach **jedem**
  Schreiber des Fremdschlüssels (`…Id =`/`new …{ …Id`), nicht nur die im Ziel genannten.

**Zähler Sprint 1:** 1 (K5, AK 4 ohne Test) – unter der Schwelle.

## Refinement Sprint 2

B-369 ist ein Wunsch mit Freigabe-Zeile (2026-11-05, Freigabe 9). Am Code nachgemessen: der Ist-Stand weicht von der Liste der
Nachprüfung vom 2026-11-14 ab (34 Stellen in vier Formen, eine neue in `VaterKinder`). Nach Entscheidung 4 geteilt: die Arcade
wird [B-1740](backlog/B-1740-lesefehler-arcade-uebersetzt.md) (`idee`; die Freigabe gilt nur für B-369, darum braucht B-1740
den Vater). B-369 bleibt als Vater-Web-Teil, ausformuliert mit Entscheidungen 5–7 zur Ausführung, geschätzt L.

## Sprint 2 — Ziel & Umfang

**Sprint-Ziel:** Scheitert im Vater-Web eine erste Ladung, steht der Ausfall mit „Erneut laden“ – und bleibt während der
Wiederholung stehen, statt einem „Lade…“ zu weichen.
**Umfang:** B-369 (Vater-Web).
**Entwickler-Brief:**

- *Quelle der Wahrheit:* keine Server-Änderung. Eine Senke `LadenOderAusfall` neben `ListenAusfall`; jede Stelle zeigt ihren
  Inhalt unter `inhaltBereit(x)`.
- *Nachbarn:* jede Stelle, die `x.error` neben einem Platzhalter oder als frühe Rückgabe zeigt – per Wächter gefunden, nicht per
  Liste (Retro-Vorschlag b2 vorweggenommen); `useGemerkterFehler` und `ListenAusfall` bleiben unverändert.
- *Guards:* `src/lesefehler.test.ts` lernt die Formen; Arcade als benannte Ausnahme bis B-1740 mit Ratsche.
- *Testweg:* Vitest für die Senke und den Wächter; Mutanten; Rollengang Vater als E2E mit `page.route`.

## Iteration 2 — umgesetzt

- Wächter zuerst rot gegen den Bestand: **46 Funde** (40 Vater-Web, 6 Arcade).
- Senke `components/LadenOderAusfall.tsx` (7 Tests), 34 Stellen in 21 Dateien umgestellt (Skript für die Ternär-Form, frühe
  Rückgaben von Hand), dazu `CategorySection` (`laedt`/`onRetry`, gemerkter Fehler) und die Bildsuche (`ListenAusfall`).
- Mutanten O1–O7 rot (O7 zuerst „ungemessen“: der Rückfall ließ `inhaltBereit` unbenutzt – derselbe Fallstrick wie Sprint 1,
  umformuliert).
- **Eigener Fehlgriff, gefunden durch den Reviewer:** die neue Rollengang-Spec überschrieb die bestehende B-183-Spec
  `e2e/lesefehler-erneut-laden.spec.ts` (gleicher Name, `Write` ohne Blick auf den Bestand). Zurückgeholt aus `git`, die neue
  Spec heißt `e2e/erste-ladung-scheitert.spec.ts`.

## Runde 2 — Re-Review / Abnahme

- `frontend-reviewer`: 🔴 1 (E2E `ausfall-wird-genannt` erwartete „Arten:“) und 🟡 1 (`skip` fehlte im Schlüssel der
  Übungsliste) behoben; 🟢 4/5 eingearbeitet; 🟢 3 → [B-1745](backlog/B-1745-fruehe-rueckgabe-kasten-faellt-bei-wiederholung.md),
  🟢 6 → [B-1744](backlog/B-1744-listenausfall-mit-platzhalter-daneben.md); 🟢 7 bewusst offen (Begründung in B-369).
- `web-design-guidelines`: keine neuen Funde.
- Vitest: volle Suite 2041/2047 unter Last (6 × „Test timed out in 5000ms“, parallel zu E2E, Reviewer-Build und den anderen
  Spuren); die vier betroffenen Dateien einzeln 85/85 grün. Endlauf unten.
- **Rollengang Vater**, maschinell im echten Chromium (5202/5302): `erste-ladung-scheitert` plus Bestand – siehe B-369.
- **Abnahme:** B-369 **abgenommen**.

## Retrospektive Sprint 2

**Was lief gut:** Wächter vor dem Umbau rot messen (46) gab eine harte Liste statt der Story-Zählung, die schon veraltet war.

**Was lief schlecht:** Eine Datei mit `Write` angelegt, ohne zu prüfen, ob der Name frei ist – eine fremde Spec ging verloren,
bis der Reviewer sie am Inhalt vermisste. `Write` meldete „updated“ statt „created“; das war das Signal.

**Vorschlag (nicht gelandet, Freigabe nötig):**

- (b3) Neue E2E-Specs bekommen den Story-Namen im Dateinamen (`b369-…spec.ts`) oder werden vor dem Schreiben per `ls` geprüft;
  als Regel in `frontend/CLAUDE.md` unter „Eine Fläche je E2E-Spec“.

**Zähler Sprint 2:** 2 (Review 🔴 1, 🟡 1) plus der eigene Fehlgriff = 3 – unter der Schwelle.

## Abschlussbericht Spur b

- **Abgenommen:** B-1720, B-1721 (Sprint 1), B-369 Vater-Web (Sprint 2). **Angehalten:** keine.
- **Branch:** `claude/nachtlauf-2026-12-12-b-20928e` (Basis `b38015cb`, ungepusht, nicht gemergt). Commits `f71344f6` (B-1720),
  `6744bb31` (B-1721), `a9f17401` (Sprint-1-Abschluss), `8eb82b0a` (B-369), dieser Bericht als letzter.
- **Tests am Ende:** `dotnet test Pugling.sln -c Release` aus dem Worktree 3534/3535, `exit=1` allein durch
  `SchreibwegMessungTests.Messung_Verlauf` (HTTP-Abbruch nach 2 min 21 s, Lauf dauerte 48 min unter Volllast neben drei Spuren);
  einzeln wiederholt grün (1/1). Diese Spur hat keine Backend-Datei geändert. Vitest voll **2047/2047** grün.
- **Migrationen:** keine.
- **Angefasste Dateien:** `frontend/src/sohn/SohnPractice.tsx`, `Lernkarte.tsx` (+ Tests), `frontend/src/components/MathText.tsx`
  (+ Tests), neu `components/LadenOderAusfall.tsx` (+ Test), 21 Dateien unter `frontend/src/vater/`, `src/lesefehler.test.ts`,
  `frontend/CLAUDE.md` (Regelzeile Lesefehler), E2E neu `fokus-nach-fehlschlag.spec.ts`, `erste-ladung-scheitert.spec.ts`,
  geändert `ausfall-wird-genannt.spec.ts`; Doku unter `docs/backlog/` und dieses Protokoll. `docs/backlog/INDEX.md` bewusst nicht
  neu erzeugt (Konflikte zwischen den Spuren) – nach dem Merge `backlog-index.sh`.
- **Neue Stories:** B-1740 (Arcade-Teil von B-369), B-1741–B-1743 (Backend, Nachschau), B-1744, B-1745 (Review zu B-369).
- **Offene Fragen an den Vater:**
  1. B-1740: Soll die Arcade denselben „Erneut laden“-Kasten bekommen (übersetzt)? Die Freigabe vom 2026-11-05 galt B-369 und
     überträgt sich nicht auf die neue Id.
  2. Retro-Vorschläge b1–b3 (Hinweis der Mutanten-Probe auf `noUnused`, Grep aller Fremdschlüssel-Schreiber im Brief,
     E2E-Dateinamen vor dem Schreiben prüfen) – landen lassen?
