using System.Globalization;
using System.Text.RegularExpressions;

namespace Pugling.Api.Services.Supervisor;

/// <summary>One position of an active plan as the planner sees it on the planned day.</summary>
/// <param name="PositionId">The position.</param>
/// <param name="ExerciseId">The exercise the position plays that day.</param>
/// <param name="ExerciseTitle">Its title.</param>
/// <param name="SubjectId">The task's subject (plan subject, else the series subject).</param>
/// <param name="Order">The plan's order of the position, the tie-break after the rules.</param>
/// <param name="DueReviews">Introduced words due for review that day.</param>
/// <param name="NewAvailable">Words of the pool never introduced yet.</param>
/// <param name="WrongYesterday">Wrong answers at the position on the last learning day before.</param>
/// <param name="CorrectYesterday">Right answers there.</param>
/// <param name="FailedTestYesterday">A test of the position on that day ended below its pass mark.</param>
/// <param name="DayStage">The stage the position plays that day.</param>
/// <param name="EasierStage">The next easier stage of the type's ladder; <c>null</c> = none (the easiest, or a stage off the
/// ladder).</param>
/// <param name="ExamDate">The nearest class test that covers this position (B-680): one whose bundle holds the exercise, or a
/// subject-wide one without a bundle; <c>null</c> = no test, the position is free material.</param>
/// <param name="ExamLearningDays">Learning days left from the planned day up to the day before the test, at least 1 with a
/// test; 0 without one.</param>
/// <param name="LessonSoon">The position's subject has a timetable lesson on the planned day or the next day.</param>
/// <param name="Weakness">The subject's share of wrong answers over the last four weeks, 0 to 1; 0 without answers.</param>
/// <param name="ExamPresses">The test names material (exercises or tags) that includes this position, so it sets a pace; a
/// test without any only orders the position by its date (B-1034: without material there is nothing to count back from).</param>
/// <param name="MissedYesterday">The position's task of the last learning day before was left open (B-1037): the missed material
/// comes back the next learning day, within the ceiling of tasks.</param>
/// <param name="ExamNewAvailable">The words a class test still needs from this position (B-1040): the exercise's words the child
/// met at none of its positions, counted at one position per exercise and 0 at the others; <c>null</c> = <paramref name="NewAvailable"/>.</param>
/// <param name="Introduced">Words of the pool the position introduced already; <c>null</c> = not known (treated as some).</param>
/// <param name="PrepBundle">The exercise is in the bundle of a class test whose preparation window covers the planned day
/// (B-1449): the position always is in the plan, before every other task, and the ceiling of tasks never cuts it.</param>
/// <param name="HomeworkId">The school homework whose confirmed stuff the position plays (B-5213); <c>null</c> = none.</param>
/// <param name="HomeworkDueOn">That homework's due day: the task is a duty without a penalty of its own - a homework not handed in
/// by its due day costs the homework penalty, never a second one - and goes first like a preparation bundle.</param>
public sealed record PlannerCandidate(int PositionId, int ExerciseId, string ExerciseTitle, int? SubjectId, int Order,
    int DueReviews, int NewAvailable, int WrongYesterday, int CorrectYesterday, bool FailedTestYesterday, int DayStage,
    int? EasierStage, DateOnly? ExamDate = null, int ExamLearningDays = 0, bool LessonSoon = false, double Weakness = 0,
    bool ExamPresses = true, bool MissedYesterday = false, int? ExamNewAvailable = null, int? Introduced = null,
    bool PrepBundle = false, int? HomeworkId = null, DateOnly? HomeworkDueOn = null)
{
    /// <summary>
    /// Goes before every other task and is never cut by the ceiling: a class test's preparation bundle (B-1449) or the stuff of a
    /// school homework due within its window (B-5213).
    /// </summary>
    public bool Priority => PrepBundle || HomeworkDueOn is not null;

    /// <summary>
    /// A position that introduces its cards but has not met one yet: without new words its round and its test are empty, so a
    /// task there could never be met and would only cost the missed-task penalty.
    /// </summary>
    public bool Cold => NewAvailable > 0 && Introduced == 0;

    /// <summary>
    /// New words per learning day this position needs so that every word of its exercise is introduced before its test - a word
    /// the child met at another position of the same exercise is not new (B-1040).
    /// </summary>
    public int NewWordsNeededPerDay => ExamDate is null || !ExamPresses || (ExamNewAvailable ?? NewAvailable) == 0
        ? 0
        : (int)Math.Ceiling((ExamNewAvailable ?? NewAvailable) / (double)Math.Max(1, ExamLearningDays));

    /// <summary>Failed the day before: a test below the pass mark, or more wrong than right answers.</summary>
    public bool Failed => FailedTestYesterday || WrongYesterday > CorrectYesterday;
}

