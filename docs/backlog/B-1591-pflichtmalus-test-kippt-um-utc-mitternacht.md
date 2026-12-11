---
tags: [typ/story, status/abgenommen, bereich/test]
aliases: [Malus-Test kippt um UTC-Mitternacht]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-09-c.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1591 · `PflichtMalusTests` kippt, wenn der Test über UTC-Mitternacht läuft

Gesehen in der vollen Suite im Nachtlauf c am 2026-12-10, Lauf von 23:41 bis 00:03 UTC. Diese Arbeit hat den Test nicht berührt.

## Ist-Stand am Code

- `GerissenePflicht_ZiehtMuenzMalusAb_ErlaubtSchuld_UndIstIdempotent` (`backend/Pugling.Api.Tests/PflichtMalusTests.cs`) legt den
  Plan auf `heute − 2` (UTC) an. Gleich danach rechnet der Kind-Login die geschlossenen Tage ab.
- Lief der Test kurz vor Mitternacht UTC, schloss beim Login ein dritter Tag: erwartet `-40`, gemessen `-90` (60 − 3 × 50).
  Allein wiederholt war er grün (23/23).
- Ursache (geprüft 2026-12-10, Spur b): zwei Uhren. Der Test nimmt „heute“ aus `DateTime.UtcNow`, der Server aus
  `TestClock` (`PuglingWebAppFactory.Clock`, standardmäßig durchgereicht). Elf der dreizehn Fälle der Klasse lesen
  „heute“ so; die zwei übrigen (Geschenke des Vaters) kennen kein Datum.
- Nachgestellt: im alten Test vor dem Kind-Login `factory.Clock.FreezeAt(morgen 00:00:01 UTC)` eingespritzt → erwartet
  `-40`, gemessen **`-90`**.

## Entscheidungen

1. **Die Klasse friert die Uhr des Hosts je Fall und liest „heute“ daraus** (`FrozenToday()`), alle elf Fälle.
   Begründung: dann gibt es nur eine Uhr, und sie steht – kein Tag kann zwischen Anlage und Abrechnung schließen.
   `TestClock.FreezeNow` ist genau dafür da, und die Fixture gehört nur dieser Klasse. Kosten: keine; die Fälle messen
   keine Sekunden.
2. **Andere Klassen mit `DateTime.UtcNow` für „heute“ bleiben**, wie sie sind. Begründung: kein dort beobachteter Kipp,
   und die Form ist verbreitet (eigene Story, falls einer kippt). Kosten: dasselbe Risiko anderswo bleibt.

## Akzeptanzkriterien

1. Der Fall bucht zwei Malus, auch wenn der Lauf über Mitternacht UTC geht. *Rot, wenn* der Test „heute“ aus einer anderen
   Uhr liest als der Server und zwischen beiden ein Tag schließt (Probe: Sprung der Host-Uhr auf den nächsten Tag
   → `-90`).
2. Alle dreizehn Fälle der Klasse bleiben grün.

## Schätzung

- **Größe S**, `wo: backend` (nur Test), keine Migration, kein Vertragsbruch.
- **Testweg:** `PflichtMalusTests` allein und in der vollen Suite.

## Verlauf

- **2026-12-10** — angelegt im Nachtlauf c (Fund in der vollen Suite, nicht im Increment).
- **2026-12-10** — Spur b ([Protokoll](../pm-sitzung-2026-12-10-b.md)): Ursache am Code bestätigt, Probe gemessen (erwartet
  `-40`, gemessen `-90`), allein gegrillt und geschätzt; gebaut (`FrozenToday()` in elf Fällen).
- **2026-12-11** — AK 1: rote Probe am alten Stand (Uhrsprung) `-90` statt `-40`; nach dem Fix liest der Test „heute“
  aus derselben stehenden Uhr. M12 (die Uhr auf morgen 00:00:01 UTC gefroren statt jetzt) → **grün wie erwartet**: Test und
  Server sehen auch dann denselben Tag. Eine Mutante „ohne Einfrieren“ fällt nur über Mitternacht – sie ist mit dieser
  Probe nicht messbar, darum Absichtserklärung. AK 2 → `PflichtMalusTests` 13/13 grün. Mutanten-Probe (`.claude/scripts/mutant-probe.py`, Debug, nach dem letzten Code-Edit, Stand `dea48efb` + Arbeitsbaum, 2026-12-11 00:41; Grundlinie nach dem Zurückspielen grün). `pugling-reviewer`: die
  gefrorene Uhr bleibt in der Klassen-Fixture, kein Fall braucht laufende Zeit.
- **2026-12-11** — abgenommen (Spur b, Sprint 1). Volle Suite Endstand `dotnet test Pugling.sln -c Release` 3483/3484, der eine Fall `ContractDocumentTests.Vertragsdokument_TraegtKeinQuelltextFormat` lief unter Last nach 3 min in ein `TaskCanceled` (Abruf des Vertragsdokuments, nicht im Diff) und war allein wiederholt grün (3/3, `exit=0`); vor den 🟢-Nachbesserungen 3484/3484 (`exit=0`).
