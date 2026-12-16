using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// The gate around the solution-showing play modes (B-821 free practice, B-3600 info mode): who may start them, on which
/// cards, and that they book nothing (B-3601).
/// </summary>
public class FreiUebenGateTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static readonly (string, string)[] ThreeWords = [("1", "a"), ("2", "b"), ("3", "c")];

    private sealed record Setup(HttpClient Father, HttpClient Child, int ChildId, int PlanId, int PositionId)
    {
        public string Url => TestApi.PracticeBase(PlanId, PositionId);
    }

    // A fresh child per case: the ledger and the minutes are read per child, the default child is shared by the fixture.
    private async Task<Setup> SetupAsync(bool introduced = true, bool nothingDue = true)
    {
        var father = await TestApi.AdultAsync(factory);
        var pin = "7" + Random.Shared.Next(100, 999);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Frei-Kind"), pin }));
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, ThreeWords);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId,
            introduced: introduced);
        if (nothingDue) Write(db => { foreach (var r in db.PositionItemProgress.Where(p => p.PlanPositionId == positionId)) r.DueOn = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(9); });
        return new Setup(father, await TestApi.ChildAsync(factory, childId, pin), childId, planId, positionId);
    }

    private void Write(Action<PuglingDbContext> change)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        change(db);
        db.SaveChanges();
    }

    private T Read<T>(Func<PuglingDbContext, T> read)
    {
        using var scope = factory.Services.CreateScope();
        return read(scope.ServiceProvider.GetRequiredService<PuglingDbContext>());
    }

    private static async Task<string> CodeOf(HttpResponseMessage res) =>
        (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString()!;

    // ---- B-3600: the info mode is the supervisor's preview ----

    [Fact]
    public async Task Info_Modus_Ist_Fuer_Das_Kind_Gesperrt_Der_Vater_Darf()
    {
        var s = await SetupAsync(introduced: false, nothingDue: false);

        Assert.Equal(HttpStatusCode.Forbidden, (await s.Child.PostAsJsonAsync(s.Url, new { mode = "Info" })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await s.Father.PostAsJsonAsync(s.Url, new { mode = "Info" })).StatusCode);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(-1)]
    public async Task Unbekannter_Modus_Wird_Abgelehnt_Statt_Als_Info_Gespielt(int mode)
    {
        var s = await SetupAsync(introduced: false, nothingDue: false);

        var res = await s.Child.PostAsJsonAsync(s.Url, new { mode });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("validation_error", await CodeOf(res));
    }

    // ---- B-3601: free practice (B-821) ----

    [Fact]
    public async Task Frei_Auf_Nacharbeits_Position_Bleibt_Dem_Kind_Zu()
    {
        var s = await SetupAsync();
        Write(db => db.PlanPositions.Single(p => p.Id == s.PositionId).Remediation = true);

        var res = await s.Child.PostAsJsonAsync(s.Url, new { mode = "Frei" });

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("free_practice_unavailable", await CodeOf(res));
    }

    [Fact]
    public async Task Der_Vater_Startet_Frei_Auch_Bei_Faelligem()
    {
        var s = await SetupAsync(nothingDue: false);
        Write(db => { foreach (var r in db.PositionItemProgress.Where(p => p.PlanPositionId == s.PositionId)) r.DueOn = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1); });
        Assert.Equal(HttpStatusCode.Conflict, (await s.Child.PostAsJsonAsync(s.Url, new { mode = "Frei" })).StatusCode);

        Assert.Equal(HttpStatusCode.Created, (await s.Father.PostAsJsonAsync(s.Url, new { mode = "Frei" })).StatusCode);
    }

    [Fact]
    public async Task Frei_Zeigt_Keine_Nie_Eingefuehrte_Karte()
    {
        var s = await SetupAsync();
        // Card 2 was never introduced: its first solution belongs to the learn round.
        Write(db => db.PositionItemProgress.RemoveRange(db.PositionItemProgress.Where(p => p.PlanPositionId == s.PositionId && p.ItemIndex == 2)));

        // The never-introduced card is due, so only the supervisor gets past the gate; the filter on the cards is what is read here.
        var start = await (await s.Father.PostAsJsonAsync(s.Url, new { mode = "Frei" })).Content.ReadFromJsonAsync<JsonElement>();
        var cards = await s.Father.GetFromJsonAsync<JsonElement>($"{s.Url}/{start.GetProperty("id").GetInt32()}/cards");

        Assert.Equal([0, 1], cards.EnumerateArray().Select(c => c.GetProperty("itemIndex").GetInt32()).Order());
    }

    [Fact]
    public async Task Frei_Fremdes_Kind_Ist_403_Und_Inaktiver_Plan_Gesperrt()
    {
        var s = await SetupAsync();
        var stranger = await TestApi.ChildAsync(factory); // the seeded child 1 does not own this plan

        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.PostAsJsonAsync(s.Url, new { mode = "Frei" })).StatusCode);

        (await s.Father.PatchAsJsonAsync($"/api/v1/supervisor/study-plans/{s.PlanId}", new { active = false })).EnsureSuccessStatusCode();
        var res = await s.Child.PostAsJsonAsync(s.Url, new { mode = "Frei" });
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        Assert.Equal("plan_inactive", await CodeOf(res));
    }

    [Fact]
    public async Task Frei_Bucht_Weder_Muenzen_Noch_Leitner_Noch_Missionsminuten()
    {
        var s = await SetupAsync();
        var before = Read(db => (
            Coins: db.ChildPointsEntries.Count(e => e.ChildId == s.ChildId),
            Rows: db.PositionItemProgress.Where(p => p.PlanPositionId == s.PositionId).OrderBy(p => p.ItemIndex)
                .Select(p => new { p.Box, p.DueOn, p.ReviewCount }).ToList()));

        var start = await (await s.Child.PostAsJsonAsync(s.Url, new { mode = "Frei" })).Content.ReadFromJsonAsync<JsonElement>();
        var sessionId = start.GetProperty("id").GetInt32();
        var review = await TestApi.PositionReviewAsync(s.Child, s.PlanId, s.PositionId, sessionId, 0, wasKnown: true);
        Assert.Equal(HttpStatusCode.NoContent, review.StatusCode);
        TestApi.BackdateSession(factory, sessionId, 600);
        (await s.Child.PostAsJsonAsync($"{s.Url}/{sessionId}/heartbeat", new { seconds = 60, active = true })).EnsureSuccessStatusCode();

        var after = Read(db => (
            Coins: db.ChildPointsEntries.Count(e => e.ChildId == s.ChildId),
            Rows: db.PositionItemProgress.Where(p => p.PlanPositionId == s.PositionId).OrderBy(p => p.ItemIndex)
                .Select(p => new { p.Box, p.DueOn, p.ReviewCount }).ToList()));
        Assert.Equal(before.Coins, after.Coins);
        Assert.Equal(before.Rows, after.Rows);
        Assert.True(Read(db => db.PracticeSessions.Single(x => x.Id == sessionId).ActiveSeconds) > 0, "the heartbeat must have counted, else the minutes check below proves nothing");

        using var scope = factory.Services.CreateScope();
        var metrics = scope.ServiceProvider.GetRequiredService<MetricsService>();
        var today = scope.ServiceProvider.GetRequiredService<LearningDay>().Today;
        Assert.Equal(0, await metrics.ValueAsync(s.ChildId, ProgressMetric.MinutesPracticed, today, today, today));
    }
}
