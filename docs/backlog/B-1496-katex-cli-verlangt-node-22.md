---
tags: [typ/story, status/abgenommen, bereich/betrieb, rolle/supervisor]
aliases: []
status: abgenommen
prio: P3
art: Aufräumen
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-efgh-merge.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1496 · Die KaTeX-Abhängigkeit verlangt Node ≥ 22.12, CI fährt Node 20

`katex@0.19.1` (B-638) zieht für seine CLI `commander@15.1.0` mit `engines.node >=22.12.0`; CI setzt `NODE_VERSION: "20"` (`.github/workflows/ci.yml`, `e2e.yml`). Ohne `engine-strict` warnt `npm ci` nur (EBADENGINE), der Browser lädt die CLI nie. Wichtig, sobald `engine-strict` kommt oder CI die Node-Version hebt.

## User Story

Als **Vater** (Betreiber) möchte ich, dass CI mit der Node-Version baut, die alle Abhängigkeiten verlangen, damit ein
strengeres `npm ci` den Build nicht eines Tages bricht.

## Ist-Stand (Basis f3c4c208)

- `.github/workflows/ci.yml:42`, `e2e.yml:41` und `deploy-azure.yml:40` setzen `NODE_VERSION: "20"`.
- `frontend/package-lock.json` führt `node_modules/katex/node_modules/commander` 15.1.0 mit `engines.node >=22.12.0`.
- `vite@8` verlangt `^20.19.0 || >=22.12.0` (`package-lock.json`, Eintrag `node_modules/vite`). Node 22 erfüllt beides.
- Lokal läuft Node 22.17.0. Node 20 hat seit April 2026 keine Pflege mehr.
- `docs/deployment-azure.md:62` nennt „20“ als Pflichtgleichstand mit `ci.yml`.

## Die echte Lücke

CI baut mit einer Node-Version, die eine Abhängigkeit ausdrücklich ablehnt. Heute folgt daraus nur eine Warnung.

## Entscheidungen

*Autonom gegrillt (Freigabe 1, `Aufräumen`), Nachtlauf j 2026-12-04.*

1. **`NODE_VERSION: "22"` in allen drei Workflows, die Doku zieht nach.** Begründung: Node 22 erfüllt `vite` und
   `commander`, und es ist die Version, mit der lokal gebaut wird. Die Workflows halten ihren Gleichstand
   (Kommentar in `ci.yml`). **Verworfen:** `commander` per `overrides` auf eine ältere Version zwingen (die KaTeX-CLI
   verlangt 15) und die Warnung hinnehmen. **Kosten:** CI-Laufzeit und Cache wechseln einmal die Node-Version.

## Akzeptanzkriterien

1. Kein Workflow setzt mehr `NODE_VERSION: "20"`. *Rot, wenn:* ein Workflow bei 20 bleibt und damit den Gleichstand
   bricht.
2. `docs/deployment-azure.md` nennt dieselbe Version. *Rot, wenn:* die Doku weiter „20“ fordert.

Absichtserklärung: Ob CI unter 22 grün läuft, zeigt erst der nächste Push. Lokal ist dieselbe Hauptversion grün
(Vitest, `vite build`, E2E).

## Schätzung

**Größe: XS** – drei Zeilen YAML und ein Doku-Absatz. Keine Migration, kein Vertragsbruch. **Risiko:** ein Werkzeug
in CI, das Node 22 nicht verträgt. Lokal läuft alles auf 22.17. **Testweg:** lokaler Lauf auf Node 22. Der CI-Lauf
nach dem Push ist der eigentliche Beleg und bleibt beim Vater.

## Verlauf

- **2026-12-03** — angelegt bei der Orchestrierung der Nachtläufe e–h (🟢-Hinweis aus dem Merge-Review).
- **2026-12-04** — Nachtlauf j: ausformuliert (Behauptung gegen Lockfile und Workflows nachgeprüft, dazu
  `deploy-azure.yml:40` und `docs/deployment-azure.md:62` gefunden), autonom gegrillt (Freigabe 1), geschätzt (XS).
  Im Sprint 1 neben B-1461 gebaut.
- **2026-12-04** — gebaut (c969210b): `NODE_VERSION: "22"` in `ci.yml`, `e2e.yml`, `deploy-azure.yml`, Doku
  nachgezogen. Beleg: lokal Node 22.17.0, Vitest 1831 grün, `vite build` und E2E `formel.spec.ts` grün;
  `frontend-reviewer`: sauber. Kein Rollengang: CI-Konfiguration, keine Oberfläche. Den CI-Lauf auf 22 zeigt erst der
  Push des Vaters. **abgenommen.**
