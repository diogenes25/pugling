---
tags: [typ/story, status/abgenommen, bereich/student, rolle/student]
aliases: [Abbuchung beim Öffnen unsichtbar]
status: abgenommen
prio: P2
art: Wunsch
groesse: M
wo: beides
migration: ja
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-11.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1692 · Der Sohn sieht nicht, was beim Öffnen nach verpassten Tagen abgebucht wurde

**Beobachtet** an der DB-Kopie vom 2026-12-11: Friedrich war seit dem 7.12. nicht in der App. Die Malusse der
verpassten Tage bucht der Server erst beim nächsten Zugriff (Tagesstand wird beim ersten Abruf des Tages gebildet).
Ein `GET student/children/3/today` an der Kopie hat sein Konto von 1258 auf **1092 Münzen** gesetzt: elf Einträge,
8 × −20 (Tagesziele Englisch und Französisch, 7.–10.12.) und 3 × −2 (WebUntis-Hausaufgaben ohne „Ja“).

Die Sohn-Startseite zeigt diese Buchungen nicht. Sie nennt am offenen Ziel Frist und Malus für **heute**
(`SohnHome.tsx`, Zeile zum offenen Pflichtziel), aber nicht, was beim Öffnen schon weg ist. Der Sohn merkt es
erst am Kontostand oder im Verlauf.

Das ist eine Frage an den Vater, keine Reparatur: Der „Stick" wirkt nur, wenn das Kind ihn spürt – aber eine
Meldung „−166 Münzen“ beim Öffnen kann auch das Gegenteil bewirken (App gleich wieder zu). Hängt an
[B-1638](B-1638-tageslast-waechst-waehrend-die-kinder-aussteigen.md): Solange die Tageslast so groß ist, wächst die
Summe mit jedem Tag Abwesenheit um rund 40–80 Münzen.

## Entscheidungen

1. **Der Sohn sieht es** (Vater, 2026-12-11). Kosten: eine Karte mehr auf der Startseite.
2. **Summe oben, Gründe aufklappbar, weg nach „Verstanden“** (Vater, 2026-12-11, Empfehlung). Kosten: wer nicht
   aufklappt, sieht die Gründe nicht.
3. *Stellvertretend:* Gezeigt wird nur `PointKind.GoalPenalty` (Tagesziel- und Hausaufgaben-Malus). Das Einziehen durch
   den Vater (`Manual`, negativ) bleibt draußen: Das bespricht der Vater selbst, und es hat seinen eigenen Grund.
4. *Stellvertretend:* Malusse, die vor der Einführung gebucht wurden, gelten als gesehen (Rückfüllung in der Migration).
   Sonst zeigte die erste Karte jeden Malus seit November.
5. *Stellvertretend:* Bestätigt wird bis zur neuesten **gezeigten** Id. Ein Malus, der dazukam, während die Seite offen
   war, bleibt stehen. Nur das Kind bestätigt; die Ansicht als Kind blendet die Karte nur aus (Muster B-1442).

## Akzeptanzkriterien

1. `GET student/me/penalty-notice` liefert die eigenen `GoalPenalty`-Buchungen nach der Marke, älteste zuerst, mit Summe
   und neuester Id. Andere Arten und fremde Kinder bleiben draußen.
2. `POST …/seen` mit der gezeigten Id leert die Karte; ein später gebuchter Malus bleibt stehen, auch wenn eine größere Id
   kommt.
3. Die Marke geht nie zurück.
4. Das Bestätigen berührt den `ConcurrencyStamp` nicht; ein Vater-Token bekommt 403.
5. Die Startseite zeigt Summe und Anzahl, die Gründe hinter „Wofür?“, „Verstanden“ bestätigt bis zur neuesten gezeigten
   Id und blendet aus; ohne Malus steht nichts da; scheitert die Bestätigung, bleibt die Karte.

## Angriffsplan

