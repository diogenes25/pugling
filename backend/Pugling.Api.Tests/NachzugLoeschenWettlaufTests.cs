using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1712: the child's login pulls a granted exercise into a started class-test duty (B-947) while the father deletes that
/// exercise. An exercise that is in the bundle only through a tag does not block its delete, so the pull-in has to read its
/// candidates under the write lock the delete takes - read before it, the new position met the foreign key, a 500 at the
/// child's login. <see cref="DeleteInWriteWindow"/> starts the delete right after the pull-in read its candidates, so the
/// interleaving is fixed rather than left to chance.
/// </summary>
public class NachzugLoeschenWettlaufTests : IClassFixture<PuglingWebAppFactory>
{
    private static readonly DateTimeOffset Start = new(2030, 6, 3, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly D = DateOnly.FromDateTime(Start.UtcDateTime);

    private readonly PuglingWebAppFactory factory;

    public NachzugLoeschenWettlaufTests(PuglingWebAppFactory factory)
    {
        this.factory = factory;
        factory.Clock.FreezeAt(Start);
    }

    private void Db(Action<PuglingDbContext> act)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        act(db);
        db.SaveChanges();
    }

    private T Read<T>(Func<PuglingDbContext, T> read)
    {
        using var scope = factory.Services.CreateScope();
        return read(scope.ServiceProvider.GetRequiredService<PuglingDbContext>());
    }

    /// <summary>Leaves only an owner grant to <paramref name="creatorId"/> on the exercise, not public.</summary>
    private void GrantOnly(int exerciseId, int creatorId) => Db(db =>
    {
        db.Exercises.Single(e => e.Id == exerciseId).ExecutePublic = false;
        db.ExerciseGrants.RemoveRange(db.ExerciseGrants.Where(g => g.ExerciseId == exerciseId));
        db.ExerciseGrants.Add(new ExerciseGrant { ExerciseId = exerciseId, CreatorId = creatorId, Permission = GrantPermission.Owner });
    });

    /// <summary>
    /// The login answers 200 and the delete 409 <c>exercise_in_use</c>, the pulled-in position stands. Red when the pull-in
    /// reads its candidates before it takes the write lock: the delete then runs through (204) and the login is a 500.
    /// </summary>
    [Fact]
    public async Task Nachzug_Beim_Login_Neben_Uebung_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var pin = "7" + Random.Shared.Next(100, 999);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Nachzug-Kind"), pin }));
        var subjectId = await TestApi.DefaultSubjectIdAsync(father);
        var planId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/study-plans",
            new { childId, title = "Englisch-Plan", subjectId, durationDays = 60 }));
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId);
        var vocabulary = $"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/vocabulary";
        var fatherId = Read(db => db.SupervisorLinks.Where(l => l.StudentId == childId).Select(l => l.SupervisorId).First());
        var stranger = Read(db =>
        {
            var a = new Adult { Name = TestApi.UniqueName("Fremd") };
            db.Adults.Add(a);
            db.SaveChanges();
            return a.Id;
        });

        async Task<int> ExerciseAsync() => await TestApi.IdAsync(await father.PostAsJsonAsync(vocabulary, new
        {
            title = TestApi.UniqueName("Nachzug-Wettlauf"),
            orderIndex = 1,
            rewardPoints = 10,
            config = new
            {
                direction = "front-to-back",
                sourceLang = "en",
                targetLang = "de",
                items = new[] { new { front = "word-" + Guid.NewGuid().ToString("N")[..8], back = "Wort" } },
            },
        }));

        // A started test whose start left the tagged exercise out for lack of a grant (the B-947 snapshot).
        var offen = await ExerciseAsync();
        var tagged = await ExerciseAsync();
        var tagId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/tags",
            new { childId, name = TestApi.UniqueName("Nachzug") }));
        (await father.PostAsJsonAsync($"/api/v1/creator/tags/{tagId}/exercises", new { exerciseIds = new[] { tagged } }))
            .EnsureSuccessStatusCode();
        GrantOnly(tagged, stranger);
        // Inside the window: the create starts the duty at once and leaves the tagged exercise out.
        var created = await father.PostAsJsonAsync("/api/v1/supervisor/class-tests", new
        {
            childId,
            title = TestApi.UniqueName("Nachzug-Arbeit"),
            scheduledDate = D.AddDays(5).ToString("yyyy-MM-dd"),
            subjectId,
            exerciseIds = new[] { offen },
            tagIds = new[] { tagId },
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var arbeit = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("klassenarbeit").GetProperty("id").GetInt32();
        Assert.Equal([tagged], Read(db => db.Klassenarbeiten.Single(a => a.Id == arbeit).PrepLeftOutExerciseIds));

        // The grant arrives: the next login pulls the exercise in, and the father deletes it while the pull-in reads.
        GrantOnly(tagged, fatherId);
        // The check is the pull-in's candidate read: the one query that loads the exercises with their prerequisites and grants.
        var deleter = new DeleteInWriteWindow(
            c => c.CommandText.Contains("ExerciseGrants", StringComparison.Ordinal)
                && c.CommandText.Contains("BuildTargetExerciseId", StringComparison.Ordinal),
            () => father.DeleteAsync($"{vocabulary}/{tagged}"));
        using var host = factory.WithWebHostBuilder(b =>
            b.ConfigureServices(s => s.ConfigureDbContext<PuglingDbContext>(o => o.AddInterceptors(deleter))));
        // The client first: the host's start-up runs its own commands, and the window must open only for the login.
        var client = host.CreateClient();
        deleter.Armed = true;
        var login = await client.PostAsJsonAsync("/api/v1/auth/child", new { childId, pin });
        Assert.NotNull(deleter.Deleting);
        var deleted = await deleter.Deleting!;

        Assert.True(login.StatusCode == HttpStatusCode.OK, $"login {login.StatusCode}: {await login.Content.ReadAsStringAsync()}");
        Assert.True(deleted.StatusCode == HttpStatusCode.Conflict, $"{deleted.StatusCode}: {await deleted.Content.ReadAsStringAsync()}");
        Assert.Equal("exercise_in_use", (await deleted.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        Assert.True(Read(db => db.PlanPositions.Any(p => p.StudyPlanId == planId && p.ExerciseId == tagged)));
    }
}
