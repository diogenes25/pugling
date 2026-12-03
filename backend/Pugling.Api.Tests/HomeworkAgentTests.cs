using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Pugling.Agent.Creator;
using Pugling.Agent.Creator.Briefing;
using Pugling.Agent.Creator.Drafting;
using Pugling.Client;

namespace Pugling.Api.Tests;

/// <summary>
/// B-656: the AI Creator reads a child's WebUntis homework (<c>homework</c>) and turns one into an exercise
/// (<c>create --homework</c>). WebUntis is <see cref="FakeWebUntisConnector"/>, the model a <see cref="FakeChatClient"/>; the
/// prompt the model would get is read off the fake's history.
/// </summary>
public class HomeworkAgentTests(SchoolWebAppFactory host) : IClassFixture<SchoolWebAppFactory>
{
    private const int StudentId = 4711;
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Now);

    private readonly FakeWebUntisConnector _fake = host.Fake.Reset();

    // Account 1 = the seeded father: creator and supervisor in one, as the agent runs at home.
    private HttpClient Authenticated() =>
        host.CreateDefaultClient(AuthHandler.Standalone(new PuglingClientOptions
        {
            BaseUrl = "http://localhost",
            AccountId = 1,
            Pin = "0000",
        }));

    private const string VocabularyJson = """
        {"title":"Hausaufgabe","items":[
          {"front":"the horse","back":"das Pferd","hint":null},
          {"front":"the sheep","back":"das Schaf","hint":null},
          {"front":"the goat","back":"die Ziege","hint":null},
          {"front":"the cow","back":"die Kuh","hint":null},
          {"front":"the pig","back":"das Schwein","hint":null}]}
        """;

    private (AgentCommands Commands, FakeChatClient Chat, CreatorApi Creator, SupervisorApi Supervisor) Agent()
    {
        var creator = new CreatorApi(Authenticated());
        var supervisor = new SupervisorApi(Authenticated());
        var chat = new FakeChatClient(VocabularyJson, VocabularyJson);
        var options = Options.Create(new AgentOptions { RepairAttempts = 1 });
        IExerciseStrategy[] strategies =
        [
            new VocabularyStrategy(chat, creator, options, NullLogger<VocabularyStrategy>.Instance),
            new ClozeStrategy(chat, creator, options, NullLogger<ClozeStrategy>.Instance),
        ];
        var pipeline = new CreatorPipeline(new BriefingBuilder(creator, supervisor, new StudentApi(Authenticated())), strategies);
        var commands = new AgentCommands(creator, supervisor, pipeline, new ExamPlanner(pipeline, creator, supervisor),
            new PlanPlanner(pipeline, supervisor), null!, null!, new PlanAssigner(creator, supervisor));
        return (commands, chat, creator, supervisor);
    }

    /// <summary>A subject with one series and unit; the unit's label names the subject, so the prompt shows which was taken.</summary>
    private static async Task<(SubjectResponse Subject, int SeriesId, int UnitId)> BookShelfAsync(CreatorApi creator, string name)
    {
        var subject = await creator.CreateSubjectAsync(new CreateSubjectDto($"{name} {Guid.NewGuid():N}"));
        var series = await creator.CreateSeriesAsync(new CreateTextbookSeriesDto(
            $"Reihe {subject.Name}", null, subject.Name, subject.Id, null, null, null, null));
        var unit = await creator.CreateUnitAsync(series.Id, new CreateSeriesUnitDto($"Unit {subject.Name}", null, 1, null, null, null, null));
        return (subject, series.Id, unit.Id);
    }

    /// <summary>A fresh child of the father with a WebUntis access and a book on each given shelf, in that order.</summary>
    private async Task<int> SchoolChildAsync(SupervisorApi supervisor, params (int SubjectId, int SeriesId, int UnitId)[] books)
    {
        var child = await supervisor.CreateChildAsync(new CreateChildDto(TestApi.UniqueName("Hausaufgabenkind"), null, 6, null, "1357"));
        foreach (var (subjectId, seriesId, unitId) in books)
            await supervisor.CreateTextbookAsync(child.Id,
                new CreateTextbookDto("Buch", null, subjectId, null, null, null, null, SeriesId: seriesId, CurrentUnitId: unitId));
        await supervisor.SetSchoolAccountAsync(child.Id, Access("Pw-1234"));
        return child.Id;
    }

    private static SetSchoolAccountDto Access(string? password, int studentId = StudentId) =>
        new("nessa.webuntis.com", "test-gymnasium", "eltern.test", password, studentId);

    private static WebUntisHomework Hw(long id, string subject, string text, DateOnly due, bool completed = false,
        string teacher = "Frau Muster", string? remark = null) =>
        new(id, subject, teacher, due.AddDays(-3), due, text, remark, completed, [StudentId]);

    private static string Prompt(FakeChatClient chat) =>
        string.Join("\n", chat.History.SelectMany(h => h.Messages).Select(m => m.Text));

    private static async Task<string> ConsoleOfAsync(Func<Task> run)
    {
        // Console is process-wide; other tests may write into the capture, so the assertions use unique texts only.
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
    /// B-1241: the school access round trip through <c>Pugling.Client</c> alone - read, set, change without a password, delete. Red
    /// if a method hits a wrong route or verb: the second read would still see the old access, the change would not keep the
    /// password, or the second delete would not answer <c>not_found</c>.
    /// </summary>
    [Fact]
    public async Task Client_Liest_Setzt_Aendert_Und_Loescht_Den_Schulzugang()
    {
        var supervisor = new SupervisorApi(Authenticated());
        var child = await supervisor.CreateChildAsync(new CreateChildDto(TestApi.UniqueName("Zugangskind"), null, 6, null, "1357"));

        Assert.False((await supervisor.GetSchoolAccountAsync(child.Id)).Configured);

        var set = await supervisor.SetSchoolAccountAsync(child.Id, Access("Client-Pw-31"));
        Assert.True(set.Configured);
        Assert.Equal("eltern.test", set.UserName);
        Assert.Equal(StudentId, set.StudentId);

        // A change without a password keeps the stored one: the next fetch still logs in with it.
        Assert.Equal(815, (await supervisor.SetSchoolAccountAsync(child.Id, Access(null, studentId: 815))).StudentId);
        var read = await supervisor.GetSchoolAccountAsync(child.Id);
        Assert.True(read.Configured);
        Assert.Equal(815, read.StudentId);
        _fake.Next = (_, _, _) => [];
        await supervisor.GetSchoolHomeworkAsync(child.Id);
        Assert.Equal("Client-Pw-31", _fake.LastLogin!.Password);

        await supervisor.DeleteSchoolAccountAsync(child.Id);
        Assert.False((await supervisor.GetSchoolAccountAsync(child.Id)).Configured);
        var again = await Assert.ThrowsAsync<PuglingApiException>(() => supervisor.DeleteSchoolAccountAsync(child.Id));
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        Assert.Equal("not_found", again.Code);
    }

    /// <summary>
    /// AK 1: <c>homework</c> lists the open homework - a missed one with its mark, a ticked-off one not at all - with the id
    /// <c>create --homework</c> takes. Red if the verb is removed (unknown command) or the completed filter is dropped.
    /// </summary>
    [Fact]
    public async Task Homework_Listet_Offene_Mit_Verpasst_Marke_Ohne_Erledigte()
    {
        var (commands, _, creator, supervisor) = Agent();
        var shelf = await BookShelfAsync(creator, "Englisch-Liste");
        var childId = await SchoolChildAsync(supervisor, (shelf.Subject.Id, shelf.SeriesId, shelf.UnitId));
        var tag = Guid.NewGuid().ToString("N")[..8];
        _fake.Next = (_, _, _) =>
        [
            Hw(9101, shelf.Subject.Name, $"offen-{tag}", Today.AddDays(2)),
            Hw(9102, shelf.Subject.Name, $"verpasst-{tag}", Today.AddDays(-2)),
            Hw(9103, shelf.Subject.Name, $"erledigt-{tag}", Today.AddDays(1), completed: true),
        ];

        var output = await ConsoleOfAsync(() => commands.RunAsync(
            CommandLine.Parse(["homework", "--child", childId.ToString()]), CancellationToken.None));

        var lines = output.Split('\n');
        Assert.Contains(lines, l => l.Contains("[    9101]", StringComparison.Ordinal) && l.Contains($"offen-{tag}", StringComparison.Ordinal)
                                    && !l.Contains("verpasst ", StringComparison.Ordinal));
        Assert.Contains(lines, l => l.Contains($"verpasst-{tag}", StringComparison.Ordinal) && l.Contains("  verpasst ", StringComparison.Ordinal));
        Assert.DoesNotContain($"erledigt-{tag}", output, StringComparison.Ordinal);
        // Decision 11: two weeks back to a month ahead.
        Assert.Equal(Today.AddDays(-14), _fake.LastFrom);
        Assert.Equal(Today.AddDays(30), _fake.LastTo);
    }

    /// <summary>
    /// AK 2 and 5: <c>create --homework</c> files the exercise in the child's book of the homework's subject - not in its
    /// first book - and the model gets text and remark as the topic, without the teacher's name. Red if <c>--homework</c>
    /// is ignored (no topic), if the series comes from the child's first book, or if the teacher goes into the topic.
    /// </summary>
    [Fact]
    public async Task Create_Homework_Nimmt_Buch_Im_Fach_Der_Aufgabe_Und_Text_Als_Thema()
    {
        var (commands, chat, creator, supervisor) = Agent();
        var other = await BookShelfAsync(creator, "Latein-Erstbuch");
        var shelf = await BookShelfAsync(creator, "Englisch-Hausaufgabe");
        // The other subject's book comes first: guessing "the child's first book" would land there.
        var childId = await SchoolChildAsync(supervisor, (other.Subject.Id, other.SeriesId, other.UnitId),
            (shelf.Subject.Id, shelf.SeriesId, shelf.UnitId));
        var teacher = $"Herr Lehrkraft-{Guid.NewGuid():N}";
        _fake.Next = (_, _, _) =>
            [Hw(9201, shelf.Subject.Name, "Vokabeln Unit 2 lernen: animals", Today.AddDays(1), teacher: teacher, remark: "auch die Aussprache")];

        var exit = await commands.RunAsync(CommandLine.Parse(
            ["create", "--type", "Vocabulary", "--child", childId.ToString(), "--homework", "9201", "--count", "5", "--dry-run"]), CancellationToken.None);

        Assert.Equal(0, exit);
        var prompt = Prompt(chat);
        Assert.Contains($"- Fach: {shelf.Subject.Name}", prompt, StringComparison.Ordinal);
        Assert.Contains($"- Unit: Unit {shelf.Subject.Name}", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain(other.Subject.Name, prompt, StringComparison.Ordinal);
        Assert.Contains("- Thema: Hausaufgabe: Vokabeln Unit 2 lernen: animals (Bemerkung: auch die Aussprache)", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain(teacher, prompt, StringComparison.Ordinal);
    }

    /// <summary>
    /// Decision 13: two books in the homework's subject are a choice the agent does not make. Red if the first of them is
    /// taken instead of the usage error.
    /// </summary>
    [Fact]
    public async Task Create_Homework_Mit_Zwei_Buechern_Im_Fach_Ist_Bedienfehler()
    {
        var (commands, chat, creator, supervisor) = Agent();
        var shelf = await BookShelfAsync(creator, "Englisch-Doppel");
        var second = await creator.CreateSeriesAsync(new CreateTextbookSeriesDto(
            $"Zweitreihe {shelf.Subject.Name}", null, shelf.Subject.Name, shelf.Subject.Id, null, null, null, null));
        var secondUnit = await creator.CreateUnitAsync(second.Id, new CreateSeriesUnitDto("Unit 1", null, 1, null, null, null, null));
        var childId = await SchoolChildAsync(supervisor, (shelf.Subject.Id, shelf.SeriesId, shelf.UnitId),
            (shelf.Subject.Id, second.Id, secondUnit.Id));
        _fake.Next = (_, _, _) => [Hw(9301, shelf.Subject.Name, "Text", Today.AddDays(1))];

        var error = await Assert.ThrowsAsync<AgentUsageException>(() => commands.RunAsync(CommandLine.Parse(
            ["create", "--type", "Vocabulary", "--child", childId.ToString(), "--homework", "9301"]), CancellationToken.None));

        Assert.Contains("--series", error.Message, StringComparison.Ordinal);
        Assert.Contains(second.Id.ToString(), error.Message, StringComparison.Ordinal);
        Assert.Equal(0, chat.Calls);
    }

    /// <summary>
    /// AK 3: a homework whose WebUntis subject has no Pugling subject ends before any model call. Red if the check is
    /// dropped (the exercise would land in a guessed series).
    /// </summary>
    [Fact]
    public async Task Create_Homework_Ohne_Fach_Bricht_Vor_Dem_Modell_Ab()
    {
        var (commands, chat, creator, supervisor) = Agent();
        var shelf = await BookShelfAsync(creator, "Englisch-Ohne-Fach");
        var childId = await SchoolChildAsync(supervisor, (shelf.Subject.Id, shelf.SeriesId, shelf.UnitId));
        var kunst = $"Kunst {Guid.NewGuid():N}";
        _fake.Next = (_, _, _) => [Hw(9401, kunst, "Bild malen", Today.AddDays(1))];

        var error = await Assert.ThrowsAsync<AgentUsageException>(() => commands.RunAsync(CommandLine.Parse(
            ["create", "--type", "Vocabulary", "--child", childId.ToString(), "--homework", "9401"]), CancellationToken.None));

        Assert.Contains("kein Pugling-Fach", error.Message, StringComparison.Ordinal);
        Assert.Equal(0, chat.Calls);

        // The advised step lifts this lock: with a subject of that name (other case) the homework has a subject, and the
        // next lock is the missing book in it - the subject one is gone.
        await creator.CreateSubjectAsync(new CreateSubjectDto(kunst.ToUpperInvariant()));
        var next = await Assert.ThrowsAsync<AgentUsageException>(() => commands.RunAsync(CommandLine.Parse(
            ["create", "--type", "Vocabulary", "--child", childId.ToString(), "--homework", "9401"]), CancellationToken.None));
        Assert.DoesNotContain("kein Pugling-Fach", next.Message, StringComparison.Ordinal);
        Assert.Contains("kein Lehrbuch", next.Message, StringComparison.Ordinal);
        Assert.Equal(0, chat.Calls);
    }

    /// <summary>
    /// Decision 13, the "none" branch: the child has no book in the homework's subject. Red if the branch picks another
    /// book or the catalog's first series instead of the usage error.
    /// </summary>
    [Fact]
    public async Task Create_Homework_Ohne_Buch_Im_Fach_Ist_Bedienfehler()
    {
        var (commands, chat, creator, supervisor) = Agent();
        var other = await BookShelfAsync(creator, "Latein-Einziges-Buch");
        var homeworkSubject = await creator.CreateSubjectAsync(new CreateSubjectDto($"Englisch-Ohne-Buch {Guid.NewGuid():N}"));
        var childId = await SchoolChildAsync(supervisor, (other.Subject.Id, other.SeriesId, other.UnitId));
        _fake.Next = (_, _, _) => [Hw(9601, homeworkSubject.Name, "Text", Today.AddDays(1))];

        var error = await Assert.ThrowsAsync<AgentUsageException>(() => commands.RunAsync(CommandLine.Parse(
            ["create", "--type", "Vocabulary", "--child", childId.ToString(), "--homework", "9601"]), CancellationToken.None));

        Assert.Contains("kein Lehrbuch", error.Message, StringComparison.Ordinal);
        Assert.Contains("--series", error.Message, StringComparison.Ordinal);
        Assert.Equal(0, chat.Calls);
    }

    /// <summary>
    /// Decision 13 through the profile: a named profile bound to one of two books in the subject settles the choice; one
    /// bound to a book of another subject is a usage error naming the profile, before any model call and without blaming
    /// a --series nobody typed. Red if the homework's book ignores the profile's series (the two-books error comes instead)
    /// or if the misfit reaches the briefing (whose message names --series).
    /// </summary>
    [Fact]
    public async Task Create_Homework_Mit_Profil_Nimmt_Dessen_Reihe_Oder_Nennt_Den_Widerspruch()
    {
        var (commands, chat, creator, supervisor) = Agent();
        var shelf = await BookShelfAsync(creator, "Englisch-Profil");
        var second = await creator.CreateSeriesAsync(new CreateTextbookSeriesDto(
            $"Zweitreihe {shelf.Subject.Name}", null, shelf.Subject.Name, shelf.Subject.Id, null, null, null, null));
        var secondUnit = await creator.CreateUnitAsync(second.Id,
            new CreateSeriesUnitDto($"Unit Zweit {shelf.Subject.Name}", null, 1, null, null, null, null));
        var other = await BookShelfAsync(creator, "Latein-Profil");
        var childId = await SchoolChildAsync(supervisor, (shelf.Subject.Id, shelf.SeriesId, shelf.UnitId),
            (shelf.Subject.Id, second.Id, secondUnit.Id));
        var onSecond = await creator.CreateProfileAsync(new CreateCreatorProfileDto(TestApi.UniqueName("Profil Zweitbuch"), null,
            shelf.Subject.Id, null, null, null, second.Id, null, null, null, null, null, true));
        var onOther = await creator.CreateProfileAsync(new CreateCreatorProfileDto(TestApi.UniqueName("Profil Latein"), null,
            other.Subject.Id, null, null, null, other.SeriesId, null, null, null, null, null, true));
        _fake.Next = (_, _, _) => [Hw(9701, shelf.Subject.Name, "Text", Today.AddDays(1))];
        var create = new[] { "create", "--type", "Vocabulary", "--child", childId.ToString(), "--homework", "9701", "--count", "5", "--dry-run" };

        var exit = await commands.RunAsync(CommandLine.Parse([.. create, "--profile", onSecond.Id.ToString()]), CancellationToken.None);
        Assert.Equal(0, exit);
        Assert.Contains($"- Unit: Unit Zweit {shelf.Subject.Name}", Prompt(chat), StringComparison.Ordinal);

        var calls = chat.Calls;
        var error = await Assert.ThrowsAsync<AgentUsageException>(() => commands.RunAsync(
            CommandLine.Parse([.. create, "--profile", onOther.Id.ToString()]), CancellationToken.None));
        Assert.Contains($"Creator-Profil {onOther.Id}", error.Message, StringComparison.Ordinal);
        Assert.Contains("lass --profile weg", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("--series", error.Message, StringComparison.Ordinal);
        Assert.Equal(calls, chat.Calls);
    }

    /// <summary>
    /// <c>plan</c> and <c>exam</c> refuse <c>--homework</c> before any model call: one homework is one exercise's material.
    /// Red if a bundle verb takes it silently (it would build a plan or class test from the homework text).
    /// </summary>
    [Theory]
    [InlineData("plan")]
    [InlineData("exam")]
    public async Task Buendel_Verben_Lehnen_Homework_Ab(string verb)
    {
        var (commands, chat, creator, supervisor) = Agent();
        var shelf = await BookShelfAsync(creator, $"Englisch-Buendel-{verb}");
        var childId = await SchoolChildAsync(supervisor, (shelf.Subject.Id, shelf.SeriesId, shelf.UnitId));
        _fake.Next = (_, _, _) => [Hw(9801, shelf.Subject.Name, "Text", Today.AddDays(1))];

        var error = await Assert.ThrowsAsync<AgentUsageException>(() => commands.RunAsync(CommandLine.Parse(
            [verb, "--child", childId.ToString(), "--homework", "9801"]), CancellationToken.None));

        Assert.Contains($"nicht bei {verb}", error.Message, StringComparison.Ordinal);
        Assert.Equal(0, chat.Calls);
    }

    /// <summary>
    /// Decision 11's override: <c>--from</c>/<c>--to</c> replace the default period, and a period ending before it starts is
    /// a usage error. Red if the options are ignored or the order check goes.
    /// </summary>
    [Fact]
    public async Task Homework_Zeitraum_Laesst_Sich_Ueberschreiben()
    {
        var (commands, _, creator, supervisor) = Agent();
        var shelf = await BookShelfAsync(creator, "Englisch-Zeitraum");
        var childId = await SchoolChildAsync(supervisor, (shelf.Subject.Id, shelf.SeriesId, shelf.UnitId));

        await ConsoleOfAsync(() => commands.RunAsync(CommandLine.Parse(
            ["homework", "--child", childId.ToString(), "--from", "2026-09-01", "--to", "2026-09-30"]), CancellationToken.None));
        Assert.Equal(new DateOnly(2026, 9, 1), _fake.LastFrom);
        Assert.Equal(new DateOnly(2026, 9, 30), _fake.LastTo);

        await Assert.ThrowsAsync<AgentUsageException>(() => commands.RunAsync(CommandLine.Parse(
            ["homework", "--child", childId.ToString(), "--from", "2026-10-01", "--to", "2026-09-30"]), CancellationToken.None));
    }

    /// <summary>
    /// AK 4: an unknown id, <c>--homework</c> with <c>--topic</c> or <c>--words</c>, and <c>--homework</c> without
    /// <c>--child</c> are usage errors with no model call. Red if a branch is dropped (another exception or an exercise
    /// without the homework's topic).
    /// </summary>
    [Theory]
    [InlineData("unbekannt")]
    [InlineData("topic")]
    [InlineData("words")]
    [InlineData("ohne-kind")]
    public async Task Create_Homework_Bedienfehler(string fall)
    {
        var (commands, chat, creator, supervisor) = Agent();
        var shelf = await BookShelfAsync(creator, $"Englisch-Bedienfehler-{fall}");
        var childId = await SchoolChildAsync(supervisor, (shelf.Subject.Id, shelf.SeriesId, shelf.UnitId));
        _fake.Next = (_, _, _) => [Hw(9501, shelf.Subject.Name, "Text", Today.AddDays(1))];
        string[] args = fall switch
        {
            "unbekannt" => ["create", "--type", "Vocabulary", "--child", childId.ToString(), "--homework", "9599"],
            "topic" => ["create", "--type", "Vocabulary", "--child", childId.ToString(), "--homework", "9501", "--topic", "Tiere"],
            "words" => ["create", "--type", "Vocabulary", "--child", childId.ToString(), "--homework", "9501", "--words", "horse"],
            _ => ["create", "--type", "Vocabulary", "--series", shelf.SeriesId.ToString(), "--homework", "9501", "--profile", "1"],
        };

        var error = await Assert.ThrowsAsync<AgentUsageException>(() => commands.RunAsync(CommandLine.Parse(args), CancellationToken.None));

        Assert.Contains(fall == "unbekannt" ? "9599" : "--homework", error.Message, StringComparison.Ordinal);
        Assert.Equal(0, chat.Calls);
    }

    /// <summary>
    /// AK 6: a refused school login comes out of the verb as the API's error with its code, which <c>Program</c> prints as one
    /// readable line - not swallowed, not repacked. Red if <c>homework</c> catches the exception.
    /// </summary>
    [Theory]
    [InlineData(SchoolConnectorFailure.LoginFailed, "school_login_failed")]
    [InlineData(SchoolConnectorFailure.Unreachable, "school_unreachable")]
    public async Task Homework_Schulfehler_Kommt_Als_Api_Fehler_Mit_Code(SchoolConnectorFailure failure, string code)
    {
        var (commands, _, creator, supervisor) = Agent();
        var shelf = await BookShelfAsync(creator, $"Englisch-Schulfehler-{code}");
        var childId = await SchoolChildAsync(supervisor, (shelf.Subject.Id, shelf.SeriesId, shelf.UnitId));
        _fake.Next = (_, _, _) => throw new SchoolConnectorException(failure, "nope");

        var error = await Assert.ThrowsAsync<PuglingApiException>(() => commands.RunAsync(
            CommandLine.Parse(["homework", "--child", childId.ToString()]), CancellationToken.None));

        Assert.Equal(code, error.Code);
    }
}