/// <summary>The supervisor's limits for the child (B-731), all four set.</summary>
public sealed record PlannerLimits(int TasksMin, int TasksMax, int WordsMin, int WordsMax);

/// <summary>One task the rules chose.</summary>
public sealed record PlannedTask(PlannerCandidate Candidate, int Order, int NewWords, int? Stage, string Reason);

/// <summary>The composed plan.</summary>
public sealed record PlannerResult(int NewWordsBudget, IReadOnlyList<PlannedTask> Tasks, IReadOnlyList<string> Warnings,
    PlannedBonus? Bonus = null);

/// <summary>The one bonus round the planner suggests (B-1205): a position that fell over the task ceiling, and why.</summary>
public sealed record PlannedBonus(PlannerCandidate Candidate, string Reason);

/// <summary>
/// The rules of the day planner (B-734) as a pure function: the same inputs give the same plan - no clock, no randomness,
/// no language model (B-644, decisions 10 and 21). Rules, in this order: due reviews first (rule 1), what failed on the last
/// learning day comes back one stage easier (rule 2), then - for the rest - the nearer class test, a lesson today or tomorrow
/// and the weaker subject lead (B-680), and floor and ceiling of tasks and new words (rule 6). The new-word budget is the
/// child's tempo or, when a class test needs more, the tempo that test needs; both between floor and ceiling. Reviews never
/// count against the new-word ceiling. The grade level (B-682) is deliberately no input here.
/// </summary>
public static partial class DailyPlanRules
{
    /// <summary>Composes the day's tasks from the candidates, the limits and the child's tempo.</summary>
    /// <param name="candidates">The positions of the child's active plans.</param>
    /// <param name="limits">The supervisor's floor and ceiling.</param>
    /// <param name="tempo">Consolidated words per learning day over the last week; <c>null</c> without a learning day.</param>
    public static PlannerResult Compose(IReadOnlyList<PlannerCandidate> candidates, PlannerLimits limits, double? tempo)
    {
        var examNeed = candidates.Sum(c => c.NewWordsNeededPerDay);
        var budget = Math.Clamp(Math.Max(tempo is { } t ? (int)Math.Round(t, MidpointRounding.AwayFromZero) : 0, examNeed),
            limits.WordsMin, limits.WordsMax);
        var warnings = new List<string>();
        if (examNeed > limits.WordsMax)
        {
            // Pressured positions only: the shortfall per learning day lasts until the nearest of their tests.
            var days = candidates.Where(c => c.NewWordsNeededPerDay > 0).Min(c => c.ExamLearningDays);
            var nearest = candidates.Where(c => c.NewWordsNeededPerDay > 0).Min(c => c.ExamDate!.Value);
            warnings.Add($"Bis zur Klassenarbeit am {nearest.Day:00}.{nearest.Month:00}. braucht der Stoff "
                + $"{examNeed} neue Karten pro Lerntag, der Deckel erlaubt {limits.WordsMax} – bis dahin fehlen etwa "
                + $"{(examNeed - limits.WordsMax) * Math.Max(1, days)} Karten.");
        }
        if (candidates.Count == 0)
            return new PlannerResult(budget, [], ["Kein aktiver Lehrplan mit Positionen – der Plan bleibt leer."]);

        // A class test's preparation bundle comes before everything (B-1449, decision 1: the test wins against the daily work).
        // Then rule 1 before rule 2: due reviews lead (most first), then yesterday's failures, then the rest in the plan's order.
        // Among the rest the nearer test leads, then a lesson today or tomorrow, then the weaker subject (B-680), then the plan's order.
        var ordered = candidates.OrderBy(c => c.ExamDate ?? DateOnly.MaxValue).ThenByDescending(c => c.LessonSoon)
            .ThenByDescending(c => c.Weakness).ThenBy(c => c.Order).ThenBy(c => c.PositionId).ToList();
        var byPlan = ordered.Where(c => !c.Priority).ToList();
        var ranked = ordered.Where(c => c.Priority)
            .Concat(byPlan.Where(c => c.DueReviews > 0).OrderByDescending(c => c.DueReviews).ThenBy(c => c.Order)
            .ThenBy(c => c.PositionId)
            .Concat(byPlan.Where(c => c.DueReviews == 0 && (c.Failed || c.MissedYesterday)))
            .Concat(byPlan.Where(c => c.DueReviews == 0 && !c.Failed && !c.MissedYesterday && c.NewAvailable > 0))
            .Concat(byPlan.Where(c => c.DueReviews == 0 && !c.Failed && !c.MissedYesterday && c.NewAvailable == 0)))
            .ToList();

        // What the day needs: every due review and failure, and positions until the new-word budget is placed; then the floor.
        var chosen = new List<PlannerCandidate>();
        var placed = 0;
        foreach (var c in ranked)
        {
            // A position a class test presses is always in: its own pace is part of the budget, not what is left over.
            var needed = c.Priority || c.DueReviews > 0 || c.Failed || c.MissedYesterday || c.NewWordsNeededPerDay > 0
                || (placed < budget && c.NewAvailable > 0);
            if (!needed) continue;
            chosen.Add(c);
            placed += c.NewWordsNeededPerDay > 0
                ? Math.Min(c.NewAvailable, c.NewWordsNeededPerDay)
                : Math.Min(c.NewAvailable, budget - Math.Min(placed, budget));
        }
        var filled = new HashSet<int>();
        foreach (var c in ranked)
        {
            if (chosen.Count >= limits.TasksMin) break;
            if (chosen.Contains(c)) continue;
            chosen.Add(c);
            filled.Add(c.PositionId);
        }
        if (chosen.Count < limits.TasksMin)
            warnings.Add($"Nur {chosen.Count} Positionen in den aktiven Plänen – weniger als der Boden von {limits.TasksMin} Aufgaben.");
        List<PlannerCandidate> cut = [];
        if (chosen.Count > limits.TasksMax)
        {
            // The bundle is never cut (B-1449, decision 1): the other tasks share what is left of the ceiling. The bundle ranks
            // first, so this differs from a plain cut only when the bundle alone is larger than the ceiling.
            var bundle = chosen.Count(c => c.Priority);
            var kept = ranked.Where(c => chosen.Contains(c) && c.Priority)
                .Concat(ranked.Where(c => chosen.Contains(c) && !c.Priority).Take(Math.Max(0, limits.TasksMax - bundle))).ToList();
            cut = [.. ranked.Where(c => chosen.Contains(c) && !kept.Contains(c))];
            chosen = kept;
        }
        chosen = [.. ranked.Where(chosen.Contains)];

        // Words go first to what a test needs per day (each pressured position gets its own pace, nearest test first), then the
        // rest of the budget in rank order - otherwise the first position would take a budget that is the sum of several paces.
        var remaining = budget;
        var granted = new Dictionary<int, int>();
        foreach (var c in chosen.Where(c => c.NewWordsNeededPerDay > 0))
        {
            var own = Math.Min(Math.Min(remaining, c.NewAvailable), c.NewWordsNeededPerDay);
            granted[c.PositionId] = own;
            remaining -= own;
        }
        var tasks = new List<PlannedTask>(chosen.Count);
        var unplayable = 0;
        foreach (var c in chosen)
        {
            var newWords = granted.GetValueOrDefault(c.PositionId);
            var extra = Math.Min(remaining, c.NewAvailable - newWords);
            remaining -= extra;
            newWords += extra;
            // An enforced task with nothing to play is a penalty without a chance (review of B-1038): leave it out.
            if (newWords == 0 && c.Cold)
            {
                unplayable++;
                continue;
            }
            var stage = c.Failed ? c.EasierStage : null;
            tasks.Add(new PlannedTask(c, tasks.Count + 1, newWords, stage,
                Reason(c, newWords, stage, budget, tempo, limits, examNeed, filled.Contains(c.PositionId))));
        }
        // A position left out for want of words gave its place under the ceiling back: what the ceiling cut takes it, in rank
        // order - a fresh bundle position (B-1449) must not cost the daily work a task for nothing.
        var refilled = 0;
        foreach (var c in cut)
        {
            if (tasks.Count >= limits.TasksMax) break;
            var newWords = Math.Min(remaining, c.NewAvailable);
            if (newWords == 0 && c.Cold) continue;
            remaining -= newWords;
            refilled++;
            var stage = c.Failed ? c.EasierStage : null;
            tasks.Add(new PlannedTask(c, tasks.Count + 1, newWords, stage,
                Reason(c, newWords, stage, budget, tempo, limits, examNeed, filled.Contains(c.PositionId))));
        }
        // The warnings tell what the plan holds, after the drop of unplayable positions and the refill.
        var bundleTasks = tasks.Count(t => t.Candidate.Priority);
        if (bundleTasks > limits.TasksMax)
            warnings.Add($"Die Vorbereitung auf die Klassenarbeit braucht allein {bundleTasks} Aufgaben – mehr als der Deckel von "
                + $"{limits.TasksMax}; sie steht trotzdem vollständig im Plan.");
        if (cut.Count > refilled)
            warnings.Add($"{cut.Count - refilled} weitere Aufgaben fielen über den Deckel von {limits.TasksMax}.");
        if (unplayable > 0)
            warnings.Add(unplayable == 1
                ? "1 Position ohne bekannte Wörter bekam heute keine neuen – ohne Aufgabe, sie hätte nichts zu spielen."
                : $"{unplayable} Positionen ohne bekannte Wörter bekamen heute keine neuen – ohne Aufgabe, sie hätten nichts zu spielen.");
        var introduced = budget - remaining;
        if (introduced < limits.WordsMin)
            warnings.Add($"Nur {introduced} neue Karten verfügbar – weniger als der Boden von {limits.WordsMin}.");
        return new PlannerResult(budget, tasks, warnings, Bonus(cut, tasks));
    }

