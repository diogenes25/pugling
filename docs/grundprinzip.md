---
tags: [typ/konzept, bereich/doku, rolle/creator, rolle/supervisor, rolle/student]
aliases: [Grundprinzip, Grundkonzept, Schulbegleiter, Drei-Ebenen-Modell, Creator-Supervisor-Student]
---

# Grundprinzip von Pugling

Pugling ist ein **Schulbegleiter**: Die App sorgt dafür, dass ein Kind jeden Tag das Richtige für die Schule
tut, und dass der Vater sieht, ob es lernt und im Stoff mitkommt. Neu gefasst am 2026-12-03, weil sich die
Grundidee über die Monate verschoben hat – von der Lern-App mit handgebauten Lehrplänen zum Begleiter, der
sich am echten Schulalltag ausrichtet.

← [Zurück zum Wiki-Index](../README.md) · Technische Landkarte: [wiki/01 · Überblick & Architektur](../wiki/01-ueberblick-architektur.md) ·
Richtungsentscheidung vom 2026-11-19: [leitbild-privatlehrer.md](leitbild-privatlehrer.md)

---

## Die Idee in einem Absatz

Das Kind bekommt **jeden Tag** eine überschaubare Menge Aufgaben, die zum **aktuellen Schulstoff** passen: Der
Stoff kommt aus den eingescannten Lehrbüchern, die Termine aus den Klassenarbeiten, die Hausaufgaben aus
WebUntis. Ein **Planer** legt daraus täglich je Kind und Fach neu fest, was heute dran ist – abhängig davon,
was das Kind schon kann und was bis zur nächsten Arbeit noch fehlt. Wer seine Pflicht erfüllt, verdient
**Münzen** für den Familien-Shop; wer sie verpasst, verliert welche. Der **Vater plant nicht mehr selbst**: Er
sieht zu, nimmt ab und belohnt.

## Wie sich die Idee entwickelt hat

| Schritt | Grundidee | Was davon bleibt |
| --- | --- | --- |
| 1 · Lernrhythmus | Jeden Tag ein paar Übungen, damit das Kind in einen Rhythmus kommt (Leitner, Punkte) | die tägliche Pflicht als Kern |
| 2 · Schulstoff | Übungen zum aktuellen Thema; der Creator erzeugt sie, später aus den eingescannten Lehrbüchern mit deren Stoff und Übungsarten | der Katalog je Buch und Unit |
| 3 · Privatlehrer | Kein einmalig erstellter Lernpfad mehr: täglich ein neuer Plan aus Klausurterminen, Hausaufgaben und Lernstand, individuell je Kind | der Tagesplaner |
| 4 · Schulbegleiter | Hausaufgabenkontrolle über WebUntis, Vater als Aufsicht, Shop und Münzen als Antrieb, Turmspiel als Spielvariante | das heutige Produkt |

