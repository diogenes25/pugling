---
tags: [typ/story, status/abgenommen, bereich/training]
aliases: []
status: abgenommen
prio: P3
art: Aufräumen
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-09-merge.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1610 · Klausurstoff zuerst: Plan- und Bündel-Abfragen je Aufruf sparen

`PositionPlayService.NewContentFirstAsync` stellt je Aufruf eine Plan-Abfrage, eine Klassenarbeits-Abfrage und je Fach eine
Bündel-Abfrage (`ClassTestBundlesInWindowAsync`, B-1563); die Tagesübersicht rechnet die Bündel in
`PositionProgressService.PreparationFirstAsync` ein zweites Mal. Kein Fehler, nur Last: bei mehreren Fächern und Positionen
wächst die Zahl der Abfragen je Seitenaufruf. Vor dem Bau messen, ob es spürbar ist.

## User Story

Als *Entwickler* möchte ich, dass eine Tagesansicht die Klassenarbeiten und ihre Bündel einmal liest statt je Position,
damit die Last eines Seitenaufrufs nicht mit der Zahl der Positionen über der Kartenkappe wächst.

## Ist-Stand am Code (2026-12-12, `main` b38015cb)

Pfade relativ zu `backend/Pugling.Api/`.

- `PositionPlayService.NewContentFirstAsync` (`Services/Shared/PositionPlayService.cs:792`) liest je Aufruf den Plan
  (Kind, Fach) und ruft `ClassTestBundlesInWindowAsync` (`:809`): eine Abfrage der Klassenarbeiten des Kindes, je Fach mit
  Arbeit im Fenster zwei Bündel-Abfragen (`ClassTestBundle.cs:17-23`).
- Aufgerufen wird es aus der Fälligkeit je Position, nur wenn die Kartenkappe schneidet (`:659-660`), und aus dem
  Positions-Test (`Controllers/Student/PositionTestsController.cs:200`).
- Die Tagesansicht ruft die Bündel ein weiteres Mal in `PositionProgressService.PreparationFirstAsync` (`:626`).
- `PositionPlayService` ist je Anfrage registriert (`Program.cs:230`, `AddScoped`), ebenso `PositionProgressService` (`:238`).

## Die echte Lücke

Kein Fehler: dieselbe Antwort wird in einer Anfrage mehrfach aus der DB gelesen. Der Klausurstoff ändert sich innerhalb einer
Lese-Anfrage nicht; ein Schreiber von Klassenarbeiten, Zuordnungen oder Tags (`KlassenarbeitenController`, Tag-Routen) ruft
in derselben Anfrage keine Fälligkeit und keine Tagesansicht (gegrept: kein `PositionPlayService`/`PositionProgressService`
in `Controllers/Supervisor/KlassenarbeitenController.cs` und den Tag-Controllern).

## Entscheidungen (autonom gegrillt, Freigabe 1: `Aufräumen`)

1. **Merken je Anfrage im `PositionPlayService`:** `ClassTestBundlesInWindowAsync` hält sein Ergebnis je (Kind, Tag) für die
   Lebensdauer des Dienstes (eine Anfrage); `NewContentFirstAsync` merkt sich das Fach je Plan. Begründung: beide Leser
   (Fälligkeit, Tagesansicht) gehen schon durch diese eine Methode, das Merken ändert keinen Aufrufer. Kosten: ein Dienst
   mit Zustand – wer in *einer* Anfrage Klausurstoff schreibt und danach liest, sähe den alten Stand; heute gibt es keinen
   solchen Weg (siehe oben). Verworfen: die Bündel als Parameter durch `Due…` reichen (viele Signaturen, Positions-Test
   und Mischrunde müssten mitziehen).
2. **Messen vor und nach dem Umbau** mit einem eingecheckten Messtest (`KlausurstoffAbfragenMessungTests`), der zugleich
   festhält, dass die Klassenarbeits-Abfragen nicht mit den Positionen wachsen.

## Akzeptanzkriterien

