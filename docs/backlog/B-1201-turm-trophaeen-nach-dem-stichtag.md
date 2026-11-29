---
tags: [typ/story, status/idee, bereich/turmspiel, bereich/lehrplan, rolle/supervisor, rolle/student]
aliases: [Turm-Trophäen nach dem Stichtag, Turm-Läufe gehen mit den Positionen]
status: idee
prio: P2
art: Frage
wo: backend
quelle: pm-sitzung-2026-11-29-a
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-1201 · Sollen die Turm-Trophäen den Stichtag überleben?

Gefunden vom `pugling-reviewer` im Review von [B-737](B-737-reset-zum-stichtag.md) (Nachtlauf A, 2026-11-29). Das Verhalten ist für den Sohn
sichtbar. Das Turmspiel gehört nicht in die Spur dieses Laufs. Darum steht hier eine Frage und keine Reparatur.

## Ist-Stand (gebaut mit B-737)

- `TowerGameRun` hängt mit Pflicht-Fremdschlüssel und Kaskade an `PlanPosition`. Der Stichtag löscht alle Positionen des Kindes, also auch
  alle Turm-Läufe.
- `TowerGameService.TrophiesAsync` summiert `TowerGameRun.Trophies`. Die Trophäen-Summe des Kindes fällt am Stichtag auf 0.
- `TowerTrophyReward` bleibt. Bezahlte Trophäen-Stufen werden darum nicht doppelt bezahlt. Der Trophäen-Pfad zeigt danach aber Stufen als
  bezahlt, die über der aktuellen Summe liegen.
- Am Stichtag-Tag beginnen auch die Turm-Minuten des Tages (`PlayedSecondsAsync`) und eine ungeöffnete Turm-Truhe wieder bei 0. Das ist nur
  erreichbar, wenn der Vater am selben Tag neue Pläne anlegt.

## Frage an den Vater

Soll die Trophäen-Summe den Stichtag überleben (ein Übertrag am Kind, also eine Migration) oder mit dem Lernstand neu beginnen (heute)?

## Verlauf

- **2026-11-29** — angelegt (Nachtlauf A) aus Fund 3 des Reviews zu B-737; das Verhalten ist an `PlannerCutoffService` dokumentiert.
