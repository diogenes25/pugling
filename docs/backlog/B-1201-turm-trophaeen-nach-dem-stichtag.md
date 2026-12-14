---
tags: [typ/story, status/abgenommen, bereich/turmspiel, bereich/lehrplan, rolle/supervisor, rolle/student]
aliases: [Turm-Trophäen nach dem Stichtag, Turm-Läufe gehen mit den Positionen]
status: abgenommen
prio: P2
art: Frage
wo: backend
quelle: pm-sitzung-2026-11-29-a
unverifiziert: false
grund: ""
ersetzt_durch: []
wartet_auf: ""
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

## Entscheidungen

1. **Die Trophäen-Summe überlebt den Stichtag** (Übertrag am Kind statt Löschen mit den Positionen). Begründung: Trophäen sind
   verdiente Belohnung, der Stichtag setzt den Lernstand zurück, nicht die Anerkennung; bezahlte Stufen blieben sonst über der Summe
   stehen (`TowerTrophyReward`, nicht doppelt bezahlt). Kosten: eine Migration (Spalte am Kind) und eine Fortschreibung im
   Stichtag-Dienst; das Turmspiel liegt in einer anderen Spur – deshalb nicht in dieser Nacht gebaut.

## Verlauf

- **2026-11-29** — angelegt (Nachtlauf A) aus Fund 3 des Reviews zu B-737; das Verhalten ist an `PlannerCutoffService` dokumentiert.
- **2026-12-14** — Frage entschieden; Bau gehört in die Turm-Spur. Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Nachtlauf b, [Protokoll](../pm-sitzung-2026-12-14-b.md)).
- **2026-12-14** — Nachtlauf 2/B ([Protokoll](../pm-sitzung-2026-12-14-b2.md)), Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten: gebaut (die Turm-Spur dieser Runde berührt `TowerGameService` nicht mit; Konflikt beim Merge möglich in `TrophiesAsync`). Migration `20261214072751_TowerTrophiesCarried` (Spalte `Children.TowerTrophiesCarried`, int, Default 0), an einer Kopie von `pugling.db.bak-auto-20261214-081947` geprobt (Wegwerf-Server :5420, drei Migrationen eingespielt, 4 Kinder, Summe Carried 0, 46 Läufe/1465 Trophäen unverändert). `PlannerCutoffService` bucht die Summe der gelöschten Läufe vor dem Löschen auf den Übertrag; `TowerGameService.TrophiesAsync` liest Übertrag plus Läufe. Rote Probe: `StichtagTests` erwartet Übertrag 2 (Lauf mit 2 Trophäen), ohne den Dienst-Schritt 0; Geschwister bleibt 0. Bleibt offen: löscht der Vater von Hand einen Plan, gehen dessen Lauf-Trophäen weiter mit (nicht Teil dieser Story). 119 Stichtag-/Tower-/Schema-/Migrations-Tests grün.