1. Eine Tagesansicht mit Klassenarbeit im Fenster liest Klassenarbeits-/Bündel-Tabellen bei einer und bei drei Positionen
   über der Kappe gleich oft. *Rot, wenn jede Position wieder fragt.*
2. Verhalten unverändert: die bestehenden B-1563-Tests (Klausurstoff zuerst, Vorbereitung oben) bleiben grün.

## Schätzung

**S.** Zwei Merk-Felder im Scoped `PositionPlayService` und ein Messtest; kein Vertrag, keine Migration.

## Testweg

Messtest vor/nach (Zahlen im Verlauf), volle Suite.

## Verlauf

- **2026-12-10** — angelegt (Merge-Review der Nachtläufe 2026-12-09, `pugling-reviewer` Fund 5; Spur a).
- **2026-12-11** — gemessen (Nachtlauf a, Wegwerf-Messtest mit `CommandCounter`, nicht eingecheckt): `GET student/children/{id}/today`, je Position 30 fällige Karten über der Kappe von 20. Ohne Arbeit 1 Position **32** Befehle, 3 Positionen **50**; mit Arbeit im Fenster (alle Übungen im Bündel) **37** bzw. **59**. Der Anteil von „Klausurstoff zuerst“ wächst also um **2 Befehle je weiterer Position** (1 Klassenarbeits-, 2 Bündel-Abfragen statt 0) bei einer Grundlast von **9 je Position**; Positionen unter der Kappe fragen gar nicht. Nicht spürbar. **Empfehlung an den Vater: verwerfen** (Aufräumen ohne Nutzen); Status bleibt `idee`, weil Verwerfen eine menschliche Entscheidung ist.
- **2026-12-12** — ausformuliert, autonom gegrillt (Freigabe 1, `Aufräumen`) und geschätzt (Nachtlauf Spur c): S, backend, keine Migration, kein Vertragsbruch.
- **2026-12-12** — gebaut (Nachtlauf Spur c): `PositionPlayService` merkt sich je Anfrage das Fach je Plan und die
  Klausurbündel je (Kind, Tag); Messtest `KlausurstoffAbfragenMessungTests` eingecheckt (gleiches Setup wie am 2026-12-11:
  30 Wörter je Position über der Kappe 20, Arbeit in 3 Tagen, Fenster 7). **Vorher** (Fix per `git apply -R` entfernt, Debug):
  mit Arbeit 1 Position **37** Befehle (davon **7** auf Klassenarbeits-Tabellen), 3 Positionen **59** (**13**); ohne Arbeit
  **32** (3) bzw. **50** (5) – der Test ist dort rot (`Assert.Equal` 7 ≠ 13). **Nachher:** mit Arbeit **34** (4) bzw.
  **48** (4), ohne Arbeit **31** (2) bzw. **45** (2) – grün. Befehl: `dotnet test backend/Pugling.Api.Tests -c Debug
  --filter FullyQualifiedName~KlausurstoffAbfragen --logger "console;verbosity=detailed"`.
- **2026-12-12** — AK 1, eine vs. drei Positionen → `KlausurstoffAbfragenMessungTests.cs` (Fact
  `Klausurstoff_Abfragen_Wachsen_Nicht_Mit_Den_Positionen`), Rückbau des Merkens → rot (gemessen, Zeile oben). AK 2 →
  volle Suite (Zahl im Sitzungslog), die B-1563-Tests liegen darin.
- **2026-12-12** — Mutanten in `Debug` nach dem letzten Edit: P1 (Plan-Merken umgangen, `PositionPlayService.cs:808`) und
  P2 (Bündel-Merken umgangen, `:827`) → je rot an `Klausurstoff_Abfragen_Wachsen_Nicht_Mit_Den_Positionen`. Review
  `pugling-reviewer`: ein 🟡 (Formatierung) behoben. Volle Release-Suite 3554/3554.
- **2026-12-12** — abgenommen. Kein Rollengang mit Wirkung: reines Aufräumen ohne sichtbares Verhalten; die drei Rollen
  sind Regressionszeugen über die grüne Suite (B-1563-Tests darin) und die E2E `klassenarbeit-countdown.spec.ts`.