    /// <summary>
    /// The day's one bonus suggestion (B-1205, decisions 2, 3, 5, 6): among the positions the ceiling cut and the refill did not
    /// take back, the one of the subject with the most wrong answers lately (the planner knows weakness per subject only; equal
    /// or unknown weakness falls back to the planner's rank). A position with nothing to play at all (no due card, nothing
    /// new, nothing introduced) is no suggestion. <c>null</c> when nothing was cut - then there is no suggestion rather than a made-up one.
    /// </summary>
    private static PlannedBonus? Bonus(IReadOnlyList<PlannerCandidate> cut, IReadOnlyList<PlannedTask> tasks)
    {
        var planned = tasks.Select(t => t.Candidate.PositionId).ToHashSet();
        var pick = cut.Where(c => !planned.Contains(c.PositionId) && !(c.NewAvailable == 0 && c.DueReviews == 0 && c.Introduced == 0)).Select((c, i) => (c, i))
            .OrderByDescending(x => x.c.Weakness).ThenBy(x => x.i).Select(x => x.c).FirstOrDefault();
        if (pick is null) return null;
        var reason = pick.Weakness > 0
            ? $"Heute über dem Tagesziel: {pick.ExerciseTitle} – hier hat es zuletzt am meisten gehakt ({(int)Math.Round(pick.Weakness * 100)} % falsch)."
            : $"Heute über dem Tagesziel: {pick.ExerciseTitle} – wenn du noch Lust hast.";
        return new PlannedBonus(pick, reason);
    }

