# PM-Sitzung 2026-12-15 – Spur A (Planer/Auswertung), Runde 4

Branch `claude/nl-1215-a-planer-d0af7a`. Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidungen nach Empfehlung des Agenten.

## Stand

- B-3100, B-3201, B-3200, B-3102: Rollengang grün, abgenommen.
- B-3101: Stand je Fach grün, in-arbeit (Heute-Blick → Idee B-4100).
- B-882: Start-Stufe grün, Beförderungs-Pfad nicht erreicht, in-arbeit.
- B-781: AK 6 nicht reproduziert (Kopiersperre/Treiber), in-arbeit.
- B-1448 (P1): nicht gebaut, ausformuliert.

## Entscheidungen

1. Aufwärmlauf zustandslos (keine Tabelle, keine Migration), nur für die Vorab-Übung der Morgen-Karte, sonst 404.
2. Tagesziel = ceil(Rest / Lerntage bis Klassenarbeit), heute zählt, Prüftag nicht.

## Rote Proben

Mutanten „Kalendertage" und „Vorab-Prüfung entfernt": 2 von 3 gefilterten Tests fielen, erwartet 2.

## Zähler

Migrationen: keine. `UnpaginatedArrayGetCount` 41→42 (nicht vorhergesagt, 1 Fund). Rollengang-Funde mit Codeänderung: leeres Profil (`stoffFaecher`), Einzahl. `FullRunTouchedActions` voraussichtlich bis +3 (2 warm-up, 1 target-status), Volllauf nicht gemessen. Betroffene Bestandstests: `MorgenKarte.test.tsx`.

## Retro-Vorschlag

Neue Listen-GETs beim Planen gegen den Array-GET-Pin prüfen.

## Nachtrag: B-1448 gebaut (Auftrag des Nutzers im Chat)

Rest B-2301 gebaut (Commit `15174121`): Tabelle `PrepReminder`, Migration `PrepReminder` (nur CreateTable, **an einer DB-Kopie noch nicht geprobt**), Vormerkung beim Öffnen der Tagesvorschau, Warteschlangen-Art `prep` (scharfer Planer, offene Hausaufgabe, ohne Preis), Link auf `warm-up/{Übung}`.
Rote Probe: Statusfilter der Warteschlange entfernt → `Vorab_Uebung_Wird_Vorgemerkt…` fiel (erwartet 1, gemessen 1), zurückgesetzt.
Tests: DayPreview/KindQueue/SchemaGuard/ContractDocument/ConventionGuard 97/97 grün; Frontend `Warteschlange`+`SohnProbe` 41/41 (im Volllauf von `src/sohn` fielen unter Last wechselnd 1–2 Fokus-Tests der Probeklausur, einzeln grün).
Zähler: keine neue Route (`FullRunTouchedActions`, Array-GET-Pin unverändert); SchemaGuard: drei Fremdschlüssel-Zeilen ergänzt. Offen: Rollengang im Browser, Migrationsprobe an Kopie.

## Nachtrag 2: B-1448/B-2301 abgenommen

Migration `PrepReminder` an Kopie der Seed-DB: Down→Up, `integrity_check` ok, `foreign_key_check` leer, Zeilenzahl Children 2→2 (Tabelle `PrepReminders` war leer; Daten der Bestandstabellen unberührt). Rollengang im Browser (API 55000, Vite 55001, Wegwerf-DB mit Enforced-Plan, offener Hausaufgabe, Vormerkung): Eintrag in „Heute" sichtbar, Link `/sohn/warm-up/1`. Folgen des Links nicht gefahren (Warm-up selbst in B-3200 abgenommen). Nebenwirkung der Probe: ein Pfad-Fehler (`/c/...` als Connection-String) legte `C:\c\Users\…\pugling-keys` an; Löschen wurde von der Sicherheitsprüfung verweigert, bitte von Hand entfernen.

## Nachtrag 3: B-3101 abgenommen, B-4100 miterledigt

Heute-Blick je Kind: `SollZeilen` in `VaterDashboard.tsx`, Absätze statt Liste (die Karten-Liste bleibt flach). Rote Probe gefallen, Browser-Rollengang grün. Frontend `src/vater` 903/903. Keine neue Route, keine Migration.

## Nachtrag 4: B-781 und B-882 abgenommen

B-781 per API-Durchlauf (Kopiersperre der Arcade verhindert Tippen per Treiber): 65 s aus 3 + 70 (gedeckelt 60) + 2, Kind „1 min“, Vater 65 s. B-882 im Browser: wartender Aufstieg sichtbar, Vorziehen mit Sperre bei offener Runde. Die mitlaufende Uhr im Üben blieb ungeprüft (nur Vitest). Keine Codeänderung, keine Migration.
