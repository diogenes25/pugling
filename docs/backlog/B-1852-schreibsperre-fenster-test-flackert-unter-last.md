---
tags: [typ/story, status/idee, bereich/test, rolle/supervisor]
aliases: [Schreibsperre-Fenster-Test flackert unter Last]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-13-g.md (Release-Suite Sprint 271)
unverifiziert: true
grund: ""
entgangen_bei: []
ersetzt_durch: []
---

# B-1852 · `SchreibsperreFensterTests.Etappe_Hinzufuegen_Neben_Ziel_Loeschen_Endet_Nie_Im_500` flackert unter Last

In der vollen Release-Suite des Nachtlaufs g (2026-12-13, Sprint 271, 23 min statt sonst 16 min, parallel liefen weitere
Nachtlauf-Sitzungen) fiel der Fall an `SchreibsperreFensterTests.cs:189`: das Hinzufügen der Etappe antwortete `404 not_found`
statt `201` – das Löschen des Ziels lag offenbar **vor** dem Lesen des Schreibers, nicht im Fenster (`DeleteInWriteWindow`).
Allein lief die Klasse gegen denselben Build grün (11/11). Der Lauf g hat an Zielen, Etappen und der Sperre nichts geändert
(nur Dev-Seed und Vater-Startseite). Vermutet: das Fenster hängt an der Reihenfolge der `Objectives`-Lesungen, die unter Last
anders fällt; ungeprüft. Herkunft des Tests: B-1731.

## Verlauf

- **2026-12-13** — angelegt aus dem Nachtlauf g (außerhalb seines Reviers, bewusst nicht angefasst).
- **2026-12-14** — Messung Nachtlauf G: Release-Suite unter Last (53 min 50 s, andere Nachtläufe parallel) 3 rot (`SchreibwegMessungTests.Messung_Verlauf`
  5 m 22 s, `ImpersonationTests.Lesegang…` 1 m 48 s, `ProbeKlausurTests.Antwort_Neben_Uebung_Loeschen…` 29 s); dieselben drei plus `StichtagTests` allein: 57/57 grün in 44 s.
  Dieser Test (`SchreibsperreFensterTests`) fiel diesmal nicht. Lastflackern ist bestätigt, die Ursache je Test nicht untersucht: bleibt `idee`.
- **2026-12-14** — Nachtlauf 2/C, Messung unter erzwungener Last: 30 Rechenprozesse (`node -e "while(true){}"`) auf einer 20-Kern-Maschine neben den parallelen Nachtläufen; die Klasse lief vier Mal, jeder Lauf dauerte 2 m 5 s bis 2 m 16 s (ohne Last rund 30 s): **0 von 4 Läufen rot, 44 von 44 Fällen grün**. Nicht reproduzierbar; ohne reproduzierte Ursache wird kein Code geändert (Vermutung „Fenster hängt an der Lesereihenfolge“ bleibt unbelegt, das Fenster wartet höchstens 3 s auf das Löschen, `DeleteInWriteWindow.FireAsync`). Bleibt `idee`.
- **2026-12-14** — Nachtlauf 3/C: nicht erneut gemessen (vier Läufe unter Last ohne Rot, siehe oben; keine neue Vermutung). Bleibt `idee`.
- **2026-12-15** (Nachtlauf h) — Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten. Nachgeprüft: Der Schreibpfad ist wie beschrieben (`ObjectiveService.AddKeyResultAsync` liest `Objectives` erst *in* der Transaktion; `DeleteInWriteWindow` feuert erst nach dem Prüf-Lesen), Timer-Hosts sind in Testhosts aus. Messung unter erzwungener Last: 40 Rechenprozesse (`node -e "while(true){}"`), Fall einzeln, 6 Läufe gestartet, 5 mit Ergebnis (1 m 32 s bis 2 m 8 s): **0 von 5 rot**; der sechste lieferte keine lesbare Ergebniszeile (zusammen mit 0 von 4 aus Nachtlauf 2/C: 0 von 9 gesehen). Keine Ursache am Test belegt, daher keine Codeänderung (Wartezeiten würden nur kaschieren). Bleibt `idee`; erneut aufmachen, sobald ein Rot mit vollständiger Meldung (`write …`/`delete …`-Text) vorliegt.

## Entscheidungen

1. **Nicht ohne Beleg ändern:** der Fall ist in neun Lastläufen nicht gefallen, die Vermutung (Lesereihenfolge) ist unbelegt. *Kosten:* das Flackern kann in einer vollen Suite weiter auftreten und einen Lauf rot färben.
