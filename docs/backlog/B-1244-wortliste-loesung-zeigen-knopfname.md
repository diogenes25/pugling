---
tags: [typ/story, status/abgenommen, bereich/training, rolle/student]
aliases: []
status: abgenommen
prio: P3
art: Aufräumen
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: "frontend-reviewer, Merge-Review merge-1129 (2026-11-29)"
grund: ""
ersetzt_durch: []
wartet_auf: ""
nachgeschaut: 2026-12-03
---

# B-1244 · Sohn-Wortliste: „Lösung zeigen“ nennt das Wort nicht

`frontend/src/sohn/WortZeile.tsx` ([B-1158](B-1158-wissens-prozent-je-vokabel.md)): Der Knopf „Lösung zeigen“ steht in
jeder Zeile gleich (mit `aria-expanded`). Ein Screenreader hört die Zeilen nicht auseinander. Vorschlag:
`aria-label` mit dem Wort über `t()` (Platzhalter, `de.ts`/`en.ts` parallel).

## User Story

Als **Sohn mit Screenreader** möchte ich in „Meine Wörter“ hören, zu welchem Wort ein „Lösung zeigen“-Knopf gehört, damit ich in der
Knopfliste das richtige Wort aufdecke.

## Ist-Stand am Code (2026-12-02, Nachtlauf h)

- `frontend/src/sohn/WortZeile.tsx:24-29`: sichtbar ist die **Vorgabe** `word.translation` (`<b className="test-prompt">`), der Knopf trägt nur
  `t("words.reveal")`/`t("words.hide")` und `aria-expanded`; die **Lösung** `word.word` erscheint erst bei `offen` (Zeile 31).
- Gerendert je Wort aus `frontend/src/sohn/SohnWoerter.tsx:56`. Die Zeile liegt **nicht** in `Lektion.tsx` (Revier von Spur f).
- Texte `words.reveal`/`words.hide` in `frontend/src/i18n/de.ts:333-334`, `en.ts:315-316`.
- Bestandstests, die den Knopf über den genauen Namen finden (Freigabe 13, vorhergesagt): `src/sohn/Wissensgrad.test.tsx:57` und `:66`,
  `src/sohn/SohnWoerter.test.tsx:55`, `e2e/wissensgrad.spec.ts:93`.

## Die echte Lücke

Der zugängliche Name des Knopfs nennt die Vorgabe der Zeile.

## Akzeptanzkriterien

1. Geschlossen heißt der Knopf „Lösung zeigen: <Vorgabe>“, offen „Lösung verbergen: <Vorgabe>“ (en: „Show solution: …“ / „Hide solution: …“).
2. Der Name nennt **nie** die Lösung (`word.word`) – auch nicht im geschlossenen Zustand.
3. Der sichtbare Knopftext bleibt „Lösung zeigen“/„Lösung verbergen“.
4. Die Vorgabe reist als Platzhalter durch `t()`, nicht durch die Übersetzung; `de.ts`/`en.ts` parallel (`i18n.test.ts`).

## Entscheidungen (autonom gegrillt, Freigabe 1 – `Aufräumen`)

1. **Die Vorgabe, nicht die Lösung, steht im Namen.** Die Story sagt „das Wort“; sichtbar ist aber die Vorgabe, die Lösung liegt bewusst hinter dem
   Knopf (B-1158 Entscheidung 7). Ein Name mit `word.word` verriete die Lösung jedem Screenreader vor dem Antippen. Kosten: keine.
2. **Sichtbarer Text vorn im Namen** („Lösung zeigen: der Bahnhof“), damit „Label in Name“ (WCAG 2.5.3) hält und Sprachsteuerung „Lösung zeigen“
   weiter trifft. Kosten: vier Bestandstests suchen den Knopf über den genauen alten Namen und ziehen nach (vorhergesagt, s. o.).
3. **`aria-label` statt `aria-describedby`.** Eine Beschreibung erscheint in der Elementliste eines Screenreaders nicht – genau dort sind die Zeilen
   heute ununterscheidbar. Kosten: der Name wiederholt die Vorgabe, die direkt davor gelesen wird.

## Schätzung