    /// <summary>
    /// The task a supervisor adds to today's plan by hand (B-1204): the planner's dose for this one position. Due reviews always
    /// count; new words only from what the day's new-word ceiling leaves after the tasks in force (decision 6) - the ceiling is the
    /// supervisor's guard against overload, and an emergency brake does not lift it. The stage is the planner's: one easier after
    /// a failure. <c>null</c> only where the planner leaves a position out too: a cold position without a new word has nothing to
    /// play, so the duty would only cost the penalty (B-1102). A position without words, or with known words none due, still has a
    /// round to play and is added with an empty dose (B-1820).
    /// </summary>
    /// <param name="c">The position as the planner sees it today.</param>
    /// <param name="budgetLeft">The day's new-word ceiling minus the new words of its tasks in force; below 0 counts as 0.</param>
    /// <param name="order">The task's rank: after every task of the day (decision 9).</param>
    /// <param name="adultName">The adult who adds it, named in the reason the child reads.</param>
    public static PlannedTask? AddedTask(PlannerCandidate c, int budgetLeft, int order, string adultName)
    {
        var newWords = Math.Min(Math.Max(0, budgetLeft), c.NewAvailable);
        if (newWords == 0 && c.Cold) return null;
        var stage = c.Failed ? c.EasierStage : null;
        var parts = new List<string> { $"Von {adultName} dazugelegt" };
        if (c.DueReviews > 0)
            parts.Add(c.DueReviews == 1 ? "1 fällige Wiederholung" : $"{c.DueReviews} fällige Wiederholungen");
        if (stage is { } s)
            parts.Add($"eine Stufe leichter (Stufe {s} statt {c.DayStage})");
        if (newWords > 0)
            parts.Add($"{newWords} neue {(newWords == 1 ? "Karte" : "Karten")} (Rest der Tagesobergrenze)");
        return new PlannedTask(c, order, newWords, stage, string.Join("; ", parts));
    }

