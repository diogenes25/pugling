---
tags: [typ/story, status/abgenommen, bereich/training, bereich/backend, rolle/student]
aliases: [Wortart und Geschlecht ohne gepflegte Erklärung]
status: abgenommen
prio: P3
art: Wunsch
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
nachgeschaut: ""
quelle: Nachtlauf Spur e 2026-12-17, Ernte aus B-1565
unverifiziert: false
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-3700 · Vokabel-Fehler: Wortart und Geschlecht aus dem Vokabelspeicher ableiten, wenn keine Erklärung gepflegt ist

B-1565 zeigt nach einem Fehler die gepflegte Erklärung (Beispielsatz). Hat der Autor keine geschrieben – bei den Bestandsübungen der
Söhne fast überall –, bleibt das Blatt bei Wort und Lösung. Der Vokabelspeicher kennt Wortart (`PartOfSpeech`) und den Artikel
(`ArticleHint`); der Server könnte daraus eine Ersatzzeile bilden („Nomen, maskulin“).

Offene Fragen: Wortlaut deutsch/englisch (Produktinhalt oder Oberfläche?), nie die Lösung verraten (Artikel steckt oft in der
Lösung), Bestandstests mit `explanation: null` bei Vokabeln.

## Verlauf

- **2026-12-17** — angelegt (Nachtlauf Spur e, Ernte).

## Entscheidungen

*Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten.*

1. **Ersatz-Erklärung aus dem Vokabelspeicher, nur wo keine gepflegte da ist:** Nomen mit bekanntem Geschlecht → „Nomen, maskulin/feminin/neutrum“, Verb → „Verb“, Adjektiv, Adverb; alles andere (Wortart unbekannt, Nomen ohne Geschlecht) bekommt keine. Die gepflegte Erklärung gewinnt immer. *Kosten:* eine dünne Zeile statt eines Beispielsatzes; sie ist besser als nichts, ersetzt aber keinen Autor.
2. **Deutscher Produkttext**, wie die Erklärungen selbst (die Söhne lernen auf Deutsch); in der englischen Oberfläche bleibt die Zeile deutsch. *Kosten:* gemischte Sprache im englischen Etikett „To remember:“.
3. **Sie reist nur im Ergebnis nach der Antwort** (`ReviewOutcome.Explanation`), nie auf der Karte; sie nennt Wortart und Geschlecht, nie die Lösung – der Server gibt sie bei Treffer wie Fehler aus (wie die gepflegte). *Kosten:* auch nach einer richtigen Antwort steht die Zeile da; das ist die Linie der gepflegten Erklärung.

- **2026-12-17** — Nachtlauf Spur c (Sonnet), Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. **Am Code nachgeprüft:** `ExerciseContentResolver.ResolveVocabularyItemsAsync` setzt `Explanation: r.Explanation`; der Resolver trägt den Vokabelspeicher schon (`PartOfSpeech`, `Noun.Genus`) – einen `ArticleHint` im Sinn der Story gibt es als Hinweis auf der Karte, nicht als Erklärung. Gebaut: `WordClassNote` im Resolver. Test `Ohne_Erklaerung_Zeigt_Der_Fehler_Die_Wortart` (6 Fälle: maskulin, feminin, Verb, gepflegte gewinnt, Other, Nomen ohne Geschlecht). Rote Probe (Fallback entfernt): erwartet 3 rot (maskulin, feminin, Verb), gemessen 3. Bestandstests mit `explanation: null` bei Vokabeln (`PositionPracticeFlowTests:594` u. a.) laufen auf Wortart `Other` und blieben grün (42/42 der Familie). Reviewer: Leck vor der Antwort geprüft (nur zwei Lesestellen, beide Review-Ergebnis) – kein Fund. Rollengang-Ersatz: Integrationstest über den echten Antwortweg (Sohn-Review).
