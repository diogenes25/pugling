using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1563: a Leitner position plays at most 20 cards a day, new ones included. The day's list (<c>dueCount</c>), the learn
/// round and the service share one cut; the rest stays due and comes first the next day. The position holds 45 known words, word i due
/// since i days - so the oldest are the highest indices and "oldest first" differs from "lowest index first".
/// Today is Monday 2026-11-30, noon UTC; the host counts days in German time like production, so the day boundary is real.
/// </summary>
public class TageskappeTests : IClassFixture<BerlinWebAppFactory>
{
    private static readonly DateOnly Today = new(2026, 11, 30);
    private const int Words = 45;
    private const string ChildPin = "5917";

    private readonly BerlinWebAppFactory factory;

    public TageskappeTests(BerlinWebAppFactory factory)
    {
        this.factory = factory;
        factory.Clock.FreezeAt(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero));
    }

    private sealed record Setup(HttpClient Child, int ChildId, int PlanId, int PositionId, int ExerciseId);

    // `newWords`: the highest indices get no progress row - never shown.
    private async Task<Setup> SetupAsync(int newWords = 0)
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Kappe-Kind"), pin = ChildPin }));
        var words = Enumerable.Range(0, Words).Select(i => ($"word{Letters(i)}", $"wort{Letters(i)}")).ToArray();
        var exerciseId = await TestApi.CreateLongVocabExerciseAsync(factory, father, "en", "de", words);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId,
            (int)TestStage.FreeText, childId: childId, introduced: false);
        Write(db =>
        {
            var plan = db.StudyPlans.Single(p => p.Id == planId);
            plan.StartDate = Today.AddDays(-60);
            plan.EndDate = Today.AddDays(30);
            var pos = db.PlanPositions.Single(p => p.Id == positionId);
            pos.CreatedAt = plan.StartDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            for (var i = 0; i < Words - newWords; i++)
                db.PositionItemProgress.Add(new PositionItemProgress
                {
                    PlanPositionId = positionId,
                    ExerciseId = exerciseId,
                    ItemIndex = i,
                    Box = 3,
                    DueOn = Today.AddDays(-i),
                    IntroducedAt = Today.AddDays(-50),
                    ImprintedAt = Today.AddDays(-50),
                });
        });
        return new Setup(await TestApi.ChildAsync(factory, childId, ChildPin), childId, planId, positionId, exerciseId);
    }

    private static string Letters(int i) => $"{(char)('a' + i / 26)}{(char)('a' + i % 26)}";

    private void Write(Action<PuglingDbContext> change)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        change(db);
        db.SaveChanges();
    }

    // Marks the cards as reviewed at noon of `day` and due again `dueIn` days later - what a played round leaves behind.
    private void Review(Setup s, DateOnly day, IEnumerable<int> indices, int dueIn) =>
        ReviewAt(s, day.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc), indices, day.AddDays(dueIn));

    private void ReviewAt(Setup s, DateTime atUtc, IEnumerable<int> indices, DateOnly dueOn) => Write(db =>
    {
        foreach (var p in db.PositionItemProgress.Where(p => p.PlanPositionId == s.PositionId && indices.Contains(p.ItemIndex)))
        {
            p.LastReviewedAt = atUtc;
            p.DueOn = dueOn;
            p.ReviewCount++;
        }
    });

    private async Task<List<int>> ServiceRoundAsync(Setup s, DateOnly day, bool dueOnly = true)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var pos = await db.PlanPositions.Include(p => p.Exercise).ThenInclude(e => e!.Prerequisites).Include(p => p.StudyPlan)
            .SingleAsync(p => p.Id == s.PositionId);
        var round = await scope.ServiceProvider.GetRequiredService<PositionPlayService>()
            .DueItemIndicesAsync(pos, day, dueOnly: dueOnly, ct: CancellationToken.None);
        return [.. round.Order()];
    }

    private async Task<int> DueCountAsync(Setup s)
    {
        var res = await s.Child.GetAsync($"/api/v1/student/children/{s.ChildId}/today");
        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        var today = await res.Content.ReadFromJsonAsync<JsonElement>();
        return today.GetProperty("positions").EnumerateArray()
            .Single(p => p.GetProperty("positionId").GetInt32() == s.PositionId).GetProperty("dueCount").GetInt32();
    }

    private async Task<List<int>> ApiRoundAsync(Setup s, string mode)
    {
        var res = await s.Child.PostAsJsonAsync(
            $"/api/v1/student/study-plans/{s.PlanId}/positions/{s.PositionId}/practice-sessions", new { mode });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var session = await res.Content.ReadFromJsonAsync<JsonElement>();
        // The response carries the round's size only; the frozen card order is read where the session keeps it.
        var id = session.GetProperty("id").GetInt32();
        using var scope = factory.Services.CreateScope();
        var order = scope.ServiceProvider.GetRequiredService<PuglingDbContext>().PracticeSessions.AsNoTracking()
            .Single(x => x.Id == id).Order;
        Assert.Equal(order.Count, session.GetProperty("total").GetInt32());
        return [.. order.Order()];
    }

    /// <summary>
    /// AK 1: 45 due cards - the day's list says 20, the learn round plays the same 20, and they are the 20 longest due
    /// (indices 25..44). Red when the cap is missing or another number (list or round 45 or not 20), when only one of the
    /// two readers is capped (list and round disagree), or when the cut takes the lowest indices instead of the oldest.
    /// </summary>
    [Fact]
    public async Task Liste_Und_Runde_Zeigen_Dieselben_20_Aeltesten()
    {
        var s = await SetupAsync();
        var oldest = Enumerable.Range(25, 20).ToList();

        Assert.Equal(20, await DueCountAsync(s));
        Assert.Equal(oldest, await ServiceRoundAsync(s, Today));
        Assert.Equal(oldest, await ApiRoundAsync(s, "Lern"));
    }

    /// <summary>
    /// Free practice (info) is not played for the record and stays uncapped. Red when the cap also cuts the info round.
    /// </summary>
    [Fact]
    public async Task Freies_Ueben_Bleibt_Ungedeckelt()
    {
        var s = await SetupAsync();

        Assert.Equal(Words, (await ServiceRoundAsync(s, Today, dueOnly: false)).Count);
    }

    /// <summary>
    /// The cap is per day, not per round: after the 20 are played, a second round the same day brings nothing new, while a
    /// card answered wrong today (still due) comes back. Red when the cap counts per round (another 20 today) or when a
    /// card already reviewed today is cut out of its own repeat.
    /// </summary>
    [Fact]
    public async Task Zweite_Runde_Am_Selben_Tag_Bringt_Nur_Die_Wiederholung()
    {
        var s = await SetupAsync();
        var played = Enumerable.Range(25, 20).ToList();
        Review(s, Today, played.Where(i => i != 30), dueIn: 3);
        Review(s, Today, [30], dueIn: 0);

        Assert.Equal([30], await ServiceRoundAsync(s, Today));
        Assert.Equal(1, await DueCountAsync(s));
    }

    /// <summary>
    /// AK 2: nothing is lost - the 25 left out stay due and the next day brings the 20 longest due of them (5..24), the day
    /// after the last 5. Red when the next day starts again at the lowest index or when today's reviews still count
    /// against tomorrow's room.
    /// </summary>
    [Fact]
    public async Task Rest_Kommt_An_Den_Folgetagen()
    {
        var s = await SetupAsync();
        Review(s, Today, Enumerable.Range(25, 20), dueIn: 7);

        var tomorrow = Today.AddDays(1);
        Assert.Equal(Enumerable.Range(5, 20).ToList(), await ServiceRoundAsync(s, tomorrow));
        Review(s, tomorrow, Enumerable.Range(5, 20), dueIn: 7);

        Assert.Equal(Enumerable.Range(0, 5).ToList(), await ServiceRoundAsync(s, Today.AddDays(2)));
    }

    /// <summary>
    /// AK 1 counts every card: 40 known words overdue and 5 never shown - the round plays the 20 longest due known ones and
    /// no new word; new words fill what a smaller backlog leaves. Red when new words pass beside the cap (25) or take
    /// places before the backlog.
    /// </summary>
    [Fact]
    public async Task Neue_Woerter_Zaehlen_Zur_Kappe()
    {
        var s = await SetupAsync(newWords: 5);

        Assert.Equal(Enumerable.Range(20, 20).ToList(), await ServiceRoundAsync(s, Today));
        Assert.Equal(20, await DueCountAsync(s));
    }

    /// <summary>
    /// New words fill the room a small backlog leaves, in the order of the book: 18 known words due and 5 new - all 18 plus
    /// the first 2 new ones. Red when new words are cut although there is room, or when they are not counted.
    /// </summary>
    [Fact]
    public async Task Neue_Woerter_Fuellen_Den_Rest()
    {
        var s = await SetupAsync(newWords: 5);
        Write(db =>
        {
            foreach (var p in db.PositionItemProgress.Where(p => p.PlanPositionId == s.PositionId && p.ItemIndex >= 18))
                p.DueOn = Today.AddDays(5);
        });

        Assert.Equal(Enumerable.Range(0, 18).Concat([40, 41]).ToList(), await ServiceRoundAsync(s, Today));
    }

    /// <summary>
    /// Today's reviews of new words use up room too: of the five newest, three were introduced today and not yet reviewed,
    /// two introduced and answered wrong today. The two come back (a repeat of today's work), the room left is 18 - the
    /// 18 longest due known cards; the three unreviewed wait behind the backlog. Red when today's reviews do not count
    /// (20 known cards) or the repeats are cut.
    /// </summary>
    [Fact]
    public async Task Heute_Eingefuehrte_Woerter_Zaehlen_Zur_Kappe()
    {
        var s = await SetupAsync();
        Write(db =>
        {
            foreach (var p in db.PositionItemProgress.Where(p => p.PlanPositionId == s.PositionId && p.ItemIndex >= 40))
            {
                p.IntroducedAt = Today;
                p.ImprintedAt = null;
                p.Box = 0;
                p.DueOn = Today;
            }
        });
        ReviewAt(s, Today.ToDateTime(new TimeOnly(11, 0), DateTimeKind.Utc), [43, 44], Today);
        var expected = Enumerable.Range(22, 18).Concat([43, 44]).ToList();

        Assert.Equal(expected, await ServiceRoundAsync(s, Today));
    }

    /// <summary>
    /// The day of a review is the German learning day (B-730): 20 cards reviewed at 23:30 UTC the evening before are 00:30
    /// today in Germany and use up today's room. Red when the cap counts reviews by the UTC calendar (then 20 more today).
    /// </summary>
    [Fact]
    public async Task Rueckblick_Zaehlt_Nach_Deutschem_Lerntag()
    {
        var s = await SetupAsync();
        ReviewAt(s, new DateTime(2026, 11, 29, 23, 30, 0, DateTimeKind.Utc), Enumerable.Range(25, 20), Today.AddDays(3));

        Assert.Empty(await ServiceRoundAsync(s, Today));
    }

    /// <summary>
    /// Reviews first holds for the day's test too: with 18 known words due and a dose of 8 it asks the 18 and only 2 new
    /// ones cold - the room the learn round has - and with 25 due no new word at all. Red when the test fills the dose
    /// regardless of the cap (it would introduce the words the round held back).
    /// </summary>
    [Theory]
    [InlineData(18, 2)]
    [InlineData(25, 0)]
    public void Tagestest_Fragt_Neue_Nur_Im_Platz_Der_Kappe(int due, int expectedNew)
    {
        var progress = Enumerable.Range(0, due).Select(i => new PositionItemProgress
        {
            ItemIndex = i,
            Box = 3,
            DueOn = Today.AddDays(-1),
            IntroducedAt = Today.AddDays(-30),
        }).ToList();

        var portion = PositionPlayService.DailyTestPortion(8, 60, progress, Today, TestLearningDay.Berlin);

        Assert.Equal(due + expectedNew, portion.Count);
        Assert.Equal(expectedNew, portion.Count(i => i >= due));
    }

    // A planned class test in the plan's subject `inDays` from today; `withExercise` puts the position's exercise in its bundle.
    private void ClassTest(Setup s, int inDays, bool withExercise = true, int? window = null) => Write(db =>
    {
        var subjectId = db.StudyPlans.Single(p => p.Id == s.PlanId).SubjectId;
        var test = new Klassenarbeit
        {
            ChildId = s.ChildId,
            SubjectId = subjectId,
            Title = "Vokabeltest",
            ScheduledDate = Today.AddDays(inDays),
            PrepWindowDays = window,
        };
        db.Klassenarbeiten.Add(test);
        db.SaveChanges();
        if (withExercise)
            db.KlassenarbeitExercises.Add(new KlassenarbeitExercise { KlassenarbeitId = test.Id, ExerciseId = s.ExerciseId });
    });

    /// <summary>
    /// Class-test material comes first in the preparation window: 40 known words due and 5 never shown, the test in three
    /// days - the round plays the 5 new words and fills the cap with the 15 longest due known ones. Red when the window
    /// does not switch the order (20..39, no new word) or when the switch lifts the cap (25 cards).
    /// </summary>
    [Fact]
    public async Task Klausurstoff_Im_Fenster_Bringt_Neue_Woerter_Zuerst()
    {
        var s = await SetupAsync(newWords: 5);
        ClassTest(s, inDays: 3);

        Assert.Equal(Enumerable.Range(25, 20).ToList(), await ServiceRoundAsync(s, Today));
        Assert.Equal(20, await DueCountAsync(s));
    }

    /// <summary>
    /// The switch holds only where the rule says: a test whose bundle lacks the exercise, a test outside its window
    /// (10 days ahead, 7-day default) and a test written today leave reviews first. Red when any planned test in the
    /// subject switches the order, when the window is ignored, or when the test day itself still counts as preparation.
    /// </summary>
    [Theory]
    [InlineData(3, false, null)]
    [InlineData(10, true, null)]
    [InlineData(0, true, null)]
    [InlineData(3, true, 2)]
    public async Task Ausserhalb_Von_Fenster_Oder_Buendel_Bleibt_Wiederholung_Zuerst(int inDays, bool withExercise, int? window)
    {
        var s = await SetupAsync(newWords: 5);
        ClassTest(s, inDays, withExercise, window);

        Assert.Equal(Enumerable.Range(20, 20).ToList(), await ServiceRoundAsync(s, Today));
    }

    /// <summary>
    /// The day's test follows the round: in the window it asks the dose of new words cold beside the 25 known ones due,
    /// capped at 20 new. Red when the test portion ignores the switch (no new word with 25 due).
    /// </summary>
    [Fact]
    public void Tagestest_Fragt_Im_Fenster_Neue_Trotz_Rueckstand()
    {
        var progress = Enumerable.Range(0, 25).Select(i => new PositionItemProgress
        {
            ItemIndex = i,
            Box = 3,
            DueOn = Today.AddDays(-1),
            IntroducedAt = Today.AddDays(-30),
        }).ToList();

        var portion = PositionPlayService.DailyTestPortion(8, 60, progress, Today, TestLearningDay.Berlin, newFirst: true);

        Assert.Equal(8, portion.Count(i => i >= 25));
    }

    /// <summary>
    /// The test endpoint reads the switch too: dose 8, 40 known words due and 5 never shown - with the class test three days
    /// ahead the day's test asks the 5 new words cold, ten days ahead none. Red when the endpoint does not pass the switch
    /// to the test portion (no new word in the window).
    /// </summary>
    [Theory]
    [InlineData(3, 5)]
    [InlineData(10, 0)]
    public async Task Tagestest_Der_Api_Folgt_Dem_Fenster(int inDays, int expectedNew)
    {
        var s = await SetupAsync(newWords: 5);
        Write(db => db.PlanPositions.Single(p => p.Id == s.PositionId).NewItemsPerDay = 8);
        ClassTest(s, inDays);

        var res = await s.Child.PostAsJsonAsync(
            $"/api/v1/student/study-plans/{s.PlanId}/positions/{s.PositionId}/tests", new { });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var id = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("attemptId").GetInt32();
        using var scope = factory.Services.CreateScope();
        var order = scope.ServiceProvider.GetRequiredService<PuglingDbContext>().TestAttempts.AsNoTracking()
            .Single(x => x.Id == id).Order;

        Assert.Equal(expectedNew, order.Count(i => i >= Words - 5));
    }

    /// <summary>
    /// A card a supervisor reviewed in a catch-up keeps <c>IntroducedAt</c> empty (B-433) but has a box and a due date: it is
    /// a review, not a new word. Here it is the longest due card (index 44) and belongs to the 20. Red when the cut sorts by
    /// <c>IntroducedAt</c> alone - the card then goes behind every learnt card and drops out (24..43 instead of 25..44).
    /// </summary>
    [Fact]
    public async Task Vom_Vater_Wiederholte_Karte_Zaehlt_Als_Wiederholung()
    {
        var s = await SetupAsync();
        Write(db =>
        {
            var card = db.PositionItemProgress.Single(p => p.PlanPositionId == s.PositionId && p.ItemIndex == Words - 1);
            card.IntroducedAt = null;
            card.ImprintedAt = null;
            card.ReviewCount = 1;
        });

        Assert.Equal(Enumerable.Range(25, 20).ToList(), await ServiceRoundAsync(s, Today));
    }
}
