---
tags: [typ/story, status/abgenommen, bereich/training, bereich/frontend, rolle/student, rolle/supervisor]
aliases: [Hausaufgaben-Frontend Feinschliff]
status: abgenommen
prio: P3
art: Aufräumen
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-02-nachtlauf.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: "2026-12-11"
wartet_auf: ""
---

# B-1323 · Hausaufgaben-Frontend: die 🟢 aus den beiden Reviews

Die 🟢-Hinweise des `frontend-reviewer` zu [B-1322](B-1322-hausaufgaben-frontend-review-funde.md), ohne Zählung zurückgestellt
(Freigabe 10). Pfade relativ zu `frontend/src/`.

## Ist-Stand am Code

1. `sohn/HausaufgabenKarte.tsx`: Wer das letzte Foto mit ✕ entfernt, verliert den Tastaturfokus an `<body>`.
2. `vater/VaterHausaufgaben.tsx`: Nach „Löschen“ verschwindet die Zeile samt ihrer Meldung, und es gibt keine Meldung auf
   Listenebene.
3. `vater/VaterHausaufgaben.tsx`: Jeder Wechsel weg vom Reiter und zurück holt alle Fotos neu (der Preis von B-1322 Fund 2).
4. Aus dem ersten Review: `AbgabeFoto` setzt beim Wechsel der Deps nicht zurück. „10 MB“ ist hart kodiert und nicht aus dem
   Vertrag. Die Payloads sind untypisiert (B-24). Ein Ladefehler eines Fotos bietet keinen Retry.

## Entscheidungen

Gegrillt im Nachtlauf c am 2026-12-09 (art `Aufräumen`, autonom).

1. **Punkt 1 bauen:** nach dem letzten ✕ geht der Fokus an das Foto-Feld (sein Label ist der sichtbare Knopf).
2. **Punkt 2 bauen:** „Löschen“ meldet sich auf Listenebene („… gelöscht.“), die Zeile darf verschwinden.
3. **Punkt 3 gestrichen:** die Fotos kommen mit `no-store` (B-761, Kinderfoto); ein Speicher im Browser hielte sie über die
   Ansicht hinaus. Der Preis ist ein Neuladen weniger Bilder im Heimnetz beim Öffnen des Reiters.
4. **Punkt 4a und 4d bauen:** `AbgabeFoto` setzt Bild und Fehler beim Wechsel der Abhängigkeiten zurück; ein Ladefehler bietet
   „Nochmal laden“. **4b gestrichen:** der Vertrag nennt die Grenze nicht; die Oberfläche spiegelt den Standard und sperrt
   höchstens früher als der Server – die sichere Richtung. **4c gehört zu B-24.**

## Akzeptanzkriterien

1. Nach dem ✕ am letzten Foto steht der Fokus am Foto-Feld. *Rot, wenn er an `<body>` fällt.*
2. Nach „Löschen“ steht eine Meldung über der Liste, die das Verschwinden der Zeile überlebt. *Rot, wenn sie mit der Zeile geht.*
3. Ein gescheitertes Foto lädt über „Nochmal laden“ erneut; ein Wechsel des Fotos zeigt nicht das alte Bild oder den alten Fehler.
   *Rot ohne Retry bzw. ohne Rücksetzen.*

## Schätzung

**Größe: S**, `wo: frontend`, keine Migration, kein Vertragsbruch.

## Verlauf

- **2026-12-02** — angelegt aus dem Re-Review von B-1322 (Nachtlauf, eigener Sprint).
- **2026-12-09** — gegrillt und geschätzt im Nachtlauf c (Protokoll `pm-sitzung-2026-12-09-c.md`); Punkte 3, 4b, 4c gestrichen bzw. verwiesen.
- **2026-12-10** — gebaut und **abgenommen** im Nachtlauf c, Commit `8ee9d15a`:
  - AK 1: Fokus an den Nachbarn bzw. ans Foto-Feld.
  - AK 2: „… gelöscht.“ über der Liste, die Meldung verschwindet bei der nächsten Änderung.
  - AK 3: `AbgabeFoto` mit Schlüssel je Foto und Versuch, dazu „Nochmal laden“.

  Vitest-Fälle sind in `HausaufgabenKarte.test.tsx` und `VaterHausaufgaben.test.tsx`, Mutanten K5, K6, V1–V4 rot.
  Rollengang: `hausaufgabe.spec.ts` fährt die Vater-Liste und das Abnehmen (passed). Der Fokus ist im Komponententest geprüft.
