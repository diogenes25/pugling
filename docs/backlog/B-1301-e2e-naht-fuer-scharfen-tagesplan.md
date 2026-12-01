---
tags: [typ/story, status/idee, bereich/lehrplan, bereich/test]
aliases: [E2E-Naht scharfer Tagesplan]
status: idee
prio: P2
art: Aufräumen
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-01-nachtlauf.md
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-1301 · Eine E2E-Spec kann keinen scharfen Tagesplan mit Aufgaben herstellen

Im Nachtlauf 2026-12-01 sollte `tagesplan-eingriff.spec.ts` den Rollengang von B-1203 (Vater streicht) und B-1206 (Sohn liest die
Begründung) wiederholbar machen. Das geht per API nicht: der Stichtag ist der einzige Weg in den scharfen Modus, und er legt den heutigen
Plan sofort aus null Positionen an (B-1039, `PlannerCutoffService` nach dem Commit). Dieser Plan bleibt für den Tag eingefroren, Aufgaben
gibt es frühestens am Folgetag. Kein Spec bereitet die E2E-DB direkt vor (`frontend/e2e/temp-paths.ts` kennt nur den Pfad). Darum laufen
alle Wege durch einen scharfen Plan nur als Integrationstest oder als Gang an einer DB-Kopie mit per SQL gesetztem Plan.

Offen: eine Test-Naht – etwa ein Seed-Schritt in `e2e/global-setup.ts`, der für ein E2E-Kind einen scharfen Plan schreibt, oder ein nur im
Development-Modus erreichbarer Endpunkt. Beides ist eine Abwägung (Testcode in der API gegen rohes SQL im Test), daher hier als Idee.