    // The reason is assembled from the inputs, one part per rule that put the task in the plan (B-644, acceptance 4).
    private static string Reason(PlannerCandidate c, int newWords, int? stage, int budget, double? tempo, PlannerLimits limits,
        int examNeed, bool filledForFloor)
    {
        var parts = new List<string>();
        if (c.PrepBundle)
            parts.Add("Vorbereitung auf die Klassenarbeit – geht vor");
        if (c.HomeworkDueOn is { } hw)
            parts.Add($"Hausaufgabe fällig am {hw.Day:00}.{hw.Month:00}.");
        if (c.DueReviews > 0)
            parts.Add(c.DueReviews == 1 ? "1 fällige Wiederholung" : $"{c.DueReviews} fällige Wiederholungen");
        if (c.Failed)
        {
            var what = c.FailedTestYesterday && c.WrongYesterday <= c.CorrectYesterday
                ? "Test am letzten Lerntag nicht bestanden"
                : $"am letzten Lerntag {c.WrongYesterday} von {c.WrongYesterday + c.CorrectYesterday} falsch";
            parts.Add(stage is { } s
                ? $"{what} – eine Stufe leichter (Stufe {s} statt {c.DayStage})"
                : $"{what} – keine leichtere Stufe verfügbar");
        }
        if (c.MissedYesterday)
            parts.Add("am letzten Lerntag offen geblieben");
        if (newWords > 0)
            parts.Add($"{newWords} neue {(newWords == 1 ? "Karte" : "Karten")} ({BudgetSource(budget, tempo, limits, examNeed)})");
        if (c.ExamDate is { } exam)
            parts.Add($"Klassenarbeit am {exam.Day:00}.{exam.Month:00}., noch {c.ExamLearningDays} {(c.ExamLearningDays == 1 ? "Lerntag" : "Lerntage")}");
        if (c.LessonSoon)
            parts.Add("Fach laut Stundenplan heute oder morgen");
        if (c.Weakness > 0)
            parts.Add($"{(int)Math.Round(c.Weakness * 100)} % falsche Antworten im Fach");
        if (filledForFloor)
            parts.Add($"aufgefüllt bis zum Boden von {limits.TasksMin} Aufgaben");
        if (parts.Count == 0)
            parts.Add("weiter in der Reihenfolge des Plans");
        return string.Join("; ", parts);
    }

