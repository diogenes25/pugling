---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit]
aliases: []
status: abgenommen
prio: P3
art: Aufräumen
groesse: S
wo: "backend"
migration: nein
vertragsbruch: nein
quelle: "B-944 (geteilt im Nachtlauf a 2026-12-09, Befunde am Code geprüft)"
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
nachgeschaut: 2026-12-11
---

# B-1574 · Vorbereitungsfenster: Testlücken bei Grenzen, PATCH, Rolle und gleichzeitigem Abgleich

**User Story.** Als Entwickler möchte ich, dass die Regeln des Vorbereitungsfensters von Tests gehalten werden, damit eine
Änderung sie nicht lautlos aufweicht.

**Ist-Stand.**

- Obergrenze 61 nicht getestet. `Fenster_Ausserhalb_Des_Bereichs_Wird_Abgewiesen` (`VorbereitungsPflichtTests.cs:655`) prüft nur −1, und nur im POST.
- Validierung im PATCH (`KlassenarbeitenController.cs:218`): kein Test mit ungültigem Wert (`PatchSemanticsTests.cs:286` prüft nur `clearPrepWindow`).
- Rolle: `RollenschnittTests.cs:50` prüft PATCH als Lehrer-Konto, nicht als Kind.
- Gleichzeitiger Abgleich: Der Anspruch auf den Start per `ExecuteUpdateAsync` (`ClassTestPrepService.cs:236-238`) und das Nachziehen (`:265-267`) haben keinen Test mit parallelen Abgleichen. Eine Mutante, die den Anspruch entfernt, bleibt grün.

**Akzeptanzkriterien (Entwurf).**

1. Tests für 61 und 62 im POST und PATCH, für einen ungültigen Wert im PATCH und für ein Kind, das PATCHt (→ 403).
2. Ein Test mit zwei gleichzeitigen Abgleichen. Er legt genau eine Position je Kandidat an und wird rot, sobald der Anspruch fehlt (Mutantenprobe belegt das).

## Entscheidungen

1. **Grenzen heißen 60 und 61, nicht 61 und 62.** `MaxWindowDays` ist 60: geprüft wird „60 geht, 61 nicht“, im POST und
   im PATCH. Begründung: Die Grenze liegt zwischen 60 und 61; 62 prüfte dasselbe wie 61. Kosten: keine.
2. **Der Wettlauf-Test misst, was auf SQLite wirklich schützt.** `BeginTransactionAsync` öffnet auf SQLite mit
   `BEGIN IMMEDIATE`, zwei Abgleiche laufen also nacheinander; der zweite sieht die Positionen des ersten, und
   `NewCandidatesAsync` schließt sie aus. Der Anspruch per `ExecuteUpdateAsync` ist darüber eine zweite Schicht. Eine
   Mutante, die **nur** den Anspruch entfernt, bleibt darum grün – das ist kein Testmangel, sondern belegt die Doppelung.
   Der Test wird rot, sobald **beide** Schichten fehlen (ohne Transaktion und ohne Anspruch). Begründung: AK 2 der
   Entwurfsfassung verlangte Unmögliches auf dieser Datenbank. Kosten: Ein Wechsel auf eine Datenbank mit „read
   committed“ ließe den Anspruch tragend werden; das steht im Kommentar des Tests.

## Akzeptanzkriterien

1. POST und PATCH mit `prepWindowDays` 60 → angenommen, 61 → `400 validation_error`; ein Kind, das PATCHt → `403`.
   *Rot, wenn* die Grenze wandert oder das Kind ändern darf.
2. Zwei gleichzeitige Logins im Fenster legen je Bündel-Übung genau eine Position an. *Rot, wenn* Transaktion und
   Anspruch fehlen (Mutantenprobe); die Einzelmutanten sind mit Begründung im Verlauf.

## Schätzung

**Größe: S**, keine Migration. Nur Tests.

## Verlauf

- **2026-12-09** — aus [B-944](B-944-vorbereitungs-pflicht-restpunkte.md) herausgelöst (Nachtlauf a, Protokoll [pm-sitzung-2026-12-09-a.md](../pm-sitzung-2026-12-09-a.md)); Ist-Stand am Code des Branches `claude/nachtlauf-2026-12-09-a-a1db3e` geprüft.
- **2026-12-10** — gegrillt (autonom, Freigabe 1: `art` Aufräumen) und geschätzt im Nachtlauf a ([pm-sitzung-2026-12-10-a](../pm-sitzung-2026-12-10-a.md)); Ist-Stand am Code von `dea48efb` nachgeprüft.
- **2026-12-11** — Tests auf dem Ist-Stand, alle vor jeder Änderung grün (kein Defekt, Testlücke): `VorbereitungsRaenderTests.cs:267` (POST 60/61), `VorbereitungsRaenderTests.cs:286` (PATCH 60/61, Wert bleibt bei Ablehnung), `VorbereitungsRaenderTests.cs:300` (Kind PATCHt → 403), `VorbereitungsRaenderTests.cs:320` (zwei gleichzeitige Logins, 8 Runden).
- **2026-12-11** — Mutanten: `B-1574-grenze-hoch` (> 61), `B-1574-grenze-tief` (>= 60), `B-1574-patch` (PATCH ohne Prüfung), `B-1574-rolle` (`[Authorize]` statt Supervisor) → je rot. Wettlauf: `B-1574-nur-anspruch` → grün und `B-1574-nur-transaktion` → grün, beides **erwartet** (Entscheidung 2); Transaktion und Anspruch zusammen entfernt (`B-1574-beide`, Transaktion als Grundlinie, Anspruch als Mutante, danach byteweise zurückgespielt) → rot.
- **2026-12-11** — **abgenommen** (Sprint 1 Nachtlauf a): Commit `9fc932be`; Rollengang an der Kopie `:5201` (Vater + Sohn abgenommen, Creator Regressionszeuge), `pugling-reviewer` ohne Blocker (1 🟡 behoben), Mutanten nach der letzten Änderung alle belegt; volle Suite 3495 von 3496 grün – der eine rote Test (`DayPreviewTests`, UTC-Fenster, allein 5/5 grün) liegt außerhalb des Diffs → [B-1651](B-1651-tagesvorschau-test-kippt-um-utc-mitternacht.md).
- **2026-12-11** — nachgeschaut (Nachtlauf a, Retro Sprint 2): Prüfpunkt Grenze 60 an beiden Enden – Server `ClassTestPrepService.MaxWindowDays` = 60 (`:55`), Oberfläche `MAX_FENSTER` = 60 und seit B-1576 dieselbe Prüfung `fensterGueltig` in Anlegen und Editor (Vitest 60 frei / 61 gesperrt, Mutante `B-1576-grenze` rot). Kein Befund.
