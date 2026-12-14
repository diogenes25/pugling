---
name: nachtlauf-parallel
description: >-
  Mehrere unbeaufsichtigte Backlog-Nachtläufe PARALLEL in eigenen Worktrees fahren, danach
  mergen, reviewen, fixen und zu einer sauberen Version zusammenführen (main per Fast-Forward).
  Nutze dies bei "parallele Nachtläufe", "starte die nächsten Nachtläufe", "arbeite das Backlog
  mit mehreren Läufen ab", "merge die Nachtläufe". Die Regeln EINES Laufs (Freigaben 1–13, Zähler,
  Kette) stehen in docs/nachtlauf.md und im Skill pm-loop – dieser Skill ist der Koordinator darüber.
---

# Parallele Nachtläufe: schneiden, starten, mergen

Gemessen in zwei Runden am 2026-12-14 (7 + 6 Spuren, zusammen ~45 Stories, Runde 2 mit 3780 grünen Tests).
Der Koordinator (diese Sitzung) schreibt **keinen** Story-Code; er schneidet, startet, merged und prüft.

## 1. Lagebild (5 Minuten, selbst)

- `docs/backlog/` nach Stufe zählen (`status:` im Frontmatter); `wartet_auf`, `art`, `prio` lesen.
- `git worktree list` und `git branch --list 'claude/*'`: **unvollendete Branches vorheriger Läufe** (in-arbeit,
  ungemergt) sind die ersten Spuren – sie *fortsetzen*, nicht neu anfangen (`source_branch` setzen).
- Zuerst ausscheiden, was kein Nachtlauf kann: Handy-/Geräteproben, Echtdaten-Läufe gegen die echte `pugling.db`
  (Heimnetz `:5200`), echte WebUntis-Zugänge, Dinge, die externe Assets brauchen. Sie bleiben `wartet_auf`.

## 2. Schneiden: Eigentum je Story, nicht je Thema

Spuren nach **Dateinähe** schneiden, nicht nach Stichwort. Typische, bewährte Schnitte:
Turmspiel (`game/`) · Planer/Pflicht-Logik (Backend) · Schule/WebUntis + Vater-Web-Robustheit · Creator/KI-Agent/Lehrer ·
Sohn-Üben (Bewertung, Hilfe, Feedback) · Belohnung/Beute/Level.

**Der Brief nennt je Story genau EINE Spur** und sagt für Grenzfälle ausdrücklich, wer baut und wer nur eine `idee` ablegt.
Gemessen: ohne diesen Satz bauten zwei Spuren dieselbe Story doppelt (B-1481, B-1482, B-1560 – letzteres mit
*verschiedenen* Regeln). Eine Story, die zwei Spuren berührt, gehört der Spur, deren Dateien sie überwiegend ändert.
Höchstens 6–7 Spuren: die Volllauf-Last und die Merge-Nähte wachsen schneller als der Durchsatz.

## 3. Der Auftrag an jede Spur (Vorlage)

`start_session` je Spur: `initiation: user_asked`, `context: fresh`, `use_worktree: true`, eigener `branch_name`,
fortgesetzte Branches über `source_branch`. Der Brief enthält **immer**:

1. **Rolle und Freigabe:** Position des Vaters einnehmen; Wunsch/Frage selbst grillen, nach eigener Empfehlung
   entscheiden, als nummerierte `## Entscheidungen` (Begründung + Kosten) festhalten, im `## Verlauf` die Zeile
   „Freigabe des Nutzers (Autonomer Modus) <Datum>, Entscheidung nach Empfehlung des Agenten" (nur gültig, wenn der
   Nutzer das im Dialog tatsächlich so erteilt hat). Vor dem Bau jede Story **am Code nachprüfen**.
2. **Eigene Stories** (Liste, mit Eigentum) und „Neues aus deiner Spur baust du mit, anderes nur als `idee`".
3. **Grenzen:** kein Push, kein Merge nach main, keine Handy-/Echtdaten-/Heimnetz-Läufe, Wegwerf-DB, **eigener
   Port-Bereich je Spur** (z. B. 54x0–54x9), Migrationen nur verlängern und an einer **Kopie** proben, kein
   `backlog-index.sh`, **keine Memory-Dateien**, eigener Id-Bereich für neue Stories (Spur-Offset, z. B. B-31xx, B-32xx).
4. **Lehren (wörtlich übernehmen):**
   - Volle Release-Suite **nicht** selbst fahren (unter Parallellast ~1 h, liefert oft nichts) – aber vor jeder
     Verhaltensänderung `grep -rn` über `backend/Pugling.Api.Tests`, `frontend/src`, `frontend/e2e` nach Feldern, Texten,
     Stufen, die man ändert; die Treffer-Tests mitlaufen lassen und anpassen (Runde 1: B-1540 brach drei Tests in
     fremden Dateien, erst im Merge sichtbar).
   - Frontend im Worktree: `node_modules` per Junction auf den Haupt-Checkout
     (`cmd /c mklink /J frontend\node_modules <haupt>\frontend\node_modules`), dann `node scripts/gen-contract.mjs`,
     `tsc -b`, `vitest run` – Frontend nie ungeprüft lassen.
   - E2E-Specs betreten das Üben über Klick auf `.pfad-knoten`, nie per `goto /sohn/practice/<id>` (B-686).
     Ein E2E ohne Ergebnis nach 10 Minuten abbrechen und die Ursache lesen, nicht warten.
   - Neue Routen/Pflichtzeilen (z. B. `EndpointCoverageGuard.FullRunTouchedActions`, `SchemaGuardTests`-Listen) im
     Brief **vorhersagen** (Freigaben 12/13: dann zählen sie nicht auf den Fünfer-Zähler).
   - Neue Spalte → Mutantenprobe „wird sie aus der DB gelesen, oder nur aus dem Speicher?" (Runde 2: fünf tote Spalten).
   - Jede 409-Fehlermeldung braucht deutschen Text in `GERMAN_PROBLEM_TEXT` (Tor `ProblemTextGuardTests`).