    /// <summary>
    /// The child's version of a stored reason (B-1206, B-1300): the child app shows no error statistics (B-644 decision 13), and an
    /// eleven-year-old needs no planner vocabulary ("Boden 2", "Deckel 6", "Stufe 2 statt 3"). Each part <see cref="Reason"/> writes is
    /// told in a short sentence of its own; the figures of wrong answers, the subject's share of them and the planner's floor and cap
    /// are left out. It reads the parts <see cref="Reason"/> writes, so the stored plans of earlier days read the same way; a part it
    /// does not know passes through unchanged. The text stays German - a translation needs codes in the contract, not text (B-4100).
    /// </summary>
    public static string ChildReason(string reason)
    {
        var parts = reason.Split("; ").Select(ChildPart).OfType<string>().ToList();
        if (parts.Count == 0) return "Weiter in der Reihenfolge des Plans";
        var text = string.Join("; ", parts);
        return char.ToUpperInvariant(text[0]) + text[1..];
    }

    // Null = the part is not for the child (error figures, the planner's own floor).
    private static string? ChildPart(string part)
    {
        if (WeaknessPart().IsMatch(part) || FloorPart().IsMatch(part)) return null;
        if (EasierPart().IsMatch(part)) return "beim letzten Mal war es schwer, heute ist es etwas leichter";
        if (NoEasierPart().IsMatch(part)) return "beim letzten Mal war es schwer, heute noch einmal üben";
        if (part == "am letzten Lerntag offen geblieben") return "beim letzten Mal ist es liegen geblieben";
        if (NewCardsPart().Match(part) is { Success: true } n) return $"{n.Groups[1].Value} neue {n.Groups[2].Value}";
        if (part == "Fach laut Stundenplan heute oder morgen") return "das Fach steht heute oder morgen im Stundenplan";
        return part;
    }

    [GeneratedRegex(@"^\d+ % falsche Antworten im Fach$", RegexOptions.CultureInvariant)]
    private static partial Regex WeaknessPart();

    [GeneratedRegex(@"^aufgefüllt bis zum Boden von \d+ Aufgaben$", RegexOptions.CultureInvariant)]
    private static partial Regex FloorPart();

    [GeneratedRegex(@"^(?:Test am letzten Lerntag nicht bestanden|am letzten Lerntag \d+ von \d+ falsch) – eine Stufe leichter \(Stufe \d+ statt \d+\)$", RegexOptions.CultureInvariant)]
    private static partial Regex EasierPart();

    [GeneratedRegex(@"^(?:Test am letzten Lerntag nicht bestanden|am letzten Lerntag \d+ von \d+ falsch) – keine leichtere Stufe verfügbar$", RegexOptions.CultureInvariant)]
    private static partial Regex NoEasierPart();

    [GeneratedRegex(@"^(\d+) neue (Karten?) \(.*\)$", RegexOptions.CultureInvariant)]
    private static partial Regex NewCardsPart();

    private static string BudgetSource(int budget, double? tempo, PlannerLimits limits, int examNeed)
    {
        // A budget a class test lifted above the child's tempo (and the floor) is named for the test, not for a tempo that did not make it.
        var own = tempo is { } tt ? (int)Math.Round(tt, MidpointRounding.AwayFromZero) : 0;
        if (examNeed > Math.Max(own, limits.WordsMin) && budget == Math.Min(examNeed, limits.WordsMax))
            return examNeed > limits.WordsMax ? $"Deckel {limits.WordsMax}, die Klassenarbeit braucht {examNeed} pro Lerntag"
                : $"{examNeed} pro Lerntag bis zur Klassenarbeit";
        if (tempo is not { } t) return $"Boden {limits.WordsMin}, noch kein Tempo";
        var shown = t.ToString("0.#", CultureInfo.GetCultureInfo("de-DE"));
        if (budget == limits.WordsMin && t < limits.WordsMin) return $"Boden {limits.WordsMin}, Tempo {shown} pro Lerntag";
        if (budget == limits.WordsMax && t > limits.WordsMax) return $"Deckel {limits.WordsMax}, Tempo {shown} pro Lerntag";
        return $"Tempo {shown} pro Lerntag";
    }
}
