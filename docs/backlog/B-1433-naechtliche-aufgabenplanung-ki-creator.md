---
tags: [typ/story, status/idee, bereich/ki-agent, bereich/betrieb, rolle/supervisor]
aliases: [Windows-Aufgabenplanung für den KI-Creator]
status: idee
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
wartet_auf: "Abnahme von B-739 und Merge nach main"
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
