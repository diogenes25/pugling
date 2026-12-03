using Pugling.Agent.Creator;
using Pugling.Agent.Creator.Briefing;
using Pugling.Client;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1450/B-1451: the agent's two ways of assigning meet the lower bound of B-596 (a vocabulary list below five words is
/// assigned only with <c>AllowShortList</c>). Run against <see cref="WordLimitWebAppFactory"/>: the standard factory switches
/// the bound off, and with it every agent path would pass whatever the agent sends.
/// </summary>
public class ShortListAgentTests(WordLimitWebAppFactory factory) : IClassFixture<WordLimitWebAppFactory>
{
    private HttpClient Authenticated() =>
        factory.CreateDefaultClient(AuthHandler.Standalone(new PuglingClientOptions
        {
            BaseUrl = "http://localhost",
            AccountId = 1,
            Pin = "0000",
        }));

    private CreatorApi Creator => new(Authenticated());
    private SupervisorApi Supervisor => new(Authenticated());

    private static AssignRequest Parse(params string[] args) => AssignRequest.Parse(CommandLine.Parse(["assign", .. args]));

    private async Task<int> ChildAsync(string name) =>
        (await Supervisor.CreateChildAsync(new CreateChildDto(TestApi.UniqueName(name), null, null, null, null))).Id;

    private async Task<int> PlayablePlanAsync(int childId)
    {
        var subjectId = (await Creator.ListSubjectsAsync()).First(s => s.Name == "Englisch").Id;
        return (await Supervisor.CreatePlanAsync(new CreatePlanDto(childId, "Laufender Plan", subjectId, null, 14))).Id;
    }

    private async Task<int> ArithmeticAsync() =>
        (await TestApi.CreateArithmeticExerciseAsync(await TestApi.AdultAsync(factory))).exerciseId;

    private async Task<int> ThreeWordsAsync() =>
        await TestApi.CreateVocabExerciseAsync(await TestApi.AdultAsync(factory),
            (TestApi.UniqueName("cat"), "Katze"), (TestApi.UniqueName("dog"), "Hund"), (TestApi.UniqueName("cow"), "Kuh"));

    /// <summary>
    /// B-1450: a book word list is the unit's whole list (B-596 decision 5), so the planner's position for it carries
    /// <c>AllowShortList</c>. Red when <c>BookListPosition</c> leaves the field out - the server answers
    /// <c>vocabulary_list_too_short</c> and the plan would lose the list.
    /// </summary>
    [Fact]
    public async Task Buchliste_Unter_Fuenf_Woertern_Wird_Eingeplant()
    {
        var exerciseId = await ThreeWordsAsync();
        var planId = await PlayablePlanAsync(await ChildAsync("Buchliste-kurz"));

        var dto = PlanPlanner.BookListPosition(new UnitWordList(exerciseId, "Wörter", 3), 3,
            PlanPlanner.Intensities[PlanIntensity.Normal]);
        var position = await Supervisor.AddPositionAsync(planId, dto);

        Assert.Equal(exerciseId, position.ExerciseId);
    }

    /// <summary>
    /// B-1451: without <c>--kurze-liste</c> the unattended run never releases a short list itself - it skips that exercise,
    /// names it, and writes the others. Red when the agent stops at the refusal (the exercise after it would be missing, exit
    /// 1), sends <c>AllowShortList</c> on its own (the short list would be a position), or reports nothing.
    /// </summary>
    [Fact]
    public async Task Kurze_Liste_Wird_Uebersprungen_Und_Genannt()
    {
        var childId = await ChildAsync("Assign-kurz");
        var planId = await PlayablePlanAsync(childId);
        var (before, shortList, after) = (await ArithmeticAsync(), await ThreeWordsAsync(), await ArithmeticAsync());

        var request = Parse("--child", $"{childId}", "--exercise-id", $"{before},{shortList},{after}");
        Assert.False(request.AllowShortList);
        var outcome = await new PlanAssigner(Creator, Supervisor).RunAsync(request, default);

        Assert.Equal(0, outcome.ExitCode);
        Assert.Null(outcome.Rejected);
        Assert.Equal([before, after], (await Supervisor.ListPositionsAsync(planId)).Select(p => p.ExerciseId).ToArray());
        Assert.Equal([shortList], outcome.SkippedShortLists.Select(i => i.ExerciseId).ToArray());
        var line = Assert.Single(outcome.Report(), l => l.Contains($"#{shortList} "));
        Assert.Contains("übersprungen: Liste zu kurz", line);
        Assert.Contains("3 words", line);
    }

    /// <summary>
    /// B-1451: a human who types <c>--kurze-liste</c> makes the father's call; the short list then becomes a position. Red
    /// when the switch is not parsed or not sent as <c>AllowShortList</c>.
    /// </summary>
    [Fact]
    public async Task Mit_Kurze_Liste_Wird_Sie_Zugewiesen()
    {
        var childId = await ChildAsync("Assign-kurz-frei");
        var planId = await PlayablePlanAsync(childId);
        var shortList = await ThreeWordsAsync();

        var outcome = await new PlanAssigner(Creator, Supervisor).RunAsync(
            Parse("--child", $"{childId}", "--exercise-id", $"{shortList}", "--kurze-liste"), default);

        Assert.Equal(0, outcome.ExitCode);
        Assert.Empty(outcome.SkippedShortLists);
        Assert.Equal([shortList], (await Supervisor.ListPositionsAsync(planId)).Select(p => p.ExerciseId).ToArray());
    }
}