- **Größe XS**, `wo: frontend`, keine Migration, kein Vertragsbruch.
- **Risiken:** ein Test, der den alten Namen genau sucht und nicht gefunden wurde → `old-phrases.py`/grep vor dem Review.
- **Angriffsplan:** 1. zwei Schlüssel `words.revealFor`/`words.hideFor` in `de.ts`/`en.ts`; 2. `aria-label` in `WortZeile.tsx`; 3. Vitest-Fall (Name mit
   Vorgabe, ohne Lösung; offen/geschlossen); 4. Bestandstests nachziehen; 5. Mutanten; 6. E2E `wissensgrad.spec.ts` als Rollengang.
- **Testweg:** Vitest `Wissensgrad.test.tsx`, E2E `e2e/wissensgrad.spec.ts` (eigene Ports 5224/5194).

## Verlauf

- **2026-11-29** — angelegt aus dem Merge-Review `merge-1129` (Nachtläufe a–d + B-1158).
- **2026-12-02** — Nachtlauf h: gegen den Code geprüft (Fund bestätigt, Zeile liegt in `WortZeile.tsx`, nicht in `Lektion.tsx`), ausformuliert,
  autonom gegrillt (Freigabe 1), geschätzt XS. Protokoll [pm-sitzung-2026-12-03-h](../pm-sitzung-2026-12-03-h.md).
- **2026-12-02** — gebaut: `aria-label` in `frontend/src/sohn/WortZeile.tsx:30` über `words.revealFor`/`words.hideFor` (`de.ts:335-336`, `en.ts:317-318`).
  - AK 1 (Name „Lösung zeigen/verbergen: <Vorgabe>“, je Zustand) → `Wissensgrad.test.tsx` „nennt die Vorgabe der Zeile…“ (zwei Zeilen, eine offen);
    Mutanten V2 (kein `aria-label`), V3 (offen = zu), V4 (Text ohne Platzhalter) → **rot**.
  - AK 2 (nie die Lösung) → „verrät im Namen nie die Lösung…“; Mutante V1 (`word.word` statt `word.translation`) → **rot**.
  - AK 3 (sichtbarer Text bleibt) → `words.reveal`/`words.hide` unverändert in `WortZeile.tsx:31`; Bestandstests `Wissensgrad.test.tsx:57,65` und
    `SohnWoerter.test.tsx:55,57` finden den Knopf über den neuen vollen Namen (vorhergesagt, Freigabe 13, ohne Zählung).
  - AK 4 (Platzhalter, de/en parallel) → `src/lib/i18n.test.ts` (Parität) grün; Sonderzeichen „Tom & Jerry <3“ unmaskiert → neuer Fall
    „liest Sonderzeichen…“, Mutante V5 (`escapeValue: true` in `src/lib/i18n.ts:44`) → **rot** (🟢-Hinweis des Reviewers, ohne Zählung).
  - Mutanten (`mutant-probe.py`): V1–V4 23:28, V1–V3 und V5 nach der letzten Änderung erneut; alle erwartet rot, gemessen rot, Grundlinie grün.
- **2026-12-02** — `tsc -b` sauber; Vitest voll **1678/1678** (149 Dateien, exit 0; vor dem nachgereichten Sonderzeichen-Fall, der nur Test ist –
  danach die drei betroffenen Dateien grün). `old-phrases.py`: keine verschwundenen Wendungen.
- **2026-12-02** — `frontend-reviewer`: kein 🔴/🟡. 🟢 Sonderzeichen-Test → ergänzt (ohne Zählung); 🟢 gleiches Muster in `VaterLernstand.tsx:254`
  → eigene Story [B-1480](B-1480-vater-lernstand-einzelheiten-knopfname.md) (andere Rolle, Sprint-Ziel ohne sie erreicht).
- **2026-12-02** — **Rollengang (E2E):** `e2e/wissensgrad.spec.ts` gegen frisch gestarteten Server (Ports 5224/5194) – der Sohn öffnet „Meine Wörter“,
  findet den Knopf über den vollen Namen „Lösung zeigen: die Straße“ (`exact: true`) und deckt genau diese Zeile auf: **1 passed, 1 gelaufen**.
  Was eine Maschine nicht urteilt: wie ein echter Screenreader (TalkBack auf dem Handy) den Namen vorliest – offen für einen Menschen, kein Blocker.
  → **abgenommen**.
- **2026-12-03** — Nachschau (Retro Sprint 3): `grep` auf „Lösung zeigen“/„Lösung verbergen“ außerhalb `src/i18n/` findet nur die nachgezogenen Tests und
  die E2E mit `exact: true`; `WortZeile.tsx:30` liest weiter `word.translation`. Kein Defekt entgangen.
