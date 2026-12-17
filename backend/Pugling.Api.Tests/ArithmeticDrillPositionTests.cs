using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-5101/B-5102: a generated type (the arithmetic drill) is playable in a plan position. Its Leitner atom is the
/// pattern (the operation), the numbers come fresh per learning day, and the card the child sees is graded against the
/// very problem it showed.
/// </summary>
public class ArithmeticDrillPositionTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private async Task<int> DrillAsync(HttpClient father, params string[] operations)
    {
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects",
            new { name = TestApi.UniqueName("Mathe") }));
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId, "Kapitel I");
        var res = await father.PostAsJsonAsync($"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/arithmetic-drill", new
        {
            title = "Rechen-Drill",
            orderIndex = 1,
            rewardPoints = 10,
            config = new { operations, minOperand = 2, maxOperand = 9, problemCount = 5 },
        });
        return await TestApi.IdAsync(res);
    }

    private static string Solve(string prompt)
    {
        var m = Regex.Match(prompt, @"^(\d+) ([+−×÷]) (\d+)$");
        Assert.True(m.Success, $"not a drill problem: {prompt}");
        int a = int.Parse(m.Groups[1].Value), b = int.Parse(m.Groups[3].Value);
        return (m.Groups[2].Value switch { "+" => a + b, "−" => a - b, "×" => a * b, _ => a / b }).ToString();
    }

    // B-5101 AK 1: the position of a drill hands out a card, and the typed answer is graded against that card's numbers.
    // Red while ItemsOf of the drill is empty (no card at all). A grader that regenerated other numbers would turn the
    // right answer wrong.
    [Fact]
    public async Task Sohn_Spielt_Die_Drill_Position_Gegen_Die_Gezeigte_Aufgabe()
    {
        var father = await TestApi.AdultAsync(factory);
        var id = await DrillAsync(father, "Multiplication");
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, id, stage: (int)TestStage.FreeText);
        var child = await TestApi.ChildAsync(factory);
        var sessionId = await TestApi.StartPositionSessionAsync(child, planId, positionId);

        var next = await child.GetFromJsonAsync<JsonElement>($"{TestApi.PracticeBase(planId, positionId)}/{sessionId}/next");
        var card = next.GetProperty("card");
        var prompt = card.GetProperty("prompt").GetString()!;
        var index = card.GetProperty("itemIndex").GetInt32();
        Assert.Equal(0, index);

        var wrong = await TestApi.PositionReviewAsync(child, planId, positionId, sessionId, index, givenAnswer: "-1");
        Assert.False((await wrong.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("wasCorrect").GetBoolean());
        var right = await TestApi.PositionReviewAsync(child, planId, positionId, sessionId, index, givenAnswer: Solve(prompt));
        Assert.True((await right.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("wasCorrect").GetBoolean());
    }

    // B-5101 AK 2: the father's test mode now shows the drill - one task per pattern - where it used to answer
    // no_checkable_content. Red while the drill has no atoms.
    [Fact]
    public async Task Vorschau_Zeigt_Eine_Aufgabe_Je_Muster()
    {
        var father = await TestApi.AdultAsync(factory);
        var id = await DrillAsync(father, "Addition", "Division");
        var data = await father.GetFromJsonAsync<JsonElement>($"/api/v1/creator/exercises/{id}/preview");
        Assert.Equal(2, data.GetProperty("items").GetArrayLength());
    }
}
