using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Pugling.Agent.Creator;
using Pugling.Agent.Creator.Briefing;
using Pugling.Agent.Creator.Drafting;
using Pugling.Client;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1552: the agent writes arithmetic exercises in vertex form. The model delivers kinds, numbers and worked solutions;
/// C# builds the task text, computes the result and insists the solution ends in it (B-460).
/// </summary>
public class ArithmeticAgentTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private const string GoodDraft = """
        {"title":"Scheitelpunktform üben","tasks":[
          {"kind":"VertexX","a":1,"d":3,"e":5,"steps":"In f(x) = (x − 3)² + 5 steht in der Klammer x − d.\nx = 3"},
          {"kind":"VertexY","a":-2,"d":1,"e":4,"steps":"Der letzte Summand ist e.\ny = 4"},
          {"kind":"ValueAt","a":2,"d":1,"e":-3,"x":4,"steps":"f(4) = 2·(4 − 1)² − 3\n= 2·9 − 3\n= 15"},
          {"kind":"Root","a":1,"d":2,"e":-9,"steps":"(x − 2)² = 9, also x − 2 = 3\nx = 5"}]}
        """;

    private HttpClient Authenticated() =>
        factory.CreateDefaultClient(AuthHandler.Standalone(new PuglingClientOptions { BaseUrl = "http://localhost", AccountId = 1, Pin = "0000" }));

    private (CreatorPipeline Pipeline, FakeChatClient Chat) Agent(params string[] responses)
    {
        var creator = new CreatorApi(Authenticated());
        var chat = new FakeChatClient(responses);
        var options = Options.Create(new AgentOptions { RepairAttempts = 1 });
        return (new CreatorPipeline(new BriefingBuilder(creator, new SupervisorApi(Authenticated()), new StudentApi(Authenticated())),
            [new ArithmeticStrategy(chat, creator, options, NullLogger<ArithmeticStrategy>.Instance)]), chat);
    }

    private async Task<GenerationRequest> RequestAsync(bool dryRun = false)
    {
        var creator = new CreatorApi(Authenticated());
        var subject = await creator.CreateSubjectAsync(new CreateSubjectDto($"Mathe-Test {Guid.NewGuid():N}"));
        var series = await creator.CreateSeriesAsync(new CreateTextbookSeriesDto(
            $"Mathe-Reihe {Guid.NewGuid():N}", null, subject.Name, subject.Id, null, null, null, null));
        var unit = await creator.CreateUnitAsync(series.Id, new CreateSeriesUnitDto("Kapitel III", null, 1, null, null, null, null));
        return new GenerationRequest(1, null, null, false, subject.Id, series.Id, unit.Id, "Arithmetic", "Scheitelpunktform", 4, [], false,
            "de", "de", 10, [], dryRun, true);
    }

    /// <summary>
    /// The numbers fix the text and the result, in German words with the true minus sign. Red when the formatting or a
    /// formula changes: the first row shows "d = 0" (no bracket), the second a coefficient and a negative d, the last the root.
    /// </summary>
    [Theory]
    [InlineData("VertexX", 1, 3, 5, null, "Gegeben ist f(x) = (x − 3)² + 5. Wie lautet die x-Koordinate des Scheitelpunkts?", 3)]
    [InlineData("VertexY", -2, -1, 0, null, "Gegeben ist f(x) = −2(x + 1)². Wie lautet die y-Koordinate des Scheitelpunkts?", 0)]
    [InlineData("ValueAt", 0.5, 0, -3, -2.0, "Gegeben ist f(x) = 0,5x² − 3. Berechne f(−2).", -1)]
    [InlineData("Root", 1, 2, -9, null, "Gegeben ist f(x) = (x − 2)² − 9. Wie lautet die größere Nullstelle?", 5)]
    public void Text_Und_Ergebnis_Rechnet_Csharp(string kind, double a, double d, double e, double? x, string prompt, double answer)
    {
        decimal? px = x is null ? null : (decimal)x;
        Assert.Null(VertexForm.Problem(kind, (decimal)a, (decimal)d, (decimal)e, px));
        Assert.Equal(prompt, VertexForm.Prompt(kind, (decimal)a, (decimal)d, (decimal)e, px));
        Assert.Equal((decimal)answer, VertexForm.Answer(kind, (decimal)a, (decimal)d, (decimal)e, px));
    }

    /// <summary>
    /// A task without one exact answer is refused: a root of 2 (no square), a coefficient of 0, an unknown kind, ValueAt without x.
    /// Red when <c>Problem</c> accepts one of them - the model would then decide a result C# cannot compute.
    /// </summary>
    [Theory]
    [InlineData("Root", 1, 0, 2, null)]
    [InlineData("Root", 1, 0, 0, null)]
    [InlineData("VertexX", 0, 1, 1, null)]
    [InlineData("Wurzel", 1, 1, 1, null)]
    [InlineData("ValueAt", 1, 1, 1, null)]
    [InlineData("VertexX", 1, 1.234, 1, null)]
    public void Ohne_Eindeutiges_Ergebnis_Wird_Abgelehnt(string kind, double a, double d, double e, double? x) =>
        Assert.NotNull(VertexForm.Problem(kind, (decimal)a, (decimal)d, (decimal)e, x is null ? null : (decimal)x));

    /// <summary>The last number of the solution, with German decimal comma and true minus. Red when the parse drops the sign or the comma.</summary>
    [Theory]
    [InlineData("a\nx = −3", -3)]
    [InlineData("a\nx = –3", -3)]
    [InlineData("f(2) = 1,5 + 2\n= 3,5", 3.5)]
    [InlineData("Ergebnis: 7 Meter.", 7)]
    public void Letzte_Zahl_Des_Rechenwegs(string steps, double expected) =>
        Assert.Equal((decimal)expected, VertexForm.LastNumber(steps));

    /// <summary>
    /// AK 1, 2: four tasks, each with task text, C#'s result and the worked solution; the self-test plays the typed results
    /// at 100 %. Red when a result were taken from the model (the draft carries none) or the steps are dropped.
    /// </summary>
    [Fact]
    public async Task Erzeugt_Aufgaben_Mit_Ergebnis_Aus_Csharp_Und_Rechenweg()
    {
        var (pipeline, chat) = Agent(GoodDraft);

        var request = await RequestAsync();
        var (_, outcome) = await pipeline.CreateAsync(request, default);

        Assert.True(outcome.DraftAccepted, string.Join(" | ", outcome.Violations));
        Assert.Equal(1, chat.Calls);
        Assert.Equal(100, outcome.SelfTestPercent);
        var created = await new CreatorApi(Authenticated()).GetExerciseAsync<ArithmeticConfig>(request.SeriesId, request.SeriesUnitId, "arithmetic", outcome.ExerciseId!.Value);
        Assert.Equal([3m, 4m, 15m, 5m], created.Config.Problems.Select(p => p.Answer));
        Assert.All(created.Config.Problems, p => Assert.False(string.IsNullOrWhiteSpace(p.Steps)));
        Assert.StartsWith("Gegeben ist f(x) = (x − 3)² + 5.", created.Config.Problems[0].Prompt);
    }

    /// <summary>
    /// A solution whose last number is not C#'s result is a violation (also after the repair round) and nothing is created.
    /// Red when the check is missing: the exercise is then created with a solution that contradicts its answer.
    /// </summary>
    [Fact]
    public async Task Rechenweg_Mit_Falscher_Letzter_Zahl_Wird_Nicht_Angelegt()
    {
        var wrong = GoodDraft.Replace("= 15", "= 16");
        var (pipeline, chat) = Agent(wrong);

        var (_, outcome) = await pipeline.CreateAsync(await RequestAsync(), default);

        Assert.False(outcome.DraftAccepted);
        Assert.Null(outcome.ExerciseId);
        Assert.Equal(2, chat.Calls); // draft + one repair round
        Assert.Contains(outcome.Violations, v => v.Contains("Aufgabe 3") && v.Contains("15"));
    }

    /// <summary>AK 3. Red when a dry run writes the exercise.</summary>
    [Fact]
    public async Task DryRun_Schreibt_Nichts()
    {
        var (pipeline, _) = Agent(GoodDraft);

        var (_, outcome) = await pipeline.CreateAsync(await RequestAsync(dryRun: true), default);

        Assert.True(outcome.DraftAccepted);
        Assert.Null(outcome.ExerciseId);
    }
}
