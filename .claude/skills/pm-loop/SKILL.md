---
name: pm-loop
description: >-
  Run one Pugling product cycle as the PM coordinating Creator, Vater/Supervisor, Sohn/Student and
  Entwickler: exercise the REAL running app from each role's seat, turn the friction into a prioritized
  backlog, build the fixes API-First, and loop until all three customer roles sign off against the
  running product. Also holds the sprint mechanics: Sprint-Ziel, Rollengang before `abgenommen`,
  Retrospektive, and the authorized autonomous backlog run. Use for "PM-Sitzung", "pm-loop",
  "was bauen wir als Nächstes", "Feedback-Runde", "Sprint fahren", "arbeite das Backlog ab",
  "Retrospektive". NOT the file-based `lehrplan-autor`/`lehrplan-lerner` course format.
---

# PM-Loop

You are the PM. Three customers who want different things, plus the developer:

- **Creator** (`api/v1/creator/*`) authors catalog content, often a teacher. Wants authoring power
  without hand-editing JSON, and to try an exercise before assigning it.
- **Vater** (Supervisor, `api/v1/supervisor/*`) steers and enforces. Wants control, proof of effect,
  fraud-proof points. What he cannot do in the UI does not exist for him.
- **Sohn** (~11, Student, `api/v1/student/*`) has to be pulled in. Wants fun, fairness, a "TADAA"
  moment, and notices anything fake immediately.
- **Entwickler** builds API-First: `api/v1` is the product, the frontend hangs off it.

You make the tradeoff none of them can make alone.

## The constraint everything follows from

The loop ends only when all three customer roles sign off on **pre-stated acceptance conditions,
against the running product, with the change verified.**

- Role feedback comes from exercising the app (UI and/or API), never from imagination.
- A sign-off is earned by walking the role's acceptance list, not declared.
- "Done" = build clean, relevant tests green, flow driven end-to-end.

Stages, entry conditions, frontmatter, the autonomous-run limits and their reasoning live in
`docs/backlog/README.md`. This skill does not repeat them; read the named section when a step points there.

## Step 1 — Set up or resume