Backend zuerst: Spalte `Child.PenaltyNoticeSeenUpTo` + Migration mit Rückfüllung, `PenaltyNoticeService`, zwei Routen im
`MeController` (nur Student), Client-Methode. Danach `AbbuchungsHinweis` neben `MeldungsHinweis` auf der Sohn-Startseite.
Testweg: `PenaltyNoticeTests` (Integration), `AbbuchungsHinweis.test.tsx`, Mutanten-Probe, Rollengang an der DB-Kopie.
Risiko: Die Malusse bucht erst der Login; die Karte zeigt nur Gebuchtes, nie eine Vorschau.

## Verlauf

- **2026-12-11** — angelegt (PM-Sitzung 2026-12-11), gemessen an der Kopie.
- **2026-12-11** — Vater-Entscheidung (Summe, aufklappbar); gebaut. Integration `PenaltyNoticeTests` 4/4, Vitest
  `AbbuchungsHinweis.test.tsx` 3/3, Wächter 100/100 + Vertrag 23/23. Mutanten-Probe (Stand `869ff4de` + Arbeitsbaum):

  | Mutante | Stelle | erwartet | gemessen |
  |---|---|---|---|
  | B1 ohne Kind-Filter (Lesen) | `PenaltyNoticeService.cs:23` | rot | rot |
  | B2 ohne Art-Filter | `PenaltyNoticeService.cs:23` | rot | rot |
  | B3 Summe 0 | `PenaltyNoticeService.cs:27` | rot | rot |
  | B4 ohne Deckel auf die gesendete Id | `PenaltyNoticeService.cs:38` | rot | rot |
  | B5 ohne Kind-Filter (Bestätigen) | `PenaltyNoticeService.cs:38` | rot | grün – **äquivalent**: Ids sind global aufsteigend, eine fremde Id bestätigt dieselben eigenen Einträge wie die nächstkleinere eigene |
  | B6 Marke darf zurück | `PenaltyNoticeService.cs:44` | rot | rot |
  | F1 bestätigt die älteste statt der neuesten Id | `AbbuchungsHinweis.tsx:32` | rot | rot |
  | F2 Karte bleibt nach „Verstanden“ | `AbbuchungsHinweis.tsx:32` | rot | rot |
  | F3 Karte verschwindet trotz gescheiterter Bestätigung | `AbbuchungsHinweis.tsx:32` | rot | rot |
  | F4 Karte ohne Malus | `AbbuchungsHinweis.tsx:38` | rot | rot |

  Ungemessen: AK 4 (Stempel, Rollen-Tor) hat keinen eigenen Mutanten; die Rolle sitzt am Klassen-Attribut des
  `MeController`. Offen: Rückfüllung der Migration (siehe `wartet_auf`).
- **2026-12-11** — Review (`pugling-reviewer`, `frontend-reviewer`), eingearbeitet:
  - 🟡 Backend: Eine Malus-Rücknahme (B-768, `FeedbackCorrectionService`) ist ein **positiver** `GoalPenalty`-Eintrag und
    erschien als Strafe („5 Münzen, für 1 verpasste Aufgabe“). Jetzt filtern Lesen und Bestätigen auf `Amount < 0`; Test
    um eine Rücknahme ergänzt. Grenze: Ein schon zurückgenommener, unbestätigter Malus erscheint weiter – er wurde ja
    abgebucht; ihn auszublenden bräuchte einen Bezug zwischen den Ledger-Zeilen, den es nicht gibt.
  - 🟡 Frontend: Beträge wie im Konto (`signedAmount`, typografisches Minus, 🪙, rot); Titel als Menge mit Plural
    („40 Münzen abgezogen“) statt „-40 Münzen“.
  - 🟡 Frontend (B-220): Karte kompakter – Anzahl im Aufklapper („Wofür? (2 Aufgaben)“), Aufklapper und „Verstanden“ in
    einer Zeile.
  - 🟢 Fokusring am `summary`; Test 3 prüft jetzt auch die Fehlermeldung.
  - 🟢 offen gelassen: Die Region sagt beim Einhängen die ganze Karte an – wie der Nachbar `MeldungsHinweis`; ein Test für
    `404` bei fehlendem Kind fehlt.

  Mutanten-Probe nach dem letzten Edit (Stand `869ff4de` + Arbeitsbaum, 17:08), alle **rot**: B1 Kind-Filter, B2
  Art-Filter, B7 Vorzeichen-Filter, B3 Summe (`PenaltyNoticeService.cs:24/28`), B4 Deckel auf die gesendete Id (`:39`),
  B6 Marke nur vorwärts (`:45`); F1 neueste Id, F2 ausblenden, F3 stehen bleiben bei Fehler (`AbbuchungsHinweis.tsx:33`),
  F4 ohne Malus keine Karte (`:39`), F5 `signedAmount` (`:50`), F6 Menge statt negativer Zahl (`:42`). B5 (Kind-Filter
  beim Bestätigen) bleibt äquivalent, siehe oben.
