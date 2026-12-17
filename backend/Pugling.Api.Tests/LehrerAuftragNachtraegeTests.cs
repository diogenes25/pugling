using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-4502: the leftovers of the class assignment review - point-free also in the bonus training and the mixed round, no
/// second set from a double materialisation, no duplicate assignment, no assignment without positions.
/// </summary>
public class LehrerAuftragNachtraegeTests(PuglingWebAppFactory factory) : MischrundeTestBase(factory), IClassFixture<PuglingWebAppFactory>
{
    // Makes the position a teacher's assignment position (B-1761): the row the point-free rule reads.
    private void MakeAssignment(int childId, int positionId) => Db(db =>
    {
        var exercise = db.PlanPositions.Where(p => p.Id == positionId).Select(p => p.Exercise!).Single();
        var unit = db.SeriesUnits.Single(u => u.Id == exercise.SeriesUnitId);
        var subjectId = db.TextbookSeries.Where(s => s.Id == unit.SeriesId).Select(s => s.SubjectId).Single()!.Value;
        var teacher = new Adult { Name = TestApi.UniqueName("Lehrerin") };
        var cls = new TeacherClass { Teacher = teacher, Name = "7b", JoinCode = TestApi.UniqueName("C").ToUpperInvariant() };
        var a = new TeacherAssignment { Class = cls, SeriesUnitId = unit.Id, SubjectId = subjectId, DueDate = Today.AddDays(5) };
        a.Positions.Add(new AssignmentPosition { ChildId = childId, PlanPositionId = positionId });
        db.TeacherAssignments.Add(a);
    });

    private async Task<int> MixedCoinsAsync(bool assignment)
    {
        var k = await KidAsync();
        var (_, pos) = await PositionAsync(k);
        if (assignment) MakeAssignment(k.ChildId, pos);
        SetDue(pos, 0, Today);
        SetDue(pos, 1, Today);
        var run = await StartAsync(k);
        var answers = run.GetProperty("cards").EnumerateArray().Select(c =>
        {
            var prompt = c.GetProperty("card").GetProperty("prompt").GetString();
            var w = Words.Single(w => w.Front == prompt || w.Back == prompt);
            return new { cardId = c.GetProperty("cardId").GetInt32(), givenAnswer = w.Front == prompt ? w.Back : w.Front, wasKnown = true };
        }).ToArray();
        var res = await k.Child.PostAsJsonAsync($"{Base(k)}/runs/{run.GetProperty("runId").GetInt32()}/submit", new { answers });
        res.EnsureSuccessStatusCode();
        return Read(db => db.ChildPointsEntries.Where(e => e.ChildId == k.ChildId && e.Kind == PointKind.ExtraTrainingCoins).Sum(e => e.Amount));
    }

    /// <summary>
    /// Decision 1: the same hits pay in the mixed round of an ordinary position and nothing in that of an assignment position.
    /// Red when the assignment check is missing (the control pays and so does the assignment) or silences every position.
    /// </summary>
    [Fact]
    public async Task Mischrunde_Zahlt_Auftragskarten_Nichts_Gewoehnliche_Schon()
    {
        Assert.True(await MixedCoinsAsync(assignment: false) > 0, "the control must pay, else the assignment case proves nothing");
        Assert.Equal(0, await MixedCoinsAsync(assignment: true));
    }

