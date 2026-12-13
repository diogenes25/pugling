using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Models;

namespace Pugling.Api.Data;

/// <summary>
/// Test seam for the browser tests (B-748): a family of three children whose plan began three days ago - one met yesterday's
/// duty, two missed it, one of those with a class test in a subject it has no level in (B-1851). The API plays only today, so a past day's outcome cannot be reached through it. Runs only when
/// the seed runs <b>and</b> <c>Seed:MorningGlance</c> is on, which only the Playwright configuration sets; the home server and
/// the copy server never seed. An own family, so the start state of every other spec stays as it was.
/// </summary>
public static class MorningGlanceSeed
{
    /// <summary>The seeded supervisor, found by its e-mail.</summary>
    public const string AdultEmail = "morgen-vater@example.com";

    /// <summary>The supervisor's PIN.</summary>
    public const string AdultPin = "0004";

    /// <summary>The child that met yesterday's duty; names sort first in the start page's list.</summary>
    public const string DoneChildName = "Aa-Morgen erfüllt";

    /// <summary>The child that missed yesterday's duty and has a class test ahead.</summary>
    public const string MissedChildName = "Aa-Morgen verpasst";

    /// <summary>
    /// A child with a class test in a subject it has no level in (B-1851): the card says "no estimate yet" once, on the level
    /// line. The other two children's cards always have a level for their test, so they cannot show it.
    /// </summary>
    public const string NoLevelChildName = "Aa-Morgen ohne Stufe";

    /// <summary>The penalty of each child's daily duty, as the start page names it while today's goal is open.</summary>
    public const int PenaltyCoins = 5;

    /// <summary>Both children's PIN.</summary>
    public const string ChildPin = "5551";

    private const string SeriesSlug = "e2e-morgenblick";

    /// <summary>Seeds the family once, anchored on the supervisor's e-mail.</summary>
    public static async Task RunAsync(PuglingDbContext db, AccountService accounts, ExerciseItemService items,
        LearningDay learningDay, CancellationToken ct)
    {
        if (await db.Adults.AnyAsync(a => a.Email == AdultEmail, ct)) return;
        var englisch = await db.Subjects.FirstOrDefaultAsync(s => s.Name == "Englisch", ct);
        var mathe = await db.Subjects.FirstOrDefaultAsync(s => s.Name == "Mathe", ct);
        if (englisch is null || mathe is null) return;
        var today = learningDay.Today;
        var start = today.AddDays(-3);

        var adult = new Adult { Name = "Morgen-Vater", Email = AdultEmail };
        db.Adults.Add(adult);
        await db.SaveChangesAsync(ct);
        var series = new TextbookSeries
        {
            Name = "Morgenblick-Naht (E2E)",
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
        var exerciseId = await VocabularyAsync(db, items, unit.Id, adult.Id, ct);

        foreach (var (name, metYesterday, testSubject) in new[]
                 { (DoneChildName, true, (Subject?)null), (MissedChildName, false, englisch), (NoLevelChildName, false, mathe) })
        {
            var child = new Child { Name = name, BirthYear = 2014 };
            db.Children.Add(child);
            await db.SaveChangesAsync(ct);
            db.SupervisorLinks.Add(new SupervisorLink { SupervisorId = adult.Id, StudentId = child.Id, Relation = SupervisorRelation.Father });
            var plan = new StudyPlan
            {
                ChildId = child.Id,
                Title = "Morgen-Plan",
                SubjectId = englisch.Id,
                StartDate = start,
                EndDate = today.AddDays(30),
                ActivatedAt = start,
            };
            db.StudyPlans.Add(plan);
            await db.SaveChangesAsync(ct);
            var position = new PlanPosition
            {
                StudyPlanId = plan.Id,
                ExerciseId = exerciseId,
                Order = 0,
                Stage = (int)TestStage.FreeText,
                Cadence = GoalCadence.Daily,
                UseLeitner = true,
                CreatedAt = learningDay.StartUtc(start),
                DutySince = start,
                PenaltyCoins = PenaltyCoins,
            };
            db.PlanPositions.Add(position);
            await db.SaveChangesAsync(ct);
            if (metYesterday)
            {
                // A passed test of the position on yesterday's learning day meets that day's goal.
                var at = learningDay.StartUtc(today.AddDays(-1)).AddHours(10);
                db.TestAttempts.Add(new TestAttempt
                {
                    StudyPlanId = plan.Id,
                    PlanPositionId = position.Id,
                    Day = today.AddDays(-1),
                    StageValue = (int)TestStage.FreeText,
                    Graded = true,
                    StartedAt = at,
                    CompletedAt = at,
                    TotalItems = 4,
                    CorrectItems = 4,
                    ScorePercent = 100,
                    Passed = true,
                });
            }
            if (testSubject is not null)
                db.Klassenarbeiten.Add(new Klassenarbeit
                {
                    ChildId = child.Id,
                    SubjectId = testSubject.Id,
                    Title = $"{testSubject.Name}-Arbeit",
                    ScheduledDate = today.AddDays(3),
                    Status = KlassenarbeitStatus.Planned,
                });
            await db.SaveChangesAsync(ct);
            await accounts.EnsureForChildAsync(child, ChildPin, ct);
        }
        await accounts.EnsureForAdultAsync(adult, AdultPin, ct);
        db.ChangeTracker.Clear();
    }

    private static async Task<int> VocabularyAsync(PuglingDbContext db, ExerciseItemService items, int unitId, int authorId,
        CancellationToken ct)
    {
        var config = new VocabularyConfig { Direction = "front-to-back", SourceLang = "en", TargetLang = "de" };
        var exercise = new Exercise
        {
            SeriesUnitId = unitId,
            AuthorAdultId = authorId,
            Type = ExerciseTypeKeys.Vocabulary,
            Title = "Morgen-Wörter",
            OrderIndex = 1,
            RewardPoints = 10,
            ConfigJson = JsonSerializer.Serialize(config, Json),
        };
        db.Exercises.Add(exercise);
        await db.SaveChangesAsync(ct);
        db.ExerciseGrants.Add(new ExerciseGrant
        {
            ExerciseId = exercise.Id,
            CreatorId = authorId,
            Permission = GrantPermission.Owner,
            GrantedByAdultId = authorId,
        });
        await db.SaveChangesAsync(ct);
        config.Items = [new VocabItem("sun", "Sonne"), new VocabItem("moon", "Mond"), new VocabItem("star", "Stern"), new VocabItem("sky", "Himmel")];
        await items.SyncFromConfigAsync(exercise.Id, config, ct);
        return exercise.Id;
    }

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
}