- **2026-12-11** — Volle Suite (Release, Stand nach den Review-Fixes): 3507/3508. Gefallen
  `AnsichtAlsKindMigrationTests.Bestand_Bleibt_Des_Kindes_Und_Sichtbar`: Der ältere Migrationstest legte das Kind über das
  heutige Modell an, dessen neue Spalte die alte Tabelle nicht hat (die bekannte Falle aus
  `backend/Pugling.Api/CLAUDE.md`). Umgestellt auf `LegacyChildRow`; alle Migrationstests 26/26.
- **2026-12-11** — Rückfüllung mit Freigabe des Nutzers in die Migration `PenaltyNoticeSeen` geschrieben (die noch
  ungetrackte Datei neu angelegt, weil der Hook das Ändern einer vorhandenen Migrationsdatei sperrt). Test
  `PenaltyNoticeSeenMigrationTests` liest den Rohwert per SQL; Mutanten-Probe (20:57) alle **rot**: M1 ohne Kind-Bezug,
  M2 ohne Art-Filter (erst rot, seit ein späteres `Manual`-Einziehen im Bestand steht – vorher grün, weil der
  Vorzeichen-Filter die Gutschrift allein ausschloss), M3 ohne Vorzeichen-Filter, M4 ohne `UPDATE`
  (`20261211154217_PenaltyNoticeSeen.cs:22/24`).
- **2026-12-11** — Migrationsprobe an frischer Kopie der echten DB (`kopie-server.sh`, :5201): Marke Theodor 2001,
  Friedrich 1698, Testjunge 1994 = je die höchste alte Malus-Id; Demo-Kind ohne Malus `NULL`. Rollengang Sohn
  (Friedrich, 375 px, Login über die Arcade): Der Login bucht 11 Malusse, die Karte zeigt „166 Münzen abgezogen“,
  „Wofür? (11 Aufgaben)“ – zugeklappt **117 px** hoch, offen 781 px mit allen 11 Gründen. Fund im Rollengang: Der
  Arcade-Knopf ist 100 % breit und quetschte „Wofür?“ in eine Wortspalte; behoben (`.abbuchungs-zeile .btn` mit
  natürlicher Breite, offen rückt er unter die Liste), Betrag bleibt einzeilig. Nach „Verstanden“ ist die Karte weg,
  auch nach Neuladen (Server: 0 offen), der Pfad steht direkt darunter.
- **2026-12-11** — Volles E2E (eigene Ports 5280/5175): 227/228; der eine Rote ist ein Entkommener aus B-1636 (alter
  Wortlaut „0 von 1“ in `heute-dran-nach-antworten.spec.ts`), nachgezogen und grün. Vitest 2013/2014 (`SohnTest`
  Fokus B-541 allein 39/39, Lastflackern). **Abgenommen** – Sohn im Rollengang, Vater und Creator als Zeugen ohne
  Fläche im Diff. Offen bleibt die Geschmacksfrage, wie Friedrich eine große Summe aufnimmt; das zeigt sein nächster
  echter Login.
