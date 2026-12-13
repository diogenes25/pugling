---
tags: [typ/story, status/abgenommen, bereich/gamification, bereich/punkte, rolle/student, rolle/supervisor]
aliases: [Pflicht-Erinnerung, Erinnerung vor dem Malus]
status: abgenommen
prio: P2
art: Wunsch
groesse: S
wo: beides
migration: nein
vertragsbruch: nein
quelle: Marktvergleich Belohnungs-Apps (Sitzung 2026-11-16, Quick-Win 1)
grund: ""
ersetzt_durch: []
---

# B-592 · Erinnerung vor Ablauf der Pflicht-Frist – für Kind und Vater

Verpasste Pflicht kostet Münzen (`PenaltyCoins`). Alle verglichenen Aufgaben-Apps (Joon, S'moresUp, OurHome, Habitica)
erinnern vor der Frist. Die Idee: rechtzeitig vor dem Tages- bzw. Wochenende eine Erinnerung an das Kind („noch
2 Stunden, sonst −20 Münzen") und an den Vater („Friedrich hat heute noch nicht geübt"). Der Kanal war offen.

Die Annahme der Ursprungsfassung, das Kind erfahre vom Abzug erst nach dem Abzug, **stimmt im geöffneten Programm nicht
mehr**: Frist und Malus stehen dort schon auf der Startseite (B-525). Offen ist nur die Erinnerung **außerhalb** der
App, für ein Kind, das die App gar nicht öffnet.

## User Story

Als **Schüler** möchte ich vor dem Ende der Frist erinnert werden, auch wenn ich die App nicht offen habe, damit ich
den Malus nicht aus Vergessen bekomme.
Als **Vater** möchte ich erfahren, dass mein Sohn heute noch nicht geübt hat, solange noch Zeit ist, damit ich
eingreifen kann, bevor es kostet.

## Ist-Stand am Code

**Schon da (im offenen Programm):**

- Die Startseite zeigt je offener Pflicht „⏰ noch N Std." bzw. „bis Sonntag" und den Malus
  (`frontend/src/sohn/SohnHome.tsx:296-308`, Frist-Logik `frontend/src/sohn/pfad.ts:92-96`).
- Der Malus kommt im Vertrag als `PositionStatus.PenaltyCoins`, „shown to the child on purpose (B-525): a price that
  only appears as a booking the next morning cannot steer anything" (`backend/Pugling.Contracts/Shared/ProgressDtos.cs:17-19`).
- Die Frist rechnet nach **Server-Uhr** (UTC-Tagesende), nicht nach Ortszeit (`pfad.ts:88-91`, `frontend/src/lib/datum.ts:107` und `:113`, dort `getUTCDay`).
  Für MEZ liegt das Tagesende damit um 01:00 bzw. 02:00 Uhr nachts.
- Vater-Seite: das Tages-Dashboard zeigt je Kind „✓ geschafft", „dran" oder nichts (`frontend/src/vater/VaterDashboard.tsx:64-69`,
  Daten `ChildrenDashboardService`/`GET supervisor/children/daily-overview`).

**Wie der Abzug entsteht:** `PositionProgressService.SettleClosedPeriodsAsync` bucht **ohne Zeitgeber** – „There is no
scheduler; this method is called at POST seams (login, shop purchase)" (`Services/Shared/PositionProgressService.cs:746-754`;
Aufrufer `Controllers/AuthController.cs:85`, `Controllers/Student/MeController.cs:296`). Ein Kind, das nie einloggt, wird
nie abgezogen.

**Nicht gefunden (belegt durch Suche):**

- Kein `IHostedService`/`BackgroundService`/`AddHostedService` im Backend (`backend/Pugling.Api`), also kein Ort, an dem
  „vor Frist" je geprüft würde.
- Kein Mail-Versand (kein SMTP-/Mail-Paket), kein Web-Push (kein VAPID, keine Push-Abo-Entität in `Models/`), kein
  Service-Worker-Code mit Push-Handler. `vite-plugin-pwa` erzeugt nur Manifest und Offline-Hülle
  (`frontend/vite.config.ts:6-30`).
- Ein Kontaktweg ist nur halb da: `Adult.Email` und `Account.Email` existieren (`Models/AdminEntities.cs:47`, `Models/IdentityEntities.cs:20`), aber nichts sendet an sie; Ruhezeiten und Benachrichtigungs-Einstellungen: nicht gefunden.

**Randbedingung des Betriebs:** Pugling läuft im Heimnetz; Service Worker und damit Web-Push gibt es nur über HTTPS, hier
über Tailscale (`docs/heimnetz.md:74-93`). Ohne diesen Weg ist Push gar nicht möglich; mit ihm steht er offen,
aber das Kind-Gerät (Tablet, Family Link) muss die Berechtigung erteilen.

