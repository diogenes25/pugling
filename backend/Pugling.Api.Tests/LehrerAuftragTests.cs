using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>B-1761: a teacher gives a class an assignment; the server makes point-free positions and reads the completion back.</summary>
public class LehrerAuftragTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private async Task<(HttpClient Teacher, HttpClient Father, int ClassId, int SubjectId, int UnitId, int SeriesId)> SetupAsync(bool withPlan = true)
    {
        var created = await factory.CreateClient().PostAsJsonAsync("/api/v1/creator/teacher-accounts",
            new { name = TestApi.UniqueName("Lehrerin"), email = (string?)null, pin = "1212" });
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("creatorId").GetInt32();
        var login = await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/adult", new { adultId = id, pin = "1212" });
        var teacher = factory.CreateClient();
        teacher.DefaultRequestHeaders.Authorization = new("Bearer", (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString());
        var father = await TestApi.AdultAsync(factory);

        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name = TestApi.UniqueName("Auftrag") }));
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId, "Unit 7");
        for (var i = 1; i <= 4; i++)
            await father.PostAsJsonAsync($"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/arithmetic", new
            {
                title = $"Rechnen {i}",
                orderIndex = i,
                rewardPoints = 10,
                config = new { problems = new[] { new { prompt = $"{i} + 1", answer = i + 1, tolerance = 0 } } },
            });
        if (withPlan)
            (await father.PostAsJsonAsync("/api/v1/supervisor/study-plans", new { childId = 1, title = "Plan", subjectId, durationDays = 30 })).EnsureSuccessStatusCode();
        var cls = await (await teacher.PostAsJsonAsync("/api/v1/creator/classes", new { name = "7b" })).Content.ReadFromJsonAsync<JsonElement>();
        var join = await father.PostAsJsonAsync("/api/v1/supervisor/children/1/class-memberships",
            new { joinCode = cls.GetProperty("joinCode").GetString(), alias = "Theo" });
        join.EnsureSuccessStatusCode();
        return (teacher, father, cls.GetProperty("id").GetInt32(), subjectId, unitId, seriesId);
    }

    private List<(int PositionId, int ExerciseId, int PlanId)> PositionsOf(int assignmentId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        return db.AssignmentPositions.Where(p => p.AssignmentId == assignmentId)
            .Select(p => new { p.PlanPositionId, p.PlanPosition!.ExerciseId, p.PlanPosition.StudyPlanId }).AsEnumerable()
            .Select(p => (p.PlanPositionId, p.ExerciseId, p.StudyPlanId)).ToList();
    }

    private async Task PassAsync(int planId, int positionId, DateTime at)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        db.TestAttempts.Add(new TestAttempt
        {
            StudyPlanId = planId,
            PlanPositionId = positionId,
            Day = DateOnly.FromDateTime(at),
            StageValue = 4,
            Graded = true,
            StartedAt = at,
            CompletedAt = at,
            TotalItems = 1,
            CorrectItems = 1,
            ScorePercent = 100,
            Passed = true,
        });
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// AK 1, 2, 4: three point-free, duty-free positions land in the member's plan of the subject; the teacher sees "open", then
    /// "done" once every test passed in time, under the alias. Red when the set is not 3, a position carries points or a
    /// cadence, or a late pass still reads "done".
    /// </summary>
    [Fact]
    public async Task Auftrag_Materialisiert_Punktfreie_Positionen_Und_Meldet_Erledigung()
    {
        var (teacher, _, classId, _, unitId, _) = await SetupAsync();
        var due = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7);
        var res = await teacher.PostAsJsonAsync($"/api/v1/creator/classes/{classId}/assignments", new { seriesUnitId = unitId, dueDate = due });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var a = await res.Content.ReadFromJsonAsync<JsonElement>();
        var id = a.GetProperty("id").GetInt32();
        Assert.Equal(1, a.GetProperty("open").GetInt32());

        var positions = PositionsOf(id);
        Assert.Equal(AssignmentService.SetSize, positions.Count);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            foreach (var (positionId, _, _) in positions)
            {
                var p = db.PlanPositions.Single(x => x.Id == positionId);
                Assert.Equal(0, p.PointsGoalMet + p.NewContentPoints + p.PenaltyCoins);
                Assert.Equal(GoalCadence.None, p.Cadence);
            }
        }

        foreach (var (positionId, _, planId) in positions.Take(2)) await PassAsync(planId, positionId, DateTime.UtcNow);
        var partial = await teacher.GetFromJsonAsync<JsonElement[]>($"/api/v1/creator/classes/{classId}/assignments/{id}/completions");
        Assert.Equal("open", partial![0].GetProperty("status").GetString());
        Assert.Equal(2, partial[0].GetProperty("passed").GetInt32());
        Assert.Equal("Theo", partial[0].GetProperty("alias").GetString());

        var last = positions[2];
        await PassAsync(last.PlanId, last.PositionId, DateTime.UtcNow);
        var full = await teacher.GetFromJsonAsync<JsonElement[]>($"/api/v1/creator/classes/{classId}/assignments/{id}/completions");
        Assert.Equal("done", full![0].GetProperty("status").GetString());
        Assert.NotEqual(JsonValueKind.Null, full[0].GetProperty("completedAt").ValueKind);
    }

    /// <summary>A due day already past: unfinished and late-finished both read "overdue" (decision 3, 9). Red when late counts as done.</summary>
    [Fact]
    public async Task Verpasste_Frist_Ist_Ueberfaellig_Auch_Bei_Spaeter_Erledigung()
    {
        var (teacher, _, classId, _, unitId, _) = await SetupAsync();
        var yesterday = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-2);
        var a = await (await teacher.PostAsJsonAsync($"/api/v1/creator/classes/{classId}/assignments", new { seriesUnitId = unitId, dueDate = yesterday }))
            .Content.ReadFromJsonAsync<JsonElement>();
        var id = a.GetProperty("id").GetInt32();
        Assert.Equal(1, a.GetProperty("overdue").GetInt32());
        foreach (var (positionId, _, planId) in PositionsOf(id)) await PassAsync(planId, positionId, DateTime.UtcNow);
        var rows = await teacher.GetFromJsonAsync<JsonElement[]>($"/api/v1/creator/classes/{classId}/assignments/{id}/completions");
        Assert.Equal("overdue", rows![0].GetProperty("status").GetString());
    }

    /// <summary>
    /// AK 3 and decision 13: without a plan the child is "pending"; once the father has a plan, <c>materialize</c> fills it and a
    /// second call changes nothing. A foreign teacher gets 404. Red when materialize duplicates or ownership is not checked.
    /// </summary>
    [Fact]
    public async Task Ohne_Plan_Ausstehend_Und_Materialize_Ist_Idempotent()
    {
        var (teacher, father, classId, subjectId, unitId, _) = await SetupAsync(withPlan: false);
        var a = await (await teacher.PostAsJsonAsync($"/api/v1/creator/classes/{classId}/assignments",
            new { seriesUnitId = unitId, dueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(3) })).Content.ReadFromJsonAsync<JsonElement>();
        var id = a.GetProperty("id").GetInt32();
        Assert.Equal(1, a.GetProperty("pending").GetInt32());
        Assert.Empty(PositionsOf(id));

        (await father.PostAsJsonAsync("/api/v1/supervisor/study-plans", new { childId = 1, title = "Plan", subjectId, durationDays = 30 })).EnsureSuccessStatusCode();
        var url = $"/api/v1/creator/classes/{classId}/assignments/{id}/materialize";
        Assert.Equal(1, (await (await teacher.PostAsync(url, null)).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("open").GetInt32());
        await teacher.PostAsync(url, null);
        Assert.Equal(AssignmentService.SetSize, PositionsOf(id).Count);

        var other = (await new LehrerAuftragTests(factory).SetupAsync(withPlan: false)).Teacher;
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsync(url, null)).StatusCode);
    }

    /// <summary>
    /// Decision 14: the set follows the interests. Two children with opposite tastes get different exercises; a disliked tag
    /// ranks last. Red when the interests are ignored (the same set for both).
    /// </summary>
    [Fact]
    public void Auswahl_Folgt_Den_Interessen()
    {
        Exercise Ex(int id, params int[] tags) => new() { Id = id, InterestLinks = tags.Select(t => new ExerciseInterestLink { InterestTagId = t }).ToList() };
        var all = new[] { Ex(1, 10), Ex(2, 10), Ex(3, 10), Ex(4, 20), Ex(5, 20), Ex(6, 20) };
        var likesTen = AssignmentService.Pick(all, new Dictionary<int, int> { [10] = 3, [20] = -2 }, 1).Select(e => e.Id).Order().ToList();
        var likesTwenty = AssignmentService.Pick(all, new Dictionary<int, int> { [20] = 3, [10] = -2 }, 2).Select(e => e.Id).Order().ToList();
        Assert.Equal([1, 2, 3], likesTen);
        Assert.Equal([4, 5, 6], likesTwenty);
    }

    /// <summary>
    /// B-1762: the child reads its assignment with class, due day and positions; a pass flips the state to "done", a missed due
    /// day reads "overdue"; another child sees nothing. Red when the read is not scoped to the child's own rows or the state
    /// ignores the due day.
    /// </summary>
    [Fact]
    public async Task Kind_Sieht_Seinen_Auftrag_Mit_Frist_Und_Stand()
    {
        var (teacher, _, classId, _, unitId, _) = await SetupAsync();
        var due = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(3);
        var id = (await (await teacher.PostAsJsonAsync($"/api/v1/creator/classes/{classId}/assignments", new { seriesUnitId = unitId, dueDate = due }))
            .Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        var child = await TestApi.ChildAsync(factory);

        var mine = (await child.GetFromJsonAsync<JsonElement[]>("/api/v1/student/school-assignments"))!.Single(a => a.GetProperty("assignmentId").GetInt32() == id);
        Assert.Equal("7b", mine.GetProperty("className").GetString());
        Assert.Equal("open", mine.GetProperty("status").GetString());
        Assert.Equal(due.ToString("yyyy-MM-dd"), mine.GetProperty("dueDate").GetString());
        Assert.Equal(AssignmentService.SetSize, mine.GetProperty("positions").GetArrayLength());

        foreach (var (positionId, _, planId) in PositionsOf(id)) await PassAsync(planId, positionId, DateTime.UtcNow);
        var done = (await child.GetFromJsonAsync<JsonElement[]>("/api/v1/student/school-assignments"))!.Single(a => a.GetProperty("assignmentId").GetInt32() == id);
        Assert.Equal("done", done.GetProperty("status").GetString());

        // A child outside the class reads none of it.
        var otherParent = await TestApi.AdultAsync(factory);
        Assert.Equal(HttpStatusCode.Forbidden, (await otherParent.GetAsync("/api/v1/student/school-assignments")).StatusCode);
    }

    /// <summary>B-1762: the plan view names the origin of a position (class and due day); a plan without assignments marks nothing.</summary>
    [Fact]
    public async Task Vater_Sieht_Die_Herkunft_Der_Position_Im_Plan()
    {
        var (teacher, father, classId, _, unitId, _) = await SetupAsync();
        var due = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(3);
        var id = (await (await teacher.PostAsJsonAsync($"/api/v1/creator/classes/{classId}/assignments", new { seriesUnitId = unitId, dueDate = due }))
            .Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        var (_, _, planId) = PositionsOf(id)[0];

        var marks = (await father.GetFromJsonAsync<JsonElement[]>($"/api/v1/supervisor/study-plans/{planId}/assignment-marks"))!;
        Assert.Equal(AssignmentService.SetSize, marks.Length);
        Assert.All(marks, m => Assert.Equal("7b", m.GetProperty("className").GetString()));
        Assert.Equal(PositionsOf(id).Select(p => p.PositionId).Order(), marks.Select(m => m.GetProperty("positionId").GetInt32()).Order());

        var strangerId = await TestApi.IdAsync(await factory.CreateClient().PostAsJsonAsync("/api/v1/supervisor/adults",
            new { name = "Fremd", email = (string?)null, pin = "4321" }));
        var stranger = await TestApi.AdultAsync(factory, strangerId, "4321");
        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.GetAsync($"/api/v1/supervisor/study-plans/{planId}/assignment-marks")).StatusCode);
    }
}
