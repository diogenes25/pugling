---
tags: [typ/story, status/abgenommen, bereich/gamification, rolle/student]
aliases: [Feier schneidet Meilenstein ab]
status: abgenommen
prio: P3
art: Defekt
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-merge.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-221]
wartet_auf: ""
nachgeschaut: ""
---

# B-1773 · Eine kleine Feier schneidet einen laufenden Meilenstein ab

`Celebration.tsx` (~Z. 59–64, 97–108): Nur Meilenstein-nach-Meilenstein wird gereiht (B-221); `small` und `encourage` rufen `show()` direkt. Ein Abzeichen oder eine Leiterstufe, die gerade gefeiert wird und schon als gesehen markiert ist, verschwindet dann für immer – etwa wenn das Kind innerhalb von ~2,5 s von „Erfolge“ zum Üben wechselt und richtig antwortet. Kleines Fenster. Vorschlag: einen unterbrochenen Meilenstein vorn wieder einreihen.

## User Story

Als Sohn möchte ich jedes neue Abzeichen und jede Leiterstufe ganz gefeiert sehen, auch wenn ich gleich danach eine
Frage richtig beantworte, damit mir kein Erfolg still verloren geht.

## Ist-Stand am Code

- `frontend/src/components/Celebration.tsx:37`: Meilensteine sind `medium` und `big`.
- `celebrate` reiht einen Meilenstein nur hinter einen laufenden Meilenstein (`:84–87`); alles andere ruft `show()`
  sofort (`:88`), `encourage` immer (`:100`).
- `show()` ersetzt die laufende Feier ohne Rücksicht (`:58–62`) und löscht deren Zeitgeber; die verdrängte Feier kommt
  nie wieder.
- Die Panels markieren vor dem Feiern als gesehen (Kommentar `:54–55`; `GamificationPanels.tsx:95`, `:173`): ein
  verdrängtes Abzeichen wird beim nächsten Laden nicht noch einmal gefeiert.
- Kleine Feiern: richtige Antwort im Üben (`SohnPractice.tsx:315`), Münzen aus Bonus/Mischrunde (`SohnBonus.tsx:257`,
  `SohnMischrunde.tsx:143`), nicht bestandener Test (`SohnTest.tsx:120`); `encourage` bei falscher Antwort.

## Die echte Lücke

Wie in der Notiz. Dazu ein zweiter, kleinerer Fall: kommt während der kleinen Feier ein neuer Meilenstein, liefe er vor
dem verdrängten – die Reihenfolge der Erfolge kippte.

## Offene Punkte

1. ~~Kleine Feier warten lassen, verwerfen oder den Meilenstein wieder einreihen?~~ → Entscheidung 1.

## Entscheidungen

1. **Die kleine Feier (und `encourage`) läuft sofort; ein dadurch unterbrochener Meilenstein kommt vorn wieder in die
   Reihe und läuft danach noch einmal ganz.** Begründung: die kleine Feier ist die Rückmeldung auf die gerade gegebene
   Antwort – warten ließe sie bis zu 10 s hinter einer Animation hängen, verwerfen nähme dem Kind die Rückmeldung. Kosten:
   der Meilenstein beginnt nach der Unterbrechung von vorn (Ton und Animation ein zweites Mal).
2. **Steht ein Meilenstein in der Reihe, reiht sich ein neuer Meilenstein dahinter**, auch wenn gerade eine kleine Feier
   läuft – die Erfolge kommen in der Reihenfolge, in der sie eintrafen.

## Akzeptanzkriterien

1. Ein Meilenstein läuft, eine kleine Feier kommt: die kleine Feier ist sofort zu sehen, danach der Meilenstein noch
   einmal; danach ist die Ebene leer.
2. Dasselbe mit `encourage`.
3. Ein Meilenstein A läuft, eine kleine Feier unterbricht, während sie läuft kommt Meilenstein B: Reihenfolge klein → A →
   B.
4. Ohne laufenden Meilenstein ändert sich nichts (bestehende Tests in `Celebration.test.tsx` grün).

## Schätzung

**Größe: XS** — zwei Bedingungen in `useCelebration`. Testweg: Vitest mit Fake-Timern in `Celebration.test.tsx`;
Rollengang: Komponententest ist der Beleg (Zeitfenster von Sekunden ist in einer E2E nicht stabil zu treffen), das
Gefühl („stört das zweite Abspielen?“) bleibt beim Menschen.

## Verlauf

- **2026-12-12** — angelegt im Review des Merges der Nachtläufe a–d ([Protokoll](../pm-sitzung-2026-12-12-merge.md)), nur am Code gelesen.
- **2026-12-12** — Nachtlauf b ([Protokoll](../pm-sitzung-2026-12-13-b.md)): ausformuliert gegen den Code (zweiter
  Fall: Reihenfolge), autonom gegrillt (Defekt, Freigabe 1), Entscheidungen 1–2; geschätzt XS.
- **2026-12-12** — Sprint 221 (Nachtlauf b, [Protokoll](../pm-sitzung-2026-12-13-b.md)) gebaut in `useCelebration`;
  rote Probe 3 rot / 3 grün vor dem Fix.
  - AK 1, kleine Feier unterbricht → `Celebration.test.tsx:56`, M1 → rot
  - AK 2, `encourage` unterbricht → `Celebration.test.tsx:72`, M1 + M2 (nur `small` reiht ein) → rot
  - AK 3, Reihenfolge klein → A → B → `Celebration.test.tsx:88`, M3 (nicht hinter wartenden) → rot
  - AK 4, ohne Meilenstein nichts eingereiht → `Celebration.test.tsx:107`, M4 → rot; Bestandsfälle grün
  - Review `frontend-reviewer` ohne Befund; vermerkt: der wiederholte Meilenstein spielt Ton/Haptik ein zweites Mal
    (Entscheidung 1 „noch einmal ganz“). Rollengang: Komponententest ist der Beleg, E2E Probe/Mischrunde 2/2 ok.
    **Abgenommen**, Gefühl des zweiten Abspielens bleibt beim Menschen.
- **2026-12-13** — Gefühlsprobe vom Vater delegiert („nach deinen eigenen Empfehlungen“): **das zweite Abspielen bleibt
  mit Ton und Haptik.** Begründung: der Ton ist der Moment des Abzeichens – stumm nachgereicht wirkte es wie ein
  Versehen; das Fenster (Meilenstein + richtige Antwort binnen ~2,5 s) ist selten. Kein Umbau, Prüfpunkt geschlossen.
