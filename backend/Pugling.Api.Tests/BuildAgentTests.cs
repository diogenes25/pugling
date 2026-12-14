using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Pugling.Agent.Creator;
using Pugling.Agent.Creator.Briefing;
using Pugling.Agent.Creator.Drafting;
using Pugling.Client;

namespace Pugling.Api.Tests;

/// <summary>
/// B-703: the agent's <c>build</c> verb gives a target exercise easier prerequisites - linked from the unit's existing
/// exercises (no model) or generated as Cloze - and never creates a position or plan.
/// </summary>
public class BuildAgentTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private const string ClozeJson = """
        {"title":"Vorstufe","text":"Every morning Tom feeds the [sheep] and the [horse]. Then he cleans the [stable].",
         "distractors":["tractor","fence"]}
        """;

    private HttpClient Authenticated() =>
        factory.CreateDefaultClient(AuthHandler.Standalone(new PuglingClientOptions
        {
            BaseUrl = "http://localhost",
            AccountId = 1,
            Pin = "0000",
        }));

    private CreatorApi Creator => new(Authenticated());

    /// <summary>Seed account 2 (teacher, PIN 9999): a second creator who holds no write grant on this account's exercises.</summary>
    private CreatorApi Teacher() => new(factory.CreateDefaultClient(AuthHandler.Standalone(new PuglingClientOptions
    {
        BaseUrl = "http://localhost",
        AccountId = 2,
        Pin = "9999",
    })));

    /// <summary>A planner whose pipeline has no strategy: any model path ends in an exception, so green proves "no model".</summary>
    private BuildPlanner OfflinePlanner()
    {
        var pipeline = new CreatorPipeline(new BriefingBuilder(Creator, new SupervisorApi(Authenticated()), new StudentApi(Authenticated())), []);
        return new BuildPlanner(Creator, pipeline);
    }

    private (BuildPlanner Planner, FakeChatClient Chat) ModelPlanner()
    {
        var chat = new FakeChatClient(ClozeJson);
        var options = Options.Create(new AgentOptions { RepairAttempts = 1 });
        var creator = Creator;
        var pipeline = new CreatorPipeline(new BriefingBuilder(creator, new SupervisorApi(Authenticated()), new StudentApi(Authenticated())),
            [new ClozeStrategy(chat, creator, options, NullLogger<ClozeStrategy>.Instance)]);
        return (new BuildPlanner(creator, pipeline), chat);
    }

    private async Task<(int SubjectId, int SeriesId, int UnitA, int UnitB)> FreshSeriesAsync()
    {
        var creator = Creator;
        var subject = await creator.CreateSubjectAsync(new CreateSubjectDto($"Build-Test {Guid.NewGuid():N}"));
        var series = await creator.CreateSeriesAsync(new CreateTextbookSeriesDto(
            $"Build-Reihe {Guid.NewGuid():N}", null, subject.Name, subject.Id, null, null, null, null));
        var a = await creator.CreateUnitAsync(series.Id, new CreateSeriesUnitDto("Unit 1", null, 1, null, null, null, null));
        var b = await creator.CreateUnitAsync(series.Id, new CreateSeriesUnitDto("Unit 2", null, 2, null, null, null, null));
        return (subject.Id, series.Id, a.Id, b.Id);
    }

    private async Task<int> GrammarAsync(int seriesId, int unitId, string title = "Ziel") =>
        (await Creator.CreateExerciseAsync(seriesId, unitId, "grammar", new ExercisePayload<GrammarConfig>(title, 1, 10,
            new GrammarConfig { Instruction = "Bilde den Satz.", Tasks = [new GrammarTask("He (have) a dog.", "has", null)] }))).Id;

    private async Task<int> ClozeAsync(int seriesId, int unitId, string title) =>
        (await Creator.CreateExerciseAsync(seriesId, unitId, "cloze", new ExercisePayload<ClozeConfig>(title, 1, 10,
            new ClozeConfig { Text = "He {{1}} a dog.", Gaps = [new Gap(1, "has")] }))).Id;

    private async Task<ExerciseDetail> DetailAsync(int id) => await Creator.GetExerciseDetailAsync(id);

    /// <summary>
    /// AK 4. Two Cloze of the unit are linked to levels 1 and 2 by id order; a Cloze of ANOTHER unit stays untouched; the
    /// planner reaches no model. Red when the pool is not limited to the target's unit (the foreign Cloze, listed first by
    /// id, would take level 1) or when the verb calls the pipeline.
    /// </summary>
    [Fact]
    public async Task Existing_Verknuepft_Nur_Innerhalb_Der_Unit_Ohne_Modell()
    {
        var (_, seriesId, unitA, unitB) = await FreshSeriesAsync();
        var foreign = await ClozeAsync(seriesId, unitB, "Fremd");
        var target = await GrammarAsync(seriesId, unitA);
        var first = await ClozeAsync(seriesId, unitA, "Erste");
        var second = await ClozeAsync(seriesId, unitA, "Zweite");

        var outcome = await OfflinePlanner().LinkExistingAsync(new BuildRequest(target, true, false), default);

        Assert.Equal(0, outcome.ExitCode);
        Assert.Equal((1, target), ((await DetailAsync(first)).BuildLevel!.Value, (await DetailAsync(first)).BuildTargetExerciseId!.Value));
        Assert.Equal((2, target), ((await DetailAsync(second)).BuildLevel!.Value, (await DetailAsync(second)).BuildTargetExerciseId!.Value));
        Assert.Null((await DetailAsync(foreign)).BuildTargetExerciseId);
        // The PUT carried the whole exercise back: the config survived the round trip.
        Assert.Equal("He {{1}} a dog.", ((await Creator.GetExerciseAsync<ClozeConfig>(seriesId, unitA, "cloze", first)).Config).Text);
    }

    /// <summary>
    /// A second run fills only free levels. Red when a taken level is filled again (the server would accept it and play the
    /// smaller id): one Cloze first, a second one later - level 1 stays with the first, level 2 gets the second; a third run is exit 3.
    /// </summary>
    [Fact]
    public async Task Zweiter_Lauf_Ergaenzt_Nur_Freie_Stufen_Und_Nichts_Frei_Ist_Exit_3()
    {
        var (_, seriesId, unitA, _) = await FreshSeriesAsync();
        var target = await GrammarAsync(seriesId, unitA);
        var first = await ClozeAsync(seriesId, unitA, "Erste");
        var planner = OfflinePlanner();
        await planner.LinkExistingAsync(new BuildRequest(target, true, false), default);
        var second = await ClozeAsync(seriesId, unitA, "Zweite");

        var again = await planner.LinkExistingAsync(new BuildRequest(target, true, false), default);

        Assert.Equal(0, again.ExitCode);
        Assert.Equal(1, (await DetailAsync(first)).BuildLevel);
        Assert.Equal(2, (await DetailAsync(second)).BuildLevel);
        var third = await ClozeAsync(seriesId, unitA, "Dritte");
        var full = await planner.LinkExistingAsync(new BuildRequest(target, true, false), default);
        Assert.Equal(3, full.ExitCode);
        Assert.Null((await DetailAsync(third)).BuildTargetExerciseId);
    }

    /// <summary>
    /// The PUT of <c>--existing</c> is a full representation: an exercise with every metadata field set keeps all of them.
    /// Red when <c>LinkAsync</c> drops one (the positional payload defaults a forgotten field to null and the PUT wipes it).
    /// </summary>
    [Fact]
    public async Task Existing_Behaelt_Alle_Metadaten_Der_Verknuepften_Uebung()
    {
        var (_, seriesId, unitA, _) = await FreshSeriesAsync();
        var target = await GrammarAsync(seriesId, unitA);
        var created = await Creator.CreateExerciseAsync(seriesId, unitA, "cloze", new ExercisePayload<ClozeConfig>("Voll", 3, 17,
            new ClozeConfig { Text = "He {{1}} a dog.", Gaps = [new Gap(1, "has", ["owns"], Distractors: ["have"])], WordBank = ["has", "have"] },
            GradeMin: 5, GradeMax: 7, SchoolTypes: SchoolTypes.Gymnasium, Source: "Quelle X", Description: "Beschreibung",
            DefaultUseLeitner: true, DefaultRequireTypedTest: true, DefaultItemCount: 4, ExecutePublic: false, BookPages: "42"));
        var before = await DetailAsync(created.Id);

        await OfflinePlanner().LinkExistingAsync(new BuildRequest(target, true, false), default);

        var after = await DetailAsync(created.Id);
        Assert.Equal(1, after.BuildLevel);
        // Lists compare by reference in a record: compare the serialized forms, equal apart from the two build fields.
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(before with { BuildLevel = 1, BuildTargetExerciseId = target }),
            System.Text.Json.JsonSerializer.Serialize(after));
    }

    /// <summary>AK 3. Red when a dry run writes the link.</summary>
    [Fact]
    public async Task DryRun_Schreibt_Nichts()
    {
        var (_, seriesId, unitA, _) = await FreshSeriesAsync();
        var target = await GrammarAsync(seriesId, unitA);
        var cloze = await ClozeAsync(seriesId, unitA, "Erste");

        var outcome = await OfflinePlanner().LinkExistingAsync(new BuildRequest(target, true, true), default);

        Assert.Equal(0, outcome.ExitCode);
        Assert.Null((await DetailAsync(cloze)).BuildTargetExerciseId);
        Assert.Contains(outcome.Report(), l => l.Contains("Trockenlauf"));
    }

    /// <summary>A prerequisite as target is a usage error: the path is one level deep. Red when the check is missing (the server then answers 400).</summary>
    [Fact]
    public async Task Eine_Vorstufe_Als_Ziel_Ist_Ein_Bedienfehler()
    {
        var (_, seriesId, unitA, _) = await FreshSeriesAsync();
        var target = await GrammarAsync(seriesId, unitA);
        var cloze = await ClozeAsync(seriesId, unitA, "Erste");
        await OfflinePlanner().LinkExistingAsync(new BuildRequest(target, true, false), default);

        await Assert.ThrowsAsync<AgentUsageException>(() =>
            OfflinePlanner().LinkExistingAsync(new BuildRequest(cloze, true, false), default));
    }

    /// <summary>
    /// AK 1, 2, 5. The model mode creates one Cloze per free level in the target's unit, linked by the POST that creates it,
    /// ascending; no plan or position appears. Red when the link is not passed to the payload or a position is created.
    /// </summary>
    [Fact]
    public async Task Modell_Erzeugt_Je_Freier_Stufe_Eine_Vorstufe_Ohne_Position()
    {
        var (subjectId, seriesId, unitA, _) = await FreshSeriesAsync();
        var target = await GrammarAsync(seriesId, unitA);
        var plansBefore = (await new SupervisorApi(Authenticated()).ListPlansAsync(1)).Count;
        var (planner, chat) = ModelPlanner();
        var template = new GenerationRequest(1, null, null, false, subjectId, seriesId, unitA, "Cloze", null, 3, [], false,
            "en", "de", 10, [], false, true);

        var outcome = await planner.GenerateAsync(new BuildRequest(target, false, false), template, default);

        Assert.Equal(0, outcome.ExitCode);
        Assert.Equal(2, chat.Calls);
        var made = outcome.Items.Select(i => i.ExerciseId!.Value).ToList();
        Assert.Equal([1, 2], outcome.Items.Select(i => i.Level).ToArray());
        foreach (var (id, level) in made.Zip([1, 2]))
        {
            var d = await DetailAsync(id);
            Assert.Equal((level, target), (d.BuildLevel!.Value, d.BuildTargetExerciseId!.Value));
            Assert.Equal(unitA, d.SeriesUnitId);
        }
        Assert.Equal(plansBefore, (await new SupervisorApi(Authenticated()).ListPlansAsync(1)).Count);

        // A rerun finds nothing free and does not ask the model again.
        var rerun = await planner.GenerateAsync(new BuildRequest(target, false, false), template, default);
        Assert.Equal(3, rerun.ExitCode);
        Assert.Equal(2, chat.Calls);
    }

    /// <summary>
    /// A Cloze of ANOTHER creator in the same unit is no pool candidate (<c>IsOwn=false</c>: the PUT would be refused). The
    /// foreign one is created first, so by id order it would take level 1. Red when the pool drops the <c>IsOwn</c> filter:
    /// the foreign Cloze gets the link (or the run ends in a 403 failure instead of exit 0).
    /// </summary>
    [Fact]
    public async Task Existing_Verknuepft_Keine_Fremde_Uebung()
    {
        var (_, seriesId, unitA, _) = await FreshSeriesAsync();
        var target = await GrammarAsync(seriesId, unitA);
        var foreign = (await Teacher().CreateExerciseAsync(seriesId, unitA, "cloze", new ExercisePayload<ClozeConfig>("Kollege", 1, 10,
            new ClozeConfig { Text = "He {{1}} a dog.", Gaps = [new Gap(1, "has")] }))).Id;
        var own = await ClozeAsync(seriesId, unitA, "Eigene");
        Assert.False((await Creator.SearchExercisesAsync(seriesUnitId: unitA)).Single(e => e.Id == foreign).IsOwn); // precondition

        var outcome = await OfflinePlanner().LinkExistingAsync(new BuildRequest(target, true, false), default);

        Assert.Equal(0, outcome.ExitCode);
        Assert.Null((await DetailAsync(foreign)).BuildTargetExerciseId);
        Assert.Equal(1, (await DetailAsync(own)).BuildLevel);
        Assert.Equal(BuildOutcome.NoCandidate, outcome.Items.Single(i => i.Level == 2).Failure);
    }

    /// <summary>
    /// A level whose draft the rules reject is named and the run exits 1, while the other level stands. The first answer is
    /// valid, the second has no gap. Red when a failed level counts as done (exit 0) or stops the other level.
    /// </summary>
    [Fact]
    public async Task Modell_Gescheiterte_Stufe_Ist_Exit_1_Und_Die_Andere_Bleibt()
    {
        var (subjectId, seriesId, unitA, _) = await FreshSeriesAsync();
        var target = await GrammarAsync(seriesId, unitA);
        var chat = new FakeChatClient(ClozeJson, "{\"title\":\"Ohne Luecke\",\"text\":\"Kein Satz mit Luecke.\",\"distractors\":[\"a\",\"b\"]}");
        var creator = Creator;
        var pipeline = new CreatorPipeline(new BriefingBuilder(creator, new SupervisorApi(Authenticated()), new StudentApi(Authenticated())),
            [new ClozeStrategy(chat, creator, Options.Create(new AgentOptions { RepairAttempts = 0 }), NullLogger<ClozeStrategy>.Instance)]);
        var template = new GenerationRequest(1, null, null, false, subjectId, seriesId, unitA, "Cloze", null, 3, [], false,
            "en", "de", 10, [], false, true);

        var outcome = await new BuildPlanner(creator, pipeline).GenerateAsync(new BuildRequest(target, false, false), template, default);

        Assert.Equal(1, outcome.ExitCode);
        Assert.Null(outcome.Items.Single(i => i.Level == 1).Failure);
        Assert.StartsWith("Entwurf verletzt die Regeln", outcome.Items.Single(i => i.Level == 2).Failure);
        Assert.Equal(1, (await DetailAsync(outcome.Items[0].ExerciseId!.Value)).BuildLevel);
    }

    /// <summary>
    /// The model mode always writes Cloze, so a target that ranks at or below it (Matching, Cloze) is a usage error before
    /// the first model call. Red when the check is missing: the model is asked and a "prerequisite" as hard as the target is created.
    /// </summary>
    [Theory]
    [InlineData("cloze")]
    [InlineData("matching")]
    public async Task Modell_Ziel_Das_Nicht_Schwerer_Als_Cloze_Ist_Bedienfehler(string route)
    {
        var (subjectId, seriesId, unitA, _) = await FreshSeriesAsync();
        var target = route == "cloze"
            ? await ClozeAsync(seriesId, unitA, "Ziel")
            : (await Creator.CreateExerciseAsync(seriesId, unitA, "matching", new ExercisePayload<MatchingConfig>("Ziel", 1, 10,
                new MatchingConfig { Pairs = [new MatchPair("a", "b"), new MatchPair("c", "d")] }))).Id;
        var (planner, chat) = ModelPlanner();
        var template = new GenerationRequest(1, null, null, false, subjectId, seriesId, unitA, "Cloze", null, 3, [], false,
            "en", "de", 10, [], false, true);

        await Assert.ThrowsAsync<AgentUsageException>(() => planner.GenerateAsync(new BuildRequest(target, false, false), template, default));

        Assert.Equal(0, chat.Calls);
    }
}