## Die echte Lücke

Schmaler als die Idee, aber an anderer Stelle: (1) Ein **Auslöser**, der unabhängig von einem Aufruf des Kindes läuft –
heute existiert keiner. (2) Ein **Kanal** nach außen, den es nicht gibt. (3) Die **Regel**, wann „noch Zeit" ist: die
Frist ist der UTC-Tageswechsel, eine Erinnerung „2 Stunden vorher" läge für das Kind mitten in der Nacht.
Der innere Teil – dem Kind Frist und Preis zeigen – ist erledigt.

## Offene Punkte (Stand 2026-12-11, erledigt durch die Entscheidungen unten)

1. **Welcher Kanal?** Empfehlung: zuerst **Hinweis beim nächsten Öffnen plus eine Zeile für den Vater im Dashboard**
   (kein neuer Auslöser, kein neuer Kanal, kein Hosted Service), Web-Push als eigene Folge-Story hinter der HTTPS-Voraussetzung.
   Mail und Messenger widersprechen dem Heimnetz-Betrieb ohne Cloud-Anbindung.
2. **Wann gilt „kurz vor Frist"?** Empfehlung: nicht UTC-Mitternacht, sondern ein **fester Zeitpunkt am Abend** je
   Betreuer-Einstellung (Vorgabe: 18:00 Ortszeit). Wer das konfiguriert, ist offen: am `Adult`, am `Child`, oder
   als `appsettings`-Wert wie `Scoring:TimeSlots`.
3. **Wer wird erinnert?** Empfehlung: Kind nur bei **offener Pflicht mit Malus > 0** (Kinder ohne Strafe nicht
   mahnen, das wäre Nörgeln); Vater nur bei **offener Pflicht und noch keinem Üben heute**
   (`ChildDay.Practiced`, `Pugling.Contracts/Supervisor/GoalDtos.cs:36-37`), je Tag höchstens einmal.
4. **Wochenpflicht:** Erinnerung am Sonntag oder schon am Freitag? Empfehlung: Freitag und Sonntag, sonst reicht ein
   Sonntagabend nicht, ein Wochenziel nachzuholen.
5. **Ruhezeiten und Schulzeit:** keine Mahnung in der Nacht und nicht in der Schulzeit. Empfehlung: ein fixes Fenster,
   kein pro-Kind-Kalender.
6. **Darf die Mahnung die Strafe abschwächen?** Nein: sie ändert nichts am Buchen. Empfehlung: ausdrücklich festhalten,
   damit sie nicht als Schonfrist gelesen wird. Dass das **Münz-/Malus-Regeln berührt**, ist hier nicht der Fall,
   solange nur angezeigt und nicht verändert wird.
7. **Grundregel für den Vater im Leitbild Privatlehrer** ([Leitbild](../leitbild-privatlehrer.md)): wenn der Vater nur
   noch belohnt (B-681), wäre „Sohn hat nicht geübt" eine Meldung für den Lehrer-Agenten. Empfehlung: den Empfänger
   offen halten; die Rollenfrage entscheidet der Nutzer dort.


## Nachprüfung am Code (2026-12-12)

Der Ist-Stand oben ist an drei tragenden Stellen überholt (Recherche-Agent, Kernbelege nachgeprüft):

- **Frist nach deutscher Zeit, nicht UTC** (B-730): `backend/Pugling.Api/Services/Shared/LearningDay.cs:15`, `:47`;
  `frontend/src/lib/datum.ts:110-114`. Lücke (3) trägt nicht mehr.
- **Es gibt einen Zeitgeber:** `DailyPlanTimer` alle 15 Minuten (`Services/Supervisor/DailyPlanTimer.cs:12-27`, `Program.cs:248-249`), der
  bei Kindern mit scharfem Planer den Malus ab 6 Uhr ohne Login bucht (`:55-64`).
- **Das Kind ist in der App mehrfach erinnert:** Frist und Preis am Pfad (`frontend/src/sohn/SohnHome.tsx:360-371`, `pfad.ts:93-97`,
  Sonntag/Pause ohne Androhung seit B-1022), Warteschlange mit roter Preis-Pille (`Warteschlange.tsx:132-151`), Abbuchungshinweis
  nach dem Abzug (`AbbuchungsHinweis.tsx:17-61`, B-1692).
- **Der Vater sieht „offen“, aber keinen Betrag:** Pille je Kind (`frontend/src/vater/VaterDashboard.tsx:165-168`).
- **Kein Kanal aus der App heraus:** kein Push (kein Service Worker mit Push-Handler, keine VAPID-Schlüssel, `frontend/vite.config.ts:8-38`
  nur Precache), keine Mail. Push setzt HTTPS über Tailscale voraus (`docs/heimnetz.md:75-98`).

