---
tags: [typ/story, status/in-arbeit, bereich/ki-agent, bereich/betrieb, rolle/supervisor]
aliases: [Windows-Aufgabenplanung für den KI-Creator]
status: in-arbeit
prio: P3
art: Wunsch
groesse: ""
wo: betrieb
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-d.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: "Der Vater richtet die Aufgabe ein (scripts/nachtlauf-agent.ps1); kein Nachtlauf registriert sie"
---

# B-1433 · Die Windows-Aufgabenplanung startet nachts Förder-Übung und Zusammenfassung je Kind

## User Story

Als **Vater** möchte ich, dass `create --mode weakness` und `summary` jede Nacht von selbst je Kind laufen, damit ich morgens Förder-Übung und
Sätze vorfinde, ohne den Agenten von Hand zu starten.

## Entscheidungen

Stellvertretend auf Anweisung des Nutzers (Orchestrierung, 2026-12-02): **gewünscht, aber erst nach Abnahme von B-739 und dem Merge nach
`main`**; kein Nachtlauf richtet die Aufgabe ein. Nach B-739 Schätz-Annahme 1 kein Zeitgeber im Backend.

## Die Befehle je Kind

Aus dem Repo-Root, Konto des Vaters (PIN in den User-Secrets des Agenten), API und Ollama müssen laufen. Kind 1 = Theodor, Kind 2 = Friedrich
(laut Familie-Notiz; vor dem Einrichten gegen die echte DB prüfen):

```powershell
dotnet run --project backend/Pugling.Agent.Creator -- summary --child 1
dotnet run --project backend/Pugling.Agent.Creator -- create --mode weakness --child 1
dotnet run --project backend/Pugling.Agent.Creator -- summary --child 2
dotnet run --project backend/Pugling.Agent.Creator -- create --mode weakness --child 2
```

- Uhrzeit nach Mitternacht und vor 6 Uhr (der Tagesplaner komponiert ab 6 Uhr und hängt nicht an diesem Lauf); `summary` ohne `--day` nimmt
  gestern in der Zone `Agent:TimeZone`.
- Exit 3 ist kein Fehler (nichts zu tun); nur 1 und 2 sollten eine Meldung auslösen.
- Hat ein Kind zwei Bücher mit Profil, braucht `create --mode weakness` je Fach ein `--series`/`--profile` – vor dem Einrichten je Kind
  einmal von Hand fahren.

## Verlauf

- **2026-12-02** — angelegt im Nachtlauf d (Frage 3 an den Vater, stellvertretend beantwortet von der Orchestrierung).
- **2026-12-14** — Nachtlauf 2/D (Sonnet), Freigabe des Nutzers (Autonomer Modus), Entscheidung nach Empfehlung des Agenten: B-739 ist in `main`, die Bedingung der Entscheidung vom 2026-12-02 ist erfüllt. Gebaut ist nur, was kein System des Vaters verändert: das Skript `scripts/nachtlauf-agent.ps1` (je Kind `summary`, dann `create --mode weakness`; Exit 3 ist „nichts zu tun“, nur 1/2 melden; Log neben dem Skript; `-DryRun`). **Nicht** eingerichtet: die Windows-Aufgabe selbst (Entscheidung 2026-12-02: kein Nachtlauf richtet sie ein) und die echten Kind-Ids (gegen die echte DB zu prüfen, Grenze dieser Nacht). Einrichten durch den Vater, Uhrzeit 02:00–05:00: `schtasks /Create /SC DAILY /ST 03:00 /TN PuglingNachtlauf /TR "pwsh -File <Repo>\scripts\nachtlauf-agent.ps1 -Children 1,2"`. Probe: `-Children 1 -DryRun` gegen eine laufende Wegwerf-API. Nicht gelaufen (Skript nur syntaktisch gelesen, PowerShell-Parser unten geprüft).
- **2026-12-16** — Nachtlauf 2026-12-16b/d (Sonnet), Freigabe des Nutzers (Autonomer Modus) 2026-12-16, Entscheidung nach Empfehlung des Agenten. Skript am Code nachgeprüft und erstmals **gelaufen**: Wegwerf-API auf `:5440` (frische Seed-DB, Konto Papa), `scripts/nachtlauf-agent.ps1 -Children 1 -DryRun` mit `Pugling__BaseUrl`/`Pugling__Pin` aus der Umgebung. Gemessen: `summary` → Exit 3 „nichts zu tun“ (Seed-Kind hat keine Auswertung), `create --mode weakness` → Exit 2 („kein Creator-Profil kennt die Reihe seiner Bücher – `--profile`/`--series`“), das Skript meldet beides richtig (ok/nichts zu tun/FEHLER) und schreibt zwei Logzeilen; Exit-Code des Skripts 1 bei Exit 2 des Verbs. Das ist genau der Fall, den „Die Befehle je Kind“ als „vor dem Einrichten je Kind einmal von Hand fahren“ vorhersagt – kein Skriptfehler. Kein Ollama-Lauf mit Modell (Seed-Kind ohne schwache Wörter). Skript unverändert; die Windows-Aufgabe und die echten Kind-Ids bleiben beim Vater. `wartet_auf` unverändert.
- **2026-12-17** — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten (Spur b): Skript unverändert, `wartet_auf` bleibt (Vater richtet die Aufgabe ein, echte Kind-Ids). Nichts gebaut.
