---
tags: [typ/story, status/in-arbeit, bereich/training, rolle/student]
aliases: []
status: in-arbeit
prio: P2
art: Wunsch
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: "Friedrich-Testdurchlauf 2026-12-08 (Kopie der DB, API-Seite)"
unverifiziert: true
wartet_auf: "Abnahme von B-1561 (Arcade-Probe des Vaters)"
grund: ""
ersetzt_durch: []
---

# B-1565 · Vokabel-Fehler zeigen mehr als das richtige Wort: Wortart und Beispielsatz

Nach einer falschen Vokabelantwort erscheint nur das richtige Wort (z. B. "l'hiver (m.)" → "der Winter"), ohne Wortart, ohne Beispiel, ohne Hinweis auf das Geschlecht. Überschneidung mit B-1561 (Hilfe-Leiter, Auflösung mit Erklärung) – erst nach dessen Abnahme prüfen, ob dies noch fehlt.

## Verlauf

- **2026-12-08** — angelegt (Quelle: Friedrich-Testdurchlauf auf einer Kopie der DB, Französisch, siehe Sitzung vom 2026-12-08).
- **2026-12-12** — zurückgestellt im Auftrag des Nutzers (Delegation vom 2026-12-12, siehe B-1564): erst nach der Abnahme von
  [B-1561](B-1561-hilfe-leiter-fuer-jede-aufgabe.md) gegen das prüfen, was Friedrich dann tatsächlich sieht – vorher entschiede das
  Grillen gegen einen Stand, den das Kind nie gesehen hat.
- **2026-12-14** — Nachtlauf 2/D (Sonnet), Freigabe des Nutzers (Autonomer Modus), Entscheidung nach Empfehlung des Agenten: **Creator-Seite gebaut**, Sohn-Anzeige gehört Spur E. Das Feld gibt es schon (`VocabItem.Explanation`, B-583; die Anzeige nach der Antwort ist B-1561). Der KI-Creator schreibt jetzt je Wort optional einen Beispielsatz mit Wortart/Geschlecht (`VocabularyDraftItem.Explanation`); C# behält ihn nur, wenn er das Wort benutzt und höchstens 200 Zeichen hat (sonst weg, ohne Reparatur-Runde). `ErklaerungJeAufgabeTests` (3 Fälle, geteilt mit B-1566). Rote Probe: Wort-Prüfung ausgehebelt (und B-1566-Mutanten) → erwartet 3 rot, gemessen 3. Offen: was Friedrich nach B-1561 tatsächlich sieht; bestehende Übungen tragen die Felder erst nach neuer Erzeugung.
- **2026-12-17** — Nachtlauf Spur e (Sonnet), Freigabe des Nutzers (Autonomer Modus) 2026-12-16, Entscheidung nach Empfehlung des Agenten.
  **Am Code nachgeprüft:** die Sohn-Anzeige gibt es schon – `Lektion.tsx` zeigt `explanation` des Reviews bei richtig, falsch und
  Aufgeben (Vokabeln: `ExerciseItem.Explanation` über `ExerciseContentResolver`; Regelaufgaben: `RuleHint`). Per Rollengang als Sohn
  gegen eine Wegwerf-Instanz belegt: falsche Vokabelantwort liefert `explanation` („m. – En hiver, il neige. …“), die Regelaufgabe
  ihren je Aufgabe eigenen Hinweis. Gebaut wurde nur, was fehlte: das Etikett „💡 Regel:“ sagte bei einem Vokabel-Beispielsatz das
  Falsche, jetzt „💡 Zum Merken:“ (en „To remember:“). Betroffene Bestandstests (vorhergesagt): `Lektion.test.tsx:263-264`,
  `SohnPractice.test.tsx:706,711` – angepasst, 140/140 grün.
  **Offen:** Bestehende Übungen tragen die Felder erst nach neuer Erzeugung oder dem Datenlauf von B-1561; für Wörter ohne gepflegte
  Erklärung leitet der Server nichts ab (Wortart/Geschlecht aus dem Vokabelspeicher) → als Idee B-3700.

- **2026-12-17** — Nachtlauf Spur c (Sonnet), Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. **Rest geschlossen, was der Nachtlauf schließen kann:** B-3700 liefert jetzt auch für Wörter ohne gepflegte Erklärung Wortart und Geschlecht (abgenommen). Übrig bleibt allein, was Friedrich nach der Abnahme von [B-1561](B-1561-hilfe-leiter-fuer-jede-aufgabe.md) tatsächlich sieht – Beobachtung des Vaters. Bleibt `in-arbeit`, `wartet_auf` unverändert auf diese Abnahme.