## Entscheidungen (im Auftrag des Nutzers, 2026-12-12)

Delegation des Nutzers im Dialog am 2026-12-12 (wörtlich in [B-1564](B-1564-luecketext-gesamttext-nur-einmal.md) und im Protokoll
`docs/pm-sitzung-2026-12-12-grillen.md`): Entscheidungen nach der vorgelegten Empfehlung, zur Nachprüfung durch den Vater gesammelt.

1. **Kein neuer Kanal in dieser Story.** Das Kind ist in der App erinnert; dazu kommt nur für den Vater auf der Startkarte je Kind
   „offen · heute droht −X Münzen“. Web-Push wird eine eigene Story ([B-1841](B-1841-web-push-erinnerung.md)) hinter der
   HTTPS-Voraussetzung und einer Probe am Handy. Begründung: der fehlende Teil ist der Betrag beim Vater, nicht noch ein Hinweis
   beim Kind; Push ist Infrastruktur (Service Worker, Schlüssel, Abo-Tabelle) mit Geräte-Abnahme. Kosten: S; nachts weckt nichts.
2. **Kein Uhrzeit-Schwellwert:** die Vater-Zeile steht, solange etwas offen ist und Malus droht. Zeitpunkt und Ruhezeiten gehören zu
   B-1841. Begründung: eine Zeile, die erst um 18 Uhr erscheint, verheimlicht dem Vater mittags die Lage. Kosten: keine.
3. **Nur mit Malus > 0 und offener Pflicht**; Betrag = Summe der `PenaltyCoins` der heute noch offenen Pflichten (Tagesziele; bei
   scharfem Planer die offenen Tagesaufgaben mit ihrem Betrag), Sonntag/Pause/`owesDuty == false` zeigen nichts. Begründung: Kinder
   ohne Strafe nicht mahnen; dieselbe Regel wie die Kinder-Anzeige (B-1022). Kosten: ein Feld im Glance-Vertrag.
4. **Wochenpflicht:** ihr Betrag erscheint in der Vater-Zeile ab Freitag (eigene Angabe „bis Sonntag −Y“). Begründung: ein Sonntagabend
   reicht nicht zum Nachholen. Kosten: XS.
5. **Keine Schonfrist:** die Anzeige ändert nichts am Buchen (Regressionstest gegen `PositionGoalPenalty`/`DailyTaskPenalty`).
6. **Empfänger bleibt der Vater** (alle Betreuer gleich); die Rollenfrage aus dem Leitbild Privatlehrer entscheidet der Nutzer dort.
7. **Gemeinsam mit [B-748](B-748-vater-morgenuebersicht-tagesmission-lernstand-klausurchance.md) bauen:** beide erweitern dieselbe
   Glance-Antwort und dieselbe Karte `HeuteKind`. Kosten: keine – ein Lauf, zwei Stories.

## Offene Punkte

- ~~Kanal, Zeitpunkt, Wer, Wochenpflicht, Ruhezeiten, Schonfrist, Empfänger~~ → Entscheidungen 1–6.
- ~~AK 6 (Hinweis verschwindet nach Quittierung)~~ – überholt: die Kinder-Anzeigen stehen dauerhaft, quittierbar ist nur der
  Abbuchungshinweis nach dem Abzug.

## Akzeptanzkriterien

1. `GET supervisor/children/at-a-glance` liefert je Kind (additiv) den heute drohenden Malus der offenen Tagespflichten und ab Freitag
   den der offenen Wochenpflichten; 0/`null` bei erfüllter Pflicht, ohne Malus, am Sonntag, in einer Pause.
2. `HeuteKind` zeigt „offen · heute droht −X“ bzw. „bis Sonntag −Y“; nichts, wenn nichts droht. Text, nicht nur Farbe.
3. Die Zahl stimmt mit dem überein, was der Tagesabschluss bucht (Test: Anzeige vor Mitternacht = Buchung danach, für Tagesziel und
   scharfe Tagesaufgabe).
4. Besitzfilter wie der Glance-Endpunkt (fremdes Kind unsichtbar).
5. Regressionstest: mit und ohne Abruf der Anzeige derselbe Abzug.

## Schätzung

- **Größe S** (Anker B-01); **wo** `beides`; **migration** nein; **vertragsbruch** nein (additives Feld).
- **Risiken:** zwei Malus-Quellen (Ziele vs. scharfe Tagesaufgaben) – dieselbe Unterscheidung wie [B-1840](B-1840-zwei-pflicht-wahrheiten.md);
  der Betrag muss aus derselben Regel kommen wie die Buchung.