    private async Task<int> BonusCoinsAsync(bool assignment)
    {
        var k = await KidAsync();
        var (_, pos) = await PositionAsync(k);
        if (assignment) MakeAssignment(k.ChildId, pos);
        var exerciseId = Read(db => db.PlanPositions.Single(p => p.Id == pos).ExerciseId);
        var run = await (await k.Child.PostAsync($"/api/v1/student/children/{k.ChildId}/extra-training/{exerciseId}/runs", null))
            .Content.ReadFromJsonAsync<JsonElement>();
        var answers = run.GetProperty("cards").EnumerateArray().Select(c =>
        {
            var prompt = c.GetProperty("prompt").GetString();
            var w = Words.Single(w => w.Front == prompt || w.Back == prompt);
            return new { itemIndex = c.GetProperty("itemIndex").GetInt32(), givenAnswer = w.Front == prompt ? w.Back : w.Front, wasKnown = true };
        }).ToArray();
        var res = await k.Child.PostAsJsonAsync(
            $"/api/v1/student/children/{k.ChildId}/extra-training/runs/{run.GetProperty("runId").GetInt32()}/submit", new { answers });
        res.EnsureSuccessStatusCode();
        return Read(db => db.ChildPointsEntries.Where(e => e.ChildId == k.ChildId && e.Kind == PointKind.ExtraTrainingCoins).Sum(e => e.Amount));
    }

    /// <summary>Decision 1 in the bonus training. Red as above.</summary>
    [Fact]
    public async Task Bonustraining_Zahlt_Auftragsuebungen_Nichts_Gewoehnliche_Schon()
    {
        Assert.True(await BonusCoinsAsync(assignment: false) > 0, "the control must pay, else the assignment case proves nothing");
        Assert.Equal(0, await BonusCoinsAsync(assignment: true));
    }

    private async Task<(HttpClient Teacher, int ClassId, int UnitId, int SubjectId)> ClassAsync(bool withPlan)
    {
        var created = await Factory.CreateClient().PostAsJsonAsync("/api/v1/creator/teacher-accounts",
            new { name = TestApi.UniqueName("Lehrerin"), email = (string?)null, pin = "1212" });
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("creatorId").GetInt32();
        var login = await Factory.CreateClient().PostAsJsonAsync("/api/v1/auth/adult", new { adultId = id, pin = "1212" });
        var teacher = Factory.CreateClient();
        teacher.DefaultRequestHeaders.Authorization = new("Bearer", (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString());
        var k = await KidAsync();
        var subjectId = await TestApi.IdAsync(await k.Father.PostAsJsonAsync("/api/v1/creator/subjects", new { name = TestApi.UniqueName("Nachtrag") }));
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(k.Father, subjectId, "Unit 1");
        for (var i = 1; i <= 4; i++)
            await k.Father.PostAsJsonAsync($"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/arithmetic", new
            {
                title = $"Rechnen {i}",
                orderIndex = i,
                rewardPoints = 10,
                config = new { problems = new[] { new { prompt = $"{i} + 1", answer = i + 1, tolerance = 0 } } },
            });
        if (withPlan)
            (await k.Father.PostAsJsonAsync("/api/v1/supervisor/study-plans", new { childId = k.ChildId, title = "Plan", subjectId, durationDays = 30 })).EnsureSuccessStatusCode();
        var cls = await (await teacher.PostAsJsonAsync("/api/v1/creator/classes", new { name = "7b" })).Content.ReadFromJsonAsync<JsonElement>();
        (await k.Father.PostAsJsonAsync($"/api/v1/supervisor/children/{k.ChildId}/class-memberships",
            new { joinCode = cls.GetProperty("joinCode").GetString(), alias = "Kind" })).EnsureSuccessStatusCode();
        return (teacher, cls.GetProperty("id").GetInt32(), unitId, subjectId);
    }

    /// <summary>
    /// Two materialisations at once (double click) leave the child with ONE set. Red without the per-assignment lock: both
    /// runs see "no positions yet" and each makes three.
    /// </summary>
    [Fact]
    public async Task Gleichzeitiges_Nachziehen_Legt_Nur_Einen_Satz_An()
    {
        var (teacher, classId, unitId, _) = await ClassAsync(withPlan: false);
        var a = await (await teacher.PostAsJsonAsync($"/api/v1/creator/classes/{classId}/assignments",
            new { seriesUnitId = unitId, dueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7) })).Content.ReadFromJsonAsync<JsonElement>();
        var id = a.GetProperty("id").GetInt32();
        var childId = Read(db => db.ClassMemberships.Single(m => m.ClassId == classId).ChildId);
        var subjectId = Read(db => db.TeacherAssignments.Single(x => x.Id == id).SubjectId);
        Db(db => db.StudyPlans.Add(new StudyPlan
        {
            ChildId = childId,
            Title = "Spaet",
            SubjectId = subjectId,
            Active = true,
            StartDate = Today.AddDays(-1),
            EndDate = Today.AddDays(30),
        }));

        var calls = Enumerable.Range(0, 4).Select(_ => teacher.PostAsync($"/api/v1/creator/classes/{classId}/assignments/{id}/materialize", null));
        foreach (var r in await Task.WhenAll(calls)) Assert.True(r.IsSuccessStatusCode, await r.Content.ReadAsStringAsync());

        Assert.Equal(AssignmentService.SetSize, Read(db => db.AssignmentPositions.Count(p => p.AssignmentId == id && p.ChildId == childId)));
    }

