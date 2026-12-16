using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Exercises;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1561, stage 4: on an asked arithmetic card the child uncovers the worked solution step by step - every line but the
/// one that states the result. A card with a step uncovered pays nothing and keeps its box.
/// </summary>
public class RechenwegSchritteTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private const string First = "Erst die Potenz: $3^2 = 9$";
    private const string Second = "Dann mal 2: $2 \\cdot 9$";
    // Occurs only in the last line of the worked solution, so a raw response can be searched for it.
    private const string ResultMarker = "Also kommt heraus";

    private sealed record Round(HttpClient Child, int PlanId, int PositionId, int SessionId)
    {
        public string Base => $"{TestApi.PracticeBase(PlanId, PositionId)}/{SessionId}";
    }

    // Item 0 has a worked solution of three lines, item 1 one of a single line, item 2 none. All introduced, so every card
    // is asked.
    private async Task<Round> RoundAsync(string mode = "Lern")
    {
        var father = await TestApi.AdultAsync(factory);
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects",
            new { name = TestApi.UniqueName("Rechenweg-Schritte") }));
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId, "Kapitel III");
        var exerciseId = await TestApi.IdAsync(await father.PostAsJsonAsync(
            $"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/arithmetic", new
            {
                title = TestApi.UniqueName("Potenzen in Schritten"),
                orderIndex = 1,
                rewardPoints = 10,
                config = new
                {
                    problems = new object[]
                    {
                        new { prompt = "2 · 3²", answer = 18m, tolerance = 0m, steps = $"{First}\n{Second}\n{ResultMarker}: 18" },
                        new { prompt = "7 × 6", answer = 42m, tolerance = 0m, steps = "7 · 6 = 42" },
                        new { prompt = "5 + 5", answer = 10m, tolerance = 0m },
                    },
                },
            }));
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText,
            useLeitner: true, introduced: true);
        var child = mode == "Info" ? father : await TestApi.ChildAsync(factory); // B-3600: Info is the supervisor's preview
        var sessionId = (await (await child.PostAsJsonAsync(TestApi.PracticeBase(planId, positionId), new { mode }))
            .Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        return new Round(child, planId, positionId, sessionId);
    }

    private static async Task<JsonElement> CardAsync(Round r, int itemIndex) =>
        (await r.Child.GetFromJsonAsync<List<JsonElement>>($"{r.Base}/cards"))!
            .Single(c => c.GetProperty("itemIndex").GetInt32() == itemIndex);

    private static Task<HttpResponseMessage> StepAsync(Round r, int itemIndex) =>
        r.Child.PostAsJsonAsync($"{r.Base}/step", new { itemIndex });

    private static async Task<JsonElement> ReviewAsync(Round r, int itemIndex, string answer)
    {
        var res = await TestApi.PositionReviewAsync(r.Child, r.PlanId, r.PositionId, r.SessionId, itemIndex, answer);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static string[] Shown(JsonElement card) =>
        [.. card.GetProperty("shownSteps").EnumerateArray().Select(e => e.GetString()!)];

    private int BoxOf(Round r, int itemIndex)
    {
        using var scope = factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<PuglingDbContext>().PositionItemProgress.AsNoTracking()
            .Single(p => p.PlanPositionId == r.PositionId && p.ItemIndex == itemIndex).Box;
    }

    /// <summary>
    /// Each call uncovers exactly one step, in order; the line with the result never leaves the server before the answer,
    /// and after the last step the call is refused. Red if a call hands out all steps, if the last line is a step, or if
    /// the count is not kept on the session.
    /// </summary>
    [Fact]
    public async Task Jeder_Aufruf_Deckt_Einen_Schritt_Auf_Nie_Das_Ergebnis()
    {
        var r = await RoundAsync();
        var card = await CardAsync(r, 0);
        JsonAssert.True(card, "canShowStep");
        JsonAssert.Null(card, "shownSteps");

        var one = await (await StepAsync(r, 0)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal([First], Shown(one));
        JsonAssert.True(one, "canShowStep");

        var twoRaw = await (await StepAsync(r, 0)).Content.ReadAsStringAsync();
        var two = JsonDocument.Parse(twoRaw).RootElement;
        Assert.Equal([First, Second], Shown(two));
        JsonAssert.False(two, "canShowStep");
        Assert.DoesNotContain(ResultMarker, twoRaw);
        // The round serves the card as the call left it.
        Assert.Equal([First, Second], Shown(await CardAsync(r, 0)));

        var refused = await StepAsync(r, 0);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("cannot_ease", (await refused.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    /// <summary>
    /// The card keeps its stage and its form: a step is no easier stage. Red if the count is read as a stage (the card
    /// would report a negative stage).
    /// </summary>
    [Fact]
    public async Task Ein_Schritt_Aendert_Die_Stufe_Der_Karte_Nicht()
    {
        var r = await RoundAsync();
        var before = (await CardAsync(r, 0)).GetProperty("stage").GetInt32();

        var after = await (await StepAsync(r, 0)).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(before, after.GetProperty("stage").GetInt32());
        JsonAssert.True(after, "eased");
    }

    /// <summary>
    /// Anti-farming: a right answer after a step pays half (B-1561, decision of 2026-12-16) and the box stays; the next card,
    /// answered without a step, pays in full and climbs. Red if the step leaves no trace the grading reads (then it pays
    /// the full amount, or nothing).
    /// </summary>
    [Fact]
    public async Task Mit_Schritt_Geloest_Zahlt_Die_Haelfte_Und_Bewegt_Keinen_Kasten()
    {
        var r = await RoundAsync();
        var boxBefore = BoxOf(r, 0);
        var otherBoxBefore = BoxOf(r, 1);
        (await StepAsync(r, 0)).EnsureSuccessStatusCode();

        var helped = await ReviewAsync(r, 0, "18");
        var alone = await ReviewAsync(r, 1, "42");

        JsonAssert.True(helped, "wasCorrect");
        var full = alone.GetProperty("awarded").GetInt32();
        Assert.True(full > 0);
        // Half of the base, rounded down, and no speed bonus: never more than half of what the unhelped card paid.
        Assert.InRange(helped.GetProperty("awarded").GetInt32(), 1, full / 2);
        Assert.Equal(boxBefore, BoxOf(r, 0));
        Assert.True(BoxOf(r, 1) > otherBoxBefore);
    }

    /// <summary>
    /// A worked solution of one line is the result itself, and a problem without one has nothing: neither card offers a
    /// step, and the call is refused. Red if the single line is handed out as a step.
    /// </summary>
    [Fact]
    public async Task Ohne_Zwischenschritt_Kein_Schritt()
    {
        var r = await RoundAsync();
        await ReviewAsync(r, 0, "18");

        JsonAssert.False(await CardAsync(r, 1), "canShowStep");
        JsonAssert.False(await CardAsync(r, 2), "canShowStep");
        Assert.Equal(HttpStatusCode.Conflict, (await StepAsync(r, 1)).StatusCode);
    }

    /// <summary>
    /// Only the current card: a step for a card the round has not reached is refused and leaves it untouched. Red if the
    /// call takes any index of the round.
    /// </summary>
    [Fact]
    public async Task Nur_Die_Aktuelle_Karte_Zeigt_Einen_Schritt()
    {
        var r = await RoundAsync();
        await ReviewAsync(r, 0, "18");
        await ReviewAsync(r, 1, "42");

        // Item 0 has steps but is behind the cursor; the current card is item 2.
        Assert.Equal(HttpStatusCode.Conflict, (await StepAsync(r, 0)).StatusCode);
    }

    /// <summary>
    /// Free practice (info mode) gives no feedback and no step. Red if the step is offered outside a learn round.
    /// </summary>
    [Fact]
    public async Task Im_Info_Modus_Gibt_Es_Keinen_Schritt()
    {
        var r = await RoundAsync(mode: "Info");

        JsonAssert.False(await CardAsync(r, 0), "canShowStep");
        Assert.Equal(HttpStatusCode.Conflict, (await StepAsync(r, 0)).StatusCode);
    }

    /// <summary>The steps are the lines before the result; blank lines do not count. Red if the last line is a step.</summary>
    [Fact]
    public void Schritte_Sind_Die_Zeilen_Vor_Dem_Ergebnis()
    {
        var type = new ArithmeticExerciseType();
        ContentItem Item(string? steps) => new(0, "2 · 3²", "18", ["18"], Steps: steps);

        Assert.Equal(["a", "b"], type.HelpSteps(Item("a\n\n b \nc")));
        Assert.Null(type.HelpSteps(Item("nur das Ergebnis")));
        Assert.Null(type.HelpSteps(Item(null)));
    }
}
