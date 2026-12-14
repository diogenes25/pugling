---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit, bereich/frontend, rolle/vater]
aliases: [Zwei Speichern auf der Klassenarbeits-Karte]
status: abgenommen
prio: P3
art: Frage
groesse: ""
wo: frontend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-13-b.md
unverifiziert: false
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1793 · Die Detailkarte einer geplanten Klassenarbeit trägt zwei Speichern

Seit B-1753 (Sprint 222) steht auf der Detailkarte einer **geplanten** Arbeit (`ClassTestDetail`,
`frontend/src/vater/VaterClassTests.tsx`) unter dem Vorbereitungs-Fenster („Fenster speichern“) der zugeklappte
Notenschlüssel mit eigenem „Notenschlüssel speichern“ und „Standard wiederherstellen“. Die Regel „je sichtbarer Fläche
höchstens ein Speichern“ (B-534, `frontend/CLAUDE.md`) kennt als Trennung nur Reiter (`SectionTabs`) und `AddPanel` –
ein `<details>` ist keins von beiden. Gefunden vom `frontend-reviewer` in Sprint 222; bewusst nicht im Sprint geändert,
weil es eine sichtbare Formfrage für den Vater ist (pm-loop Step 5).

**Gebrauchte Entscheidung (Vater):** Fenster und Schlüssel in **ein** Formular mit einem Speichern legen (der Schlüssel
bleibt nach dem Termin allein stehen), die Detailkarte in Reiter teilen („Übungen“ / „Einstellungen“), oder das
zugeklappte `<details>` als dritte erlaubte Trennung in `frontend/CLAUDE.md` aufnehmen?

## Entscheidungen

1. **Das zugeklappte `<details>` wird als dritte erlaubte Trennung der Regel „je sichtbarer Fläche höchstens ein Speichern“ geführt**
   (neben Reitern und `AddPanel`). Begründung: ein zugeklapptes Feld ist für den Vater eine eigene Fläche; ein Formular mit einem
   Speichern zwänge den Schlüssel in den Fenster-Zustand (der Schlüssel steht nach dem Termin allein), Reiter für zwei Felder sind
   zu schwer. Kosten: die Regel in `frontend/CLAUDE.md` bekommt eine Ausnahme mehr; der Docblock von `SchluesselEditor` nennt sie schon.

## Akzeptanzkriterien

1. `frontend/CLAUDE.md` nennt `<details>` als dritte Trennung für „höchstens ein Speichern“; der Frontend-Wächter (falls vorhanden) kennt sie.
2. Die Detailkarte bleibt unverändert.

## Verlauf

- **2026-12-13** — angelegt in Sprint 222 (Review-Fund 🟡 1); der Docblock von `SchluesselEditor` nennt die Ausnahme.
- **2026-12-14** — Frage entschieden und gegrillt; Bau ist eine Zeile in `frontend/CLAUDE.md` (Frontend-Revier). Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Nachtlauf b, [Protokoll](../pm-sitzung-2026-12-14-b.md)).
- **2026-12-14** — Nachtlauf 2/B ([Protokoll](../pm-sitzung-2026-12-14-b2.md)), Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten: gebaut, eine Absatz-Regel in `frontend/CLAUDE.md` („Als dritte Trennung gilt ein zugeklapptes `<details>`“). AK 2 stimmt (Detailkarte unverändert). Es gibt keinen Frontend-Wächter für die Regel; nichts nachzuziehen. Reiner Doku-Bau, kein Rollengang.
