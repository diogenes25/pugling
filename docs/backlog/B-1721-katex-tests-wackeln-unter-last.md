---
tags: [typ/story, status/idee, bereich/frontend, rolle/entwickler]
aliases: [KaTeX-Tests wackeln unter Last]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-11-c.md
unverifiziert: true
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1721 · Formel-Tests fallen im vollen Vitest-Lauf unter Last

Gemessen im Nachtlauf Spur c vom 2026-12-11, während drei Nachbarspuren parallel bauten (21 dotnet/node-Prozesse): zwei volle
Vitest-Läufe, je **1 rot von 2018** – einmal `src/sohn/Wissensgrad.test.tsx` „WortZeile – Formeln (B-1495) › setzt die Formel
der Vorgabe und der Lösung“, einmal `src/sohn/Formeln.test.tsx` „setzt die Formel im Aufgabentext“. Einzeln und zu viert
(`Formeln`, `Wissensgrad`, `VaterAuswertung.problemwoerter`, `PlanPositions.bericht`) 26/26 grün; ein voller Lauf ohne die
Last derselben Stunde war 2018/2018 grün.

Vermutung (ungeprüft): `MathText` lädt KaTeX per dynamischem `import()`, die Tests warten mit dem `waitFor`-Vorgabewert
(1000 ms) auf `.katex` – unter Last dauert der erste Import länger. Zu klären: ob ein vorgeladenes KaTeX im Test-Setup oder ein
längeres `waitFor` je Formel-Test die richtige Reparatur ist (ein Vorladen würde den Quelltext-Zwischenstand unprüfbar machen).

## Verlauf

- **2026-12-11** — angelegt im Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-11-c.md)); außerhalb des Sprint-Diffs, ohne
  Zählung.
