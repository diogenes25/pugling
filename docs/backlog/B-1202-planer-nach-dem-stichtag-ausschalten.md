---
tags: [typ/story, status/verworfen, bereich/lehrplan, rolle/supervisor]
aliases: [Planer nach dem Stichtag ausschalten, zurück in den Schattenmodus]
status: verworfen
prio: P1
art: Frage
wo: beides
quelle: pm-sitzung-2026-11-29-a
unverifiziert: false
grund: "entschieden 2026-12-14: die Pause ist die Notbremse, der Planer bleibt nach dem Stichtag scharf"
ersetzt_durch: []
---

# B-1202 · Darf der Vater den Planer nach dem Stichtag wieder ausschalten?

Gefunden vom `pugling-reviewer` im Review von [B-737](B-737-reset-zum-stichtag.md) (Nachtlauf A, 2026-11-29), Fund 1.

## Ist-Stand (gebaut mit B-737)

- Vor B-737 war der Modus „scharf“ über die API nicht erreichbar. Wie man ihn wieder verlässt, war darum nie entschieden.
- Der Stichtag läuft einmal: ein zweiter Aufruf antwortet `409 planner_already_live`. Durfte `PATCH children/{id}` den Modus auf „Schatten“
  oder „aus“ zurücksetzen, öffnete das einen zweiten Stichtag. Der hätte alles gelöscht, was das Kind seit dem ersten gelernt hat.
- Darum lehnt `PATCH` seit B-737 das Verlassen von „scharf“ mit `409 planner_already_live` ab. Das Vater-Web zeigt nach dem Stichtag keinen
  Ausschalter mehr („Seit dem Stichtag wirksam – der Tagesplaner lässt sich nicht mehr ausschalten.“). Gewählt wurde die vorsichtigste
  Lesart ohne Migration: kein Datenverlust, aber auch keine Notbremse über den Modus.
- Einzelne Tage überbrückt die Pause (`children/{id}/pauses`): kein Malus, die Serie bleibt stehen.
- **Eine frühere Entscheidung setzt das Zurückschalten voraus:** [B-1039](B-1039-umschalten-scharf-umschalttag-und-wochenziel.md)
  Entscheidung 2 („die angebrochene Woche wird beim Zurückschalten übersprungen“) regelt, was beim Wechsel von „scharf“ zurück gilt. Die Regel
  ist gebaut, über die API aber seit B-737 nicht erreichbar.

## Frage an den Vater

Reicht die Pause als Notbremse? Oder soll der Planer nach dem Stichtag wieder aus- und einschaltbar sein, ohne erneuten Reset? Das zweite
bräuchte eine dauerhafte Marke „Stichtag gesetzt“ am Kind (Migration), damit das Wiedereinschalten ohne Reset auf „scharf“ geht.

## Entscheidungen

1. **Nach dem Stichtag lässt sich der Planer nicht mehr ausschalten; die Pause (`children/{id}/pauses`) ist die Notbremse.**
   Begründung: Ein zweiter Stichtag löschte den Lernstand seit dem ersten (siehe `409 planner_already_live`); eine dauerhafte Marke
   „Stichtag gesetzt“ wäre eine Migration für einen Fall, den keiner braucht, solange ein kranker Tag oder eine Auszeit über die
   Pause geht. Kosten: kein „zurück in den Schatten“ – wer es doch will, meldet es als eigene Story.
2. **B-1039 Entscheidung 2 (angebrochene Woche beim Zurückschalten überspringen) bleibt gebaut, aber über die API unerreichbar.**
   Kosten: toter Pfad im Planer; er ist getestet und schadet nicht.

## Verlauf

- **2026-11-29** — angelegt (Nachtlauf A); die Sperre ist gebaut und getestet (`StichtagTests.Stichtag_prueft_Rolle_Eigentum_Bestaetigung_und_laeuft_einmal`).
- **2026-12-14** — Entscheidung: Pause genügt als Notbremse, nichts zu bauen → `verworfen`. Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Nachtlauf b, [Protokoll](../pm-sitzung-2026-12-14-b.md)).
