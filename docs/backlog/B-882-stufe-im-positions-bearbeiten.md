---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/supervisor]
aliases: [Stufe im Bearbeiten, wartender Aufstieg sichtbar]
status: abgenommen
prio: P2
art: Wunsch
groesse: ""
wo: beides
migration: nein
vertragsbruch: nein
quelle: "Review von B-849 und B-841 im Nachtlauf 2026-11-23-e (docs/pm-sitzung-2026-11-23-e.md)"
unverifiziert: false
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-882 · Die Stufe einer bestehenden Position ändern und einen wartenden Aufstieg sehen

## Idee

Zwei Lücken an derselben Stelle des Vater-Webs, beide aus Reviews des Aufbau-Wegs:

1. Das Bearbeiten-Formular einer Position kann die Stufe nicht ändern, obwohl `UpdatePositionDto.currentBuildLevel`
   es kann (B-848: mit Prüfung gegen offene Runden, `build_level_in_play`). Die Norm „jeder Endpunkt braucht ein UI“
   ist damit nur halb erfüllt; heute geht es nur über die API.
2. Seit B-849 kann ein Aufstieg auf den nächsten Lerntag warten (`PlanPosition.BuildLevelEffectiveOn`). Die Zeile zeigt
   die heute gespielte Stufe; dass morgen eine höhere gilt, sieht der Vater nirgends, und `PositionResponse` trägt das
   Datum nicht. Der Vater kann einen wartenden Aufstieg auch nicht „sofort“ setzen: dieselbe Stufe zu senden ist keine
   Änderung.

## Zu entscheiden (im Dialog, `Wunsch`)

- Soll der Vater einen wartenden Aufstieg sehen („ab morgen Stufe 2“), und soll er ihn vorziehen können?
- Darf die Stufe im Bearbeiten-Formular auch auf „ohne Aufbau-Weg“ zurück (heute kennt der Server kein Zurücksetzen auf
  `null`, siehe B-702 Verlauf vom 2026-11-23)?

## Verlauf

- **2026-11-23** — Aus den Reviews von B-849 und B-841 aufgenommen (Nachtlauf E); bewusst nicht im Sprint gebaut, weil
  beide Punkte eine Entscheidung brauchen, die B-704 nicht hergibt.
- **2026-11-24** — Hinweis aus dem Review von B-702 (Sprint 126): `BuildPath.Since` ist seit B-702 im Vertrag (der Tag, ab
  dem die gespielte Stufe gilt; `null`, solange ein Aufstieg wartet). Wer die Zeit auf der Stufe zeigt, entscheidet mit:
  Setzt der Vater bei wartendem Aufstieg die Stufe zurück auf die, die das Kind gerade spielt, beginnt `Since` heute –
  der Beginn der Vorstufe ist beim Aufstieg schon überschrieben worden.

## Entscheidungen (Nachtlauf 2/C, nach Empfehlung des Agenten)

1. **Der Vater sieht einen wartenden Aufstieg** („höhere Stufe ab 16.07.2027“) – `PositionResponse.BuildLevelFrom`, nur gesetzt, solange der Aufstieg wartet. Begründung: sonst widerspricht die Zeile („Stufe 1“) dem Kind („Stufe 2 morgen“).
2. **Er kann ihn vorziehen:** dieselbe Stufe noch einmal senden, solange einer wartet, gilt sofort (gleiche Prüfung wie jede Stufenänderung, inkl. `build_level_in_play`); im Web der Knopf „Jetzt spielen“. Kosten: ein Echo der angezeigten Stufe kann vorziehen – gewollt, der Vater hat sie gesehen.
3. **Kein Zurück auf „ohne Aufbau-Weg“.** Begründung: der Server kennt es nicht (B-702), und eine Übung ohne Weg zurückzustellen bräuchte Regeln für laufende Runden und Lernstand. Kosten: nur Löschen und neu anlegen geht. Bleibt offen.
4. **Geteilt:** das Auswahlfeld der Stufe im Bearbeiten-Formular ist [B-3201](B-3201-stufe-im-bearbeiten-formular-waehlen.md) (die Zeile kennt die Unit der Übung nicht und müsste sie nachladen).

## Verlauf (Nachtlauf 2/C)

- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Gebaut: Vertrag `BuildLevelFrom`, `PlanPositionsController` (Map + `raiseWaits`), Web (Pille + „Jetzt spielen“, `aufstiegWartetText`). Test `Wartender_Aufstieg_Ist_Sichtbar_Und_Laesst_Sich_Vorziehen`; Bestandstests `AufbauStufe*` 39/39, Vertragstore 125/125. Rote Probe (`|| raiseWaits` entfernt): erwartet `(2, null)`, gemessen `(2, 16.07.2027)`. Vitest `StartLevelField`/`PlanPositions` 106/106. Rollengang nicht im Browser. Keine Migration (Feld nur im Vertrag). `in-arbeit` bis B-3201 (Auswahlfeld).
- **2026-12-14** — Nachtlauf 3/B: Auswahlfeld gebaut (B-3201); es fehlt nur noch der Rollengang im Browser, dann `abgenommen`.

- 2026-12-15 Rollengang: Start-Stufe-Feld grün (siehe B-3201). Der Pfad ‚höhere Stufe ab …/Jetzt spielen‘ (wartende Beförderung) braucht einen bestandenen Kindertest und wurde im Browser nicht erreicht – bleibt in-arbeit.
- 2026-12-15 Rollengang grün (Wegwerf-DB, Übung mit Vorstufe, wartender Aufstieg gesetzt): Zeile zeigt „höhere Stufe ab 16.12.2026“ und „Jetzt spielen“; bei offener Runde 409 mit deutschem Text, nach Beenden der Runde „Die höhere Stufe wird ab jetzt gespielt.“, Zeile „Stufe 2 von 2“. Abgenommen.
