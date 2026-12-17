using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Pugling.Api.Tests;

/// <summary>
/// B-5203: the bonus area in the "view as child" mode. A supervisor plays the bonus training and the mixed review as the
/// child would - the answers report the coins the child would get - while the child's world stays untouched: wallet,
/// Leitner boxes, the daily cap, the halving per exercise and the child's own open runs.
/// </summary>
public class AnsichtBonusTests(PuglingWebAppFactory factory) : MischrundeTestBase(factory), IClassFixture<PuglingWebAppFactory>
{
    private async Task<HttpClient> ViewAsync(Kid k)
    {
        var issued = await k.Father.PostAsJsonAsync($"/api/v1/supervisor/children/{k.ChildId}/impersonation", new { });
        issued.EnsureSuccessStatusCode();
        var view = Factory.CreateClient();
        view.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            (await issued.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!);
        return view;
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage res)
    {
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private (int Coins, string Boxes, int Runs) Child(Kid k) => Read(db =>
    (
        db.ChildPointsEntries.Where(e => e.ChildId == k.ChildId).Sum(e => e.Amount),
        string.Join(";", db.PositionItemProgress.Where(p => p.PlanPosition!.StudyPlan!.ChildId == k.ChildId)
            .OrderBy(p => p.Id).Select(p => $"{p.Box}/{p.DueOn}/{p.ReviewCount}")),
        db.ExtraTrainingRuns.Count(r => r.ChildId == k.ChildId) + db.MixedReviewRuns.Count(r => r.ChildId == k.ChildId)));

    private (int Extra, int Mixed, int Cards) ViewRuns(Kid k) => Read(db =>
    (
        db.ExtraTrainingRuns.IgnoreQueryFilters().Count(r => r.ChildId == k.ChildId && r.Impersonated),
        db.MixedReviewRuns.IgnoreQueryFilters().Count(r => r.ChildId == k.ChildId && r.Impersonated),
        db.MixedReviewCards.IgnoreQueryFilters().Count(c => c.Run!.ChildId == k.ChildId && c.Run.Impersonated)));

    private static object[] RightAnswers(JsonElement run) =>
    [
        .. run.GetProperty("cards").EnumerateArray().Select(c =>
        {
            var card = c.TryGetProperty("card", out var inner) ? inner : c;
            var prompt = card.GetProperty("prompt").GetString();
            var word = Words.Single(w => w.Front == prompt || w.Back == prompt);
            return (object)new
            {
                itemIndex = card.GetProperty("itemIndex").GetInt32(),
                givenAnswer = word.Front == prompt ? word.Back : word.Front,
                wasKnown = true,
            };
        }),
    ];

    /// <summary>
    /// A bonus run in the view reports coins but books none, and neither the child's cap nor its halving nor its open run
    /// sees it. Red when the run is stamped as the child's (the child would own an open run and a completed pass), or when
    /// the wall lets the coin entry through.
    /// </summary>
    [Fact]
    public async Task Bonuslauf_In_Der_Ansicht_Meldet_Muenzen_Und_Bucht_Keine()
    {
        var k = await KidAsync();
        await PositionAsync(k);
        var view = await ViewAsync(k);
        var overview = await JsonAsync(await view.GetAsync($"/api/v1/student/children/{k.ChildId}/extra-training"));
        var exerciseId = overview.GetProperty("exercises").EnumerateArray().First().GetProperty("exerciseId").GetInt32();
        var before = Child(k);

        var run = await JsonAsync(await view.PostAsync($"/api/v1/student/children/{k.ChildId}/extra-training/{exerciseId}/runs", null));
        var result = await JsonAsync(await view.PostAsJsonAsync(
            $"/api/v1/student/children/{k.ChildId}/extra-training/runs/{run.GetProperty("runId").GetInt32()}/submit",
            new { answers = RightAnswers(run) }));

        Assert.True(result.GetProperty("coinsAwarded").GetInt32() > 0, "The view must report the coins the child would have got.");
        Assert.Equal(before, Child(k));
        Assert.Equal((1, 0, 0), ViewRuns(k));
        // The child's cap and halving did not move: its own first run pays in full.
        var own = await JsonAsync(await k.Child.PostAsync($"/api/v1/student/children/{k.ChildId}/extra-training/{exerciseId}/runs", null));
        Assert.NotEqual(run.GetProperty("runId").GetInt32(), own.GetProperty("runId").GetInt32());
        var ownResult = await JsonAsync(await k.Child.PostAsJsonAsync(
            $"/api/v1/student/children/{k.ChildId}/extra-training/runs/{own.GetProperty("runId").GetInt32()}/submit",
            new { answers = RightAnswers(own) }));
        Assert.Equal(100, ownResult.GetProperty("runPercent").GetInt32());
    }

    /// <summary>
    /// The view resumes its own open run and never the child's, and the child never resumes the view's. Red when the
    /// open-run lookup ignores the view (the supervisor would pick up the child's run) or the unique index lets only one
    /// of the two open runs live.
    /// </summary>
    [Fact]
    public async Task Offene_Bonuslaeufe_Von_Kind_Und_Ansicht_Sind_Getrennt()
    {
        var k = await KidAsync();
        await PositionAsync(k);
        var view = await ViewAsync(k);
        var overview = await JsonAsync(await k.Child.GetAsync($"/api/v1/student/children/{k.ChildId}/extra-training"));
        var exerciseId = overview.GetProperty("exercises").EnumerateArray().First().GetProperty("exerciseId").GetInt32();
        var url = $"/api/v1/student/children/{k.ChildId}/extra-training/{exerciseId}/runs";

        var own = (await JsonAsync(await k.Child.PostAsync(url, null))).GetProperty("runId").GetInt32();
        var viewRun = (await JsonAsync(await view.PostAsync(url, null))).GetProperty("runId").GetInt32();

        Assert.NotEqual(own, viewRun);
        Assert.Equal(viewRun, (await JsonAsync(await view.PostAsync(url, null))).GetProperty("runId").GetInt32());
        Assert.Equal(own, (await JsonAsync(await k.Child.PostAsync(url, null))).GetProperty("runId").GetInt32());
        // The view cannot hand in the child's run: its lookup does not see it.
        var foreign = await view.PostAsJsonAsync($"/api/v1/student/children/{k.ChildId}/extra-training/runs/{own}/submit", new { answers = Array.Empty<object>() });
        Assert.Equal(System.Net.HttpStatusCode.NotFound, foreign.StatusCode);
    }

    /// <summary>
    /// A mixed review round in the view moves no box, books no coin and leaves no run the child sees. Red when the wall
    /// lets the Leitner progress or the points entry through, or when the round or its cards stay visible to the child.
    /// </summary>
    [Fact]
    public async Task Mischrunde_In_Der_Ansicht_Hinterlaesst_Beim_Kind_Nichts()
    {
        var k = await KidAsync();
        var (_, positionId) = await PositionAsync(k);
        for (var i = 0; i < Words.Length; i++) SetDue(positionId, i, Today);
        var view = await ViewAsync(k);
        var before = Child(k);

        var run = await JsonAsync(await view.PostAsync($"{Base(k)}/runs", null));
        var result = await JsonAsync(await view.PostAsJsonAsync($"{Base(k)}/runs/{run.GetProperty("runId").GetInt32()}/submit",
            new
            {
                answers = run.GetProperty("cards").EnumerateArray().Select(c =>
                {
                    var prompt = c.GetProperty("card").GetProperty("prompt").GetString();
                    var word = Words.Single(w => w.Front == prompt || w.Back == prompt);
                    return new { cardId = c.GetProperty("cardId").GetInt32(), givenAnswer = word.Front == prompt ? word.Back : word.Front, wasKnown = true };
                }).ToArray(),
            }));

        Assert.True(result.GetProperty("total").GetInt32() > 0);
        Assert.Equal(before, Child(k));
        var (_, mixed, cards) = ViewRuns(k);
        Assert.Equal(1, mixed);
        Assert.True(cards > 0);
        // The child draws its own round afterwards; the view's open/completed round is none of its business.
        var childOverview = await JsonAsync(await k.Child.GetAsync(Base(k)));
        Assert.Equal(JsonValueKind.Null, childOverview.GetProperty("openRunId").ValueKind);
    }
}
