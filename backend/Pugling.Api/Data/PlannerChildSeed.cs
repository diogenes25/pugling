using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Models;

namespace Pugling.Api.Data;

/// <summary>
/// Test seam for the browser tests (B-1301): a family whose day planner is enforced and whose plan for today already holds
/// tasks. The API cannot reach that state - the cutoff day deletes every plan of the child before it makes today's plan, so
/// today's enforced plan is always empty and frozen for the day. Runs only when the seed runs <b>and</b>
/// <c>Seed:PlannerChild</c> is on, which only the Playwright configuration sets; the home server and the copy server never
/// seed. An own family, so the start state of every other spec stays as it was.
/// </summary>
public static class PlannerChildSeed
{
    /// <summary>The seeded supervisor; its id is part of the seed contract (4, after Papa, Herr Schmidt and Demo-Vater).</summary>
    public const string AdultEmail = "planer-vater@example.com";

    /// <summary>The supervisor's PIN.</summary>
    public const string AdultPin = "0002";

    /// <summary>The child's name, how a spec finds it in the supervisor's child list.</summary>
    public const string ChildName = "Planer-Kind";

    /// <summary>The child's PIN.</summary>
    public const string ChildPin = "3333";

    private const string SeriesSlug = "e2e-tagesplan";

    private const int RewardPoints = 10;

    /// <summary>
    /// Seeds the family once (anchored on the supervisor's e-mail) and makes today's plan through the real planner, the same
    /// call the cutoff day makes (<see cref="DailyPlanner.SwitchedToEnforcedAsync"/>): the tasks, their reasons and their order
    /// are the product's, and the plan exists at any hour, not only from 6 a.m.
    /// </summary>
    public static async Task RunAsync(PuglingDbContext db, AccountService accounts, ExerciseItemService items,
        LearningDay learningDay, DailyPlanner planner, CancellationToken ct)
    {
        if (await db.Adults.AnyAsync(a => a.Email == AdultEmail, ct)) return;
        var englisch = await db.Subjects.FirstOrDefaultAsync(s => s.Name == "Englisch", ct);
        if (englisch is null) return;
        var today = learningDay.Today;

        var adult = new Adult { Name = "Planer-Vater", Email = AdultEmail };
        db.Adults.Add(adult);
        await db.SaveChangesAsync(ct);

        var series = new TextbookSeries
        {
            Name = "Tagesplan-Naht (E2E)",
            Slug = SeriesSlug,
            SubjectId = englisch.Id,
            SourceLanguage = "en",
            TargetLanguage = "de",
            OwnerAdultId = adult.Id,
        };
        db.TextbookSeries.Add(series);
        await db.SaveChangesAsync(ct);
        var unit = new SeriesUnit { SeriesId = series.Id, OrderIndex = 1, Label = "Unit 1" };
        db.SeriesUnits.Add(unit);
        await db.SaveChangesAsync(ct);

        // Two exercises, so the plan holds two tasks: one to strike, one that stays.
        var colours = await VocabularyAsync(db, items, unit.Id, adult.Id, "Planer-Farben",
            [("red", "rot"), ("blue", "blau"), ("green", "grün"), ("yellow", "gelb")], ct);
        var animals = await VocabularyAsync(db, items, unit.Id, adult.Id, "Planer-Tiere",
            [("dog", "Hund"), ("cat", "Katze"), ("horse", "Pferd"), ("bird", "Vogel")], ct);

        var child = new Child
        {
            Name = ChildName,
            BirthYear = 2014,
            PlannerMode = PlannerMode.Enforced,
            PlannerSince = today,
            PenaltyCoinsPerMissedTask = 2,
            DailyTasksMin = 2,
            DailyTasksMax = 4,
            // Without a tempo the budget is the floor, granted in rank order: the first exercise takes its four words, and the
            // second only gets a task (it has no known word yet) if the floor leaves some over.
            DailyNewWordsMin = 6,
            DailyNewWordsMax = 8,
        };
        db.Children.Add(child);
        await db.SaveChangesAsync(ct);
        db.SupervisorLinks.Add(new SupervisorLink { SupervisorId = adult.Id, StudentId = child.Id, Relation = SupervisorRelation.Father });

        var plan = new StudyPlan
        {
            ChildId = child.Id,
            Title = "Planer-Plan",
            SubjectId = englisch.Id,
            StartDate = today,
            EndDate = today.AddDays(30),
            ActivatedAt = today,
        };
        db.StudyPlans.Add(plan);
        await db.SaveChangesAsync(ct);
        var createdAt = learningDay.StartUtc(today);
        var order = 0;
        foreach (var exerciseId in new[] { colours, animals })
            db.PlanPositions.Add(new PlanPosition
            {
                StudyPlanId = plan.Id,
                ExerciseId = exerciseId,
                Order = order++,
                Stage = (int)TestStage.SelfAssess,
                Cadence = GoalCadence.Daily,
                UseLeitner = true,
                NewItemsPerDay = 2,
                CreatedAt = createdAt,
                DutySince = today,
                PointsGoalMet = GoalPointsPolicy.Effective(RewardPoints),
            });
        await db.SaveChangesAsync(ct);

        await accounts.EnsureForAdultAsync(adult, AdultPin, ct);
        await accounts.EnsureForChildAsync(child, ChildPin, ct);
        db.ChangeTracker.Clear();
        await planner.SwitchedToEnforcedAsync(child.Id, ct);
    }

    private static async Task<int> VocabularyAsync(PuglingDbContext db, ExerciseItemService items, int unitId, int authorId,
        string title, (string Front, string Back)[] words, CancellationToken ct)
    {
        var config = new VocabularyConfig { Direction = "front-to-back", SourceLang = "en", TargetLang = "de" };
        var exercise = new Exercise
        {
            SeriesUnitId = unitId,
            AuthorAdultId = authorId,
            Type = ExerciseTypeKeys.Vocabulary,
            Title = title,
            OrderIndex = 1,
            RewardPoints = RewardPoints,
            ConfigJson = JsonSerializer.Serialize(config, Json),
        };
        db.Exercises.Add(exercise);
        await db.SaveChangesAsync(ct);
        // The owner grant the create endpoint writes: without it the supervisor could not edit his exercises after the first start.
        db.ExerciseGrants.Add(new ExerciseGrant
        {
            ExerciseId = exercise.Id,
            CreatorId = authorId,
            Permission = GrantPermission.Owner,
            GrantedByAdultId = authorId,
        });
        await db.SaveChangesAsync(ct);
        config.Items = [.. words.Select(w => new VocabItem(w.Front, w.Back))];
        await items.SyncFromConfigAsync(exercise.Id, config, ct);
        return exercise.Id;
    }

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
}
