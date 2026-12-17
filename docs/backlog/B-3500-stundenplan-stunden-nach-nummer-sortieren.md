---
tags: [typ/story, status/abgenommen, bereich/lehrplan, rolle/supervisor]
aliases: [Stundenplan nach Stundennummer sortieren]
status: abgenommen
prio: P3
art: Defekt
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: "Review B-1447 (2026-12-03), offen gelassen; Nachtlauf 2026-12-16 Spur c"
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-3500 · „Morgen in der Schule" und der Stundenplan sortieren „10. Stunde" vor „3. Stunde"

`TimeOfDay` ist freier Text; die Tagesvorschau (`DayPreviewService`) und die Vater-Liste ordnen nach dem Text, nicht nach
der Stundennummer. Ab der 10. Stunde steht sie vor der 3. – ein Kind mit Nachmittagsunterricht sieht die Reihenfolge verkehrt.
Zu klären beim Ausformulieren: die führende Zahl aus dem Text lesen (auch „1./2. Stunde", „08:00") statt eines neuen Felds.

## Entscheidungen (Spur d, 2026-12-17)

1. **Führende Zahl lesen, kein neues Feld** (wie in der Story empfohlen): „3. Stunde“, „1./2. Stunde“ → Stundennummer; „08:00“/„9.30“ → Uhrzeit. Reihenfolge: nummerierte Stunden, dann Uhrzeiten (nach Minute), dann Text ohne Zahl, zuletzt Einträge ohne Zeit (bisher standen sie zuerst). Begründung: ein Wochentag mischt fast nie beides (Datei-Import liefert nur HH:mm, Handeintrag Stunden); Nullwerte ans Ende, weil „unbekannt“ nicht die erste Stunde ist. Kosten: kein Mischen von Stunde und Uhrzeit über eine Stundentafel.
2. **Auch die Vater-Liste** (`GET …/timetable`, Import-Antwort) ordnet je Wochentag nach demselben Schlüssel; vorher Fachname. Kosten: keine.

## Verlauf

- **2026-12-17** (Nachtlauf d) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Am Code nachgeprüft: Vorschau ordnete `OrderBy(TimeOfDay ?? "")` (Text), Vater-Liste nach Fachname. Gebaut: `LessonOrder.Key`, Vorschau + zwei Listen. Rote Probe: Vorschau mit Text-Sortierung → erwartet „Aaa“ (3. Stunde) zuerst, gemessen „Ccc“ (08:00); mit Schlüssel 33/33 grün (DayPreview/TagsRatingsTimetable/StundenplanDateiImport). Abnahme nach Review am Lauf-Ende.

- **2026-12-17** (Nachtlauf d, Abnahme) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Review: pugling-reviewer ohne Fund (Randfälle „1./2. Stunde“, „10“, leer gelesen). Rollengang: kein Browser im Lauf, Ersatz sind die Integrationstests bzw. Komponententests dieser Story (benannt oben); Nachprüfung am echten Kind-/Vater-Web bleibt dem Morgen.
