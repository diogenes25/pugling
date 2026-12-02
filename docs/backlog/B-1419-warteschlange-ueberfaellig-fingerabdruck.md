---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/student]
aliases: [Überfällig-Fingerabdruck, Überfällig bleibt zu]
status: abgenommen
prio: P2
art: Defekt
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-b.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1419 · Ein zugeklapptes „Überfällig“ bleibt zu, wenn dieselbe Position mehr überfällige Karten bekommt

Gefunden vom `frontend-reviewer` im Re-Review zu B-1418 (Nachtlauf Spur b, Sprint 3, 🟡); wegen des Fünfer-Zählers nicht mehr
behoben.

## Ist-Stand am Code

`frontend/src/sohn/Warteschlange.tsx`, `ueberfaelligStand`: der Fingerabdruck, für den ein „zu“ der Gruppe „Überfällig“ gilt,
besteht je Eintrag nur aus `kind:positionId` (bzw. Mission/Ziel/Titel).

- Heute hat Position 4 zwei überfällige Karten, das Kind klappt „Überfällig“ zu. Morgen sind es neun – der Fingerabdruck ist
  weiter `cards:4`, die Gruppe bleibt zu.
- Sind die Karten gelernt, ist der Stand leer und die Gruppe verschwindet; das gemerkte `ueberfaelligStand` bleibt im Speicher.
  Wird dieselbe Position eine Woche später wieder überfällig, passt der alte Fingerabdruck, und die Gruppe startet zu.

Gerade die häufigste überfällige Zeile – Leitner-Karten einer Position – kommt also immer wieder unter demselben Schlüssel.

## Was zu tun ist

Den Tag (`queue.day`) und die Menge (`e.count`) in den Fingerabdruck nehmen: ein „zu“ gilt dann für diesen Tag und diese
Menge. Rot-Probe: dieselbe Position mit anderem `count` bzw. an einem anderen `day` → `aria-expanded="true"`.
Dazu der 🟢 aus demselben Review: der Kommentar „nur wenn etwas Neues überfällig ist“ stimmt nicht ganz – auch ein kleinerer
Stand öffnet die Gruppe wieder (die sichere Richtung); Kommentar und Testname angleichen.

## Verlauf

- **2026-12-02** — angelegt (Review-Fund zu B-1418, Nachtlauf Spur b; Lauf am Fünfer-Zähler beendet (Sprint 3, Zähler 6 > 5)).
- **2026-12-02** — behoben auf Branch `fix-1203-frontend` (Merge-Review, Entscheidung der Orchestrierung: Tag und Menge in
  den Fingerabdruck). `ueberfaelligStand(day, eintraege)` nimmt `queue.day` und je Eintrag `count` auf; ein „zu“ gilt nur
  für genau diesen Stand, jeder andere (neuer Tag, mehr **oder weniger** Karten) öffnet die Gruppe wieder – Doku-Kommentar am
  Hook und Testname („…sobald sich der überfällige Stand ändert“) angeglichen. Test `Warteschlange.test.tsx` „öffnet
  ‚Überfällig‘ wieder bei anderer Menge oder an einem anderen Tag (B-1419)“ (Menge 9, Menge 1, anderer Tag → offen; derselbe
  Stand → zu). **Rote Proben:** `count` aus dem Fingerabdruck genommen → erwartet rot, gemessen rot (1 failed, `Expected
  "true"`, Fall Menge 9); `day` herausgenommen → erwartet rot, gemessen rot (1 failed, Fall anderer Tag); zurückgespielt grün
  (22/22). Abnahme durch die Orchestrierung nach dem Re-Review.
- **2026-12-02** — Mutantenprobe (Merge-Review, mit B-1418 gemessen an `99c0ba7d`): M14 `count` aus dem Fingerabdruck
  (`sohn/Warteschlange.tsx:78`) erwartet rot, gemessen rot; M15 `day` heraus (`:79`) erwartet rot, gemessen rot – beide am Fall
  „…bei anderer Menge oder an einem anderen Tag (B-1419)“. **Nicht** selbst abgenommen.
- **2026-12-02** — abgenommen (Orchestrierung, Merge der Nachtläufe 2026-12-03). Gebaut in a2bf0bad, M14/M15 rot. Belege auf `merge-1203` (92eedda0): .NET-Suite 3164/3164 grün (Release, Exit 0), Vitest 1676/1676, `tsc -b` sauber, `dotnet format --verify-no-changes` sauber; `frontend-reviewer`/`pugling-reviewer` im Merge-Review und Re-Review. Rollengang: E2E `warteschlange` grün (Teil von 10/10).
