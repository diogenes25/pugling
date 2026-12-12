---
tags: [typ/story, status/verworfen, bereich/lernen, bereich/frontend, rolle/student, rolle/supervisor]
aliases: [Lernzeit-Timer, Mindestlernzeit, Zeit absitzen]
status: verworfen
prio: P2
art: Wunsch
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: Feedback von Friedrich/Vater, 2026-12-04
grund: "zusammengelegt mit B-781 (derselbe Bedarf; Tempo, Vater-Sicht und ein Wert für Kind und Vater sind dort Entscheidungen 4–5)"
ersetzt_durch: [B-781]
---

# B-1549 · Aktive Lernzeit als Timer sichtbar machen – und das Tempo daneben, damit niemand Zeit absitzt

Der Vater verlangt mindestens **eine Stunde aktive Arbeit** am Tag. Das Kind soll sehen, wie viele Minuten es
heute aktiv gearbeitet hat, und – daneben – wie viel es in einer Minute schafft (Tempo, z. B. Karten oder
Treffer je Minute). Zweck: **Absitzen verhindern**, nicht Zeit messen um der Zeit willen.

## Ist-Stand am Code (Vorab, ungeprüft)

- Aktive Sekunden werden je Session gezählt: `PositionPracticeController.cs:290-297` (Heartbeat, je Schlag auf
  120 s geklemmt), gespeichert in `StudyPlanEntities.cs:143` (`ActiveSeconds`); `MetricsService.cs:41` summiert.
- Die frühere Tagesanforderung `DailyMinutesRequired` gibt es im Code **nicht mehr** (nur noch in
  `docs/vokabeltraining-prozess.md:49`) – die Stunde ist heute eine **mündliche Vorgabe des Vaters**, nicht
  durchgesetzt.
- Eine Kind-seitige Anzeige der Tageszeit habe ich nicht gefunden (`git grep ActiveSeconds -- frontend/src`: leer).

## Offene Punkte

1. **Nur anzeigen oder auch erzwingen?** Empfehlung: erst anzeigen (Timer + Tempo); die Mindestzeit als
   Pflicht-Bedingung erst, wenn die Anzeige trägt.
2. **Wie wird „aktiv" geprüft?** Der Heartbeat zählt Zeit, auch wenn nur die Seite offen ist. Absitzen =
   Karte offen lassen. Naheliegend: aktiv nur, wenn zwischen Antworten weniger als N Sekunden liegen; Tempo
   (richtige Antworten/Minute) als Gegenprobe. Grenze N und Tempo-Untergrenze entscheidet der Vater.
3. **Zählt die Spielzeit (Turmspiel) mit?** Sie hat ihren eigenen Zähler (`TowerGameService`); Empfehlung: nein.
4. **Je Kind einstellbar?** Mindestminuten am Child, nicht global (Friedrich ≠ Theodor).
5. Zählen Hausaufgaben/Klassenarbeits-Lernen mit?

## Akzeptanzkriterien (Entwurf)

1. Die Startseite des Kindes zeigt die heute aktiv gearbeiteten Minuten und das Tempo je Minute.
2. Eine offen gelassene, nicht bediente Karte erhöht die aktive Zeit nicht über die gewählte Grenze hinaus.
3. Der Vater sieht dieselbe Zahl je Kind und Tag.

## Verlauf

- **2026-12-04** — angelegt (Quelle: Friedrichs Feedback). Ist-Stand nur vorab gesichtet, `unverifiziert`.
- **2026-12-12** — verworfen **im Auftrag des Nutzers** (Delegation vom 2026-12-12, siehe B-1564): zusammengelegt mit
  [B-781](B-781-lernzeit-anzeige-mit-aktivitaetsnachweis.md); Tempo, Vater-Sicht und die WIP-Vorarbeit (`wip/b-1549-lernzeit`) sind dort aufgenommen.
