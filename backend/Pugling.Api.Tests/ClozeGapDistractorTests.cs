using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Pugling.Agent.Creator;
using Pugling.Agent.Creator.Briefing;
using Pugling.Agent.Creator.Drafting;
using Pugling.Client;

namespace Pugling.Api.Tests;

/// <summary>B-601: the KI-Creator may write wrong forms per gap; C# cleans them so none is a right answer of its gap.</summary>
public class ClozeGapDistractorTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private HttpClient Authenticated() =>
        factory.CreateDefaultClient(AuthHandler.Standalone(new PuglingClientOptions
        {
            BaseUrl = "http://localhost",
            AccountId = 1,
            Pin = "0000",
        }));

    private async Task<(CreatorApi Creator, int SeriesId, int UnitId, CreatorPipeline Pipeline, int SubjectId)> SetupAsync(string json)
    {
        var creator = new CreatorApi(Authenticated());
        var subject = await creator.CreateSubjectAsync(new CreateSubjectDto($"Gap-Test {Guid.NewGuid():N}"));
        var series = await creator.CreateSeriesAsync(new CreateTextbookSeriesDto(
            $"Gap-Reihe {Guid.NewGuid():N}", null, subject.Name, subject.Id, null, null, null, null));
        var unit = await creator.CreateUnitAsync(series.Id, new CreateSeriesUnitDto("Unit 1", null, 1, null, null, null, null));
        var chat = new FakeChatClient(json);
        var strategy = new ClozeStrategy(chat, creator, Options.Create(new AgentOptions { RepairAttempts = 1 }),
            NullLogger<ClozeStrategy>.Instance);
        var pipeline = new CreatorPipeline(new BriefingBuilder(creator, new SupervisorApi(Authenticated()), new StudentApi(Authenticated())), [strategy]);
        return (creator, series.Id, unit.Id, pipeline, subject.Id);
    }

    /// <summary>
    /// Gap 1 accepts "doesn't" and "did not"; the model offers both among its wrong forms plus a fifth and sixth, and an entry for
    /// a gap that does not exist. Red when the cleaning lets an accepted spelling through (B-461: it would be a right answer
    /// shown as wrong), keeps more than four, or keeps the entry of gap 9.
    /// </summary>
    [Fact]
    public async Task Ablenker_Je_Luecke_Werden_Bereinigt_Und_Gespeichert()
    {
        const string json = """
            {"title":"Fragen","text":"She [doesn't|did not] (do) like tea, [does] she? Yes, she [does].",
             "distractors":["tractor","fence"],
             "gapDistractors":[{"gap":1,"words":["don't","DOESN'T","did not","isn't","do","does","can't"]},
                               {"gap":9,"words":["nope"]}]}
            """;
        var (creator, seriesId, unitId, pipeline, subjectId) = await SetupAsync(json);
        var request = new GenerationRequest(1, null, null, false, subjectId, seriesId, unitId, "Cloze", "Unit 1", 3, [], false,
            "en", "de", 10, [], false, true);

        var (_, outcome) = await pipeline.CreateAsync(request);

        Assert.Empty(outcome.Violations);
        var gaps = (await creator.GetExerciseAsync<ClozeConfig>(seriesId, unitId, "cloze", outcome.ExerciseId!.Value)).Config.Gaps;
        Assert.Equal(["don't", "isn't", "do", "does"], gaps[0].Distractors);
        Assert.Null(gaps[1].Distractors);
        Assert.Null(gaps[2].Distractors);
    }
}
