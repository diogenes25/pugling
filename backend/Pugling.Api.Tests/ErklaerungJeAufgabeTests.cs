using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Pugling.Agent.Creator;
using Pugling.Agent.Creator.Briefing;
using Pugling.Agent.Creator.Drafting;
using Pugling.Client;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1565 / B-1566, creator side: the agent writes an example sentence per word, a case explanation per translated sentence and
/// a hint of its own per grammar task - and C# keeps only what fits (the child's screen is the other lane's).
/// </summary>
public class ErklaerungJeAufgabeTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private HttpClient Authenticated() =>
        factory.CreateDefaultClient(AuthHandler.Standalone(new PuglingClientOptions { BaseUrl = "http://localhost", AccountId = 1, Pin = "0000" }));

    private CreatorPipeline Agent(params string[] responses)
    {
        var creator = new CreatorApi(Authenticated());
        var chat = new FakeChatClient(responses);
        var options = Options.Create(new AgentOptions { RepairAttempts = 0 });
        return new CreatorPipeline(new BriefingBuilder(creator, new SupervisorApi(Authenticated()), new StudentApi(Authenticated())),
        [
            new VocabularyStrategy(chat, creator, options, NullLogger<VocabularyStrategy>.Instance),
            new TranslationStrategy(chat, creator, options, NullLogger<TranslationStrategy>.Instance),
            new GrammarStrategy(chat, creator, options, NullLogger<GrammarStrategy>.Instance),
        ]);
    }

    private async Task<GenerationRequest> RequestAsync(string type, int count, bool dryRun)
    {
        var creator = new CreatorApi(Authenticated());
        var subject = await creator.CreateSubjectAsync(new CreateSubjectDto($"Erklaerung-Test {Guid.NewGuid():N}"));
        var series = await creator.CreateSeriesAsync(new CreateTextbookSeriesDto(
            $"Erklaerung-Reihe {Guid.NewGuid():N}", null, subject.Name, subject.Id, null, null, null, null));
        var unit = await creator.CreateUnitAsync(series.Id, new CreateSeriesUnitDto("Unit 1", null, 1, null, null, null, null));
        return new GenerationRequest(1, null, null, false, subject.Id, series.Id, unit.Id, type, "Unit 1", count, [], false,
            "fr", "de", 10, [], dryRun, true);
    }

    /// <summary>
    /// B-1565: an example sentence that uses the word stays, one about something else and an over-long one are dropped; the word with
    /// its gender note ("l'hiver (m.)") is found as "hiver". Red when the filter is missing (all three examples stay) or matches
    /// the whole front (the gender note keeps "hiver" from being found).
    /// </summary>
    [Fact]
    public async Task Beispielsatz_Bleibt_Nur_Wenn_Er_Das_Wort_Benutzt()
    {
        var tooLong = "L'hiver " + new string('x', VocabularyStrategy.MaxExampleLength);
        var json = $$"""
            {"title":"Jahreszeiten","items":[
              {"front":"l'hiver (m.)","back":"der Winter","hint":null,"explanation":"En hiver, il neige souvent."},
              {"front":"le printemps","back":"der Frühling","hint":null,"explanation":"Nous aimons les fleurs."},
              {"front":"l'été (m.)","back":"der Sommer","hint":null,"explanation":"{{tooLong}}"},
              {"front":"l'automne (m.)","back":"der Herbst","hint":null,"explanation":null},
              {"front":"la saison","back":"die Jahreszeit","hint":null,"explanation":"Quelle saison préfères-tu ?"}]}
            """;

        var (_, outcome) = await Agent(json).CreateAsync(await RequestAsync("Vocabulary", 5, dryRun: true), default);

        Assert.True(outcome.DraftAccepted, string.Join(" | ", outcome.Violations));
        using var draft = System.Text.Json.JsonDocument.Parse(outcome.DraftJson);
        var kept = draft.RootElement.GetProperty("items").EnumerateArray()
            .Select(i => i.GetProperty("explanation").GetString()).ToList();
        Assert.Equal(["En hiver, il neige souvent.", null, null, null, "Quelle saison préfères-tu ?"], kept);
    }

    /// <summary>
    /// B-1566: a translated sentence carries its case explanation into the stored config. Red when the strategy leaves the field
    /// out of the payload.
    /// </summary>
    [Fact]
    public async Task Uebersetzung_Speichert_Die_Erklaerung_Je_Satz()
    {
        var json = """
            {"title":"Pronomen","items":[
              {"source":"Il me donne un livre.","target":"Er gibt mir ein Buch.","alternatives":null,"explanation":"Das Pronomen me steht vor dem konjugierten Verb."},
              {"source":"Elle te voit.","target":"Sie sieht dich.","alternatives":null,"explanation":null},
              {"source":"Nous vous aidons.","target":"Wir helfen euch.","alternatives":null,"explanation":"  Vous ist hier das Objekt, deshalb vor aidons.  "}]}
            """;
        var request = await RequestAsync("Translation", 3, dryRun: false);

        var (_, outcome) = await Agent(json).CreateAsync(request, default);

        Assert.True(outcome.DraftAccepted, string.Join(" | ", outcome.Violations));
        var stored = await new CreatorApi(Authenticated()).GetExerciseAsync<TranslationConfig>(request.SeriesId, request.SeriesUnitId, "translation", outcome.ExerciseId!.Value);
        Assert.Equal(["Das Pronomen me steht vor dem konjugierten Verb.", null, "Vous ist hier das Objekt, deshalb vor aidons."],
            stored.Config.Items.Select(i => i.Explanation));
    }

    /// <summary>
    /// B-1566: the same rule hint under two tasks is a violation (it explains neither); a missing hint is none. Red when the rule is
    /// missing: the exercise is then accepted with one rule line under both tasks - exactly what Friedrich saw at position 216.
    /// </summary>
    [Fact]
    public async Task Grammatik_Mit_Derselben_Regelzeile_Zweimal_Ist_Ein_Verstoss()
    {
        var json = """
            {"title":"Pronomen","instruction":"Setze das Pronomen ein.","tasks":[
              {"prompt":"Il ___ donne un livre. (me)","answer":"me","ruleHint":"mich/mir → me, dich/dir → te"},
              {"prompt":"Elle ___ voit. (te)","answer":"te","ruleHint":"mich/mir → me, dich/dir → te"},
              {"prompt":"Nous ___ aidons. (vous)","answer":"vous","ruleHint":null}]}
            """;

        var (_, outcome) = await Agent(json).CreateAsync(await RequestAsync("Grammar", 3, dryRun: true), default);

        Assert.False(outcome.DraftAccepted);
        Assert.Contains(outcome.Violations, v => v.Contains("Regelhinweise") && v.Contains("mich/mir"));
    }
}
