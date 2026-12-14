---
tags: [typ/protokoll, bereich/pm]
aliases: [Nachtlauf 2/C 2026-12-14]
---

# Nachtlauf 2/C 2026-12-14 – Vater-Web-Robustheit, Schulanbindung, Testflackern

Branch `claude/nl-1214b-c-vaterweb-11895d` (Start: `main` 590d9494, per Fast-Forward). Freigaben 1–13 aus `docs/nachtlauf.md`; Auftrag des
Nutzers vom 2026-12-14: Wunsch-/Frage-Stories dieser Spur selbst grillen, nach Empfehlung des Agenten.

## Sprint-Ziel (Rollensicht)

Der Vater verliert keine Eingabe und sieht jeden Lesefehler, wo er ihn früher als „leer“ las; er sieht, was für sein Kind morgen gilt
(wartender Aufstieg, Vorab-Übung), und die Hinweise am Stundenplan lesen sich eindeutig.

## Stände

| Story | Ergebnis |
|---|---|
| B-1800 | Teil 1 + 3 gebaut (Katalogsuche, Vokabel-Store, Tag-Auswahl; Ratsche 43 → 40), `in-arbeit` (Teil 2: 40 Auswahlfelder) |
| B-1801 | gebaut an der Senke (`inhaltBereit` bleibt über passenden Daten wahr, Kasten darüber; 9 frühe Rückgaben umgestellt), `in-arbeit` bis Browser-Rollengang |
| B-1482 | abgenommen („Münzen am Nachtragstag gebucht“) |
| B-1446 | Hinweise je Knopf in eigener Spalte; bleibt `in-arbeit` (echte Datei, Klick-Rollengang: Mensch) |
| B-2302 | Sohn-Karte nennt die Vorab-Übung; Spielen als B-3200 abgeteilt; `in-arbeit` |
| B-882 | `BuildLevelFrom` im Vertrag, Pille + „Jetzt spielen“ (Vorziehen), `in-arbeit`; Auswahlfeld als B-3201 abgeteilt |
| B-684 | gegrillt (Entscheidungen 1–6), geteilt in B-3202 (Server) und B-3203 (Fehler-Daten + Web); nicht gebaut |
| B-1841 | gegrillt (18 Uhr, Ruhezeit, Technik), geteilt in B-3204/B-3205; nicht gebaut (Paket + Handy) |
| B-763 | nachgeprüft, nichts zu bauen ohne Kamera-Handy |
| B-1443 | nicht angefasst, Empfehlung notiert |
| B-1852 | gemessen: 0/4 rot unter 30 Rechenprozessen (44/44 Fälle grün, 2 m 5 s–2 m 16 s je Lauf), nicht reproduziert, kein Code geändert |
| B-1850, B-1816 (Smoke) | B-1850 nicht gemessen (keine volle E2E-Suite); B-1816 war schon `abgenommen` (Spur A) |
| B-1448 | Rest ohne Planer = B-2300 (Runde 1) + B-2302 (hier); B-2301 gehört Spur B |

## Fünfer-Zähler

2 von 5: (1) Frontend-Review 🟡 Katalogsuche über `stale` (Suchwort als Abhängigkeit); (2) 🟡 Aktivieren-Knopf bei gescheitertem Nachladen
gesperrt. Ohne Zählung: Doku-🟡 Backend-Review (`<see cref>` → `<c>`, Hinweis am Update-DTO), 🟢 Frontend-Hinweise (Store-Filter-`stale`,
Doku `useAsync`) – nicht behoben, 🟢 Backend-Testlücken (`build_level_in_play` beim Vorziehen, Daily/Weekly bleibt 400) – nicht behoben.
Vorhergesagt/benannt (Freigabe 12/13): Bestandstest-Änderungen B-369/B-1745 in `LadenOderAusfall.test.tsx` (Brief benannte sie).

## Rote Proben (erwartet/gemessen)

- B-1800 Katalogsuche auf HEAD zurück: Ratsche 41 statt 40.
- B-1801 `data !== null`-Zeile aus `inhaltBereit`: 2 von 11 fallen (erwartet ≥1).
- B-2302 Zeile hinter `false &&`: 1 von 3 fällt.
- B-882 `|| raiseWaits` entfernt: erwartet `(2, null)`, gemessen `(2, 16.07.2027)`.

## Nachgeschaut

- Reviewer-Aussage „Anzahl `<LadenOderAusfall>`-Senken je Datei = Zahl der `inhaltBereit(`-Aufrufe“: vom Reviewer gezählt, nicht von mir wiederholt.
- Vitest voll nach B-1801: 2186/2186 grün (vor den Review-Fixes); danach `src/vater/VaterClassTests|VaterPlanDetail` 32/32, `StartLevelField|PlanPositions` 106/106.
- Backend: `AufbauStufe*` 39/39, Vertrags-/Konventionstore 125/125, danach `ContractDocumentTests`+`AufbauStufeAufstiegTests` 28/28. Volle Suite **nicht** gefahren (Auftrag).
- E2E nicht gelaufen (Specs `vater-zeitachse.spec.ts` nur im Wortlaut angepasst); kein Browser-Rollengang, Ersatz Vitest.

## Migrationen

Keine (`BuildLevelFrom` ist nur im Vertrag). Neu entstehen Migrationen erst mit B-3202 und B-3204.

## Betroffene Bestandstests

`LadenOderAusfall.test.tsx` (B-369-Fall „lässt geladene Zeilen … stehen“, B-1745-Gruppe ersetzt), `lesefehler.test.ts` (Muster B-1745 entfernt),
`ChildrenTimeline.test.tsx` + `e2e/vater-zeitachse.spec.ts` (Wortlaut). Ratsche `EndpointCoverageGuard`: keine neue Route.

## Offen

- B-1800 Teil 2 (40 Auswahlfelder), B-1801 Browser-Rollengang (Fokus beim Nachladen im echten Browser), Layout B-1446 nicht gesehen.
- Neue Stories: B-3200 (Aufwärmlauf), B-3201 (Stufe im Bearbeiten), B-3202/B-3203 (Klausur-Scan, Fehler), B-3204/B-3205 (Web-Push).
- Merge-Hinweis: `docs/openapi/v1.json` und `frontend/CLAUDE.md` (Senken-Regel) können mit anderen Spuren kollidieren; Vertrag nach dem Merge neu erzeugen.

## Retro (nur Vorschlag)

- c2-1: Ändert eine Story die Semantik einer geteilten Senke, im Brief die Zahl ihrer Aufrufer (hier ~50 Inline-Stellen) und die Fälle „stale“ und „erste Ladung“ vorab nennen – der Review fand nur die Folgen an zwei Stellen (Suchwort ohne Abhängigkeit, Knopf über altem Stand).
- c2-2: Lastflackern erst mit erzwungener Last messen (Rechenprozesse auf allen Kernen); hier ließ sich B-1852 trotz vierfacher Dauer nicht auslösen – kein Grund, Code anzufassen.
