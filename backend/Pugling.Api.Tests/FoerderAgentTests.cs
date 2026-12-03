using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Pugling.Agent.Creator;
using Pugling.Agent.Creator.Briefing;
using Pugling.Agent.Creator.Drafting;
using Pugling.Api.Data;
using Pugling.Client;

namespace Pugling.Api.Tests;

/// <summary>
/// B-739: the nightly support run <c>create --mode weakness</c> against the real API, the model a <see cref="FakeChatClient"/>.
/// Every case works on a fresh child whose weak words are three unique English words, so the fake's draft covers exactly
/// them. Each case names the change that turns it red.
/// </summary>
public class FoerderAgentTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private const string ChildPin = "2468";
    // The agent reads today in the learning day's zone (B-1432); the test names the tag the same way.
    private static DateOnly Today => new AgentOptions().Today(TimeProvider.System);

    // Account 1 = the seeded father: creator and supervisor in one, as the agent runs at home.
    private HttpClient Authenticated() =>
        factory.CreateDefaultClient(AuthHandler.Standalone(new PuglingClientOptions
        {
            BaseUrl = "http://localhost",
            AccountId = 1,
            Pin = "0000",
        }));

    private sealed record Child(int Id, string[] Words);

    /// <summary>A model that is down: every call fails like an unreachable Ollama.</summary>
    private sealed class DownChatClient : IChatClient
    {
        public int Calls { get; private set; }

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            throw new HttpRequestException("Ollama is not reachable.");
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose() { }
    }

    private (AgentCommands Commands, CreatorApi Creator) Agent(IChatClient chat)
    {
        var creator = new CreatorApi(Authenticated());
        var supervisor = new SupervisorApi(Authenticated());
        var options = Options.Create(new AgentOptions { RepairAttempts = 1 });
        IExerciseStrategy[] strategies =
        [
            new VocabularyStrategy(chat, creator, options, NullLogger<VocabularyStrategy>.Instance),
            new ClozeStrategy(chat, creator, options, NullLogger<ClozeStrategy>.Instance),
        ];
        var pipeline = new CreatorPipeline(new BriefingBuilder(creator, supervisor, new StudentApi(Authenticated())), strategies);
        var commands = new AgentCommands(creator, supervisor, pipeline, new ExamPlanner(pipeline, creator, supervisor),
            new PlanPlanner(pipeline, supervisor), null!, null!, new PlanAssigner(creator, supervisor));
        return (commands, creator);
    }

    /// <summary>
    /// A fresh child of the father who answered each of three unique words wrong once, so all three are weak. Without
    /// <paramref name="weak"/> the child exists but has answered nothing.
    /// </summary>
    private async Task<Child> ChildAsync(bool weak = true)
    {
        var father = await TestApi.AdultAsync(factory);
        var supervisor = new SupervisorApi(Authenticated());
        var child = await supervisor.CreateChildAsync(new CreateChildDto(TestApi.UniqueName("Förderkind"), null, 6, null, ChildPin));
        var tag = Guid.NewGuid().ToString("N")[..8];
        string[] words = [$"the otter {tag}", $"the badger {tag}", $"the heron {tag}"];
        if (!weak) return new Child(child.Id, words);

        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, "en", "de",
            (words[0], "der Otter"), (words[1], "der Dachs"), (words[2], "der Reiher"));
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)Pugling.Api.Models.TestStage.FreeText,
            childId: child.Id);
        var childClient = await TestApi.ChildAsync(factory, child.Id, ChildPin);
        var sessionId = await TestApi.StartPositionSessionAsync(childClient, planId, positionId);
        for (var i = 0; i < words.Length; i++)
            await TestApi.PositionReviewAsync(childClient, planId, positionId, sessionId, i, givenAnswer: "falsch");
        return new Child(child.Id, words);
    }

    // The model's draft: the three weak words plus two of its own - a vocabulary exercise holds at least five (B-596).
    private static string Draft(Child child) => $$"""
        {"title":"Förderung: Tiere am Fluss","items":[
          {"front":"{{child.Words[0]}}","back":"der Otter","hint":null},
          {"front":"{{child.Words[1]}}","back":"der Dachs","hint":null},
          {"front":"{{child.Words[2]}}","back":"der Reiher","hint":null},
          {"front":"the beaver {{child.Id}}","back":"der Biber","hint":null},
          {"front":"the trout {{child.Id}}","back":"die Forelle","hint":null}]}
        """;

    private static async Task<(int SeriesId, int UnitId)> ShelfAsync(CreatorApi creator)
    {
        var subject = await creator.CreateSubjectAsync(new CreateSubjectDto($"Förder-Fach {Guid.NewGuid():N}"));
        var series = await creator.CreateSeriesAsync(new CreateTextbookSeriesDto(
            $"Förder-Reihe {Guid.NewGuid():N}", null, subject.Name, subject.Id, null, null, null, null));
        var unit = await creator.CreateUnitAsync(series.Id, new CreateSeriesUnitDto("Unit 1", null, 1, null, null, null, null));
        return (series.Id, unit.Id);
    }

    private static CommandLine Weakness(int childId, (int SeriesId, int UnitId) shelf, params string[] more) =>
        CommandLine.Parse(["create", "--mode", "weakness", "--child", $"{childId}", "--series", $"{shelf.SeriesId}",
            "--series-unit", $"{shelf.UnitId}", "--source-lang", "en", "--target-lang", "de", .. more]);

    private async Task<IReadOnlyList<int>> TaggedTodayAsync(CreatorApi creator, int childId)
    {
        var tag = (await creator.ListTagsAsync(childId)).FirstOrDefault(t => t.Name == WeaknessRun.TagName(Today));
        return tag is null ? [] : [.. (await creator.ListTagExercisesAsync(tag.Id)).Items.Select(e => e.Id)];
    }

    private T Read<T>(Func<PuglingDbContext, T> read)
    {
        using var scope = factory.Services.CreateScope();
        return read(scope.ServiceProvider.GetRequiredService<PuglingDbContext>());
    }

    private (int Plans, int Positions) PlansOf(int childId) => Read(db =>
        (db.StudyPlans.Count(p => p.ChildId == childId), db.PlanPositions.Count(p => p.StudyPlan!.ChildId == childId)));

    /// <summary>
    /// AK 1: the run files one exercise from the weak words under today's tag, and the child's plans and positions stay as they
    /// were - no position refers to the new exercise. Red if the run assigns the exercise (a position more, or one on it) or
    /// stops tagging it.
    /// </summary>
    [Fact]
    public async Task Foerderlauf_legt_eine_Uebung_im_Katalog_an_ohne_Position()
    {
        var child = await ChildAsync();
        var chat = new FakeChatClient(Draft(child));
        var (commands, creator) = Agent(chat);
        var shelf = await ShelfAsync(creator);
        var before = PlansOf(child.Id);

        Assert.Equal(0, await commands.RunAsync(Weakness(child.Id, shelf), CancellationToken.None));

        var exerciseId = Assert.Single(await TaggedTodayAsync(creator, child.Id));
        var exercise = await creator.GetExerciseDetailAsync(exerciseId);
        Assert.Equal(shelf.UnitId, exercise.SeriesUnitId);
        Assert.Equal(before, PlansOf(child.Id));
        Assert.Equal(0, Read(db => db.PlanPositions.Count(p => p.ExerciseId == exerciseId)));
        Assert.Contains(child.Words[0], chat.LastMessages.Select(m => m.Text).Aggregate((a, b) => a + b));
    }

    /// <summary>
    /// AK 2: a second run on the same day stops before the model (exit 3) and leaves one exercise under the tag. Red if the
    /// idempotency check goes (a second exercise, a second model call).
    /// </summary>
    [Fact]
    public async Task Zweiter_Lauf_am_selben_Tag_baut_keine_zweite_Uebung()
    {
        var child = await ChildAsync();
        var chat = new FakeChatClient(Draft(child));
        var (commands, creator) = Agent(chat);
        var shelf = await ShelfAsync(creator);
        Assert.Equal(0, await commands.RunAsync(Weakness(child.Id, shelf), CancellationToken.None));
        var calls = chat.Calls;

        Assert.Equal(3, await commands.RunAsync(Weakness(child.Id, shelf), CancellationToken.None));

        Assert.Equal(calls, chat.Calls);
        Assert.Single(await TaggedTodayAsync(creator, child.Id));
    }

    /// <summary>
    /// AK 3: without weak words the run asks no model, creates no exercise and no tag, and says so with exit 3. Red if it
    /// generates anyway (a model call, an empty or invented exercise).
    /// </summary>
    [Fact]
    public async Task Ohne_schwache_Woerter_entsteht_nichts()
    {
        var child = await ChildAsync(weak: false);
        var chat = new FakeChatClient("{}");
        var (commands, creator) = Agent(chat);
        var shelf = await ShelfAsync(creator);

        Assert.Equal(3, await commands.RunAsync(Weakness(child.Id, shelf), CancellationToken.None));

        Assert.Equal(0, chat.Calls);
        Assert.Empty(await creator.ListTagsAsync(child.Id));
        Assert.Empty(await creator.SearchExercisesAsync(seriesUnitId: shelf.UnitId));
    }

    /// <summary>
    /// AK 5: a model that is down ends the run with its error and leaves nothing behind - no exercise in the unit, no tag.
    /// Red if the tag were written before the draft (an empty marker would block the day's retry).
    /// </summary>
    [Fact]
    public async Task Modell_aus_endet_mit_Fehler_ohne_Teilstand()
    {
        var child = await ChildAsync();
        var chat = new DownChatClient();
        var (commands, creator) = Agent(chat);
        var shelf = await ShelfAsync(creator);

        await Assert.ThrowsAsync<HttpRequestException>(() => commands.RunAsync(Weakness(child.Id, shelf), CancellationToken.None));

        Assert.True(chat.Calls > 0);
        Assert.Empty(await creator.ListTagsAsync(child.Id));
        Assert.Empty(await creator.SearchExercisesAsync(seriesUnitId: shelf.UnitId));
    }

    /// <summary>
    /// The mode's usage errors come before anything is read: no child, a second source of words (<c>--words</c>,
    /// <c>--homework</c>, <c>--general</c>) and an unknown mode. Red if a check goes (the run would build from another source).
    /// </summary>
    [Theory]
    [InlineData("--mode weakness braucht --child", "--mode", "weakness")]
    [InlineData("--words geht nicht", "--mode", "weakness", "--child", "1", "--words", "the cat")]
    [InlineData("--homework geht nicht", "--mode", "weakness", "--child", "1", "--homework", "5")]
    [InlineData("--general geht nicht", "--mode", "weakness", "--child", "1", "--general")]
    [InlineData("--mode kennt nur", "--mode", "kaputt", "--child", "1")]
    public async Task Foerdermodus_Bedienfehler(string expected, params string[] args)
    {
        var chat = new FakeChatClient("{}");
        var (commands, _) = Agent(chat);

        // The message names the mode's own check: any other usage error further down (a child not visible, no book) would make
        // the case green without the check (measured: mutant M5, 2026-12-02).
        var error = await Assert.ThrowsAsync<AgentUsageException>(() => commands.RunAsync(CommandLine.Parse(["create", .. args]),
            CancellationToken.None));
        Assert.Contains(expected, error.Message, StringComparison.Ordinal);
        Assert.Equal(0, chat.Calls);
    }

    private static async Task<string> ConsoleOfAsync(Func<Task> run)
    {
        // Console is process-wide; other tests may write into the capture, so the assertions use the child's id.
        var previous = Console.Out;
        var capture = new StringWriter();
        Console.SetOut(capture);
        try
        {
            await run();
        }
        finally
        {
            Console.SetOut(previous);
        }
        return capture.ToString();
    }

    /// <summary>
    /// Merge review, finding 2: with <c>--schultest</c> a child whose weak words all have a sentence card is told so, not that it
    /// has no weak words - and a child without weak words still hears the latter. Both end with exit 3 and no model call. Red if
    /// the outcome loses the count of carded words (the carded child gets the "no weak words" line).
    /// </summary>
    [Fact]
    public async Task Schultest_Foerderlauf_unterscheidet_keine_schwachen_von_schon_versorgten_Woertern()
    {
        var chat = new FakeChatClient("{}");
        var (commands, creator) = Agent(chat);
        var shelf = await ShelfAsync(creator);

        var none = await ChildAsync(weak: false);
        var noneExit = 0;
        var noneText = await ConsoleOfAsync(async () =>
            noneExit = await commands.RunAsync(Weakness(none.Id, shelf, "--schultest", "--type", "Cloze"), CancellationToken.None));
        Assert.Equal(3, noneExit);
        Assert.Contains($"Kind {none.Id} hat in diesem Sprachpaar keine schwach beherrschten Wörter", noneText);

        var carded = await ChildAsync();
        var mastery = await new StudentApi(Authenticated()).ListWordMasteryAsync(carded.Id, onlyWeak: true,
            sourceLang: "en", targetLang: "de");
        var gaps = new List<Gap>();
        foreach (var (word, index) in carded.Words.Select((w, i) => (w, i)))
        {
            var id = mastery.Single(m => m.Word == word).VocabularyId;
            gaps.Add(new Gap(index + 1, "", VocabKey: (await creator.GetVocabularyAsync(id)).Key,
                Decoding: [new WordPair(0, "The", "Der", null), new WordPair(0, word, "Tier", id)]));
        }
        var cardShelf = await ShelfAsync(creator);
        await creator.CreateExerciseAsync(cardShelf.SeriesId, cardShelf.UnitId, "cloze",
            new ExercisePayload<ClozeConfig>("Vorhandene Satzkarten", 1, 10, new ClozeConfig
            {
                Text = "1. The {{1}} swims.\n2. The {{2}} digs.\n3. The {{3}} flies.",
                Gaps = gaps,
                WordBank = ["otter", "badger", "heron"],
            }));
        var cardedExit = 0;
        var cardedText = await ConsoleOfAsync(async () =>
            cardedExit = await commands.RunAsync(Weakness(carded.Id, shelf, "--schultest", "--type", "Cloze"), CancellationToken.None));
        Assert.Equal(3, cardedExit);
        Assert.Contains($"Alle 3 schwach beherrschten Wörter von Kind {carded.Id} haben im Katalog schon eine Satzkarte", cardedText);
        Assert.DoesNotContain($"Kind {carded.Id} hat in diesem Sprachpaar keine", cardedText);
        Assert.Equal(0, chat.Calls);
    }
}
