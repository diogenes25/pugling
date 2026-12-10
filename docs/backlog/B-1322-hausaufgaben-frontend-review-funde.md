---
tags: [typ/story, status/abgenommen, bereich/training, bereich/frontend, rolle/student, rolle/supervisor]
aliases: [Hausaufgaben-Frontend Review-Funde]
status: abgenommen
prio: P2
art: Defekt
groesse: M
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-02-nachtlauf.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: 2026-12-10
wartet_auf: ""
---

# B-1322 · Hausaufgaben-Frontend: die Review-Funde zu B-762/B-763 beheben

Der `frontend-reviewer` hat den Stand `c462f9fb` (plus AddPanel-Fix) am 2026-12-02 geprüft: 8 🟡, 5 🟢. Der Zähler von
Sprint A stand da schon bei 5, also hätte der erste Fix den Lauf beendet (Freigabe 3/10). Darum ist nichts davon gebaut.
Diese Story sammelt die Funde, damit [B-762](B-762-hausaufgaben-vater-web-anlegen-und-abnehmen.md) und [B-763](B-763-hausaufgaben-sohn-app-karte-und-foto-abgabe.md)
abgenommen werden können. Für den Bau sollte sie geteilt werden, weil 3 und 4 Produktfragen streifen.

## Ist-Stand am Code (🟡)

Pfade relativ zu `frontend/src/`.

1. `vater/VaterKind.tsx:112` mit `vater/HausaufgabenKontrolle.tsx:24-27`: Die Reiter sind nur `hidden`. Nach „Jetzt übernehmen“
   im Reiter „Schule“ zeigt „Hausaufgaben“ die alte Liste, bis die Seite neu geladen wird.
2. `vater/VaterHausaufgaben.tsx:138-150`: Beim Öffnen des Kind-Hubs werden alle Abgabe-Fotos geholt, auch wenn ein anderer
   Reiter offen ist. Das sind bis zu 40 × Abgaben × 5, unter StrictMode doppelt.
3. `sohn/HausaufgabenKarte.tsx:104`: Mit `capture` liefert Android nur ein Bild, und jede neue Auswahl ersetzt die vorige.
   Auf dem Kamera-Weg kommt darum nur ein Foto zustande (AK 2 „ein oder mehrere“). Vorschlag: Auswahl anhängen und
   `value = ""` zurücksetzen, plus ✕ je Foto.
4. `sohn/HausaufgabenKarte.tsx:54-58`: Die Karte zeigt keine Frist (`dueOn`) und erfüllt damit AK 1 von B-763 nicht. Bei
   Aufgaben, die von Hand angelegt wurden, fehlt sie ganz.
5. `sohn/HausaufgabenKarte.tsx:99-104`: Der Foto-Knopf hat keinen sichtbaren Tastaturfokus, denn den Fokus trägt das
   `sr-only`-Input, nicht das Label.
6. `sohn/HausaufgabenKarte.tsx:86-92`: Der Client prüft die Größe nicht. Mehr als 10 MB je Bild fällt erst nach dem Upload
   auf, und mehr als etwa 51 MB in Summe ergibt einen rohen 413 ohne `code`.
7. `vater/VaterHausaufgaben.test.tsx:31-32, 70-71`: Das `revokeObjectURL` beim Aushängen ist ungetestet (Mutante V14), und
   der AK-2-Kommentar verspricht eine Token-Prüfung, die nur die E2E leistet.
8. `vater/VaterHausaufgaben.tsx`: Es gibt kein „Löschen“, obwohl das Backend `DELETE …/homework/{id}` hat. Eine vertippte
   Aufgabe kostet das Kind sonst Malus. Das verlangt die Frontend-Norm „jeder Endpunkt braucht ein UI“.

## 🟢 ohne Zählung

`AbgabeFoto` setzt beim Wechsel der Deps nicht zurück. Die englischen Fehlertexte nennen Auswege. „10 MB“ ist hart
kodiert. Die Payloads sind untypisiert (B-24). Ein Ladefehler bietet keinen Retry.

## Akzeptanzkriterien

1. Je 🟡 ein Fix mit einem Test, der ohne den Fix rot ist. *Rot, wenn* der jeweilige Szenario-Satz oben weiter zutrifft.

## Verlauf

- **2026-12-02** — angelegt aus dem `frontend-reviewer`-Lauf über Sprint A (Nachtlauf, Halt bei Zähler 5).
- **2026-12-02** — Freigabe des Nutzers (Klick „Ja, eigener Sprint“ in der Sitzung des Nachtlaufs): B-1322 läuft als eigener Sprint mit
  neuem Fünfer-Zähler. Gebaut, je 🟡 ein Test mit roter Probe:
  1. `VaterHausaufgaben` bekommt `aktiv` (`VaterKind`: `tab === "hausaufgaben"`) und lädt beim Öffnen des Reiters neu.
  2. Abgabe-Fotos rendern nur bei offenem Reiter, also auch erst dann der Abruf.
  3. Die Foto-Auswahl hängt an, das Feld setzt `value = ""` zurück; je Foto ein Knopf „Foto n ✕“.
  4. Die Karte zeigt „fällig TT.MM.JJJJ“.
  5. Das Feld steht vor seinem Label, `.foto-feld:focus-visible + label` zeichnet den Fokusrahmen (`index.css`).
  6. Ein Foto über 10 MB sperrt „Abgeben“ mit Hinweis (`MAX_FOTO_MB`); fünf Fotos zu je 10 MB liegen unter der Grenze des Servers.
  7. Test für `revokeObjectURL` beim Aushängen; der AK-2-Kommentar sagt, dass der Token erst in der E2E geprüft wird.
  8. Knopf „Löschen“ je Zeile mit Rückfrage vor `run` (`api.deleteChildHomework`).
- **2026-12-02** — **abgenommen** (eigener Sprint, Zähler neu: 3 Funde). Die Stufen dazwischen fielen weg, weil die Story aus acht
  festgestellten Funden mit je einem Szenario-Satz besteht und der Nutzer den Sprint freigegeben hat. Nachweise:
  - Je Fix eine rote Probe in seinem Test, 11 Proben, alle rot an der richtigen Stelle.
  - Vitest **1646/1646**, `tsc -b` Exit 0.
  - E2E `hausaufgabe.spec.ts` **1 passed**, an der Ausgabe gelesen (Rollengang Vater/Sohn).
  - Re-Review des `frontend-reviewer`: alle acht behoben, ein neues 🟡 (welches Foto zu groß ist) behoben.
  - Zählende Funde des Sprints: `tsc` TS6133 beim Bauen, Wächter B-447 (`formatDate` statt `arcadeDatum` in der Arcade), das 🟡 aus dem Re-Review.
  - Die übrigen 🟢 sind zurückgestellt als [B-1323](B-1323-hausaufgaben-frontend-feinschliff.md).
- **2026-12-10** — nachgeschaut im Nachtlauf c (Retro): die Dateien liefen erneut durch `frontend-reviewer`; kein neuer Fehler aus
  dieser Abnahme – die gleichnamigen Knöpfe waren bei B-761 offen benannt, die 🟢 standen in B-1323 (jetzt gebaut).
