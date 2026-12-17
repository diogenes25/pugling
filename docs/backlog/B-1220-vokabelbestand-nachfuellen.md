---
tags: [typ/story, status/geschaetzt, bereich/katalog, rolle/creator, lerntechnik/vokabeln]
aliases: [Vokabelbestand nachfüllen, Nachfüll-Lauf]
status: geschaetzt
prio: P2
art: Wunsch
groesse: M
wo: ".claude/skills/lehrwerk-aufbereiten"
migration: nein
vertragsbruch: nein
quelle: B-647 (geteilt im Nachtlauf C, 2026-11-29)
grund: ""
ersetzt_durch: []
wartet_auf: "Stichprobe des Vaters je Buch und seine Freigabe für den Lauf gegen die echte DB"
---

# B-1220 · Vokabelbestand nachfüllen: Wortart und Formen für die echte DB

Teil der [B-647](B-647-vokabeln-vollstaendig-ladeweg-und-bestand.md), abgetrennt im Nachtlauf C vom 2026-11-29. Der
Code-Teil von B-647 (Vertrag, Prüfung, Filter, Tipp, Editor, Ladeweg) ist dort gebaut. Hier bleibt, was nur mit dem
Vater geht: die Datenerhebung für den Bestand, seine Stichprobe und der überwachte Lauf gegen die echte DB.
Entscheidungen, Risiken und Begründungen stehen unverändert in B-647 (Entscheidungen 3 und 7, Risiken 1, 2, 4, 5).

## User Story

Als **Creator** möchte ich, dass auch die rund 1.100 schon geladenen Vokabeln Wortart und Formen tragen, **damit**
`?incomplete=true` für en, fr und la 0 Treffer liefert und Birkenbihl-, Artikel- und Beugungsübungen auf den Bestand
zählen können.

## Akzeptanzkriterien

Aus B-647 übernommen:

- Auf einer Kopie der echten DB: Nach dem Nachfüll-Lauf liefert `?incomplete=true` für en, fr und la **0**
  Treffer. Die 29 Übersetzungssätze tragen `Phrase`. `ItemProgress` und `PositionItemProgress` sind zeilengleich
  vor und nach dem Lauf.
- Auf der Kopie wird gezählt, bei wie vielen Einträgen sich durch die neue Wortart das Weglassen des Artikels
  (B-421, nur `Noun`/`Other`) ändert. Jede solche Änderung ist dem Vater vorgelegt, bevor die echte DB angefasst wird.
- Der Vater hat eine Stichprobe je Buch geprüft. Erst danach läuft der Nachfüll-Lauf gegen die echte DB.

## Angriffsplan

1. Opus füllt die Grammatik-Spalten der TSVs (Format: `.claude/skills/lehrwerk-aufbereiten/FORMAT.md`) für Access 3,
   Access 5, VIVA 1 und Découvertes 2 aus den Seiten-Markdowns; `laden.py --pruefen` meldet jede Lücke.
2. Ein Skript zieht die Werte per `PATCH creator/vocabulary/batch` nach (nie `word`/`translation`). Einträge ohne
   Buchquelle (Seed, KI-Übungen, Handanlagen) als Liste ausgeben und in einem eigenen Durchgang füllen.
3. Probe auf der Kopie (`scripts/heimnetz.ps1 -Database <kopie> -Port <anderer>`), Zählungen wie oben, Stichprobe.
4. Lauf gegen die echte DB mit Freigabe.

## Schätzung

**Größe: M.** Kein Code am Produkt mehr, aber Datenerhebung über vier Bücher und ein überwachter Lauf gegen die echte
DB (Anker: der Datenteil von E6). `migration: nein`, `vertragsbruch: nein`, `wo: .claude/skills/lehrwerk-aufbereiten`.

## Verlauf

- **2026-11-29** — aus B-647 abgetrennt (Nachtlauf C): der Code-Teil ist dort gebaut, dieser Teil braucht die
  Stichprobe des Vaters und läuft nicht unbeaufsichtigt. Stufe `geschaetzt` mit den Entscheidungen von B-647;
  `wartet_auf` die Stichprobe.
- **2026-12-16** — Vater: Nachtlauf füllt die Grammatik-Spalten der TSVs (Angriffsplan 1) und probt an der Kopie (Plan 2–3); die Stichprobe je Buch und der Lauf gegen die echte DB bleiben beim Vater.
- **2026-12-16** — Nachtlauf 2026-12-16b/d (Sonnet), Freigabe des Nutzers (Autonomer Modus) 2026-12-16, Entscheidung nach Empfehlung des Agenten: nur Vorarbeit, keine Echtdaten (die TSVs liegen als `raw/` im Haupt-Checkout, gitignored; die Spalten füllt Opus aus den Seiten-Markdowns, nicht ein Nachtlauf in dieser Spur). Gemessen mit `laden.py --pruefen` an den vier Büchern: **alle** TSVs tragen noch die alten sechs Spalten (Access 3: 1 Datei/124 Wörter, Access 5: 4 Dateien, VIVA 1: 6 Dateien/168 Wörter, Découvertes 2: 9 Dateien) – jede meldet „ohne Grammatik-Spalten“, Prüfung sonst bestanden. Dabei gefunden und behoben: `--pruefen` stürzte an Access 5 ab (`UnicodeEncodeError`, Makron in einem Hinweis, Windows-Konsole cp1252) – `tolerante_ausgabe()` in `laden.py`; rote Probe: Test `Konsole` ohne den Aufruf 1 rot von 27, mit ihm 27 grün. Offen für den Vater/Opus: Spalten füllen (Angriffsplan 1), dann Nachzieh-Skript (Plan 2) – das ist Daten- und Freigabearbeit, hier nicht begonnen.
