---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit, bereich/medien, rolle/supervisor, rolle/creator]
aliases: [Klausur-Scan, Klausur einscannen]
status: abgenommen
prio: P3
art: Wunsch
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: docs/leitbild-privatlehrer.md
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-684 · Die korrigierte Klausur einscannen: Note und Fehler erfassen

Damit die echte Klausur die Notenstufe verifizieren kann (B-683), wird die korrigierte Arbeit fotografiert und
ausgewertet: die Note und – wertvoller – die Fehler. Sie zeigen dem Lehrer-Agenten, was die Schule tatsächlich abfragt
und wo das Kind trotz guter Übungswerte scheitert (vgl. Friedrichs und Theodors Testformate). Das Lesen von Fotos gibt
es schon für Buchseiten (`fill --images`, Skill `lehrwerk-aufbereiten`).

Zu klären beim Ausformulieren: wer scannt (Vater nach B-681, nicht das Kind), wo das Foto liegt (Datenschutz,
`raw/` ist heute gitignored), ob die Fehler als eigene Daten an der `Klassenarbeit` hängen oder nur in den nächsten
Plan einfließen.

## Verlauf

- **2026-11-19** — angelegt aus dem Leitbild-Gespräch mit dem Vater ([Leitbild](../leitbild-privatlehrer.md)).
- **2026-12-01** — Ablageweg entschieden in [B-761](B-761-hausaufgaben-foto-ablage-mit-anmeldung-und-loeschfrist.md) (Entscheidung 6): Klausur-Scans liegen im selben Ordner neben der DB und werden wie dort als Blob ausgeliefert.
- **2026-12-14** — Nachtlauf C: nicht angefasst. Die offenen Fragen (wer scannt, wo liegt das Foto, Fehler als Daten an der `Klassenarbeit`) sind Produkt- und Datenschutzentscheidungen und hängen an B-681/B-683 sowie dem Foto-Ablageweg von B-761; ohne das Ausformulieren dieser Nachbarn wäre jede Antwort geraten. Bleibt `idee`.

## Entscheidungen (Nachtlauf 2/C, nach Empfehlung des Agenten)

1. **Der Vater scannt, nicht das Kind** (B-681: er nimmt ab). Das Kind sieht das Foto der Klausur nicht. Kosten: der Vater muss fotografieren und hochladen.
2. **Ablage wie B-761:** derselbe Ordner-Gedanke (neben der DB, nie öffentlich, Unterordner je Kind, Blob-Auslieferung mit `no-store`), ein eigenes Zeilenmodell `KlassenarbeitScan` (`KlassenarbeitId`, `FileName` als GUID, Maße, `Bytes`, `UploadedAt`, `DeletedAt`), höchstens 10 Seiten je Arbeit. Wiederverwendet wird `HomeworkPhotoStore` (Ordnername bleibt, das Kind ist der Schlüssel) und die Bildprüfung aus `HomeworkService`. Kosten: der Store trägt dann zwei Fachwörter; umbenennen wäre ein eigener Umbau.
3. **Löschfrist: 90 Tage nach dem Hochladen**, lazy wie bei B-761 (Hausaufgaben 30 Tage nach Annahme). Begründung: eine Klausur wird beim Wiederholen und beim Elterngespräch länger gebraucht; die Fehler bleiben ohnehin als Daten.
4. **Die Fehler sind Daten an der `Klassenarbeit`, nicht nur ein Foto:** `KlassenarbeitFehler` (Freitext je Zeile, optional `exerciseId`/`itemIndex`-Verweis, `Kind`: Rechtschreibung/Inhalt/Sonstiges). Der Vater trägt sie nach Durchsicht des Fotos ein (Version 1; das automatische Lesen per Modell, `fill --images`, ist ein späterer Schritt – ein Modell liest Handschrift unzuverlässig). Sie fließen als Liste in das Briefing des Lehrer-Agenten (B-680).
5. **Die Note bleibt beim Vater** (B-683 Entscheidung 6): das Foto trägt sie nicht ein.
6. **Geteilt:** [B-3202](B-3202-klausur-scan-ablage-server.md) Server (Entität, Migration, Upload/Blob/Löschen, Frist, Tests), [B-3203](B-3203-klausur-fehler-erfassen-und-anzeigen.md) Fehler-Daten und Web-Oberfläche.

## Verlauf (Nachtlauf 2/C)

- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Gegen den Code geprüft: `HomeworkPhotoStore`/`HomeworkPhoto`/`HomeworkPhotoResult` tragen den Ablageweg; `Klassenarbeit` hat nur `Grade`/`GradeComment`. Entscheidungen 1–6, `idee → gegrillt`; nicht gebaut (zwei Stories, eine Migration, Review-Aufwand über diesen Lauf hinaus).
- **2026-12-14** — Nachtlauf 3/d: Teile B-3202 und B-3203 gebaut (Server + Web); Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Bleibt `gegrillt`, bis beide abgenommen sind (Rollengang fehlt).

## Verlauf (Spur g, 2026-12-15)

- Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten. Nachgeschaut: B-3202 (Scan-Ablage) und B-3203 (Fehler erfassen/anzeigen) sind abgenommen (Rollengang 2026-12-15); der Rest der Entscheidung 4, „Fehler fließen ins Briefing des Lehrer-Agenten“, ist mit B-4000 gebaut. Damit sind Entscheidungen 1–6 erfüllt. **Abgenommen.**
