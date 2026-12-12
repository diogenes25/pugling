---
tags: [typ/protokoll, bereich/pm]
aliases: [Merge Nachtläufe 2026-12-12]
---

# Merge der Nachtläufe a–d vom 2026-12-12

Vier parallele Nachtläufe ab `main` `b38015cb` (darin schon der Merge vom 2026-12-11 samt Review-Fixes), gemergt im
Worktree `pugling-merge-1212` (Branch `merge-1212`), danach Review über den Gesamt-Diff und Fixes. Gepusht ist nichts.

## Branches

| Spur | Branch | letzter Commit | Abgenommen | Offen / neu |
| --- | --- | --- | --- | --- |
| a Wettläufe Katalog/Klassenarbeit | `claude/nachtlauf-2026-12-12-a-f6cc21` | `33ea4788` | B-1712, B-1713, B-1730, B-1732 | neu B-1731, B-1733 (idee) |
| b Frontend-Defekte | `claude/nachtlauf-2026-12-12-b-20928e` | `7e4ab522` | B-1720, B-1721, B-369 (Vater-Web) | B-1740 (Arcade) wartet auf Vater; neu B-1741–B-1745 |
| c Probeklausur | `claude/nachtlauf-2026-12-12-c-abdb9b` | `c90c63f8` | B-1750, B-1751, B-1610 | B-249 geteilt → B-1750–B-1753; B-1752/B-1753 warten auf Vater; neu B-1754. Lauf endete am Fünfer-Zähler (6) |
| d Auszeichnungs-Leiter | `claude/nachtlauf-2026-12-12-d-0d41f0` | `3f227d37` | B-221 | B-09 geteilt → B-1760–B-1762 (ausformuliert); Münzfrage an den Vater |

Berichte und Verlauf je Spur: `docs/pm-sitzung-2026-12-12-{a,b,c,d}.md`.

## Merge

- Reihenfolge a → b → d → c, je `--no-ff`.
- Konflikte:
  - B-1690, B-1710, B-1711 (a ∩ b): beide Spuren hängten je eine Nachschau-Zeile an; beide behalten.
  - `docs/backlog/INDEX.md` (b/d, c): per `.claude/scripts/backlog-index.sh` neu erzeugt.
  - `EndpointCoverageGuard.FullRunTouchedActions` (d 365, c 368, Basis 364): auf **369** gesetzt (+1 d, +4 c); im vollen
    Lauf gemessen bestätigt.
- Keine doppelten Story-Ids (Blöcke 1730/1740/1750/1760; Review-Funde ab 1770).
- **Migrationen**, Kette linear nach Zeitstempel: `PenaltyNoticeSeen` → `20261212085453_AuszeichnungsLeiter` (d, Tabelle
  `LadderAwards`) → `20261212085752_ProbeKlausur` (c, Tabellen `ProbeRuns`, `ProbeCards`). Beide legen nur Tabellen an;
  der Snapshot fügte sich ohne Konflikt. Der Designer von `ProbeKlausur` kannte `LadderAward` nicht (siehe Fund 2).

## Review und Fixes

`pugling-reviewer` und `frontend-reviewer` parallel über `b38015cb..merge-1212`, Schwerpunkt Nahtstellen; keine 🔴.

