---
tags: [typ/konzept, bereich/punkte, bereich/gamification, rolle/supervisor, rolle/student]
---

# 05 · Punkte & Bonus-System

← [Zurück zum Wiki-Index](../README.md)

Punkte sind die Währung der Motivation. Diese Seite erklärt **exakt**, wie sie entstehen, welche
Bonus-Quellen es gibt (mit Formeln) und wie der Vater sie je Kind hochdreht.

---

## 1. Das Ledger & die Punkt-Kategorien

Jede Buchung ist eine **`ChildPointsEntry`** (positiv = gutgeschrieben, negativ = ausgegeben) mit einer
Kategorie **`PointKind`** — dadurch ist auswertbar, *woher* Punkte kamen. Es gibt **zwei Währungen**:
🪙 **Münzen** (für reale Vater-Belohnungen aus dem Familien-Shop) und 💎 **Gems** (für Skins/Avatar). Die Währung ist eine
**reine Funktion des `PointKind`** (kein eigenes Feld, kein Ledger-Umbau) — festgelegt in
[`PointKindCurrency`](../backend/Pugling.Api/Services/Shared/PointKindCurrency.cs), der Saldo je Währung kommt
zentral aus [`WalletService`](../backend/Pugling.Api/Services/Shared/WalletService.cs).

| `PointKind` | Währung | Quelle |
| --- | --- | --- |
| `Base` | 🪙 Münzen | Basispunkte einer richtigen Leitner-Wiederholung (inkl. Zeitfenster-Faktor) |
| `Goal` | 🪙 Münzen | Ziel einer Lehrplan-Position erreicht (Tag/Woche) |
| `Manual` | 🪙 Münzen | manuelle Vater-Buchung |
| `ShopCoins` | 🪙 Münzen | **Familien-Shop-Kauf** – Coin-Anteil (negativ) |
| `GoalPenalty` | 🪙 Münzen | **Pflicht-Malus** – gerissenes Positionsziel (negativ, siehe §2) |
| `ObjectiveCoins` | 🪙 Münzen | Pflicht-Lernziel (Objective) oder eines seiner Key Results erreicht |
| `DailyBoxCoins` | 🪙 Münzen | Münz-Anteil der Tagesbox (alle Tagesziele des Tages erfüllt; B-535) |
| `Combo` | 💎 Gems | Combo-Bonus (Treffer in Folge) |
| `Speed` | 💎 Gems | Bonus für schnelle Antwort |
| `Mission` | 💎 Gems | erfüllte Mission |
| `Achievement` | 💎 Gems | erreichte Auszeichnung |
| `SkinPurchase` | 💎 Gems | **Skin freigeschaltet** (negativ) |
| `ShopGems` | 💎 Gems | **Familien-Shop-Kauf** – Gem-Anteil (negativ) |
| `ManualGems` | 💎 Gems | manuelle Vater-Buchung in Gems (Geschenk oder Einzug, siehe §7) |
| `ObjectiveGems` | 💎 Gems | Stretch-Lernziel oder eines seiner Key Results erreicht |
| `DailyBoxGems` | 💎 Gems | Gem-Anteil der Tagesbox |

Kurz: **Fleiß fürs Lernen → Münzen** (→ echte Werte beim Vater), **Motivations-Boni → Gems** (→ Kosmetik).
Lesen: `GET /api/v1/supervisor/children/{childId}/points` (Vater, kombiniert mit Buchungen) bzw. `GET /api/v1/student/me/points`
(Sohn — nur die Salden `coins` **und** `gems`; die Buchungen liegen paginiert unter `GET /api/v1/student/me/points/entries`
bzw. einzeln unter `…/entries/{entryId}`). Ein Test (`PointKindCurrencyTests`) erzwingt, dass jeder `PointKind`
genau einer Währung zugeordnet ist (kein stiller Verlust bei neuem Kind).

---

## 2. Zwei Punkte-„Bahnen"