5. **Qualität/Abschluss:** Commits je Story, Reviewer-Agenten (`pugling-reviewer`, `frontend-reviewer`), rote Proben mit
   Zahlen, Fünfer-Zähler, Protokoll `docs/pm-sitzung-<Datum>-<spur>.md` (Retro nur Vorschlag), **früh und oft committen**
   (ein Lauf hatte am Ende 33 uncommittete Dateien), Abschlussbericht: Branch, letzter Commit, abgenommen/angehalten,
   Migrationen (Name), betroffene Bestandstests, Offenes.

Ein Lauf, der „auf das E2E wartet" und sich nicht meldet, hängt: nachfassen (`SendMessage`), nicht abwarten.

## 4. Merge (Koordinator, in eigenem Worktree `merge-<datum>` von main)

1. Reihenfolge: zuerst Branches mit Migrationen/Backend-Kern, Vater-Web und Turm zuletzt; **fertige zuerst, Nachzügler danach**.
2. `git merge --no-edit` je Spur; Konflikte einzeln lesen. Häufigste Familien: gleiche Story doppelt gebaut (eine Fassung
   wählen, die andere samt Test aus dem Code entfernen und in der Story vermerken), Backlog-Dateien (beide Verläufe
   behalten), Zähler wie `FullRunTouchedActions` (Summe nachrechnen, am Lauf bestätigen).
   **Auto-Merge ohne Konflikt ist kein Beweis**: zwei Fassungen derselben Regel können lautlos nebeneinander landen.
3. Nach den Merges: `dotnet build Pugling.sln -c Release`, `dotnet ef migrations has-pending-model-changes`
   (Zeitstempel-Reihenfolge ist unkritisch, EF wendet fehlende Glieder in Id-Reihenfolge an).
4. **Review parallel zur Suite:** `pugling-reviewer` (Schwerpunkt Migrationen, Wallet-Invariante, Rollen/Ownership,
   Nahtstellen) und `frontend-reviewer` (Nahtstellen, Konventionen) auf `git diff main...merge-…`, beide **nur lesend**.
   Funde 🔴/🟡 selbst beheben (Beispiel Runde 2: ein entfernter Hook wurde von einer anderen Spur noch benutzt).
5. Volllauf **allein** (nichts parallel): `dotnet test Pugling.sln -c Release` (~20 min), danach `gen-contract`
   (die Suite schreibt `docs/openapi/v1.json`), `tsc -b`, `vitest run`, E2E-Auswahl auf eigenen Ports
   (`PUGLING_E2E_API_PORT`/`_WEB_PORT`; nie die Standardports, dort lebt das Heimnetz). Rote Tests nach den Familien aus
   Abschnitt 5 behandeln, dann **erneut** vollständig laufen – ein Grün zählt nur am letzten Stand.
6. Migrationen an einer **Kopie** des jüngsten DB-Backups anwenden (API mit `ConnectionStrings__Default=Data Source=<Kopie>`
   starten, danach `integrity_check`, `foreign_key_check`, Zeilenzahl). Die echte `pugling.db` nie anfassen.
7. `bash .claude/scripts/backlog-index.sh`, Merge-Protokoll `docs/pm-sitzung-<Datum>-merge.md` (Nähte, Funde, Offenes,
   Retro), Memory-Notiz, dann `main` per `git merge --ff-only merge-<datum>`. **Kein Push** (bleibt beim Nutzer).

## 5. Rote Tests nach dem Merge – die vier Familien

| Familie | Beispiel | Reparatur |
| --- | --- | --- |
| Gewollte Verhaltensänderung kippt Bestandstest einer anderen Spur | B-1540 vs. `SchulVokabeltestTests` | Test an die Regel anpassen, Regel im Kommentar nennen |
| Mechanisches Tor | `TimeOnly.FromDateTime` im Parser; 409-Code ohne Text; Ratsche | Muster des Tors befolgen, Zähler nachrechnen |
| Nahtbruch zwischen Spuren | entfernter Hook wird noch benutzt | Aufrufer auf das neue Muster umstellen |
| Test falsch aufgesetzt | `goto` ins Üben umgeht den gemerkten Plan | Spec reparieren (Klick), nicht den Code |

## 6. Nach dem Merge

Aufräumen (Worktrees/Branches) und Push **nur auf Wunsch des Nutzers**. Offene Reste (Handy, Echtdaten, nicht
angefasste Stories) im Abschlussbericht nennen und – falls gewünscht – als nächste Runde schneiden (Abschnitt 1).
Retro-Vorschläge der Spuren sammeln, nicht landen.

## Typische Fehler (alle gemessen)

- Doppelt gebaute Story durch unscharfes Eigentum · ein Lauf ohne Commit bis zum Schluss · ein Lauf, der an einem
  hängenden E2E wartet · Volllauf unter Parallellast (nicht belastbar) · Merge als „fertig" gemeldet, ohne den
  Volllauf am letzten Stand · Migration nur durch einen Roh-SQL-Test belegt statt an einer DB-Kopie.