    /// <summary>Decision 3: the same unit twice is a 409 with its own code. Red when the second one is created.</summary>
    [Fact]
    public async Task Derselbe_Auftrag_Zweimal_Ist_409()
    {
        var (teacher, classId, unitId, _) = await ClassAsync(withPlan: true);
        var body = new { seriesUnitId = unitId, dueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7) };
        (await teacher.PostAsJsonAsync($"/api/v1/creator/classes/{classId}/assignments", body)).EnsureSuccessStatusCode();

        var second = await teacher.PostAsJsonAsync($"/api/v1/creator/classes/{classId}/assignments", body);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("assignment_exists", (await second.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        Assert.Equal(1, Read(db => db.TeacherAssignments.Count(a => a.ClassId == classId)));
    }

    /// <summary>Two creates at once (double click) make ONE assignment, the other gets 409. Red without the per-class lock.</summary>
    [Fact]
    public async Task Gleichzeitiges_Anlegen_Desselben_Auftrags_Gibt_Einen_Und_Ein_409()
    {
        var (teacher, classId, unitId, _) = await ClassAsync(withPlan: true);
        var body = new { seriesUnitId = unitId, dueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7) };

        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => teacher.PostAsJsonAsync($"/api/v1/creator/classes/{classId}/assignments", body)));

        Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(3, results.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(1, Read(db => db.TeacherAssignments.Count(a => a.ClassId == classId)));
    }

    /// <summary>The list counts come from one batch: two assignments of one class, each with its own numbers.</summary>
    [Fact]
    public async Task Liste_Zaehlt_Je_Auftrag_Die_Eigenen_Kinder()
    {
        var (teacher, classId, unitId, subjectId) = await ClassAsync(withPlan: true);
        var other = Read(db => db.TextbookSeries.Where(s => s.SubjectId == subjectId).Select(s => s.Id).First());
        (await teacher.PostAsJsonAsync($"/api/v1/creator/classes/{classId}/assignments",
            new { seriesUnitId = unitId, dueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7) })).EnsureSuccessStatusCode();
        Db(db => db.SeriesUnits.Add(new SeriesUnit { SeriesId = other, Label = "Unit 2" }));
        var second = Read(db => db.SeriesUnits.Single(u => u.SeriesId == other && u.Label == "Unit 2").Id);
        // The second unit has no exercises: the child stays pending there while it is open in the first.
        (await teacher.PostAsJsonAsync($"/api/v1/creator/classes/{classId}/assignments",
            new { seriesUnitId = second, dueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7) })).EnsureSuccessStatusCode();

        var list = await teacher.GetFromJsonAsync<JsonElement[]>($"/api/v1/creator/classes/{classId}/assignments");

        Assert.Equal(2, list!.Length);
        Assert.Equal(1, list.Single(a => a.GetProperty("seriesUnitId").GetInt32() == unitId).GetProperty("open").GetInt32());
        Assert.Equal(1, list.Single(a => a.GetProperty("seriesUnitId").GetInt32() == second).GetProperty("pending").GetInt32());
    }
}
