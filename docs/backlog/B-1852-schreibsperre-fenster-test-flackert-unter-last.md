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

- **2026-12-16** (Nachtlauf 1216b/f) — Freigabe des Nutzers (Autonomer Modus) 2026-12-16, Entscheidung nach Empfehlung des Agenten. Messung: Klasse `SchreibsperreFensterTests` zehnmal hintereinander unter 40 Rechenprozessen (`node -e "while(true){}"`, 20 Kerne, daneben fünf weitere Nachtläufe), Release: **10 von 10 Läufen grün, 110 von 110 Fällen** (Laufzeit 2 m 21 s bis 5 m 54 s statt ~30 s). Zusammen mit 0 von 9 der Vorläufe: 0 von 19 gesehen. Nicht reproduzierbar. Gebaut stattdessen die Diagnose, die dem nächsten Rot fehlte: `DeleteInWriteWindow.Trace` hält den als Prüfung gezählten und den auslösenden Befehl (Text, Transaktion ja/nein, Thread), und `AssertPairAsync` hängt ihn an die Fehlermeldung (`… - window: check: … | fired by: …`). Rote Probe: ein Tippfehler im ersten Wurf (Kürzen nach der Länge des Originals statt des geglätteten Texts) ließ 6 von 11 Fällen mit „the delete must have started inside the writer's request“ fallen, nach der Korrektur 11/11 – die Meldung trägt also nachweislich ihren Zweig. Bleibt `idee`; mit der Trace-Zeile im Rot lässt sich die Lesereihenfolge belegen oder widerlegen.

- **2026-12-17** — Nachtlauf Spur c (Sonnet), Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Nicht erneut gemessen: 0 von 19 gesehen (Stand 2026-12-16), Entscheidung 1 gilt; die Trace-Zeile im nächsten Rot bleibt der Weg. In dieser Spur lief `SchreibsperreNachzugTests` (andere Klasse als `SchreibsperreFensterTests`). Bleibt `idee`.
