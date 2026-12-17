---
tags: [typ/story, status/in-arbeit, bereich/frontend]
aliases: []
status: in-arbeit
prio: P2
art: Wunsch
groesse: "M"
wo: "android/, frontend/src/lib/nativeSpeech.ts"
migration: "nein"
vertragsbruch: "nein"
quelle: "Vater, 2026-12-16"
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-5211 · Pugling läuft auf dem Kinderhandy als eigene App, ohne dass Chrome freigegeben ist

Die installierte Pugling-App der Kinder ist eine WebAPK, also ein Fenster von Chrome (docs/heimnetz.md). Sperrt
Family Link Chrome, läuft sie nicht. Der Vater muss Chrome deshalb freigeben – und dann spielen die Kinder im
Browser etwas anderes als Pugling.

## User Story

Als Vater möchte ich Pugling auf den Kinderhandys als App haben, die ohne Chrome läuft, damit Chrome in Family
Link gesperrt bleiben kann und Pugling trotzdem „Immer erlaubt“ ist.

## Entscheidungen

1. **Hülle statt Neubau.** Eine Android-App mit eigenem WebView lädt die bestehende Adresse (`…/sohn`). Ein nativer
   Neubau hieße: 416 Frontend-Dateien neu schreiben, Tests neu aufbauen, jede Funktion künftig doppelt pflegen.
   Kosten der Hülle: was der WebView nicht kann, braucht je eine Brücke (Vorlesen) oder entfällt (Web-Push).
2. **Entfernte Adresse, kein eingepacktes Frontend.** Frontend-Änderungen kommen weiter über den Heimnetz-Server an,
   ohne neue APK; Frontend und API können nicht auseinanderlaufen (B-533). Kosten: ohne Verbindung zum Server gibt
   es nur die zwischengespeicherte Oberfläche.
3. **Ohne Gradle, ohne Bibliotheken.** Auf dem Rechner liegen SDK und JDK (vom Turmspiel), kein Gradle. Die Hülle
   ist reines Java gegen die Plattform und wird mit `aapt2`, `javac`, `d8`, `apksigner` gebaut. Kosten: kein
   `androidx`, darum Kamerafoto über `MediaStore` statt `FileProvider`.
4. **Die Adresse wird beim Bauen festgelegt** (`-Url`, sonst die Tailscale-Adresse des Rechners). Kosten: eine
   andere Adresse braucht eine neue APK.
5. **Ab Android 10.** Davor stellt Chrome selbst den WebView; eine Chrome-Sperre träfe die Hülle mit.
6. **Web-Push bleibt aus.** Der WebView kennt kein Web-Push; der Schalter meldet „nicht unterstützt“. Ersatz über
   Firebase erst, wenn er fehlt.

## Akzeptanzkriterien

- Die App öffnet `/sohn`, Anmeldung und Üben laufen, ohne dass Chrome gebraucht wird.
- Der Vorlese-Knopf erscheint und spricht in der Sprache der Karte.
- Ein Hausaufgaben-Foto lässt sich aufnehmen oder aus der Galerie wählen.
- Fremde Adressen öffnet die App nicht.
- Family Link führt die App und lässt „Immer erlaubt“ zu (Probe am Kinderhandy, Vater).

## Verlauf

- 2026-12-16: Gebaut (`android/`, `frontend/src/lib/nativeSpeech.ts`), Anleitung in docs/heimnetz.md. Probe im Emulator
  `pl-test` (Android 16, WebView 156) gegen `vite preview`: Die Arcade-Anmeldeseite erscheint; `speechSynthesis` fehlt im
  WebView wirklich (`'speechSynthesis' in Window.prototype` → false), über die Brücke liefert es de/en/fr-Stimmen und
  `speak` erreicht die Sprachausgabe; `location.href = "https://example.com/"` bleibt wirkungslos; die Dateiauswahl
  bietet Kamera und Galerie, Abbrechen lässt die App laufen; ein zweiter Bau installiert sich als Aktualisierung.
  Vitest 2288/2288 grün.
- **Nicht geprüft:** Anmeldung und Üben gegen eine echte API, ein wirklich hochgeladenes Foto, der APK-Download des
  Turmspiels, `/turm/` im WebView, HTTPS über Tailscale (Service Worker) – und die eigentliche Frage, ob Family Link
  die App führt und „Immer erlaubt“ zulässt. Das ist die Probe am Kinderhandy; bis dahin bleibt die Story `in-arbeit`.
- **2026-12-17** (Nachtlauf a) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Nachgeprüft: Gerät nötig (Probe am Kinderhandy), nicht angefasst; bleibt `in-arbeit`.