Lern-Punkte entstehen an zwei Stellen (Bahn A/B). Daneben buchen drei weitere Quellen gutgeschriebene
Punkte: Missionen/Auszeichnungen (`GamificationService`, §5), erreichte **Lernziele** samt Key Results
([`ObjectiveRewardService`](../backend/Pugling.Api/Services/Shared/ObjectiveRewardService.cs) — einmalig,
Pflichtziel → `ObjectiveCoins`, Stretch-Ziel → `ObjectiveGems`) und die **Tagesbox**
([`DailyBoxService`](../backend/Pugling.Api/Services/Shared/DailyBoxService.cs) — einmal je Tag, an dem alle
**Tagesziele** erfüllt sind (`DayOverview.RewardsUnlocked`; hat der Plan keine Tagesziele, zählen alle Ziele – B-535),
zufälliger Münz-/Gem-Zug, mit der Streak skaliert → `DailyBoxCoins`/`DailyBoxGems`). Seit B-527 ist die Box eine
**Truhe**: gezogen wird beim Verdienen (Streak dieses Tages), gebucht erst, wenn das Kind sie öffnet
(`POST student/children/{id}/daily-box/open`, die älteste wartende zuerst; verfällt nie). Ein offenes Wochenziel sperrt
die Box nicht; es hat seinen eigenen Malus am Ende der Woche. Dieselbe Regel öffnet das Bonus-Training. Serie (Streak)
und Auswertung zählen weiter **alle** Ziele (`dutyDone`).

### Bahn A — Positionsziele (`PositionProgressService`)

Nach Session-Ende und Test-Submit wird ausgewertet, ob eine `PlanPosition` ihr Ziel in der aktuellen
Periode erfüllt hat. Fällige Punkte werden **idempotent** gebucht (`PositionGoalReward` je
Position/Periode → nie doppelt):

| Ereignis | `PointKind` | Punkte |
| --- | --- | --- |
| Positionsziel erreicht (`cadence=Daily`) | `Goal` | `pointsGoalMet` der Position (Default 20) |
| Positionsziel erreicht (`cadence=Weekly`) | `Goal` | einmal je Wochenperiode |

Diese Bahn gilt für jede Pflichtposition, auch ohne Leitner. Ob ein Ziel erfüllt ist, entscheidet die
Position anhand ihres Übungstyps und `ExerciseCheckMode`: testfähige Übungen über bestandene Tests,
checkbare Katalogübungen über gelöste Aufgaben, reine Inhaltsübungen über Session-Abschluss.

### Bahn B — Review-Punkte (`ScoringService`, nur Leitner-Pläne)

Beim server-autoritativen `POST …/practice-sessions/{sid}/review` einer **richtigen** Antwort auf einer
`useLeitner`-Position bucht der `ScoringService` mehrere Beiträge auf einmal – **nur an einer Position mit Pflicht**
(`cadence` `Daily`/`Weekly`). Eine Position ohne Pflicht (`None`, „frei · ohne Münzen“) bewegt Kasten und Lernstand,
bucht aber nichts: sie wäre sonst ein zweiter, ungedeckelter Münzweg neben dem Bonus-Training (B-538).

```text
Review-Punkte = Base (Pflicht)  + Combo (falls Meilenstein)  + Speed (falls schnell)
```

Falsche Antwort → **0 Punkte** (und Karte fällt in Box 1).

**Was „richtig" heißt** (`AnswerGrader`, für Üben, Test und Vorschau gleich): Groß-/Kleinschreibung und doppelte
Leerzeichen zählen nicht, und ein **führender Artikel** der Antwortsprache darf fehlen – „Stadt" für „die Stadt",
„école" für „l'école" (Deutsch, Englisch, Französisch; B-421). Ein anderer oder hinzugefügter Artikel bleibt falsch.
Trainiert eine Vokabelübung genau den Artikel, setzt der Creator den Haken „Artikel muss mitgetippt werden"
(`articleRequired`). Lückentexte vergleichen weiter exakt. Eine nie gesehene Karte wird zuerst nur **gezeigt**
(Kennenlernkarte, 0 Punkte) und erst in der nächsten Runde gewertet (B-419).

