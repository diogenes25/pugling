---
tags: [typ/story, status/idee, bereich/training, bereich/frontend, rolle/student]
aliases: [Abschreiben mit Auslassungszeichen, Lernkarte OK gesperrt bei „…“]
status: idee
prio: P1
art: Defekt
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-04.md
grund: ""
ersetzt_durch: []
---

# B-1544 · Die Lernkarte lässt ein Wort mit „…“ nicht abschreiben – „OK“ bleibt gesperrt

**Beobachtet** von Theodor am 2026-11-28, 20:03, als Rückmeldung zur Karte „nicht nur …, sondern auch“ → „non solum …,
sed etiam“ (Plan 14, Position 195): „Richtig abgeschrieben. trotzdem kann ich nicht OK drücken.“ Die Meldung steht seit
sechs Tagen offen.

## Ist-Stand am Code (gemessen 2026-12-04)

- Im Schritt „abschreiben“ gibt `abgeschrieben(eingabe, wort)` (`frontend/src/sohn/Lernkarte.tsx:36-41`) „OK“ nur frei,
  wenn `normalizeAnswer` der Eingabe gleich `normalizeAnswer` einer Klammerform des Worts ist. Ein Auslassungszeichen
  kennt sie nur als `...` → `…` mit **gleichem** Leerraum drumherum.
- Nachgerechnet mit derselben Normalisierung gegen „non solum …, sed etiam“: angenommen werden nur
  `non solum …, sed etiam` und `non solum ..., sed etiam`. **Abgelehnt** werden `non solum..., sed etiam` (am Handy die
  übliche Schreibweise), `non solum, sed etiam`, `non solum … sed etiam`, `non solum sed etiam`.
- Der Server sieht „…“ dagegen als weglassbaren Platzhalter (`AnswerVariants.cs:67, 88, 102, 191`) – im Erinnern-Schritt
  wäre die Antwort also richtig, an die das Kind gar nicht herankommt.
- Der Abschreib-Schritt hat **keinen Ausweg**: kein „Weiß nicht“, kein „Überspringen“ (`Lernkarte.tsx:133-150`). Das Kind
  steckt fest, bis es die Runde verlässt.
- Betroffen in der echten DB: **32 von 1670** Vokabeln tragen `…` oder `...` im Wort (Englisch, Französisch, Latein),
  z. B. „Dear Sir or Madam, …“, „aussi … que“, „It was a pity that ...“.

## Ansatz (für die Ausformulierung)

Regel an die Senke: die Abschreib-Prüfung soll dieselben Formen annehmen wie der Server – also den Platzhalter
weglassbar und den Leerraum um ihn egal. Die gemeinsame Fallliste `docs/fallliste-antwortvergleich.json` (B-493) ist der
Ort, der Client und Server zusammenhält; neue Fälle gehören dorthin, nicht nur in einen Komponententest. Zu klären: ob
der Abschreib-Schritt zusätzlich einen Ausweg braucht (Sackgasse grundsätzlich, nicht nur bei „…“).

## Verlauf

- **2026-12-04** — angelegt im PM-Loop aus Theodors Rückmeldung (echte DB, Kopie) und am Code nachgerechnet.