Verworfen ist damit der **feste, vom Vater von Hand gebaute Lehrplan** als Normalweg. Die Werkzeuge dafür
gibt es in der API weiter (siehe „Drei Ebenen"), sie sind aber Eingriff und Ausnahme, nicht der Alltag.

---

## Die fünf Bausteine

### 1 · Tägliche Pflicht

Jeden Tag wird etwas getan – das ist der älteste und wichtigste Gedanke. Eine verpasste Pflicht kostet
Münzen (`PenaltyCoins`), bleibt als Nacharbeit stehen und bricht die Serie. Ein Plan, der jeden Tag neu
entsteht, darf das nicht aufweichen und nicht unfair machen.

### 2 · Stoff aus der Schule

Die Lehrbücher der Kinder sind aus Fotos aufbereitet und liegen als Katalog vor
(`TextbookSeries → SeriesUnit → Exercise`). Der Creator – ein Mensch oder der KI-Creator – baut Übungen in
den Themen **und Übungsarten** des Buchs, wo vorhanden auch nach den Arbeitsblättern. Geübt wird also das,
was in der Schule gerade dran ist, in der Form, in der es dort abgefragt wird.

### 3 · Täglicher Plan je Kind und Fach

Der Planer erzeugt jeden Tag die Aufgaben aus drei Quellen:

- **Termine:** eingetragene Klassenarbeiten und ihr Stoff.
- **Schulalltag:** die Hausaufgaben aus WebUntis, künftig der Stundenplan.
- **Lernstand:** was das Kind schon beherrscht, was fällig ist, wo es Fehler macht.

Ziel ist die bestmögliche Vorbereitung auf die nächste Arbeit; ohne Termin läuft ein freier Plan, damit das
Kind im Stoff bleibt.

### 4 · Hausaufgabenkontrolle

Was die Schule aufgibt, taucht in Pugling als Tagesaufgabe auf. Deckt Pugling das Thema ab, wird dort geübt
und gemessen. Deckt Pugling es nicht ab, gibt das Kind mindestens eine **Rückmeldung** („erledigt"), auf
Wunsch mit einem **Foto** des Hefts, das der Vater abnimmt.

### 5 · Motivation

Münzen fürs Lernen (Familien-Shop: Spielzeit, Taschengeld), Gems aus Boni (Skins), dazu Auszeichnungen,
Missionen, Truhe und Serie. Das **Turmspiel** ist die Spielvariante desselben Lernstoffs. Reale Belohnungen
löst der Vater außerhalb der App ein – die App hält nur Vertrag und Kontostand.

---

## Wer was tut

| Wer | Aufgabe |
| --- | --- |
| **Kind** | Erledigt die Tagesaufgaben, bestätigt Hausaufgaben, verdient Münzen und gibt sie im Shop aus. |
| **Planer / Privatlehrer** | Legt täglich je Fach fest, was dran ist; wertet den Lernstand aus. |
| **Creator** (Mensch oder KI) | Liefert den Stoff: Bücher aufbereiten, Übungen bauen. |
| **Vater** | **Aufsicht und Belohnung:** sieht, ob und was das Kind lernt und ob es mitkommt; nimmt Hausaufgaben ab; füllt den Shop und löst ein. Er richtet ein (Bücher, Schulzugang, Klassenarbeiten), baut aber keine Tagespläne. |

> **Entschieden vom Vater am 2026-12-03:** (a) Der Vater ist **Aufsicht**, nicht Planer – mehr als „nur
> Belohnung" im Leitbild, weniger als „steuert" im alten Grundprinzip. (b) Der **Malus bleibt Kernidee**:
> Pugling motiviert mit Münzen *und* erzwingt mit ihrem Verlust.

---

## Die drei Ebenen (Schnitt von API und Code)

Unabhängig von der Produktidee ist die API in drei **Rollen** geschnitten, entkoppelt vom Login. Dieser
Schnitt gilt unverändert.

| Ebene | Verantwortet | Route |
| --- | --- | --- |
| **Creator** | Inhalt: Fächer, Lehrwerk-Reihen und Units, typisierte Übungen, Vokabelspeicher. **Kindneutral** – die Übung kennt kein Kind, kein Ziel, keine Punkte.[^1] | `api/v1/creator/…` |
| **Supervisor** | Alles am Kind: Lehrpläne und Positionen mit Pflichtziel und Punkten, Klassenarbeiten, Schulzugang, Hausaufgaben, Shop, Auswertung. | `api/v1/supervisor/…` |
| **Student** | Lernen: Tagesaufgaben spielen, Abschlusstests, eigener Fortschritt, Shop. | `api/v1/student/…` |

Fachlich gilt weiter **Inhalt ≠ Lehrplan**: Dieselbe Creator-Übung kann in beliebig vielen Plänen stecken,
jeweils mit eigenem Ziel. Ein `StudyPlan` ist ein Container aus `PlanPosition`s; der Planer wählt täglich
aus ihnen aus, statt dass das Kind sie der Reihe nach abarbeitet. Der Vater ist zugleich Creator und
Supervisor (ein Token, beide Ebenen); daneben gibt es das reine **Lehrer-Konto** ohne Betreuungsauftrag.

Die Bibliothek ist für alle Creator lesbar; ändern darf nur ein Owner, über **RWX-Grants** lässt sich
Mit-Pflege oder das Zuweisen gezielt freigeben.

[^1]: Gilt für die Katalog-**Entität** (`Exercise` trägt keine `ChildId`) — nicht uneingeschränkt für den
    Creator-**Arbeitsplatz**: `GET creator/profiles/match?childId=` liest bewusst kindbezogen und ist
    ownership-geprüft. Die fachliche Neuverhandlung dieses Grenzfalls ist
    [B-46](backlog/B-46-interessenbasierte-uebungen.md) zugewiesen.

## Technische Umsetzung (Kurzabriss)

- **Identität ≠ Rolle:** `Account` (Login + PIN-Hash) → `AccountProfile[]` (`Role` → `Adult`/`Child`-Profil).
  Das JWT trägt `aid` und **mehrere** Rollen-Claims; `AuthAccess` prüft Eigentum OR-verknüpft je Rolle.
- **Ein Student, mehrere Supervisor:** `SupervisorLink` (Supervisor ⇢ Student). Das Wallet ist gemeinsam,
  die Einlösung **ausstellergebunden** (`SupervisorId`-Momentaufnahme auf Kauf und Aktivierung).
- **Der Server entscheidet:** ob ein Ziel erreicht ist, wie viele Punkte fließen und was heute dran ist –
  das Kind kann sich nichts selbst gutschreiben.
- **API nach Ebenen** (`ApiRoutes.Creator/Supervisor/Student`); das Präfix ist Taxonomie, nicht die
  Auth-Wand – einzelne Routen sind bewusst dual.

---

## Was vom Konzept schon trägt

Stand 2026-12-03 laut [Backlog](backlog/INDEX.md); maßgeblich bleibt der Index, nicht diese Tabelle.

| Baustein | Stand |
| --- | --- |
| Tägliche Pflicht, Malus, Nacharbeit, Serie | gebaut |
| Lehrbücher als Katalog, Übungen in Buch-Form | gebaut (vier Bücher) |
| Tagesplaner | gebaut, mit Schattenmodus; Klausur-Vorrang offen ([B-1449](backlog/B-1449-klassenarbeit-vorrang-im-tagesplaner.md)) |
| WebUntis-Hausaufgaben als Tagesaufgabe | gebaut ([B-1260](backlog/B-1260-taeglicher-hausaufgaben-import-aus-webuntis.md)), Abnahme am echten Schulzugang steht aus |
| Hausaufgabe mit Foto | Kern gebaut; Foto-Ablage und Abgabe in der Sohn-App offen ([B-761](backlog/B-761-hausaufgaben-foto-ablage-mit-anmeldung-und-loeschfrist.md), [B-763](backlog/B-763-hausaufgaben-sohn-app-karte-und-foto-abgabe.md)) |
| Automatische Prüfung, ob die fotografierte Hausaufgabe richtig ist | keine Story – bisher nimmt der Vater ab |
| Stundenplan, Vorschau auf morgen | Ideen ([B-1445](backlog/B-1445-stundenplan-aus-webuntis-lesen.md)–[B-1448](backlog/B-1448-hausaufgaben-check-vor-schulbeginn.md)) |
| Notenstufe je Fach | Idee ([B-682](backlog/B-682-notenstufe-je-fach-statt-liga.md)) |
| Shop, Münzen, Gems, Auszeichnungen | gebaut |
| Turmspiel | in Arbeit (`game/`) |

---

**Verwandt:** [leitbild-privatlehrer.md](leitbild-privatlehrer.md) ·
[wiki/01 · Überblick & Architektur](../wiki/01-ueberblick-architektur.md) ·
[wiki/05 · Punkte & Bonus](../wiki/05-punkte-und-bonus.md) ·
[docs/endpunkt-beziehungen.md](endpunkt-beziehungen.md) · [CLAUDE.md](../CLAUDE.md)