| Fund | Stufe | Entscheidung |
| --- | --- | --- |
| Probeklausur-Start prüft Klassenarbeit und Bündel ohne Schreibsperre (Regel aus Spur a); Löschen dazwischen → FK-Fehler, die Doppeltipp-Rückfallebene findet keine Runde → 500 | 🟡 | behoben: Start liest und speichert unter der Sperre; ein verworfener Vortagsrest bleibt auch ohne neuen Start verworfen. Test `Probe_Start_Neben_Klassenarbeit_Loeschen_Endet_Nie_Im_500` mit `DeleteInWriteWindow`; rote Probe **erwartet 200, gemessen 500** |
| `ProbeKlausur.Designer` ohne `LadderAward` – ein späteres `migrations remove` hätte die Tabelle aus dem Snapshot verloren und die echte DB nicht mehr starten lassen | 🟡 | behoben: Modellkörper = Snapshot (+38 Zeilen, nur `LadderAward`); `.cs` der Migration unverändert |
| Arcade: die fünf Probe-Fehlercodes ohne Übersetzung – ein englisch eingestelltes Kind liest die rohe Server-Zeile | 🟡 | behoben: `PROBLEM_KEYS`, `problem.*` in de/en, Arcade-Wächter um die Codes erweitert; rote Probe **5 rot / 30 grün** |
| Stichtag löscht Leiterstufen, die erreicht, aber noch nicht gebucht sind – nach der Migration ist das die ganze Historie der Kinder | 🟢, auf echte Daten gewichtet | behoben: Stichtag bucht vorher die ganze Leiter (`AwardWholeLadderAsync`, neben Malus und Zielbelohnungen). Test `Stichtag_bucht_erreichte_Leiterstufen_vorher`; rote Probe **erwartet [5, 10], gemessen []** |
| `SohnProbe` baut seinen Fehlerkasten von Hand (wie `SohnMischrunde`), kein neuer Versuch nach gescheitertem Start | 🟡 / 🟢 | als B-1774 abgelegt (beide Bildschirme zusammen) |
| Tagesstufen buchen erst an der nächsten Truhe | 🟢 | B-1772 |
| „Probe bucht nichts“ prüft die Leiter nicht | 🟢 | B-1770 (ein bloßes `Assert.False` könnte nie fallen) |
| Falscher 409-Code, wenn eine Übung mitten in der Runde gelöscht wird | 🟢 | B-1771 |
| Kleine Feier schneidet einen laufenden Meilenstein ab | 🟢 | B-1773 |
| B-1610-Cache: Bündel/Plan-Invariante nur per Kommentar gehalten | 🟢 | hingenommen |

Fix-Commit: `4e0a6116`.

## Tests

- Nach dem Merge, vor den Fixes: `dotnet test Pugling.sln -c Release` **3576/3576** (Ratsche 369 bestätigt).
- Nach den Fixes: Vitest **2065/2065** (178 Dateien), `tsc -b` 0, `npm run build` grün, `dotnet format --verify-no-changes`
  0; volle .NET-Suite **3578/3578**.
- Migrationsprobe an einer Kopie der echten DB (`kopie-server.sh`, Port 5205): `AuszeichnungsLeiter` und `ProbeKlausur`
  spielen ein (die echte DB stand schon auf `PenaltyNoticeSeen`); Zeilen vorher/nachher gleich, u. a. Children 4,
  StudyPlans 16, PlanPositions 260, ItemProgress 325, ItemReviewEvents 6019, ChildPointsEntries 2007,
  AchievementAwards 3, Klassenarbeiten 7, TowerGameRuns 46, TestAttempts 177; neue Tabellen leer.
- E2E: je Spur gelaufen (a Rollengang an der Kopie 22/22, b Vater/Sohn, c `probeklausur.spec.ts` 2 passed, d an der Kopie);
  nach dem Merge kein gemeinsamer Playwright-Lauf.

## Nach dem FF in den Haupt-Checkout

- `npm run gen:contract` (oder `npm install`): `frontend/src/lib/contract.ts` ist gitignored und kennt Probe- und
  Leiter-Typen sonst nicht.
- Zwei neue Migrationen spielen beim nächsten Heimnetz-Start ein (`AuszeichnungsLeiter`, `ProbeKlausur`), dazu die noch
  wartenden älteren (`PenaltyNoticeSeen` u. a.).

## Offene Fragen an den Vater

1. **B-221 / Leiter (d):** Soll eine Stufe Münzen bringen, und wie viele? Kennzahlen bei 0 einklappen?
2. **B-1752/B-1753 / Probeklausur (c):** Welche Zahl ist „die Prognose“ (letzter Probetag, Mittel, Verlauf)? Schlüssel als
   fünf Zahlenfelder oder Auswahl? Gilt ein geänderter Schlüssel rückwirkend? Nicht abgegebene erste Runde werten oder
   verfallen lassen (gebaut: verfällt)?
3. **B-1740 (b):** Arcade bekommt denselben „Erneut laden“-Kasten, übersetzt?
4. **Spur a:** neues Schema-Tor für Fremdschlüssel auf Katalogzeilen (EA); `DeleteInWriteWindow` als Standardwerkzeug in
   pm-loop (EB); B-1731/B-1733 in den nächsten Lauf?
5. Retro-Vorschläge der Spuren (b1–b3, d1–d2, c: Hinweis in `mutant-probe.py` ist schon gelandet, nur Ergebnistabelle).
6. Weiterhin offen vom 2026-12-11: Datenläufe B-649 und B-1312, B-1700.
