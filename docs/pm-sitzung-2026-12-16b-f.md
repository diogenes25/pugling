# Sitzung 2026-12-16 (b), Spur f: Web-Push und Teststabilität

Branch `claude/nachtlauf-1216b-f-push-tests-f843dd`, Ports 5460/5461 (E2E). Freigabe des Nutzers (Autonomer Modus) 2026-12-16,
Entscheidung nach Empfehlung des Agenten.

## Entscheidungen

1. **B-1841: nichts Neues bauen.** Der Auftrag nannte „WebPush-NuGet-Paket“ und „Service Worker“ als offen; am Code geprüft sind beide erledigt
   (B-3204 Entscheidung 7: RFC 8291/8292 aus dem Framework, bewusst **kein** Paket; B-3205: `public/push-sw.js`, `PushSchalter`).
   Ein nachträgliches Paket wäre eine zusätzliche Lieferkette ohne Gewinn. *Kosten:* keine; die Zustellung bleibt unabgenommen (Handy, HTTPS).
2. **B-1852: Diagnose statt Wartezeit.** Nicht reproduzierbar (0 von 19), also kein Eingriff in die Produktivlogik; der Test nennt künftig im Rot
   Prüf- und Auslöse-Befehl. *Kosten:* ein weiteres Rot kann noch einmal passieren, ist dann aber ablesbar.
3. **B-1850: gemessen, nicht geändert** (3 von 3 grün unter Last). *Kosten:* die erste Spec eines Laufs liegt unter Last bei 50 von 60 s.

## Verlauf

- Messung B-1852: 10 Läufe × 11 Fälle unter 40 Spinnern, 110/110 grün (2 m 21 s bis 5 m 54 s je Lauf).
- Messung B-1850: 3 × `rueckmeldung.spec.ts` unter 12 Spinnern, 3/3 grün (34–50 s). Erster Versuch unter 40 Spinnern: API-Start >600 s (Migrationskette).
- `PushErinnerungTests` 7/7 grün; `PushController.cs` auf `dotnet format` gebracht (Kommit `PushController: Whitespace-Format`).
- Rote Probe der Trace-Änderung: Fehler im Helfer → 6/11 rot, korrigiert → 11/11 grün.
- Fünfer-Zähler: 1 (der eigene Helferfehler, behoben vor dem Commit; der Format-Fund ist ohne Zählung/Kosmetik).

## Offenes

- Zustellung der Web-Push-Erinnerung am echten Handy (B-1841/B-3204/B-3205, `Reminders:Subject`).
- B-1850/B-1852 bleiben `idee` bis ein Rot mit Trace vorliegt.
- Vorhersage Pflichtzeilen: keine (keine neue Route, Spalte oder Migration).