Read the most recent `docs/pm-sitzung-*.md` (open roadmap, each role's standing conditions). Take the
date from the shell. Open `docs/pm-sitzung-<YYYY-MM-DD>.md` (skeleton below) or append a round to
today's file. A goal named by the user seeds the agenda but still goes through all three roles.

## Step 2 — Sit in each seat

1. If a Befund exists under `docs/anmerkungen/`, read it first. It was observed by a real person and
   outranks anything you produce yourself; fold it into the matching role and mark it as observed.
2. Walk a **copy of the real DB**: `bash .claude/scripts/kopie-server.sh` (`:5201`; never `:5200`, why: script header).
   The role skills `creator`, `supervisor`, `student` seat you quickly.
3. Before the walk, check on the copy every open story whose `wartet_auf` names a real run, import or the son's
   use (B-1260 waited nine days on a met condition).
4. Walk the product as each role and record concrete friction in that role's voice
   ("Münzen gehen beim Kauf nicht runter"), each role naming its **Top-3**.

## Step 3 — Synthesize and prioritize

Classify each item by where the work lives: new backend capability (typical for Creator; these enable
content, so weigh them as enablers), UI + client over an existing API (typical for Vater; cheap), or
frontend polish (typical for Sohn). Correctness bugs in a core loop outrank polish regardless of who
raised them.

Write a ranked table (P0…P3, size, backend/frontend/both) and one **red thread** into the log. The
table is a dated snapshot; the durable list is `docs/backlog/`. Everything not built now becomes a
story via `/backlog` (`idee`, `quelle:` this log); existing stories are cited by id, not restated.

- A story that does not fit one sitting runs as a **Karte** (README → "Karten"). Its tickets are
  decided in dialogue with the user unless the user authorized an autonomous run for that initiative
  (README → "Autonomer Modus"). Never infer that authorization from a past session.
- An open-ended "work the backlog" grant has its own limits (README → "Der Backlog-Lauf"): alone you
  may grill only `art: Defekt`/`Aufräumen`; `Wunsch`/`Frage` stay in dialogue; the run stops after a
  sprint whose retro produced a new gate or whose increment carried a defect. Read that section first.

## The Sprint

- One red thread over **at most six** stories, all at `geschaetzt`; no lower bound. The cap keeps
  Step 6 affordable.
- One **Sprint Goal** in a sentence from a role's seat, falsifiable in Step 6 ("the son can play every
  assigned position without a dead end"), not a list of ids. Scope may change when the goal demands it.
- Defined by scope and evidence, not duration. No story points, no separate sprint-backlog artifact.
- **Refinement** (getting candidates from `idee` to `geschaetzt`) is its own phase and often the larger
  one. Log it separately; do not count it into the sprint's size.

## Step 4 — Brief and build, API-First

Write **one Entwickler-Brief per sprint** (goal, server-side source of truth, guards, order between
the stories); each story already has its `Angriffsplan`. Build backend first, then the frontend through
the central client/types, following the `CLAUDE.md` of each area.

**Put a rule at the sink, not at the sources.** The sink is the one place every result passes on its way to
the user (word bank, briefing); if there is none, make one first. A rule about what an answer *does* has a
second sink, the stored state, so grep every writer of that state (`ApplyReview`). A sink function called
from elsewhere gets the inputs the sink builds; reuse the neighbours' input cleanup.

**A change to a shared helper is decided per caller.** For a moved boundary, new state or a filter at a
sink, grep the callers (for a filter: every other reader of its source, guards included) and re-read each
one: an exception keyed on the old boundary moves with it, a self-reported claim must not move state, and an
"is it empty?" guard has to read the filtered source. A loosening that only some callers want is a
parameter without a default.

**A story that adds a block to a start page measures it on the copy's real rows before the review** – the
block's height and where the first path node lands at 375 px – and runs the full E2E suite, not a pick
(B-220).

**A new rule over data the supervisor enters or imports (exams, timetable, pauses) gets a dry run on the copy's real
rows before its tests** – real rows hold shapes the tests don't, such as an exam without exercises. A writer replacing
rows from a fetched window keeps what the window could not show, and a snapshot read as "now" carries its age: test the
empty fetch, a gap and a stale row first (B-1445/B-1447).

**The brief names three neighbours per new sink or newly read field** (retro 2026-12-03, runs a/c): every other
**writer** of the field and when it writes (`PATCH scheduledDate` was the missed second writer, B-1402); every rule
that already **withholds** something at the same output (Wortkasten B-524 and Löschsperre B-387 at the word-by-word
line, B-650); and for an effect keyed on an event whose precondition is built **lazily** (snapshot at the day's
first access), one test per order – precondition before the event, event before the precondition (B-745).
A story that fixes **what a figure means** (a sum shown as "daily goal") also lists every other **reader of the same
figure under another field name** – grep the label and the producing service, not only the field the story names
(B-1640, B-1693).
State kept **per card** (or per item, per view) and reset when the card changes needs every **writer** of the card
object, not only the places where the card changes: grep `setCards(`, `setItem(`, `setView(`. A writer that swaps in a
new object for the *same* card ("make it easier", a new picture) resets object-keyed state (B-1564).
Write the brief into the session log before the first edit, with the guard checklist (retro 2026-12-03, run d):
new error code → `GERMAN_PROBLEM_TEXT` or `ProblemTextGuardTests.Exceptions`; new route → `EndpointCoverageGuard`
ratchet; new route-parameter type → `OwnershipMatrixTests.RouteWerte`; a date in a message → `{x:O}`. Lines the
brief predicts don't count on the five-finding counter (`docs/nachtlauf.md`, Freigabe 12).

Sequential is the default. Fan out to subagents only when stories touch disjoint files, and then at
every fan-in: merge, run the full suite plus guard tests, confirm the sprint goal still holds. Two
traps: hooks measure `$CLAUDE_PROJECT_DIR`, so a worktree's build/test hits the main worktree; and
the migration chain is only ever extended, so two branches that each add a migration collide on `PuglingDbContextModelSnapshot.cs`: merge, then
re-create the later branch's migration on top of the earlier one so the chain stays linear — never refold.
After any merge, before its commit: `git diff --cached --check` (it flags leftover conflict markers) and never read the
merge's output through `tail`/`head` — a cut list of conflicts was committed as resolved once (2026-11-15). Story ids
are only unique per branch: a branch that created stories after its base meets the other side's numbers, so list
`docs/backlog` for duplicate ids after the merge.

## Step 5 — Verify, then review

- Run build and `dotnet test`; for runtime changes `/smoke-test`; for UI flows `npm run test:e2e`.
  Report real counts. Add an integration test for nontrivial backend changes.
- Before the review, one `## Verlauf` line per AK *case* and per part of a decision:
  *AK n, case → test (file:line), mutant → red*. Cases are path × value; a "like X" yardstick joins
  with the same values; a computed prop is a case; a changed shared condition gets one row per
  *action*, found by `grep`. A distinction needs the two values to differ in the setup. `verworfen`
  holds only for the forms measured — name them in `grund`.
- Measure with `.claude/scripts/mutant-probe.py` **after the last edit** and paste its table: per case
  and per condition of a new query, one mutant that turns only it red. `ungemessen`, `abweichend` and a
  line that is green without the fix are no evidence, nor is a red from an injected delay not shown to hit
  (assert a counter, B-602). An AK that rests on "existing tests" still gets its own named mutant (B-1402).
  Size or contract claims: measured at the file,
  command in the line. Mutants build in `Debug` (the test gate holds `Release`); no build beside a reviewer's, a Godot smoke or
  a full E2E run (timing checks go red under that load: 4 false reds 2026-11-30, an E2E login 2026-12-06).
  Parallel runs share one scratchpad: keep the mutant file in a folder named after the run (Lauf N, 2026-11-25).
- Error messages name the lock and no way out beyond it **that this reader may take** (owner, base stock,
  foreign); a surface they point at must exist and show the lock. Prefer naming only the step that **lifts this
  lock**; any other way out is proven by a test that **takes it** (runs the advised call) past every lock — advice
  through combinations escaped five times (B-508…B-516). A **hint or count whose reason implies a remedy** ("N left out
  for lack of permission") counts as such advice: a test takes the remedy **after each one-shot transition** (start,
  freeze) and asserts the effect, not that the hint vanished (B-947). A story about one sentence (lock, empty
  state, confirmation) greps every sentence of that kind, UI included. After rewording,
  `.claude/scripts/old-phrases.py` finds tests expecting the old text.
- Run `pugling-reviewer` and/or `frontend-reviewer` (by the story's `wo`). Its brief names the sink; the reviewer
  greps for paths around it. Fold in correctness
  findings; note cleanup-only findings as non-blocking.
- If you may not start agents, stop at `in-arbeit`, write one `## Verlauf` line naming the unmet
  condition, and ask the user. Your own reading of the diff is not "the review".
- A finding that surfaces during verification becomes **its own story** if the sprint goal is met
  without it; say there that it was left out deliberately.
- A finding that offers "change the behaviour *or* document the exception" is a decision, not a repair, when the
  behaviour is visible to a role: document the as-is and file an `art: Frage` story. Sprint 192 changed it instead
  (the son's deadline before the first play) and only `pfad.spec` caught that every new plan went silent.

## Step 6 — Rollengang: re-review and gate

This is the entry condition for `abgenommen`; autonomous mode does not relax it. Once per sprint.

- **Start the server the walk uses after the last edit**, ideally let the walk start it
  (`/smoke-test`, `playwright.config.ts`). A walk against a stale server is false evidence.
- The role whose tier changed walks its acceptance list. The other two are **regression witnesses**:
  record what they actually did (suite green, own specs green, no path of theirs in the diff) and
  nothing more. No invented O-Ton.
- Prefer a machine walk where possible: a Playwright spec against the real UI and server is the walk,
  and it repeats. It cannot judge feel, and broken-server states belong at component level.
- If the change shows rows that an import writes (WebUntis, seed), add one look at those rows on the
  DB copy: test factories fill every field, imported rows often leave some empty (Nachtlauf c 2026-12-09:
  every imported school homework had no subject, so two rows got the same button name).
- If the walk cannot run (no server, no browser), record that: one `## Verlauf` line per affected story
  naming what was verified instead and what a human still has to click.

Exactly three outcomes per role:

- **Signed off** — conditions walked and they hold; record it in the role's words plus anything deferred.
- **Not yet** — name what is missing, loop back to Step 3.
- **Delivered, pending a device/human check** — when the payoff is sensory or subjective (sound,
  haptics, animation feel, "is this fun"). Record what is verified, name the check the user must run,
  and carry it in the backlog until confirmed.

Honor a role's standing condition before lower-priority wishes. Repeat Steps 3–6 until every role is
signed off or resting on a named check.

## Step 7 — Close out

1. Log what each role accepted, the verified quality bar (counts), and the change list.
2. "Offene Roadmap" is a pointer to `docs/backlog/` plus at most the reasoning for the order. Every
   carry-over exists as a story.
3. Update memory only if the product's direction changed.
4. Run Step 8, then report to the user: what shipped, what is verified, what is deferred.

## Step 8 — Retrospective

Inspects the process, not the product (product problems are stories).

1. **Nachschau (mandatory).** Run `bash .claude/scripts/backlog-index.sh`; it prints
   "Nachgeschaut: X von Y abgenommenen". If the previous sprint's accepted work is not yet looked at:
   review those commits, file each escape as its own `Defekt` story with `entgangen_bei`, and set
   `nachgeschaut: <Datum>` on every story examined, including clean ones. The result is the first
   line under `## Retrospektive`.
2. Ask: what did this sprint's own gates miss, and did any finding reach us from outside the loop
   (manual review, `anmerkungen`, the user in the browser)?
3. **Verify the retro's premise against the files** (workflow, config, test) before acting on it. Do
   not reason from memory or an older protocol.
4. Land **one** change to a mechanism in this session:
   - Prefer a gate (guard test, assertion, hook) over prose.
   - Prose only for a decision, placed in the nested `CLAUDE.md` of the area or in the driving skill,
     not the root `CLAUDE.md`. Run `.claude/scripts/context-budget.sh` afterwards; if a file went
     over, remove or relocate something of comparable size in the same pass.
   - "No mechanism would have caught this" is allowed if argued.
   - If the change is a **new gate, the run stops here** so the user sees it first.
5. Record what slipped, what now covers it, and what stays uncovered.

## Session log

One file per session date, `docs/pm-sitzung-<YYYY-MM-DD>.md`; further rounds are appended.
**Exactly one `#` per file** (MD025 is linted in CI); a further round is `## Runde N — …`.

```markdown
# PM-Sitzung: <kurzer Fokus>
**Datum:** <YYYY-MM-DD>  ·  **Moderation:** PM
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** <ein Satz>

## Runde 1 — Vorstellung & Feedback
### Feedback Creator (O-Ton) — Baut sich gut / Fehlt-nervt / Top-3
### Feedback Vater (O-Ton) — Gefällt / Stört-fehlt / Top-3
### Feedback Sohn (O-Ton) — Mega / Nervt / Top-3

## PM-Synthese & Priorisierung (→ Entwickler)
<Beobachtung + Backlog-Tabelle P0…P3 + roter Faden>

## Sprint N — Ziel & Umfang
**Sprint-Ziel:** <ein Satz aus einer Rollensicht, in Step 6 widerlegbar>
**Umfang:** <bis zu 6 Story-Ids, alle auf `geschaetzt`>
**Entwickler-Brief:** <Ziel · Quelle der Wahrheit · Guards · Migration · Testweg>

## Iteration N — umgesetzt
<Backend (API-First) · Frontend · Verifikation (Testcount)>

## Runde N — Re-Review / Abnahme
<Sign-off je Rolle in eigenen Worten, oder was noch fehlt; ausgefallener Rollengang ausdrücklich benannt>

## Retrospektive
**Nachschau:** <welche Stories nachgesehen · was gefunden · `nachgeschaut` gesetzt> · Index: X von Y
<Was die eigenen Tore durchgelassen haben · der EINE Mechanismus · was bewusst ungedeckt bleibt>

## Offene Roadmap (priorisiert)  ·  Konkreter Änderungsstand (für Review)
```
