using System.Net.Http.Json;
using System.Text.Json;
using Pugling.Agent.Creator;
using Pugling.Agent.Creator.Briefing;
using Pugling.Client;

namespace Pugling.Api.Tests;

/// <summary>
/// B-4000: the mistakes a supervisor entered from a child's corrected class tests reach the AI creator's briefing - only for
/// that child, only from written tests of the unit's subject, spelling and content as separate rules, never "other".
/// </summary>
public class ClassTestBriefingTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private HttpClient Authenticated() =>
        factory.CreateDefaultClient(AuthHandler.Standalone(new PuglingClientOptions { BaseUrl = "http://localhost", AccountId = 1, Pin = "0000" }));

    private BriefingBuilder Builder => new(new CreatorApi(Authenticated()), new SupervisorApi(Authenticated()), new StudentApi(Authenticated()));

    private async Task<int> ChildAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        return await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Klausur-Kind"), pin = "4711" }));
    }

    private async Task<int> TestWithErrorsAsync(int childId, int? subjectId, string status, params (string Text, string Art)[] errors)
    {
        var father = await TestApi.AdultAsync(factory);
        var created = await father.PostAsJsonAsync("/api/v1/supervisor/class-tests",
            new { childId, subjectId, title = "Arbeit", scheduledDate = Today.AddDays(-3), status });
        Assert.True(created.IsSuccessStatusCode, await created.Content.ReadAsStringAsync());
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("klassenarbeit").GetProperty("id").GetInt32();
        foreach (var (text, art) in errors)
            Assert.True((await father.PostAsJsonAsync($"/api/v1/supervisor/class-tests/{id}/errors", new { text, art })).IsSuccessStatusCode);
        return id;
    }

    private async Task<(int SubjectId, int SeriesId, int UnitId)> UnitAsync()
    {
        var creator = new CreatorApi(Authenticated());
        var subject = await creator.CreateSubjectAsync(new CreateSubjectDto($"Klausurfehler {Guid.NewGuid():N}"));
        var series = await creator.CreateSeriesAsync(new CreateTextbookSeriesDto(
            $"Klausurfehler-Reihe {Guid.NewGuid():N}", null, subject.Name, subject.Id, null, null, null, null));
        var unit = await creator.CreateUnitAsync(series.Id, new CreateSeriesUnitDto("Unit 1", null, 1, null, null, null, null));
        return (subject.Id, series.Id, unit.Id);
    }

    private static GenerationRequest Request((int SubjectId, int SeriesId, int UnitId) u, int? childId, bool general = false) =>
        new(ChildId: childId, ProfileId: null, UnitId: null, General: general, SubjectId: u.SubjectId, SeriesId: u.SeriesId,
            SeriesUnitId: u.UnitId, TypeKey: "Cloze", Topic: null, ItemCount: 3, Words: [], UseWeakWords: false, SourceLang: "en",
            TargetLang: "de", RewardPoints: 10, Interests: [], DryRun: true, Strict: true);

    /// <summary>
    /// Spelling and content mistakes of a written test in the unit's subject become two rules; "other", a planned test and a
    /// written test of another subject stay out; `--general` and a run without a child carry nothing. Red if the subject filter,
    /// the written-only filter, the Other exclusion or the general cut is dropped (the named text then appears where it must not).
    /// </summary>
    [Fact]
    public async Task Fehler_Der_Arbeit_Kommen_Ins_Briefing_Nur_Fuer_Das_Kind_Im_Fach()
    {
        var unit = await UnitAsync();
        var childId = await ChildAsync();
        await TestWithErrorsAsync(childId, unit.SubjectId, "Written",
            ("Akzent bei é vergessen", "Spelling"), ("Passé composé nicht gewusst", "Content"), ("Zeit ging aus", "Other"));
        await TestWithErrorsAsync(childId, unit.SubjectId, "Planned", ("GEPLANTER-FEHLER", "Spelling"));
        await TestWithErrorsAsync(childId, null, "Written", ("OHNE-FACH-FEHLER", "Spelling"));

        var forChild = (await Builder.BuildAsync(Request(unit, childId))).ToPromptText();
        var general = (await Builder.BuildAsync(Request(unit, childId, general: true))).ToPromptText();
        var noChild = (await Builder.BuildAsync(Request(unit, null))).ToPromptText();

        Assert.Contains("Schreibfallen gezielt üben", forChild);
        Assert.Contains("Akzent bei é vergessen", forChild);
        Assert.Contains("Diesen Stoff wiederholen", forChild);
        Assert.Contains("Passé composé nicht gewusst", forChild);
        Assert.DoesNotContain("Zeit ging aus", forChild);
        Assert.DoesNotContain("GEPLANTER-FEHLER", forChild);
        Assert.DoesNotContain("OHNE-FACH-FEHLER", forChild);
        foreach (var prompt in new[] { general, noChild })
            Assert.DoesNotContain("Fehler aus den letzten Klassenarbeiten", prompt);
    }

    /// <summary>The rule text is bounded and stable: more than the cap is cut, duplicates collapse. Red if the cap or Distinct goes.</summary>
    [Fact]
    public void Faktenblock_Ist_Begrenzt_Und_Ohne_Dubletten()
    {
        var many = Enumerable.Range(0, 40).Select(i => new ClassTestMistake(Pugling.Contracts.KlassenarbeitFehlerArt.Spelling, $"F{i:00}", null))
            .Append(new ClassTestMistake(Pugling.Contracts.KlassenarbeitFehlerArt.Spelling, "F00", null)).ToList();
        var text = new ClassTestFacts(many).ToPromptText();
        Assert.Contains("F14", text);
        Assert.DoesNotContain("F15", text);
        Assert.Equal(1, text.Split("F00").Length - 1);
        Assert.Equal("", ClassTestFacts.None.ToPromptText());
    }
}
