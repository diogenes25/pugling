using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Agent.Creator;
using Pugling.Agent.Creator.Briefing;
using Pugling.Api.Data;
using Pugling.Client;
using TestStage = Pugling.Api.Models.TestStage;

namespace Pugling.Api.Tests;

/// <summary>
/// B-630: what children reported about a unit's exercises reaches the AI creator's briefing, cut to the reason's reach
/// (B-623 decision 2) and turned into one prompt rule per reason. Each case runs on its own unit and its own children.
/// </summary>
public class FeedbackBriefingTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    // Account 1 = the father: creator of the unit's exercises AND supervisor of the children created here.
    private HttpClient Authenticated() =>
        factory.CreateDefaultClient(AuthHandler.Standalone(new PuglingClientOptions
        {
            BaseUrl = "http://localhost",
            AccountId = 1,
            Pin = "0000",
        }));

    private BriefingBuilder Builder => new(new CreatorApi(Authenticated()), new SupervisorApi(Authenticated()),
        new StudentApi(Authenticated()));

    private sealed record Unit(int SubjectId, int SeriesId, int SeriesUnitId, int ExerciseId);

    // A unit with one book word list: card 0 = hello/hallo, card 1 = goodbye/tschüss.
    private async Task<Unit> UnitAsync(string name)
    {
        var creator = new CreatorApi(Authenticated());
        var subject = await creator.CreateSubjectAsync(new CreateSubjectDto($"Rückmeldung {name} {Guid.NewGuid():N}"));
        var series = await creator.CreateSeriesAsync(new CreateTextbookSeriesDto(
            $"Rückmeldung-Reihe {name} {Guid.NewGuid():N}", null, subject.Name, subject.Id, null, null, null, null));
        var unit = await creator.CreateUnitAsync(series.Id, new CreateSeriesUnitDto("Unit 1", null, 1, null, null, null, null));
        var exercise = await creator.CreateExerciseAsync(series.Id, unit.Id, "vocabulary",
            new ExercisePayload<VocabularyConfig>("Wörter aus dem Buch", 1, 10, new VocabularyConfig
            {
                Direction = "front-to-back",
                SourceLang = "en",
                TargetLang = "de",
                Items = [new VocabItem("hello", "hallo", null), new VocabItem("goodbye", "tschüss", null)],
            }));
        return new Unit(subject.Id, series.Id, unit.Id, exercise.Id);
    }

    // A child of the father with a position on the exercise, logged in as itself.
    private async Task<(int ChildId, HttpClient Child, string FeedbackUrl)> ChildAsync(int exerciseId)
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Melder"), pin = "4711" }));
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId);
        return (childId, await TestApi.ChildAsync(factory, childId, "4711"),
            $"/api/v1/student/study-plans/{planId}/positions/{positionId}/feedback");
    }

    private static async Task ReportAsync(HttpClient child, string url, int itemIndex, params string[] reasons)
    {
        var res = await child.PostAsJsonAsync(url, new { reasons, itemIndex });
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
    }

    private static GenerationRequest Request(Unit unit, int? childId, bool general = false) =>
        new(ChildId: childId, ProfileId: null, UnitId: null, General: general,
            SubjectId: unit.SubjectId, SeriesId: unit.SeriesId, SeriesUnitId: unit.SeriesUnitId, TypeKey: "Cloze",
            Topic: null, ItemCount: 3, Words: [], UseWeakWords: false, SourceLang: "en", TargetLang: "de",
            RewardPoints: 10, Interests: [], DryRun: true, Strict: true);

    private const string AheadRule = "Nicht über den Stoff hinaus";
    private const string WrongRule = "nicht wiederverwenden";
    private const string EasierRule = "etwas leichter";

    /// <summary>
    /// AK 1: child A reports "not covered in class" (lies with the child) and "wrong translation" (lies with the exercise),
    /// child B "too hard". A's briefing carries A's own reason and the translation; B's carries the translation and its
    /// own "too hard", never A's "not covered"; a run without a child, or with `--general`, carries the translation only. AK 4: it is the text
    /// the <c>briefing</c> verb prints. Red if the reach filter is dropped (A's reason in B's briefing) or the child's own
    /// reasons are not loaded (A's briefing without its rule).
    /// </summary>
    [Fact]
    public async Task Reichweite_Je_Grund_Kind_A_Kind_B_Und_Ohne_Kind()
    {
        var unit = await UnitAsync("Reichweite");
        var a = await ChildAsync(unit.ExerciseId);
        var b = await ChildAsync(unit.ExerciseId);
        await ReportAsync(a.Child, a.FeedbackUrl, 0, "AheadOfClass");
        await ReportAsync(a.Child, a.FeedbackUrl, 1, "WrongTranslation");
        await ReportAsync(b.Child, b.FeedbackUrl, 0, "TooHard");

        var forA = (await Builder.BuildAsync(Request(unit, a.ChildId))).ToPromptText();
        var forB = (await Builder.BuildAsync(Request(unit, b.ChildId))).ToPromptText();
        var general = (await Builder.BuildAsync(Request(unit, null))).ToPromptText();
        // `--general` keeps A's material but promises content tailored to nobody: A's own reasons stay out.
        var generalFromA = (await Builder.BuildAsync(Request(unit, a.ChildId, general: true))).ToPromptText();

        Assert.Contains($"{AheadRule}", forA);
        Assert.Contains("hello", forA[forA.IndexOf(AheadRule, StringComparison.Ordinal)..]);
        Assert.DoesNotContain(EasierRule, forA);
        Assert.DoesNotContain(AheadRule, forB);
        Assert.Contains(EasierRule, forB);
        Assert.DoesNotContain(AheadRule, general);
        Assert.DoesNotContain(EasierRule, general);
        Assert.DoesNotContain(AheadRule, generalFromA);
        foreach (var prompt in new[] { forA, forB, general, generalFromA })
            Assert.Contains(WrongRule, prompt);
        // The card is named with prompt and solution, read from the preview (which asks this list backwards).
        Assert.Contains("tschüss = goodbye", general[general.IndexOf(WrongRule, StringComparison.Ordinal)..]);
    }

    /// <summary>
    /// B-1151: a card a child reported as wrongly translated is not drawn into the next exercise's word slice - the briefing
    /// names it as "do not reuse", so the builder must not also hand it over as a required word. The child who reported it
    /// and a run without any report differ: the unreported run still carries the word. Red if the builder slices the pool
    /// before the reports are read (the word returns in <c>WordPairs</c>).
    /// </summary>
    [Fact]
    public async Task Eine_gemeldete_Fehluebersetzung_kommt_nicht_in_die_Wortscheibe()
    {
        var unit = await UnitAsync("Scheibe");
        var withReport = await ChildAsync(unit.ExerciseId);
        await ReportAsync(withReport.Child, withReport.FeedbackUrl, 1, "WrongTranslation");
        var request = Request(unit, null) with { TypeKey = "Vocabulary", ItemCount = 2 };

        var briefing = await Builder.BuildAsync(request with { ChildId = withReport.ChildId });

        Assert.DoesNotContain(briefing.WordPairs, p => p.Word == "goodbye" || p.Word == "tschüss");
        Assert.Contains(briefing.WordPairs, p => p.Word == "hello");
        // Control: another unit whose card nobody reported still hands over both words.
        var clean = await UnitAsync("Scheibe-ohne");
        var unreported = await Builder.BuildAsync(Request(clean, null) with { TypeKey = "Vocabulary", ItemCount = 2 });
        Assert.Contains(unreported.WordPairs, p => p.Word == "goodbye" || p.Word == "tschüss");
    }

    /// <summary>
    /// AK 3: a report marked done still counts - it is experience, not open work. Red if only open reports are read.
    /// </summary>
    [Fact]
    public async Task Erledigte_Rueckmeldung_Zaehlt_Weiter()
    {
        var unit = await UnitAsync("Erledigt");
        var a = await ChildAsync(unit.ExerciseId);
        await ReportAsync(a.Child, a.FeedbackUrl, 0, "AheadOfClass");
        var supervisor = new SupervisorApi(Authenticated());
        var entry = Assert.Single(await supervisor.ListFeedbackAsync(childId: a.ChildId));
        await supervisor.UpdateFeedbackAsync(entry.Id, new UpdateFeedbackDto(FeedbackStatus.Done));

        Assert.Contains(AheadRule, (await Builder.BuildAsync(Request(unit, a.ChildId))).ToPromptText());
    }

    /// <summary>
    /// Without write permission on an exercise the creator's counts are closed (403); with a child, the supervisor's view of
    /// the account's own children stands in for the reasons that lie with the exercise. Without a child nothing stands in:
    /// the agent may not read supervisor views then. Red if the fallback is dropped (the child's run loses the rule), dropped
    /// under `--general`, or taken without a child.
    /// </summary>
    [Fact]
    public async Task Ohne_Schreibrecht_Liest_Der_Lauf_Mit_Kind_Die_Eigenen_Kinder()
    {
        var unit = await UnitAsync("Fremd");
        var a = await ChildAsync(unit.ExerciseId);
        await ReportAsync(a.Child, a.FeedbackUrl, 1, "WrongTranslation");
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            await db.ExerciseGrants.Where(g => g.ExerciseId == unit.ExerciseId && g.CreatorId == 1).ExecuteDeleteAsync();
        }

        var forA = (await Builder.BuildAsync(Request(unit, a.ChildId))).ToPromptText();
        Assert.Contains(WrongRule, forA);
        // The card in its stored orientation is what proves the fallback: the creator's path names it as the preview
        // check asks it ("tschüss = goodbye"), the supervisor's path as the card stands.
        Assert.Contains("goodbye = tschüss", forA);
        // `--general` with a child keeps the fallback: the reasons for everyone hold for every run (B-623 decision 2).
        Assert.Contains("goodbye = tschüss", (await Builder.BuildAsync(Request(unit, a.ChildId, general: true))).ToPromptText());
        Assert.DoesNotContain(WrongRule, (await Builder.BuildAsync(Request(unit, null))).ToPromptText());
    }

    /// <summary>
    /// AK 2: each reason becomes its rule, and a reason that was not reported brings none. Red if a reason's rule is
    /// missing from the mapping or a rule is written unconditionally.
    /// </summary>
    [Theory]
    [InlineData(FeedbackReason.AheadOfClass, "Nicht über den Stoff hinaus")]
    [InlineData(FeedbackReason.TooMuchAsked, "nur die Vokabel")]
    [InlineData(FeedbackReason.TooStrict, "wenig Akzent- und Buchstabenfallen")]
    [InlineData(FeedbackReason.WrongTranslation, "nicht wiederverwenden")]
    [InlineData(FeedbackReason.SeveralMeanings, "mehreren Bedeutungen")]
    [InlineData(FeedbackReason.TooHard, "etwas leichter")]
    [InlineData(FeedbackReason.TooEasy, "etwas anspruchsvoller")]
    [InlineData(FeedbackReason.Liked, "Gut angekommen")]
    public void Jeder_Grund_Wird_Seine_Regel(FeedbackReason reason, string rule)
    {
        var text = new FeedbackFacts([new FeedbackNote(reason, "Wörter", "hello = hallo", 1)]).ToPromptText();
        Assert.Contains(rule, text);
        foreach (var other in RuleTexts.Where(r => r != rule))
            Assert.DoesNotContain(other, text);
    }

    private static readonly string[] RuleTexts =
    [
        "Nicht über den Stoff hinaus", "nur die Vokabel", "wenig Akzent- und Buchstabenfallen", "nicht wiederverwenden",
        "mehreren Bedeutungen", "etwas leichter", "etwas anspruchsvoller", "Gut angekommen",
    ];

    /// <summary>
    /// AK 3: at most <see cref="FeedbackFacts.MaxNotes"/> cards are named, the most reported first; a reason whose cards
    /// all fall past the cut keeps its rule. Red without the cut (the sixteenth card named) or if the rule hangs on the
    /// named cards (the rare reason disappears).
    /// </summary>
    [Fact]
    public void Obergrenze_Haelt_Den_Prompt_Klein_Und_Behaelt_Jede_Regel()
    {
        var notes = Enumerable.Range(1, FeedbackFacts.MaxNotes + 1)
            .Select(i => new FeedbackNote(FeedbackReason.WrongTranslation, "Wörter", $"wort{i:00} = Wort", 100 - i))
            .Append(new FeedbackNote(FeedbackReason.TooStrict, "Wörter", "selten = rar", 1))
            .ToList();

        var text = new FeedbackFacts(notes).ToPromptText();

        Assert.Contains($"wort{FeedbackFacts.MaxNotes:00}", text);
        Assert.DoesNotContain($"wort{FeedbackFacts.MaxNotes + 1:00}", text);
        Assert.DoesNotContain("selten", text);
        Assert.Contains("- Wähle Antworten mit wenig Akzent- und Buchstabenfallen. Als zu streng bewertet gemeldet.", text);
    }

    /// <summary>
    /// AK 3, review finding: one card reported as several notes (two children, a report after a done one) takes one place
    /// under the cap, with the counts summed. Red without summing: the duplicate takes two places and the fifteenth distinct
    /// card falls out.
    /// </summary>
    [Fact]
    public void Eine_Karte_In_Mehreren_Zeilen_Belegt_Einen_Platz()
    {
        var notes = Enumerable.Range(1, FeedbackFacts.MaxNotes)
            .Select(i => new FeedbackNote(FeedbackReason.WrongTranslation, "Wörter", $"wort{i:00} = Wort", 100 - i))
            .Append(new FeedbackNote(FeedbackReason.WrongTranslation, "Wörter", "wort01 = Wort", 99))
            .ToList();

        var text = new FeedbackFacts(notes).ToPromptText();

        Assert.Contains($"wort{FeedbackFacts.MaxNotes:00}", text);
    }
}