- **Angriffsplan:** im Lauf von B-748: Glance-Service um den Betrag → `HeuteKind` → Tests.
- **Testweg:** Glance-Tests (`Pugling.Api.Tests`), Vitest `VaterDashboard`, E2E gemeinsam mit B-748.

## Verlauf

- **2026-11-16** — angelegt aus dem Marktvergleich Belohnungs-Apps (Quick-Win 1).
- **2026-11-19** — ausformuliert (Vorbereitungslauf): Frist und Malus stehen im offenen Programm schon (B-525); es fehlen
  Auslöser, Kanal und Zeitpunktregel, weil das Backend keinen Zeitgeber kennt (`SettleClosedPeriodsAsync` läuft
  nur an Login/Kauf); sieben offene Punkte mit Empfehlung.
- **2026-12-12** — am Code nachgeprüft (drei Ist-Stand-Aussagen überholt, siehe „Nachprüfung am Code“); gegrillt **im Auftrag des
  Nutzers** (Delegation vom 2026-12-12): Entscheidungen 1–7, Umfang auf die Vater-Zeile verengt, Push nach B-1841, AK final.
- **2026-12-12** — geschätzt: S, beides, keine Migration, kein Vertragsbruch; Bau zusammen mit B-748.
- **2026-12-13** — in Arbeit (Nachtlauf g, Sprint 270, mit B-748 an derselben Glance und Karte).
- **2026-12-13** — Nachweis je Fall (Mutanten in Debug nach dem letzten Edit, alle 30 rot; Tabelle im Protokoll):
  - AK 1, offene Tagespflicht mit Malus → Betrag; erfüllt/ohne Malus → 0 → `backend/Pugling.Api.Tests/VaterMorgenblickTests.cs:212`, Mutanten B4/B5/B8 → rot.
  - AK 1, Woche erst ab Freitag, eigener Betrag → `backend/Pugling.Api.Tests/VaterMorgenblickTests.cs:233`, Mutanten B1/B2/B6/B7 → rot.
  - AK 1, Sonntag und Pause zeigen nichts → `backend/Pugling.Api.Tests/VaterMorgenblickTests.cs:252`, Mutante B3 → rot.
  - AK 2, „offen · heute droht −X“ / „bis Sonntag −Y“ / nichts → `frontend/src/vater/blick.test.ts:101`, `frontend/src/vater/VaterDashboard.test.tsx:178`, Mutanten F1/F6 → rot.
  - AK 3, Anzeige = Buchung, Tagesziel → `backend/Pugling.Api.Tests/VaterMorgenblickTests.cs:291`; scharfe Tagesaufgabe mit ihrem Betrag → `backend/Pugling.Api.Tests/VaterMorgenblickTests.cs:355`, Mutante B9 → rot.
  - AK 4, Besitzfilter → `backend/Pugling.Api.Tests/ChildrenGlanceTests.cs:187` (`Zeigt_Nur_Eigene_Kinder`), Mutante B10 → rot.
  - AK 5, mit und ohne Abruf derselbe Abzug → `backend/Pugling.Api.Tests/VaterMorgenblickTests.cs:291`.
  - **Bekannte Lücke (bewusst, kein Bau):** die Anzeige folgt der Kinder-Anzeige (B-1022), die Buchung hat zusätzlich das
    Erst-Spiel-Tor (B-535): ein nie gespielter Plan zeigt „droht −5“, gebucht wird 0 → als Ist-Stand festgehalten in `backend/Pugling.Api.Tests/VaterMorgenblickTests.cs:327`.
    Gleiche Wurzel wie [B-1840](B-1840-zwei-pflicht-wahrheiten.md); Frage an den Vater im Protokoll.
- **2026-12-13** — Rollengang an der Kopie (Sonntag 13.12.): bei allen drei Kindern keine Drohzeile, Glance `penaltyCoinsToday` 0 und
  `penaltyCoinsThisWeek` null – Sonntag frei (AK 1); die Werktagsfälle trägt `vater-morgenblick.spec.ts` („offen · heute droht −5
  Münzen“ an zwei Seed-Kindern, grün in der vollen E2E-Suite).
- **2026-12-13** — abgenommen (Sprint 270): alle AK belegt; die Lücke Anzeige/Buchung beim ungespielten Plan ist festgehalten und als
  Frage an den Vater im Protokoll.
- **2026-12-13** — Vater-Frage 1 entschieden im Auftrag des Nutzers: der Ist-Stand bleibt (Vater-Zeile = Kinder-Anzeige, Buchung erst
  ab dem ersten Spiel); Begründung im Protokoll `docs/pm-sitzung-2026-12-13-g.md`, Runde 2.