### Der Pflicht-Malus (der „Stick") — `PositionProgressService.SettleClosedPeriodsAsync`

Bahn A/B sind reine Belohnung (Carrots). Der **Malus** ist die Gegenkraft und setzt das Kern-Versprechen
der App um: *Lernen wird erzwungen.* Reißt eine Pflichtposition (`cadence=Daily|Weekly`) mit gesetztem
**`penaltyCoins`** ihre **abgeschlossene** Periode (Ziel nicht erreicht), werden `penaltyCoins` 🪙 als
`PointKind.GoalPenalty` **abgezogen**.

- **Schulden erlaubt:** der Münz-Saldo darf dadurch **negativ** werden und blockt dann den Shop-Kauf
  (`insufficient_coins`), bis das Kind wieder verdient **oder der Vater Münzen verschenkt** (§7).
- **Idempotent** je Position/Periode über `PositionGoalPenalty` (Unique-Index `(PlanPositionId, PeriodKey)`,
  das negative Spiegelbild von `PositionGoalReward` → nie doppelt bestraft).
- **Kein Scheduler:** die App rechnet **faul** an POST-Nahtstellen nach — beim **Kind-Login** (`auth/child`)
  und beim **Shop-Kauf** (vor der Deckungsprüfung, also nicht durch „schnell kaufen" umgehbar).
  Rückblick höchstens 14 Tage.
- **Fairness:** kein Malus für Perioden, in denen der Plan **inaktiv** oder **außerhalb des Datumsfensters**
  war (der Vater hatte ihn aus → es durfte gar nicht gelernt werden), und keiner vor dem **ersten eigenen Spieltag**
  des Kindes im Plan (erste eigene Antwort in einer Übungsrunde oder eigener Test; Runden und Tests des Vaters zählen nicht – B-535).
  Ab diesem Tag zählt jede Pflichtposition, auch eine nie geöffnete; eine später angelegte erst ab ihrem Anlegen.
- Default `penaltyCoins=0` → reine Belohnung (bisheriges Verhalten). Der Malus ist **opt-in pro Position**.

Der Malus wohnt bewusst am **Pflichtziel (Münzen = reale Privilegien)** und **nicht** am Missions-System
(§5, Gems = Kosmetik) — nur so trifft die Konsequenz spürbar.

---

## 3. Die Basispunkte-Formel

```text
basis = isNew  ?  newContentPoints                         // erster gewerteter Treffer → „neuer Stoff zählt am meisten"
                            :  max(2, 8 − box)             // Wiederholung: je höher die Box, desto weniger

Base  = round(basis × Zeitfenster-Multiplikator)
```

- `isNew`: der Inhalt hat seinen Neu-Bonus noch nicht bekommen (`PositionItemProgress.NewBonusPaidAt` leer, B-535).
  Gezahlt wird er genau einmal, beim **ersten richtigen gewerteten** Treffer – Kennenlernen und Selbsteinschätzung
  zählen nicht, ein falscher erster Versuch lässt ihn für später stehen.
- `box` ist der Zustand **vor** dem Aufstieg.
- Wiederholungs-Staffel `max(2, 8−box)`: Box 1→7, Box 2→6, Box 3→5, Box 4→4, Box 5→3, ab Box 6→2.

### Zeitfenster-Multiplikator

Der Multiplikator hängt an der **Server-Uhrzeit** der Antwort. Fenster kommen aus **zwei** Quellen:

1. **global** aus der Konfiguration (`Scoring:TimeSlots` in `appsettings.json` — seit dem DB-Umbau keine
   Tabelle mehr):

   | Fenster | Zeit | Multiplikator |
   | --- | --- | --- |
   | Vormittag | 08:00–12:00 | ×1.5 |
   | Nachmittag | 12:00–18:00 | ×1.0 |
   | Nach der Schule | 14:00–16:00 | ×1.5 (beginnt später als „Nachmittag“, gewinnt also) |
   | Abend | 18:00–21:00 | ×0.8 |

2. **je Pflicht** an der `PlanPosition` (`timeSlots`, vom Vater im Positions-Formular gesetzt) — der
   „Hausaufgaben-Faktor 13–15 Uhr". Träger ist die **Position**, nicht das Kind: „zwischen 13 und 15" ist
   eine Aussage über *diese* Aufgabe, abendliches Vokabelüben bleibt unberührt.

Beide Quellen bilden **eine** Liste; ein Positions-Fenster ersetzt die globalen also nicht, und Faktoren
werden **nie** multipliziert. Überlappung ist erlaubt, die Auswahl trotzdem bestimmt: das **engste**
(am spätesten beginnende) Fenster gewinnt, bei Gleichstand das früher endende. Außerhalb aller Fenster: ×1.0.
`Scoring:TimeSlotsEnabled=false` liefert ×1.0 — und schaltet damit auch die Positions-Fenster ab (die
Test-Suite läuft so, sonst hinge die eingecheckte Doku an der Uhrzeit des Laufs).

---

## 4. Ereignis-Boni

### Combo (Treffer in Folge)

Serverseitig gezählte richtige Antworten in Folge derselben Sitzung. Alle `comboThreshold` Treffer
gibt es einen **eskalierenden** Bonus:

```text
comboBonus = (combo > 0 && combo % comboThreshold == 0)
             ?  comboBonusPoints × (combo / comboThreshold)    // 1., 2., 3. Meilenstein → ×1, ×2, ×3
             :  0
```

Beispiel bei `comboThreshold=5, comboBonusPoints=5`: beim 5. Treffer +5, beim 10. +10, beim 15. +15 …
`comboThreshold=0` oder `comboBonusPoints=0` → Combo aus.

### Schnelle Antwort (Speed)

```text
speedBonus = (speedThresholdSeconds > 0 && speedBonusPoints > 0
              && 1.0s ≤ gemessene Zeit ≤ speedThresholdSeconds)
             ?  speedBonusPoints : 0
```

Die Zeit misst der Server als Abstand zur letzten Antwort derselben Sitzung. Die **Untergrenze von 1 s**
verhindert Punkte-Farming durch Doppel-Klicks. Bei der ersten Karte einer Sitzung gibt es keinen Speed-Bonus.

### Rechenbeispiel

Plan: `newContentPoints=12, comboThreshold=5, comboBonusPoints=5, speedThresholdSeconds=8, speedBonusPoints=3`.
Kind beantwortet **die 5. Karte in Folge richtig**, es ist ein **neuer Inhalt**, um **10:00 Uhr**
(Vormittag ×1.5), **4 s** nach der letzten Antwort:

```text
Base  = round(12 × 1.5) = 18   (PointKind.Base)
Combo = 5 × (5/5) = 5          (PointKind.Combo, 5. Meilenstein)
Speed = 3                      (PointKind.Speed, 4s liegt in [1,8])
──────────────────────────────
Summe = 26 Punkte in 3 Buchungen
```

Die `ReviewOutcome`-Antwort meldet `{ wasCorrect, expected, awarded (=Base), box, dueOn, combo, comboBonus, speedBonus, next, done }`
— `next` ist die nächste Karte der Sitzung (oder `null`), `done` meldet das Sitzungsende.

---

## 5. Missionen & Auszeichnungen

Eine Motivations-Ebene **über** den Einzel-Boni. Beide sind **pro Kind vom Vater konfigurierbar**,
messen dieselben serverseitigen Metriken und belohnen **idempotent** (kein Client-Vertrauen).

### Fortschritts-Metriken (`ProgressMetric`)

| Metrik | Zählt |
| --- | --- |
| `NewWords` | neu eingeführte Inhalte |
| `CorrectReviews` | richtige Leitner-Wiederholungen |
| `TestsPassed` | bestandene Abschlusstests |
| `MinutesPracticed` | geübte Minuten |
| `DaysComplete` | vollständig geschaffte Tage |
| `StreakDays` | aktuelle Serie vollständiger Tage in Folge |

### Missionen (zeitgebundene, wiederkehrende Ziele)

`period` ∈ `Daily | Weekly | OneOff`. Erreicht das Kind im Zeitraum die `target`-Marke der `metric`,
gibt es **einmal je Zeitraum** `rewardPoints`.

```http
POST   /api/v1/supervisor/children/{childId}/missions
{ "title": "Wochenziel: 3 Tests bestehen", "metric": "TestsPassed", "target": 3, "period": "Weekly", "rewardPoints": 30 }

GET    /api/v1/supervisor/children/{childId}/missions        // Definitionen (Vater)
PATCH  /api/v1/supervisor/children/{childId}/missions/{id}    { "target": 4, "rewardPoints": 40, "active": true }
DELETE /api/v1/supervisor/children/{childId}/missions/{id}
```

### Auszeichnungen (permanente Badges)

Ab `threshold` der `metric` (lebenslang bzw. aktuelle Serie) einmalig verliehen — mit Emoji-Icon und
optionaler Punkte-Belohnung.

```http
POST /api/v1/supervisor/children/{childId}/achievements
{ "title": "Wortschatz-Sammler", "icon": "📚", "metric": "NewWords", "threshold": 100, "rewardPoints": 50 }
```

### Wann wird ausgewertet?

`GamificationService.EvaluateAndAwardAsync` läuft **nach jeder gewerteten Wiederholung** und beim
Abruf der Sohn-Sicht (`GET /api/v1/student/me/missions|achievements`) — Belohnungen fließen beim Spielen, nicht
erst beim Ansehen. Sinnvolle Vorlagen werden pro Kind geseedet (frei editier-/löschbar).

**Sohn-Sicht** (mit Fortschritt, jeweils paginiert + Einzelansicht `…/{id}`): `GET /api/v1/student/me/missions` →
`{ id, title, metric, period, target, current, completed, rewardPoints }`; `GET /api/v1/student/me/achievements` →
`{ id, title, icon, metric, threshold, current, earned, earnedAt, rewardPoints }`.

---

## 6. Bonus je Kind/Übung steuern

Zwei Wege, die Motivation gezielt hochzudrehen (z. B. Grammatik-Bonus für ein lustloses Kind):

1. **Pro Position** — die Bonus-Felder (`comboThreshold`, `comboBonusPoints`, `speedThresholdSeconds`,
   `speedBonusPoints`, `newContentPoints`, `pointsGoalMet`) sowie der **Münz-Malus** `penaltyCoins`
   (0 = aus, siehe §2) jederzeit per
   `PATCH /api/v1/supervisor/study-plans/{planId}/positions/{positionId}` anpassen. Das Bonus-System ist damit
   kind- und übungsindividuell.
2. **Bonus-Vorschlag an einer Katalog-Übung** (`SuggestedBonus`) — dient nur als Vorlage: beim
   Anlegen einer Position werden die Werte **einmal** in die Position übernommen. Spätere Änderungen
   an der Übung wirken **nicht** rückwirkend auf bestehende Positionen.

```jsonc
// SuggestedBonus (an der Exercise, siehe 03 · Übungstypen)
"suggestedBonus": { "comboThreshold": 3, "comboBonusPoints": 5,
                    "speedThresholdSeconds": 8, "speedBonusPoints": 3, "newContentPoints": 12 }
```

---

## 7. Ausgeben: Skins und Familien-Shop

Die Kehrseite des Verdienens — zwei getrennte Kreisläufe (💎 Gems → Skins, 🪙 Münzen → Familien-Shop).

> **Hinweis:** Das früher hier beschriebene separate **Angebots**-System (`Reward`/`RewardRedemption`,
> Direktkauf mit Vater-Erfüllung) wurde **entfernt** — der **Familien-Shop** deckt es vollständig ab und ist
> der **einzige Münz-Ausgabeweg**. Einen `PointKind.Reward` gibt es nicht mehr.

### Skins (💎 Gems, sofortiger Kauf)

Kosmetische Charaktere, server-autoritativer Besitz. Kosten in `SkinCatalog` (Backend =
Quelle der Wahrheit). Kauf bucht **Gems** ab (`PointKind.SkinPurchase`), rüstet direkt aus und erhöht
`Child.ConcurrencyStamp` → paralleler Doppelklick scheitert mit 409 statt doppelt abzubuchen.

```http
GET  /api/v1/student/me/skins                 // { gems, selected, owned }
POST /api/v1/student/me/skins/{skinId}/purchase   // Gems abbuchen + ausrüsten
POST /api/v1/student/me/skins/{skinId}/equip      // bereits besessenen Skin auswählen
```

### Familien-Shop (🪙 Münzen + 💎 Gems, Inventar + Aktivierungsanfrage)

Der **Familien-Shop** ist der Münz-Ausgabeweg für reale Belohnungen: Der Vater pflegt einen
**Artikel-Katalog** (`ShopArticle`) mit Eigenschaften wie Einheit (`UnitType`: Minute, Stunde, Stück, …)
und Kategorie (`ActionType`: TV, Zocken, Süßigkeit, Ausflug, …). Je Artikel können mehrere
**Angebote** (`ShopListing`) mit eigenem Preis (Münzen **und/oder** Gems), Menge pro Kauf und Bestand
definiert werden. Bestand kann sich automatisch auffüllen (`ShopRefillKind`: None / Once / Daily /
TwiceDaily / Weekly).

Ablauf (Logik in [`ShopService`](../backend/Pugling.Api/Services/Shared/ShopService.cs)):

1. **Sohn kauft ein Angebot** — Münzen (`PointKind.ShopCoins`) und Gems (`PointKind.ShopGems`) sofort
   abgebucht, Bestand des Listings reduziert, **aggregiertes Inventar** (`ChildInventory`) für den
   Artikel um `UnitsPerPurchase` erhöht. ConcurrencyStamp verhindert Doppelkäufe.
2. **Sohn stellt Aktivierungsanfrage** (`ActivationRequest`) — möchte `quantity` Einheiten
   tatsächlich verbrauchen (z. B. „Ich will jetzt 30 min Fernsehen"). Status: `Pending`.
3. **Vater genehmigt** (`Approved`) — Inventar entsprechend reduziert; oder **lehnt ab** (`Rejected`) —
   Inventar bleibt unverändert.
4. **Vater storniert** einen offenen Kauf (`cancel`) — Münzen/Gems erstattet, Inventar reduziert.

```http
# Vater — Artikel-Katalog
GET    /api/v1/supervisor/shop/articles
POST   /api/v1/supervisor/shop/articles   { "articleNumber":"TV-001","title":"Fernsehen","unitType":"Minute","actionType":"TV" }
PATCH  /api/v1/supervisor/shop/articles/{articleId}
DELETE /api/v1/supervisor/shop/articles/{articleId}

# Vater — Angebote je Artikel
GET    /api/v1/supervisor/shop/articles/{articleId}/listings
POST   /api/v1/supervisor/shop/articles/{articleId}/listings
       { "coinPrice":120,"gemPrice":30,"unitsPerPurchase":30,"currentStock":5,"maxStock":5,
         "refillKind":"Weekly","refillDayOfWeek":"Monday" }
PATCH  /api/v1/supervisor/shop/articles/{articleId}/listings/{listingId}
DELETE /api/v1/supervisor/shop/articles/{articleId}/listings/{listingId}

# Vater — Kind-Inventar, Kaufhistorie & Aktivierungsanfragen
GET    /api/v1/supervisor/children/{childId}/shop/inventory
GET    /api/v1/supervisor/children/{childId}/shop/purchases[?status=Owned]
POST   /api/v1/supervisor/children/{childId}/shop/purchases/{purchaseId}/cancel
GET    /api/v1/supervisor/children/{childId}/shop/activations[?status=Pending]
POST   /api/v1/supervisor/children/{childId}/shop/activations/{requestId}/approve
POST   /api/v1/supervisor/children/{childId}/shop/activations/{requestId}/reject

# Sohn — Shop-Übersicht, Kaufen & Aktivieren
GET    /api/v1/student/me/shop            // { coins, gems, available[], inventory[], purchases[] }
GET    /api/v1/student/me/shop/inventory[?skip=&take=]          // eigener Bestand (paginiert; Gegenstück zum activate-POST)
POST   /api/v1/student/me/shop/listings/{listingId}/purchase
POST   /api/v1/student/me/shop/inventory/{articleId}/activate   { "quantity": 30 }
GET    /api/v1/student/me/shop/activations[?status=Pending]
```

### Verschenken und Einziehen (Vater → Kind, 🪙 Münzen **oder** 💎 Gems)

Die manuelle Vater-Buchung `POST /api/v1/supervisor/children/{childId}/points` nimmt neben `amount`
(positiv = verschenken, negativ = einziehen) und `reason` eine **`currency`**:

```http
POST /api/v1/supervisor/children/{childId}/points
{ "amount": 50, "reason": "Zimmer aufgeräumt", "currency": "Coins" }       // → PointKind.Manual
{ "amount": 20, "reason": "Extra fürs Vorlesen", "currency": "Gems" }      // → PointKind.ManualGems
{ "amount": -30, "reason": "Handy ohne Freigabe", "currency": "Coins" }   // Einzug → PointKind.Manual, negativ
```

Seit B-1302 gelten zwei Grenzen: `amount` darf nicht `0` sein und liegt zwischen **−1000 und 1000** je Buchung
(ein Tippfehler mit einer Null zu viel soll weder ein Vermögen verschenken noch einziehen), und ein **Einzug braucht
einen Grund** – das Kind liest ihn in seinem Verlauf, ohne Grund sähe er dort wie ein Geschenk aus. Beides beantwortet
der Server mit `400 validation_error`. Ein Einzug darf das Konto **ins Minus** führen; er bumpt wie jeder abbuchende
Pfad den `ConcurrencyStamp` des Kindes, ein gleichzeitiger Kauf endet dann mit `409 concurrency_conflict`.

So kann der Vater auch **Gems verschenken** (ging vorher nicht — Münzen konnte er schon immer manuell buchen).
Zweck: **Belohnung außerhalb der App** *und* das **Druckventil gegen die Malus-Schulden-Todesspirale** (§2) —
zu hohe Schulden töten die Motivation, also kann der Vater sie gezielt ausgleichen. Der **Einzug** ist das
Gegenstück ohne Lernbezug: der Vater nimmt Münzen zurück, etwa für Gerätezeit ohne Freigabe. Im Frontend sitzt beides
als Formular „Verschenken oder einziehen" unter `/vater/konto` (`VaterKonto.tsx`, Umschalter „Verschenken / Einziehen",
beim Einziehen Grund Pflicht und eine Rückfrage), inkl. Hinweis bei negativem Münzsaldo.

> **Merke:** Der Familien-Shop bleibt der einzige Weg, auf dem der **Sohn** Münzen *ausgibt*. Daneben gibt es
> drei vater-getriebene Münz-Bewegungen: der **Malus** zieht Münzen ab (§2), das **Verschenken** gibt welche dazu, das
> **Einziehen** nimmt welche zurück.

---

## 8. Bewusst offen

- **Mehrere Zeitfenster je Position** — die Ablage ist eine Liste, das Formular stellt eines ein (§3).
- **Dauer-Bonus** als eskalierender Sitzungs-Bonus — kein eigener `PointKind`, heute über
  `MinutesPracticed`-Missionen abgebildet.

Codeanker: [`ScoringService`](../backend/Pugling.Api/Services/Shared/ScoringService.cs),
[`PositionProgressService`](../backend/Pugling.Api/Services/Shared/PositionProgressService.cs),
[`GamificationService`](../backend/Pugling.Api/Services/Shared/GamificationService.cs),
[`ShopService`](../backend/Pugling.Api/Services/Shared/ShopService.cs).
