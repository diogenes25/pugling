---
tags: [typ/story, status/in-arbeit, bereich/motivation, rolle/student, lerntechnik/vokabeln]
aliases: [Sammelalbum, Vokabel-Karten, Quartett]
status: in-arbeit
prio: P2
art: Wunsch
groesse: XL
wo: beides
migration: ja
vertragsbruch: nein
quelle: docs/blox-fruits-motivationsplan.md#b-mittlerer-hebel
grund: ""
ersetzt_durch: []
---

# B-1157 · Sammelkarten: jede gemeisterte Vokabel wird eine Karte

Die Sammelkarte ist die gelernte Vokabel selbst, kein Extra daneben: Sammeln erzwingt so Lernen. Eine Karte entsteht,
sobald die Vokabel als gemeistert gilt (Maß: B-1158). Seltenheit kommt aus Schwierigkeit und Lernweg, nicht aus
Zufall; Zufall nur bei Glanz-Varianten und Motiven aus der Kiste. Etappen:

1. Album mit Set-Fortschritt je Unit oder Thema („Unité 5: 14 von 39").
2. Set-Boni und Glanz-Varianten.
3. Quartett-Duell (vier Werte aus echten Lerndaten) und Verschmelzen, erst nach Messung, ob das Album zieht.

Leitplanken: kein Echtgeld, kein Zufall bei der Frage, ob Arbeit zählt, Kartenflut begrenzen (nur gemeisterte Wörter).
Offen für die Recherche: Bildquelle (KI-Creator zeichnet Bilder zu Vokabeln), Verhältnis zu Skins und Turm-Spiel-Gegnern,
Schemaänderung (Migration an die Kette, die Bestandsdaten der echten DB mitnimmt). Ist-Stand am Code steht aus.
Hängt an [B-1158](B-1158-wissens-prozent-je-vokabel.md).

## Ist-Stand am Code (2026-12-15)

- Das Maß „gemeistert“ steht seit B-1158: `KnowledgeCalculator` (`backend/Pugling.Api/Services/Shared/KnowledgeCalculator.cs:11`) und `KnowledgeService` (`KnowledgeService.cs:10`) rechnen den Wissensgrad je Vokabel; er **sinkt** nach der Leitner-Fälligkeit (B-1158, Entscheidung 3), eine freigeschaltete Karte soll aber bleiben – dafür braucht es einen **gespeicherten Besitz** (Tabelle), die Rechnung allein trägt ihn nicht.
- Es gibt noch keine Karte, kein Album, keine Tabelle; Skins (`Child.OwnedSkins`, `AdminEntities.cs:195`) sind ein anderer Besitz. Das verworfene Sammelalbum für Gems (B-376) war ein Kauf-Album; hier entsteht die Karte aus Lernen, nicht aus Gems.
- Bilder zu Vokabeln kann der KI-Creator zeichnen (`images`), sie sind aber nicht für jede Vokabel da.

## Die echte Lücke

Gemeisterte Wörter verschwinden unsichtbar in der Statistik; es gibt nichts, das das Kind „besitzt“ und weitersammeln will.

## Entscheidungen

Entscheidet wie der Vater (Autonomer Modus), nach Empfehlung des Agenten:

1. **Eine Karte entsteht, wenn der Wissensgrad der Vokabel 80 % erreicht** (Zahl in der Konfiguration, die Rangfolge ist die Entscheidung) und **bleibt für immer** – auch wenn der Grad später „wackelt“. *Kosten:* Karte ≠ aktueller Wissensstand; die Anzeige darf „wackelt“ zeigen, die Karte bleibt.
2. **Gespeichert wird der Besitz** (`CollectedCards`: Kind, Vokabel-Eintrag, `CollectedAt`, Seltenheit), nicht berechnet. *Kosten:* Migration; ein Rückbau eines Worts im Katalog lässt die Karte stehen (Eintrag bleibt als Text-Momentaufnahme).
3. **Seltenheit aus der Schwierigkeit, nicht aus dem Zufall:** gewöhnlich / selten / episch nach der Zahl der Fehler auf dem Weg zur Karte (0–1 / 2–4 / ab 5). Zufall gibt es nur später bei Glanz-Varianten (Etappe 2 der Story). *Kosten:* „episch“ bekommt, wer sich am meisten abmühte – das ist gewollt.
4. **Etappe 1 ohne Bild:** die Karte zeigt Wort, Übersetzung, Unit und Seltenheit; Bilder kommen aus dem KI-Creator nur dort, wo vorhanden. *Kosten:* weniger „Sammelkarte“-Gefühl zu Beginn.
5. **Album je Unit** mit Fortschritt („Unité 5: 14 von 39“) in der Sohn-App; keine Tauschfunktion, keine Duelle in Etappe 1.
6. **Aufteilung (XL → drei Stories):** (a) Server: Besitz, Auslösung bei der Antwort, Album-Endpunkt; (b) Album-Oberfläche; (c) Set-Boni und Glanz-Varianten (erst nach Messung, ob das Album zieht).

## Akzeptanzkriterien (final, Etappe 1)

1. Erreicht eine Vokabel 80 %, entsteht genau eine Karte; weiteres Üben und ein späterer Abfall ändern sie nicht.
2. Das Album nennt je Unit „N von M“ aus Server-Zahlen; M zählt die Vokabeln der Unit.
3. Der Sohn sieht nur seine Karten (Ownership), der Vater die seines Kindes.
4. Kein Zufall bei der Frage, ob eine Karte entsteht.

## Schätzung

**Größe XL** (vor der Teilung), nach der Teilung: (a) L, (b) M. `wo: beides`, Migration ja, Vertragsbruch nein. Risiken: Auslösung hängt am Pfad, der den Wissensgrad schreibt (kein zweiter Zähler); Schema-Wächter (`SchemaGuardTests`-Listen) für die neue Tabelle; Mutantenprobe der neuen Spalten. Im Nachtlauf wird XL nicht gebaut – geteilt, nicht gebaut.

## Verlauf

- **2026-11-29** — angelegt aus dem Gespräch zum Motivationsplan (Sammeln wie Pokémon-Karten und Quartett).
- **2026-12-15** (Nachtlauf Runde 4/D) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Am Code nachgeprüft (B-1158 gebaut, aber noch kein Besitz), `idee` → `geschaetzt`: Entscheidungen 1–6, Größe XL, geteilt in drei Stufen (a Server, b Album, c Boni). Nicht gebaut.
- **2026-12-15** (Nachtlauf Runde 4/D) — Stufe (a) Server gebaut: Tabelle `CollectedCards` (Kind, Vokabel, Text-Momentaufnahme, Seltenheit, Fehlerzahl; Unique je Kind und Wort; Migration `CollectedCards`, nur Anlegen), `CardService` (Schwelle 80 % in `GradeThreshold`, Seltenheit 0–1/2–4/5+ Fehler), Auslösung im `ItemProgressService.RecordAsync` aus dem `KnowledgeJump` (derselbe Weg, der den Grad schreibt; ein Wort, das schon über 80 % steht, bekommt seine Karte lazy bei der nächsten Antwort), `GET student/children/{childId}/cards` (Album je Unit „N von M“, Eigentum über `ChildOwnershipFilter`). Das Übersetzungsfeld heißt im Vertrag `Meaning`, weil `Translation` die Lösungsfeld-Regel auslöst. Belegt: `SammelkartenTests` (3 Fälle), SchemaGuard (zwei neue FK-Zeilen), 251 Tests der Wissens-/Vertrags-/Tor-Familie grün bis auf einen Bestandstest, den schon die Wiedergutmachung (B-594) gerissen hatte (`MeldungBuchtNachMigrationTests` liest über das Kopf-Modell und migriert nun bis zum Kopf). Mutantenprobe: 6 Mutanten, 5 fielen; **einer überlebt** (Fehlerzahl im echten Antwortweg bleibt 0 → alle Karten gewöhnlich) – ein Integrationstest „Fehler, dann richtig“ kam nicht zustande, weil die richtige Antwort nach Fehlversuchen in derselben Runde keine Wertung auslöste (zu klären). **Offen:** Stufe (b) Album-Oberfläche, (c) Boni; Migration an Kopie der echten DB; der überlebende Mutant.
- **2026-12-16** (Nachtlauf 2026-12-16b, Spur a) — Freigabe des Nutzers (Autonomer Modus) 2026-12-16, Entscheidung nach Empfehlung des Agenten. Am Code nachgeprüft: Stufe a steht (`CardService`, `ItemProgressService.WinCardAsync`, `ChildCardsController`). **Überlebender Mutant geschlossen:** Test `Fuenf_Fehler_Vor_Dem_Treffer_Machen_Die_Karte_Episch` ruft `RecordAsync` direkt (fünf gezählte Fehler, dann Treffer; die Runde zählt einen wiederholten Fehler nicht, darum nicht über HTTP). Rote Probe: Fehlerzahl auf 0 fest → erwartet (5, Epic), gemessen Common/0, rot; zurückgespielt, 4/4 `SammelkartenTests` grün. **Stufe b gebaut:** `/sohn/album` (`SohnAlbum.tsx`, Link „🃏 Mein Album“ auf der Erfolge-Seite, `api.cardAlbum`, Texte de/en, `SohnAlbum.test.tsx` 2 Fälle, E2E `album.spec.ts`). Review: `frontend-reviewer` keine Befunde über 🟢; `pugling-reviewer` 🟡 Rennen zweier gleichzeitiger Antworten auf dasselbe Wort (Unique-Index → `DbUpdateException` → 500 der Antwort) → Story [B-3300](B-3300-karte-rennen-zwei-antworten.md); sein zweites 🟡 (ungespeicherte Zeilen fehlten in `prior`) trifft nicht zu: `AnswersOfWordAsync` liest `ChangeTracker`-Zeilen mit (`ItemProgressService.cs:146-150`). **Offen:** Stufe c (Set-Boni, Glanz), erst nach Messung, ob das Album zieht; Migration `CollectedCards` an Kopie der echten DB.

- **2026-12-17** — Nachtlauf Spur c (Sonnet), Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Nachgeprüft: Stufen a und b stehen (`CardService`, `SohnAlbum`); Stufe c (Set-Boni, Glanz) steht nach Entscheidung 6 hinter der Messung, ob das Album zieht – eine Beobachtung am Kind, die kein Nachtlauf liefert. Nicht gebaut; die Story bleibt `in-arbeit` mit diesem einen offenen Rest. Das Rennen zweier gleichzeitiger Antworten ([B-3300](B-3300-karte-rennen-zwei-antworten.md)) ist behoben (409 statt 500).

## Entscheidungen (Stufe c, Nachtlauf 2026-12-18, nach Empfehlung des Agenten)

7. **Die Messung „zieht das Album?“ entfällt als Sperre.** Der Nutzer hat Stufe c ausdrücklich beauftragt; die Bremse ist stattdessen ein kleiner Betrag (25 Münzen, einmal je Seite) und ein Wächter gegen Trick-Units. *Kosten:* ohne Beobachtung am Kind; Betrag ist eine Konstante (`CardService.SetBonusCoins`) und lässt sich ohne Migration ändern.
8. **Satz-Bonus wird vom Kind abgeholt** (`POST …/cards/units/{unitId}/set-bonus`), nicht im Antwortweg gebucht. Grund: der Antwortpfad bleibt frei von Wallet-Schreibzugriffen (Stempel-Konflikte); der Klick ist der Belohnungsmoment. Doppeltipp: Unique-Zeile `CardSetBonuses` (Kind, Unit) + Kind-Stempel. Nur das Kind selbst (403 für den Vater).
9. **Eine Seite zählt als Satz ab 5 Wörtern** (`MinSetSize`), gegen eine auf 1–2 Wörter gekürzte Unit. Wächst die Unit später, zahlt sie nicht erneut (die Zeile bleibt). *Kosten:* ein Creator könnte eine große Unit auf 5 bereits gesammelte Wörter kürzen – nur er, nicht das Kind (Reviewer 🟢, bewusst hingenommen).
10. **Glanz ist die einzige Zufallsstelle und rein kosmetisch:** jede zehnte Karte, aber aus einer festen Mischung von Kind- und Wort-Id (FNV-1a), nicht aus einem Würfelwurf – nicht neu auswürfelbar, kein Einfluss auf Münzen oder Seltenheit. Alt-Karten bleiben nicht glänzend (Spalte `IsShiny` Standard 0).

## Verlauf (Nachtlauf 2026-12-18, Spur Push + Karten)

- **2026-12-18** — Freigabe des Nutzers (Autonomer Modus) 2026-12-18, Entscheidung nach Empfehlung des Agenten. Stufe c in zwei Sprints. **Server:** `CollectedCard.IsShiny`, Tabelle `CardSetBonuses`, `PointKind.CardSetCoins = 25` (Münzen), `ChildCardsController.ClaimSetBonus`, Fehler `card_set_incomplete`/`card_set_claimed` (mit deutschem Text in `GERMAN_PROBLEM_TEXT`, i18n de/en); Migration `CardSetBonusAndShiny`, an Wegwerf-DB geprobt (Karte aus Stand `AnsichtBonusLaeufe` bleibt, `IsShiny` = 0, Tabelle da). Tests `SammelkartenSatzTests` 6/6. Rote Proben: Glanz fest `false` → 1 von 6 fällt (Glanz aus DB), Stempel-Bump entfernt → 1 von 6 fällt (Doppeltipp); beide zurückgespielt, 6/6. Wächter: `SchemaGuardTests` +2 FK-Zeilen (Karten-Bonus→Kind, →Unit), `ProblemTextGuardTests` rot bis die zwei Codes Texte hatten (Lehre 6). **Oberfläche:** `SohnAlbum` zeigt ✨ + „glänzend“ in Worten und „N Münzen holen“ je kompletter Seite (Ansicht-als-Kind gesperrt, Neuladen nach Absage). Vitest `SohnAlbum.test.tsx` 6/6; rote Probe (Unit-Id 0 im Aufruf, Glanz-Pill weg) → 2 von 4 fielen; Vitest voll 2329/2329. Review `pugling-reviewer`: 3 🟢, davon eines (zu breiter `DbUpdateException`-Fang) behoben (Zähler Server: 1); `frontend-reviewer`: 1 🟡 (kein Neuladen nach `card_set_claimed`) + 🟢 Serverzahl in der Meldung, 🎉 `aria-hidden`, Ansicht-Sperre ungetestet – alle behoben (Zähler Oberfläche: 4). Nicht belegt: E2E-Klick im Browser (Ersatz: Vitest + Integrationstest), Messung am Kind.
