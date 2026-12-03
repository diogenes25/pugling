using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// The father's start view on the phone: <c>GET supervisor/children/at-a-glance</c> answers per child "on track?",
/// "homework done?" and "when is the next class test?" - only for his own children.
/// </summary>
public class ChildrenGlanceTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private const string Url = "/api/v1/supervisor/children/at-a-glance";

    // A fresh supervisor with its own children, so counts are not shared with other tests of the fixture.
    private async Task<HttpClient> FreshAdultAsync()
    {
        var pin = "7" + Random.Shared.Next(100, 999);
        var res = await factory.CreateClient().PostAsJsonAsync("/api/v1/supervisor/adults", new { name = TestApi.UniqueName("Blick"), pin });
        res.EnsureSuccessStatusCode();
        var id = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        return await TestApi.AdultAsync(factory, id, pin);
    }

    private static async Task<int> ChildAsync(HttpClient father, string name) =>
        await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children", new { name, pin = "5" + Random.Shared.Next(100, 999) }));

    // The suite counts in the UTC calendar (see TagesbegriffTests), like the server's learning day under test.
    private DateOnly Today => DateOnly.FromDateTime(factory.Services.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime);

    private async Task SeedAsync(Action<PuglingDbContext> seed)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        seed(db);
        await db.SaveChangesAsync();
    }

    private static JsonElement Row(JsonElement glance, int childId) =>
        glance.GetProperty("children").EnumerateArray().Single(c => c.GetProperty("childId").GetInt32() == childId);

    /// <summary>
    /// Each homework lands in at most one bucket. Red when rework counts as handed in, when the missed window includes
    /// today or reaches past seven days, when a hand-in waiting for review is only counted within the window or also as done
    /// today, or when "missed" follows the status instead of the penalty's rule (on time and given back, set too late).
    /// </summary>
    [Fact]
    public async Task Hausaufgaben_Werden_Nach_Stand_Gezaehlt()
    {
        var father = await FreshAdultAsync();
        var childId = await ChildAsync(father, "Hanna");
        var today = Today;
        // Set a day before its due day (or before today), so it is a homework the child could see in time. A handed-in
        // status carries its hand-in on the due day, as the real paths write it - "missed" is read from the hand-ins.
        Homework Hw(int dueInDays, HomeworkStatus status)
        {
            var hw = new Homework
            {
                ChildId = childId,
                Text = "Aufgabe",
                DueOn = today.AddDays(dueInDays),
                Status = status,
                CreatedAt = today.AddDays(Math.Min(dueInDays, 0) - 1).ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc),
            };
            if (status is HomeworkStatus.Submitted or HomeworkStatus.Accepted or HomeworkStatus.Done)
                hw.Submissions.Add(new HomeworkSubmission { SubmittedAt = hw.DueOn.ToDateTime(new TimeOnly(8, 0), DateTimeKind.Utc) });
            return hw;
        }
        var handedInOnTime = Hw(-2, HomeworkStatus.Rework);
        handedInOnTime.Submissions.Add(new HomeworkSubmission
        {
            SubmittedAt = today.AddDays(-2).ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc),
        });
        var setTooLate = Hw(-3, HomeworkStatus.Open);
        setTooLate.CreatedAt = today.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc);
        await SeedAsync(db => db.Homeworks.AddRange(
            Hw(0, HomeworkStatus.Open),        // open
            Hw(3, HomeworkStatus.Rework),      // open: given back, has to be handed in again
            Hw(0, HomeworkStatus.Done),        // done today
            Hw(-1, HomeworkStatus.Open),       // missed
            Hw(-7, HomeworkStatus.Rework),     // missed, last day of the window
            Hw(-8, HomeworkStatus.Open),       // outside the window
            Hw(-20, HomeworkStatus.Submitted), // waiting for review, however old
            Hw(-2, HomeworkStatus.Accepted),   // done in the past: no bucket
            Hw(0, HomeworkStatus.Submitted),   // waiting for review only, not done today
            handedInOnTime,                    // given back, but not missed: handed in on its due day
            setTooLate));                      // set after its due day: the child never saw it in time

        var homework = Row(await father.GetFromJsonAsync<JsonElement>(Url), childId).GetProperty("homework");

        Assert.Equal(2, homework.GetProperty("open").GetInt32());
        Assert.Equal(1, homework.GetProperty("doneToday").GetInt32());
        Assert.Equal(2, homework.GetProperty("missed").GetInt32());
        Assert.Equal(2, homework.GetProperty("awaitingReview").GetInt32());
    }

    /// <summary>
    /// The next class test is the earliest planned one from today on - not a cancelled one, not one in the past; tests over
    /// without a grade are counted. Red when the status filter or the date bound is missing, or a graded test counts.
    /// </summary>
    [Fact]
    public async Task Naechste_Klassenarbeit_Und_Fehlende_Noten()
    {
        var father = await FreshAdultAsync();
        var childId = await ChildAsync(father, "Karl");
        var today = Today;
        Klassenarbeit Test(string title, int inDays, KlassenarbeitStatus status, decimal? grade = null) => new()
        {
            ChildId = childId,
            Title = title,
            ScheduledDate = today.AddDays(inDays),
            Status = status,
            Grade = grade,
        };
        await SeedAsync(db => db.Klassenarbeiten.AddRange(
            Test("Abgesagt", 1, KlassenarbeitStatus.Cancelled),
            Test("Vorbei ohne Note", -3, KlassenarbeitStatus.Planned),
            Test("Geschrieben ohne Note", -10, KlassenarbeitStatus.Written),
            Test("Geschrieben mit Note", -12, KlassenarbeitStatus.Written, 2.0m),
            Test("Später", 9, KlassenarbeitStatus.Planned),
            Test("Englisch", 5, KlassenarbeitStatus.Planned)));

        var row = Row(await father.GetFromJsonAsync<JsonElement>(Url), childId);
        var next = row.GetProperty("nextClassTest");

        Assert.Equal("Englisch", next.GetProperty("title").GetString());
        Assert.Equal(5, next.GetProperty("daysUntil").GetInt32());
        // No bundle, no vocabulary: no readiness is estimated.
        Assert.Equal(JsonValueKind.Null, next.GetProperty("totalItems").ValueKind);
        Assert.Equal(2, row.GetProperty("ungradedClassTests").GetInt32());
    }

    /// <summary>
    /// Only finished days are judged: a plan started today is on track although today's goal is still open, and a child
    /// without any plan has no duty. A duty left undone on the past week's days is behind. Red when today enters the window
    /// (the fresh plan would read as slipping), when today's goal is ignored (it would read as no duty), or when missed days
    /// are not counted.
    /// </summary>
    [Fact]
    public async Task Pflicht_Wird_An_Abgeschlossenen_Tagen_Gemessen()
    {
        var father = await FreshAdultAsync();
        var ohnePlan = await ChildAsync(father, "Anton");
        var neu = await ChildAsync(father, "Berta");
        var faul = await ChildAsync(father, "Carl");
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: neu);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: faul);
        var start = Today.AddDays(-30);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            await db.StudyPlans.Where(p => p.Id == planId).ExecuteUpdateAsync(u => u
                .SetProperty(p => p.StartDate, start).SetProperty(p => p.ActivatedAt, start));
            await db.PlanPositions.Where(p => p.Id == positionId).ExecuteUpdateAsync(u => u
                .SetProperty(p => p.CreatedAt, start.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)));
        }

        var glance = await father.GetFromJsonAsync<JsonElement>(Url);
        string Track(int childId) => Row(glance, childId).GetProperty("duty").GetProperty("track").GetString()!;

        Assert.Equal("NoDuty", Track(ohnePlan));
        Assert.Equal("OnTrack", Track(neu));
        Assert.Equal("Behind", Track(faul));
        var duty = Row(glance, faul).GetProperty("duty");
        Assert.True(duty.GetProperty("missedDaysLastWeek").GetInt32() >= 2);
        Assert.Equal(duty.GetProperty("dutyDaysLastWeek").GetInt32(), duty.GetProperty("missedDaysLastWeek").GetInt32());
        // Nothing practised: no goal met, but every duty day's goal is counted. Red when the sums come from today only.
        Assert.Equal(0, duty.GetProperty("goalsMetLastWeek").GetInt32());
        Assert.True(duty.GetProperty("goalsTotalLastWeek").GetInt32() >= duty.GetProperty("dutyDaysLastWeek").GetInt32());
    }

    /// <summary>The glance is the supervisor's: a child's token is refused. Red when the role gate is dropped.</summary>
    [Fact]
    public async Task Ist_Dem_Kind_Verschlossen()
    {
        var child = await TestApi.ChildAsync(factory);

        Assert.Equal(System.Net.HttpStatusCode.Forbidden, (await child.GetAsync(Url)).StatusCode);
    }

    /// <summary>A child of another supervisor never appears. Red when the supervisor filter is missing.</summary>
    [Fact]
    public async Task Zeigt_Nur_Eigene_Kinder()
    {
        var father = await FreshAdultAsync();
        var own = await ChildAsync(father, "Eigen");
        var stranger = await FreshAdultAsync();
        await ChildAsync(stranger, "Fremd");

        var children = (await father.GetFromJsonAsync<JsonElement>(Url)).GetProperty("children");

        Assert.Equal([own], children.EnumerateArray().Select(c => c.GetProperty("childId").GetInt32()));
    }
}
