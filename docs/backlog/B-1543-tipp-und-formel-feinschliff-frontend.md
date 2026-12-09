---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/creator, rolle/supervisor]
aliases: [Tipp und Formel Feinschliff]
status: abgenommen
prio: P3
art: Aufräumen
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-04-ijkl-merge.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1543 · Feinschliff an der Formel-Vorschau im Editor (Review-🟢)

Gefunden im Merge-Review der Nachtläufe i–l (2026-12-04, `frontend-reviewer`), an
[B-223](B-223-gestufte-hinweise-vor-der-antwort.md) und [B-1461](B-1461-formeln-im-vater-web.md).

Verengt am 2026-12-09: die Punkte 1 und 2 (Tipp-Knopf in `SohnPractice.tsx`) liegen im Revier der parallelen Spur a und
stehen jetzt in [B-1600](B-1600-tipp-knopf-kosten-und-fokus.md).

## User Story

Als **Creator/Vater** möchte ich im Editor jede Formel-Vorschau vom Screenreader am Feld vorgelesen bekommen und im
Lückentext die Lücken so sehen wie das Kind, damit die Vorschau überall dasselbe zeigt.

## Ist-Stand am Code (geprüft 2026-12-09, Spur d)

3. `FormelVorschau` steht ohne `aria-describedby` an Lückentext (`frontend/src/vater/exerciseConfig.tsx:570-572`), Anweisung
   (`:589-592`), Lesetext (`:597-602`) und Schreibauftrag (`:619-624`); `RowField`/`RepeatedTextFields` verbinden sie über
   `vorschauFuer` (`components/FormelVorschau.tsx:37-39`).
4. Die Lückentext-Vorschau setzt den ganzen Text mit `MathText` (`FormelVorschau.tsx:27`) – `{{1}}` bleibt roh; das Kind
   sieht die Lücken gesetzt (`ClozePrompt.tsx`).
5. `frontend/package.json` hat kein `engines`; nur CI pinnt Node (`.github/workflows/ci.yml:40-41`, Grund B-1496).

## Entscheidungen

1. **Punkt 3:** die vier Felder bekommen `aria-describedby={vorschauFuer(text, id)}`, die Vorschau die `id` – das Muster
   aus `RowField`. Kosten: keine.
2. **Punkt 4:** `FormelVorschau` bekommt `luecken`; dann zerlegt sie mit `clozeParts` und zeichnet jede Lücke als die
   neutrale Lücke des Kindes („…“, Name „Lücke n“). Begründung: das Kind sieht auf jeder Karte die anderen Lücken als „…“;
   welche gefragt ist, wechselt je Karte – die Vorschau zeigt den Text, nicht eine Karte. Kosten: eine Prop.
3. **Punkt 5:** `"engines": { "node": ">=22.12.0" }` in `package.json` und im Wurzeleintrag des Lockfiles. Ohne
   `engine-strict` warnt npm nur. Kosten: keine.

## Akzeptanzkriterien

1. Jedes der vier Felder mit `$…$` nennt die Vorschau in `aria-describedby`; ohne `$` keine. *Rot, wenn:* ein Feld die
   Verbindung nicht trägt.
2. Die Lückentext-Vorschau zeigt keine `{{n}}`, sondern je Lücke einen Platzhalter mit Namen „Lücke n“, und die Formel
   daneben gesetzt. *Rot, wenn:* der Text unzerlegt gesetzt wird.
3. `package.json` und `package-lock.json` tragen `engines.node >=22.12.0`. Absichtserklärung ohne Test (kein Code liest es).

## Schätzung

- **Größe S**, `wo: frontend`, keine Migration, kein Vertragsbruch.
- **Testweg:** Vitest an `FormelVorschau` und `ConfigEditor`; Mutanten je Feld und für die Zerlegung.

## Verlauf

- **2026-12-04** — angelegt aus dem Merge-Review der Nachtläufe i–l (`frontend-reviewer`, 🟢 ×5).
- **2026-12-09** — Spur d ([Protokoll](../pm-sitzung-2026-12-09-d.md)): Punkte 3–5 am Code bestätigt, 1–2 nach B-1600
  abgetrennt (Revier Spur a); allein gegrillt (Aufräumen), geschätzt.
- **2026-12-10** — gebaut (Spur d). AK 1 → `FormelEditor.test.tsx` „beschreibt das Feld …“ (vier Fälle) + „zeigt ohne Formel auf
  keine Vorschau“, Mutanten je Feld (`exerciseConfig.tsx:578/599/610/635`) → alle rot. AK 2 → „zeichnet die Lücken wie beim
  Kind …“ und „zeigt im Lückentext-Feld die Lücken …“, Mutanten Zerlegung (`FormelVorschau.tsx:34`), Name (`:37`), Prop am
  Feld (`exerciseConfig.tsx:579`) → rot. AK 3 ohne Test (Absichtserklärung). Mutanten-Probe (`.claude/scripts/mutant-probe.py`, Debug, nach dem letzten Code-Edit, Stand `7e28f7d6` + Arbeitsbaum, 2026-12-10 00:21; Zurückspielen grün). Suite `dotnet test Pugling.sln -c Release` 3446/3446 grün (`exit=0`; danach nur Kommentare geändert, Debug-Build der Probe grün), Vitest 1893/1893, E2E 8/8 (`formel`, `lueckentext-am-handy`, `nacharbeit`, `nacharbeit-bis-erledigt`, `uebungstypen`, Ports 5234/5184). `frontend-reviewer`: 🟢 Lückenname
  aus `t("play.gap")` übernommen. Rollengang Vater/Creator = `formel.spec` Schritt 1: Vorschau ohne `{{1}}`, „Lücke 1“ als „…“,
  Textfeld beschreibt sie.
