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

# B-1566 · Grammatik-Erklärung je Aufgabe mit eigenem Beispiel statt derselben Regelzeile

Bei Pos. 216 (me/te/nous/vous) zeigen drei verschiedene Aufgaben dieselbe Regelzeile "mich/mir → me, dich/dir → te …"; nur der letzte Fall bekommt einen Zusatz. Die Regel erklärt nicht, warum das Pronomen vor dem Verb steht. Vorschlag: je Aufgabe ein kurzer Satz, der genau diesen Fall erklärt. Überschneidung mit B-1561 (Satz-Erklärungen, Regelhinweise) – erst nach dessen Abnahme prüfen.

## Verlauf

- **2026-12-08** — angelegt (Quelle: Friedrich-Testdurchlauf auf einer Kopie der DB, Französisch, siehe Sitzung vom 2026-12-08).
- **2026-12-12** — zurückgestellt im Auftrag des Nutzers (Delegation vom 2026-12-12, siehe B-1564): erst nach der Abnahme von
  [B-1561](B-1561-hilfe-leiter-fuer-jede-aufgabe.md) gegen das prüfen, was Friedrich dann tatsächlich sieht – vorher entschiede das
  Grillen gegen einen Stand, den das Kind nie gesehen hat.
- **2026-12-14** — Nachtlauf 2/D (Sonnet), Freigabe des Nutzers (Autonomer Modus), Entscheidung nach Empfehlung des Agenten: **Creator-Seite gebaut**. Grammatik: der Prompt verlangt je Aufgabe einen Hinweis zu genau diesem Fall, und dieselbe Regelzeile unter zwei Aufgaben ist ein Regelverstoß (Reparatur-Runde, `GrammarStrategy`) – das ist Friedrichs Pos. 216. Übersetzung: optionale Erklärung je Satz (`TranslationDraftItem.Explanation` → `TranslationItem.Explanation`). Bestandstest `Uebersetzung_und_Grammatik_entstehen_ebenfalls_selbstgetestet` pinnte zwei gleiche Hinweise und wurde angepasst (zählt 1, Fünfer-Zähler 2). Proben siehe B-1565. Offen: Sohn-Anzeige (Spur E), bestehende Übungen bleiben, bis sie neu erzeugt werden.
- **2026-12-17** — Nachtlauf Spur e (Sonnet), Freigabe des Nutzers (Autonomer Modus) 2026-12-16, Entscheidung nach Empfehlung des Agenten.
  **Am Code nachgeprüft:** die Sohn-Anzeige gibt es schon – `Lektion.tsx` zeigt `explanation` des Reviews bei richtig, falsch und
  Aufgeben (Vokabeln: `ExerciseItem.Explanation` über `ExerciseContentResolver`; Regelaufgaben: `RuleHint`). Per Rollengang als Sohn
  gegen eine Wegwerf-Instanz belegt: falsche Vokabelantwort liefert `explanation` („m. – En hiver, il neige. …“), die Regelaufgabe
  ihren je Aufgabe eigenen Hinweis. Gebaut wurde nur, was fehlte: das Etikett „💡 Regel:“ sagte bei einem Vokabel-Beispielsatz das
  Falsche, jetzt „💡 Zum Merken:“ (en „To remember:“). Betroffene Bestandstests (vorhergesagt): `Lektion.test.tsx:263-264`,
  `SohnPractice.test.tsx:706,711` – angepasst, 140/140 grün.
  **Offen:** Bestehende Übungen tragen die Felder erst nach neuer Erzeugung oder dem Datenlauf von B-1561; für Wörter ohne gepflegte
  Erklärung leitet der Server nichts ab (Wortart/Geschlecht aus dem Vokabelspeicher) → als Idee B-3700.

- **2026-12-17** — Nachtlauf Spur c (Sonnet), Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Nichts Neues zu bauen: Creator (B-1566, 2026-12-14) und Sohn-Anzeige (Spur e, 2026-12-17) stehen; die Erklärung je Regelaufgabe kommt über `RuleHint`. Offen allein die Beobachtung nach der Abnahme von [B-1561](B-1561-hilfe-leiter-fuer-jede-aufgabe.md). Bleibt `in-arbeit`.
