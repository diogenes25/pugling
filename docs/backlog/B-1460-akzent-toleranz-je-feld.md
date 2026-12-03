---
tags: [typ/story, status/abgenommen, bereich/training, rolle/student, lerntechnik/vokabeln]
aliases: [Akzent-Toleranz je Feld]
status: abgenommen
prio: P3
art: Wunsch
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: "Review zu B-625 im Nachtlauf f, 2026-12-02 (pugling-reviewer, Fund 3)"
grund: ""
ersetzt_durch: []
---

# B-1460 · Zählt ein Akzentfehler in einem von mehreren Feldern halb?

Seit [B-625](B-625-ein-eingabefeld-je-bedeutung.md) wird ein Eintrag mit mehreren Formen Feld für Feld gewertet. Die
Akzent-Toleranz aus [B-624](B-624-akzentfehler-nicht-ganzer-fehler.md) (Position mit `AccentLenient`: falsch nur am
Akzent ⇒ halb) greift dort nicht mehr: ein Feld ohne Akzent zählt als Fehltreffer.

Beispiel: „dès que, aussitôt que“ auf einer nachsichtigen Position. Das Kind tippt „des que“ / „aussitot que“ – 0 von
2 Treffern, Kasten 1. Vor B-625 war „des que“ allein schon halb.

## Frage an den Vater (beantwortet 2026-12-03)

Soll ein Feld, das nur am Akzent scheitert, auf einer nachsichtigen Position als Treffer für die Hälften-Schwelle
zählen (dann wäre „des que / aussitot que“ halb), oder bleibt es ein Fehltreffer, weil B-625/1 die Karten bewusst
schwerer macht? Die Entscheidungen von B-625 und B-624 sagen dazu nichts; der Nachtlauf hat es darum nicht entschieden.

## Entscheidung

1. Ein Feld, das nur am Akzent scheitert, zählt für die Hälften-Schwelle als getroffen – nur auf einer Position mit
   `AccentLenient`; sonst ist das Feld falsch. Enthält die Antwort ein solches Feld, ist das Ergebnis höchstens „halb“,
   nie „richtig“ (Ausgang B-624: Kasten hält, keine Münzen, Combo hält). Der Abschlusstest bleibt binär.

## Akzeptanzkriterien

1. Nachsichtige Position, „dès que, aussitôt que“: „des que“ / „aussitot que“ ⇒ halb; „dès que“ / „aussitot que“ ⇒ halb.
2. Ohne `AccentLenient`: „des que“ / „aussitot que“ ⇒ falsch (Kasten 1).
3. Alle Felder richtig mit Akzenten ⇒ richtig; der Test wertet ein Akzent-Feld falsch.

## Verlauf

- **2026-12-02** — als Frage aufgenommen (Nachtlauf f, Review zu B-625).
- **2026-12-03** — entschieden von der Orchestrierung stellvertretend für den Vater (Antwort 1); geschätzt S, keine
  Migration, kein Vertragsbruch; gebaut im Nachtlauf f, Sprint 1b, zusammen mit den Review-Fixes von B-625.
- **2026-12-03** — **abgenommen** (Nachtlauf f, Sprint 1b; Commits `bc6a7a1c`, `c5bd9004`): AK 1–3 in
  `EingabefeldJeTeilTests.Akzent_Je_Feld_Zaehlt_Nur_Zur_Haelfte`, Üben in
  `EingabefeldJeTeilPfadTests.Ueben_Akzent_Im_Feld_Zaehlt_Auf_Nachsichtiger_Position_Halb`, Mischrunde in
  `MischrundeWertungTests.Akzentfelder_Zaehlen_Nur_Auf_Milder_Position_Zur_Haelfte`; Mutanten rot, Re-Review ohne
  offenes 🔴/🟡. Rollengang gemeinsam mit B-625.
