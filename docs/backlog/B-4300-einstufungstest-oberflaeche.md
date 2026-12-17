---
tags: [typ/story, status/abgenommen, bereich/training, rolle/student]
aliases: [Einstufungstest Oberfläche]
status: abgenommen
prio: P3
art: Wunsch
groesse: M
wo: frontend
migration: nein
vertragsbruch: nein
nachgeschaut: ""
quelle: docs/backlog/B-587-einstufungstest-vor-der-vokabel-position.md (Teilung Spur B 2026-12-15)
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-4300 · Oberfläche für den Einstufungstest einer Vokabel-Position

Der Server steht ([B-587](B-587-einstufungstest-vor-der-vokabel-position.md)): `POST student/study-plans/{planId}/positions/{positionId}/placement/start` liefert die Karten, `…/check` wertet und bucht keine Münzen.
Es fehlt der Einstieg für das Kind: ein Angebot „Schon gekonnt? Teste dich“ an einer Vokabel-Position, bevor ein Wort eingeführt ist (der Server sagt sonst `409 placement_unavailable`), und der Lauf – derselbe wie der Aufwärmlauf (`SohnBonusRun`, Muster B-3200) mit eigenen Routen und einem Ergebnistext „N Wörter kannst du schon“.

## Verlauf

- **2026-12-15** — angelegt (Spur B, Teilung von B-587).

## Entscheidungen

*Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten.*

1. **Das Angebot kommt vom Server:** `PositionStatus.PlacementOffered` (Tagesansicht des Kindes), berechnet mit denselben Bedingungen wie `placement/start` – das Kind sieht den Link nie, um dann ein `409 placement_unavailable` zu bekommen. *Kosten:* ein Feld mehr in jeder Tagesansicht (eine zusätzliche Abfrage nur für die wenigen Positionen, die die billigen Bedingungen bestehen).
2. **Der Link steht unter dem Pfad-Knoten** („Schon gekonnt? Teste dich“), nicht auf dem Knoten: der Knoten startet Üben (B-686). *Kosten:* eine zweite Tipp-Fläche je betroffene Position.
3. **Der Lauf ist `SohnBonusRun` im Modus `einstufung`** (wie das Aufwärmen, B-3200): Route `/sohn/einstufung/:planId/:positionId`, ohne Münzen, Rückweg zur Startseite, Ergebnis „N Wörter kannst du schon“ (bei 0: aufmunternder Satz ohne Zahl). *Kosten:* `SohnBonusRun` trägt jetzt zwei Sondermodi; ein Umbau in eigene Komponenten lohnt, sobald ein dritter kommt.

- **2026-12-17** — Nachtlauf Spur c (Sonnet), Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. **Am Code nachgeprüft:** Server wie in B-587 beschrieben, Route und Fehlercode stimmen; das Angebot musste neu aus dem Server kommen (kein Feld in der Tagesansicht). Gebaut: Vertrag `PlacementOffered`, `api.startPlacement/checkPlacement`, Route, Link, i18n de/en, CSS. Betroffene Bestandstests (vorhergesagt): keine – `PositionStatus` bekam ein Feld mit Vorgabe am Ende. Tests: `PlacementTests` (Angebot vor und nach dem Test; anderer Übungs-Fortschritt schließt es und `start` antwortet 409), `SohnBonus.test.tsx` (zwei Fälle), `SohnHome.test.tsx` (ein Fall). Rote Proben: `PlacementOffered` auf `true` fest → erwartet 1 rot, gemessen 1; Link ohne `placementOffered` und `startPlacement` ausgehebelt → erwartet 3 rot, gemessen 3 (`SohnBonus` ×2, `SohnHome` ×1). Reviewer `pugling-reviewer`: 🟡 Angebot und Start nicht deckungsgleich bei Fortschritt auf einer anderen Übung der Position → behoben (eigene Abfrage ohne Übungsfilter, Test mit Mutante: gemessen rot), 🟢 Tageswert auf Vergangenheitstagen → im Vertragstext vermerkt. `frontend-reviewer`: 🟡 Label-in-Name (sichtbarer Text fehlte im `aria-label`) → behoben, 🟡 „1 Wörter“ → `_one/_other`, 🟢 Münzen-Guard im Ergebnis → `!ohneMuenzen`; 🟢 Zurück-Text mit Aufwärm-Schlüssel und 🟢 fehlendes E2E bewusst offen. **Rollengang-Ersatz (benannt):** Integrations- und Komponententests, **keine** E2E-Spec (Zeit; der Knoten-Link und die Route sind nur auf Komponentenebene belegt) – eine E2E über `.pfad-knoten` → Einstufung bleibt als Rest in der Retro. Commit 6ccad256 und Nachfolger.
