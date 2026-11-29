# PM-Sitzung: Nachtlauf Spur d (Klassenarbeit und KI-Agent)

**Datum:** 2026-11-29  ·  **Moderation:** PM (autonomer Nachtlauf, Spur d von vier)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** B-745 (Klausurnote wirkt auf die Notenstufe) und danach B-656 (KI-Creator: Übung aus Hausaufgabe) bauen.

## Ausgangslage

Der Lauf startete im Worktree `.claude/worktrees/2026-11-29-d-c64e5f` auf dem Branch `claude/2026-11-29-d-c64e5f`.
Die Basis ist `main` mit `d7568d4e`. Das Revier umfasst B-745 und B-656. Andere Spuren laufen parallel: a (Lehrplan/Pflicht),
b (Hausaufgaben), c (Vokabel-/Übungsinhalt).

## Vorprüfung der Stories (kein Sprint)

Vor dem Sprint wurde geprüft, ob beide Stories baubar sind. Beide sind es nicht. Es gibt darum **keinen Sprint**:
weder Sprint-Ziel noch Bau, Rollengang, Mutanten-Probe oder Review.

- **B-745** (M, backend, `migration: offen`): angehalten. Die drei Entscheidungen, wegen derer Nachtlauf L die Story schon am
  2026-11-24 angehalten hatte, sind weiter offen (`wartet_auf` gesetzt; das Log von 2026-11-24-l, „Offene Entscheidungen“,
  Punkt 1, ist unbeantwortet). Ohne die Antwort zum Anker lässt sich die Story nicht sinnvoll bauen. Ohne Anker nimmt der Tageslauf
  aus `SubjectLevelService.Apply` die Klausurwirkung beim nächsten Zugriff zurück. Mit Anker braucht es eine Migration an
  `ChildSubjectLevel`. Diese Entscheidung gehört dem Vater. Ein autonomer Lauf darf sie nicht stellvertretend fällen, denn es ist
  ein `Wunsch` (README → „Der Backlog-Lauf“).
- **B-656** (M, backend): angehalten, wie der Auftrag es vorsieht. Die Story braucht Endpunkt, DTO und Fake-Connector aus
  B-654. Auf `main` gibt es davon nichts: `grep -rn "SchoolHomework\|school-homework" backend frontend/src` liefert 0 Treffer.
  B-654 steht auf `geschaetzt` und liegt im Revier von Spur b. Ein Bau vor deren Merge müsste die Verträge erfinden.

Beide Stories haben je eine `## Verlauf`-Zeile vom 2026-11-29 bekommen. `docs/backlog/INDEX.md` wurde **bewusst nicht** neu
erzeugt: Der Status beider Stories ist unverändert, und ein neu erzeugter Index würde beim Merge der vier Spuren nur einen
Konflikt erzeugen. Die Orchestrierung erzeugt ihn nach dem Merge einmal.

## Retrospektive

**Nachschau:** keine. Dieser Lauf hat kein Inkrement abgenommen. Die Nachschau des vorigen Sprints gehört dem nächsten Lauf,
der einen Sprint fährt, und `backlog-index.sh` lief nicht (siehe oben, Index).

Was der Prozess durchgelassen hat: Die Spur wurde mit zwei Stories besetzt, von denen keine baubar war. B-745 trägt seit
2026-11-24 ein nicht leeres `wartet_auf` mit einer Nutzer-Entscheidung. B-656 trägt `wartet_auf: "B-654 …"`, und B-654 ist
selbst erst `geschaetzt`. Beides steht im Frontmatter. Eine Prüfung „ist `wartet_auf` leer?“ bei der Spurvergabe hätte den
Leerlauf verhindert. **Kein Mechanismus gelandet:** Die Spurvergabe macht die Orchestrierungs-Sitzung, nicht dieser Lauf, und
dieser Lauf soll nicht in fremde Werkzeuge eingreifen. Als Vorschlag an die Orchestrierung: Vor der Vergabe die Spalte
`wartet_auf` aus `INDEX.md` (zweite Tabelle) lesen und Stories mit Nutzer- oder Fremd-Abhängigkeit nicht vergeben.

## Abschlussbericht

- **Abgenommen:** keine.
- **Angehalten:** B-745 (Nutzer-Entscheidung fehlt), B-656 (B-654 nicht auf `main`).
- **Branch:** `claude/2026-11-29-d-c64e5f`. Der letzte Commit ist der Doku-Commit dieses Logs, Basis `d7568d4e`.
- **Tests:** nicht gelaufen, weil sich keine `.cs`-Datei geändert hat. Der Lauf berührt nur Markdown.
- **Migrationen:** keine.
- **Neue Stories:** keine. Der Id-Bereich 1230ff ist unbenutzt.
- **Offene Fragen an den Vater (B-745):**
  1. **Anker:** Soll eine Klausurnote die Stufe dauerhaft setzen, bis neuer Lernstand sie überholt? Dafür braucht es eine
     Spalte an `ChildSubjectLevel` und damit eine Migration. Oder soll sie nur bis zur nächsten Tagesbewertung gelten, dann
     wäre die Klausur praktisch wirkungslos? Die Empfehlung der Story ist der Anker.
  2. **Kommanote → Stufe:** Wird 4,5 zu Stufe 4 (Vorschlag, wie B-740) oder kaufmännisch gerundet zu 5?
  3. **`ClearGrade`:** Eine gelöschte Note dreht die Stufe nicht zurück (Vorschlag). Bestätigen?
- **Für B-656:** Nach dem Merge von Spur b mit B-654 ist B-656 baubar. Vorher prüfen, ob das DTO eine Bemerkung (`remark`)
  trägt (Risiko 1 der Story).
