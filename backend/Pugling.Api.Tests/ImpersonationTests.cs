using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1442 "view as child": a supervisor takes a one-hour token with the student role and plays the child's exercises and
/// tests exactly as the child would - and the child's world stays untouched (coins, learning state, goal, attempts,
/// missions, box). Own fixture, because the cases freeze the shared test clock.
/// </summary>
public class ImpersonationTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private sealed record Setup(HttpClient Father, HttpClient Child, HttpClient View, int PlanId, int PositionId);

    private static readonly (string, string)[] Words = [("house", "Haus"), ("tree", "Baum"), ("dog", "Hund")];

    private static readonly JsonSerializerOptions SnapshotJson = new() { ReferenceHandler = ReferenceHandler.IgnoreCycles };

    /// <summary>
    /// AK 2: the token is a login of the child - role Student, id of the child - and reads the child's surface. Red when
    /// the endpoint is missing or issues a token the student endpoints refuse.
    /// </summary>
    [Fact]
    public async Task Supervisor_Bekommt_Ein_Token_Mit_Der_Sicht_Des_Kindes()
    {
        var father = await TestApi.AdultAsync(factory);

        var res = await father.PostAsJsonAsync("/api/v1/supervisor/children/1/impersonation", new { });

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var login = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Student", login.GetProperty("role").GetString());
        Assert.Equal(1, login.GetProperty("id").GetInt32());
        var expires = login.GetProperty("expiresAt").GetDateTime();
        Assert.InRange(expires - DateTime.UtcNow, TimeSpan.FromMinutes(55), TimeSpan.FromMinutes(61));
        var view = WithToken(login.GetProperty("token").GetString()!);
        Assert.Equal(HttpStatusCode.OK, (await view.GetAsync("/api/v1/student/children/1/today")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await view.GetAsync("/api/v1/student/me/points")).StatusCode);
    }

    /// <summary>
    /// AK 2: nobody but a supervisor of the child gets the view - a foreign child answers 404 like every child-scoped
    /// endpoint, a teacher account (Creator only) and the child itself 403. Red when the role gate or the ownership
    /// filter is missing.
    /// </summary>
    [Fact]
    public async Task Nur_Ein_Betreuer_Des_Kindes_Bekommt_Die_Ansicht()
    {
        var father = await TestApi.AdultAsync(factory);
        int foreignChild;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var child = new Child { Name = "Fremdes Kind" };
            db.Children.Add(child);
            db.SaveChanges();
            foreignChild = child.Id;
        }
        var teacher = await NewTeacherAsync();
        var child1 = await TestApi.ChildAsync(factory);

        Assert.Equal(HttpStatusCode.NotFound,
            (await father.PostAsJsonAsync($"/api/v1/supervisor/children/{foreignChild}/impersonation", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await teacher.PostAsJsonAsync("/api/v1/supervisor/children/1/impersonation", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await child1.PostAsJsonAsync("/api/v1/supervisor/children/1/impersonation", new { })).StatusCode);
    }

    /// <summary>
    /// AK 4 and 5: a whole practice round - a new word right, a known word wrong, a word never introduced - ends without
    /// any trace in the child's world, while the answer reports the coins the child would have got. Red when the wall
    /// lets a booking through (coins, box, due date, introduction, new-word bonus, cross-plan learning state), when the
    /// end of the round runs the evaluations, or when the round becomes visible to the child's readers.
    /// </summary>
    [Fact]
    public async Task Uebungsrunde_In_Der_Ansicht_Hinterlaesst_Beim_Kind_Nichts()
    {
        var s = await SetupAsync();
        var before = Snapshot(s);

        var session = await TestApi.StartPositionSessionAsync(s.View, s.PlanId, s.PositionId);
        var hit = await ReviewAsync(s.View, s, session, 0, "house");
        await ReviewAsync(s.View, s, session, 1, "falsch");
        var end = await s.View.PostAsJsonAsync($"{TestApi.PracticeBase(s.PlanId, s.PositionId)}/{session}/end", new { });
        Assert.True(end.IsSuccessStatusCode, await end.Content.ReadAsStringAsync());

        Assert.True(hit.GetProperty("wasCorrect").GetBoolean());
        Assert.True(hit.GetProperty("awarded").GetInt32() > 0, "The view must report the coins the child would have got.");
        Assert.Equal(before, Snapshot(s));
        Assert.Equal(1, Runs(s, impersonated: true).sessions);
    }

    /// <summary>
    /// AK 4: a final test played to the end in the view - all answers right, so the child would pass and earn its goal -
    /// books nothing and leaves the child's attempts of the day untouched. Red when the submit records the cross-plan
    /// learning state, runs the goal evaluation, or the attempt counts as one of the child's.
    /// </summary>
    [Fact]
    public async Task Test_In_Der_Ansicht_Hinterlaesst_Beim_Kind_Nichts()
    {
        var s = await SetupAsync();
        var before = Snapshot(s);
        var baseUrl = TestsBase(s);

        var attemptId = await TestApi.IdWithKeyAsync(await s.View.PostAsJsonAsync(baseUrl, new { }), "attemptId");
        var submit = await s.View.PostAsJsonAsync($"{baseUrl}/{attemptId}/submit", new
        {
            answers = Words.Select((w, i) => new { itemIndex = i, givenAnswer = w.Item1 }).ToArray(),
        });

        Assert.True(submit.IsSuccessStatusCode, await submit.Content.ReadAsStringAsync());
        Assert.True((await submit.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("passed").GetBoolean());
        Assert.Equal(before, Snapshot(s));
        Assert.Equal(1, Runs(s, impersonated: true).attempts);
    }

    /// <summary>
    /// The view never takes over the child's own run: with the child's test still open, the view starts its own attempt
    /// instead of resuming the child's - and a child's attempt id is unknown to the view. Red when the resume or the load
    /// of an attempt read the child's rows under the view's token.
    /// </summary>
    [Fact]
    public async Task Ansicht_Uebernimmt_Den_Offenen_Test_Des_Kindes_Nicht()
    {
        var s = await SetupAsync();
        var baseUrl = TestsBase(s);
        var childAttempt = await TestApi.IdWithKeyAsync(await s.Child.PostAsJsonAsync(baseUrl, new { }), "attemptId");

        var viewAttempt = await TestApi.IdWithKeyAsync(await s.View.PostAsJsonAsync(baseUrl, new { }), "attemptId");

        Assert.NotEqual(childAttempt, viewAttempt);
        Assert.Equal(HttpStatusCode.NotFound, (await s.View.GetAsync($"{baseUrl}/{childAttempt}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await s.Child.GetAsync($"{baseUrl}/{viewAttempt}")).StatusCode);
    }

    /// <summary>
    /// AK 3: the view sees what the child sees today - the same mission page and the same cards in a round - and the
    /// child's anti-cheat rules hold for it (no other day). Red when the token is treated as a supervisor (other day
    /// allowed) or the view gets another order of cards.
    /// </summary>
    [Fact]
    public async Task Ansicht_Sieht_Und_Darf_Was_Das_Kind_Heute_Sieht_Und_Darf()
    {
        var s = await SetupAsync();

        Assert.Equal(await Text(s.Child, "/api/v1/student/children/1/today"), await Text(s.View, "/api/v1/student/children/1/today"));
        var childSession = await TestApi.StartPositionSessionAsync(s.Child, s.PlanId, s.PositionId);
        var viewSession = await TestApi.StartPositionSessionAsync(s.View, s.PlanId, s.PositionId);
        var cards = $"{TestApi.PracticeBase(s.PlanId, s.PositionId)}/{{0}}/cards";
        Assert.Equal(await Text(s.Child, string.Format(cards, childSession)), await Text(s.View, string.Format(cards, viewSession)));

        var yesterday = DateOnly.FromDateTime(factory.Clock.GetUtcNow().UtcDateTime).AddDays(-1);
        var otherDay = await s.View.PostAsJsonAsync(TestApi.PracticeBase(s.PlanId, s.PositionId), new { day = yesterday });
        Assert.Equal(HttpStatusCode.Forbidden, otherDay.StatusCode);
    }

    /// <summary>
    /// AK 6: outside the admitted play paths every write is refused with its own code - shop, savings goal, bonus round,
    /// remarks - so the child's surface can show it as not available. Red when the write filter is not registered or
    /// admits more than the play paths.
    /// </summary>
    [Fact]
    public async Task Ansicht_Darf_Ausserhalb_Des_Spielens_Nichts_Schreiben()
    {
        var s = await SetupAsync();

        var writes = new[]
        {
            await s.View.PostAsJsonAsync("/api/v1/student/me/shop/listings/1/purchase", new { }),
            await s.View.PutAsJsonAsync("/api/v1/student/me/savings-goal", new { listingId = 1 }),
            await s.View.PostAsJsonAsync("/api/v1/student/children/1/mixed-review/runs", new { }),
            await s.View.PostAsJsonAsync("/api/v1/remarks", new { text = "aus der Ansicht" }),
            await s.View.PostAsJsonAsync($"{TestApi.PracticeBase(s.PlanId, s.PositionId)}/1/cards/0/image/reshuffle", new { }),
        };

        foreach (var res in writes)
        {
            Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
            var problem = await res.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("impersonation_read_only", problem.GetProperty("code").GetString());
        }
    }

    /// <summary>
    /// AK 8: the supervisor's catch-up with their own token stays a booking path - a right answer pays the child. Red when
    /// the view's rules leak into the supervisor's own token (wall or filter keyed to the role instead of the claim).
    /// </summary>
    [Fact]
    public async Task Nachtrag_Mit_Eigenem_Token_Bucht_Weiter()
    {
        var s = await SetupAsync();
        var coinsBefore = Coins();

        var session = await TestApi.StartPositionSessionAsync(s.Father, s.PlanId, s.PositionId);
        await ReviewAsync(s.Father, s, session, 0, "house");

        Assert.True(Coins() > coinsBefore);
    }

    /// <summary>
    /// AK 4, read paths: a bulk statement that a read under the view would run against the child's data (the daily
    /// evaluation replacing reopened days, the subject levels freezing a class test's predicted grade) is suppressed, while
    /// one on the view's own runs still lands. Red when the command wall is not registered or lets a foreign table through.
    /// </summary>
    [Fact]
    public async Task Massenanweisung_In_Der_Ansicht_Erreicht_Die_Daten_Des_Kindes_Nicht()
    {
        var s = await SetupAsync();
        await TestApi.StartPositionSessionAsync(s.View, s.PlanId, s.PositionId);
        using var scope = factory.Services.CreateScope();
        var accessor = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Http.IHttpContextAccessor>();
        var previous = accessor.HttpContext;
        accessor.HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimsPrincipalExtensions.ImpersonatorClaim, "1")], "test")),
        };
        try
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();

            var foreign = await db.Children.Where(c => c.Id == 1).ExecuteUpdateAsync(u => u.SetProperty(c => c.Name, "Umbenannt"));
            var own = await db.PracticeSessions.IgnoreQueryFilters().Where(x => x.StudyPlanId == s.PlanId && x.Impersonated)
                .ExecuteUpdateAsync(u => u.SetProperty(x => x.ActiveSeconds, 7));

            Assert.Equal(0, foreign);
            Assert.Equal(1, own);
        }
        finally
        {
            accessor.HttpContext = previous;
        }
        using var check = factory.Services.CreateScope();
        Assert.NotEqual("Umbenannt", check.ServiceProvider.GetRequiredService<PuglingDbContext>().Children.Single(c => c.Id == 1).Name);
    }

    /// <summary>
    /// AK 4, the surface: walking the child's screens in the view - mission page, progress curve, subject levels, wallet,
    /// shop, skins, missions - leaves the child's world as it was, including the stored daily evaluation, the class tests
    /// and the subject levels the reads materialize. The child reads first, so only what the view itself would add shows.
    /// A statement of intent on today's data (nothing is reopened here); the suppression itself is pinned by the case above.
    /// </summary>
    [Fact]
    public async Task Lesegang_Durch_Die_Sohn_Oberflaeche_Hinterlaesst_Nichts()
    {
        var s = await SetupAsync();
        string[] screens =
        [
            "/api/v1/student/children/1/today", "/api/v1/student/children/1/progress-curve", "/api/v1/student/me/subject-levels",
            "/api/v1/student/me/points", "/api/v1/student/me/shop", "/api/v1/student/me/skins", "/api/v1/student/me/missions",
        ];
        foreach (var url in screens) await Text(s.Child, url);
        var before = Snapshot(s);

        foreach (var url in screens) await Text(s.View, url);

        Assert.Equal(before, Snapshot(s));
    }

    /// <summary>
    /// Playing like the child on new words: the view meets them on learn cards, and once it recalled them its next round
    /// asks them - as the child's would. The view saves no introduction, so the server reads it from the view's own rounds
    /// of the day; the child's own state stays untouched, and the child still meets the words on learn cards. Red when the
    /// view's introductions are not laid over the progress (the second round is learn cards again) or when they leak into
    /// the child's reads.
    /// </summary>
    [Fact]
    public async Task Ansicht_Kommt_Nach_Ihren_Lernkarten_Zur_Abfrage()
    {
        var s = await SetupAsync(introduced: false);
        var before = Snapshot(s);

        var first = await TestApi.StartPositionSessionAsync(s.View, s.PlanId, s.PositionId);
        var learn = await CardsAsync(s.View, s, first);
        Assert.NotEmpty(learn);
        Assert.All(learn, card => Assert.True(IsLearnCard(card), card.ToString()));
        foreach (var card in learn)
        {
            var index = card.GetProperty("itemIndex").GetInt32();
            var recall = await ReviewAsync(s.View, s, first, index, Words[index].Item1);
            Assert.True(recall.GetProperty("wasCorrect").GetBoolean(), recall.ToString());
        }
        var end = await s.View.PostAsJsonAsync($"{TestApi.PracticeBase(s.PlanId, s.PositionId)}/{first}/end", new { });
        Assert.True(end.IsSuccessStatusCode, await end.Content.ReadAsStringAsync());

        var quiz = await CardsAsync(s.View, s, await TestApi.StartPositionSessionAsync(s.View, s.PlanId, s.PositionId));

        Assert.NotEmpty(quiz);
        Assert.All(quiz, card => Assert.False(IsLearnCard(card), card.ToString()));
        Assert.Equal(before, Snapshot(s));
        var own = await CardsAsync(s.Child, s, await TestApi.StartPositionSessionAsync(s.Child, s.PlanId, s.PositionId));
        Assert.All(own, card => Assert.True(IsLearnCard(card), card.ToString()));
    }

    /// <summary>
    /// A view round of a build level the position no longer plays introduces nothing: its order names another exercise's
    /// cards. The round is seeded, as a level change between two view rounds of one day needs a whole build path. Red when
    /// the view's introductions are read from every round of the day whatever its level - the round below is quiz cards.
    /// </summary>
    [Fact]
    public async Task Ansicht_Liest_Keine_Einfuehrungen_Aus_Runden_Einer_Anderen_Stufe()
    {
        var s = await SetupAsync(introduced: false);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            db.PracticeSessions.Add(new PracticeSession
            {
                StudyPlanId = s.PlanId,
                PlanPositionId = s.PositionId,
                Day = DateOnly.FromDateTime(factory.Clock.GetUtcNow().UtcDateTime),
                Impersonated = true,
                // The position has no build path, so a stamped level marks the round as overtaken.
                BuildLevel = 1,
                Order = [0, 1, 2],
                Cursor = 3,
            });
            db.SaveChanges();
        }

        var cards = await CardsAsync(s.View, s, await TestApi.StartPositionSessionAsync(s.View, s.PlanId, s.PositionId));

        Assert.NotEmpty(cards);
        Assert.All(cards, card => Assert.True(IsLearnCard(card), card.ToString()));
    }

    /// <summary>
    /// The round number of a remediation position counts the view's own rounds, not the child's: the view plays its own
    /// rounds only. The child's two earlier rounds are seeded. Red when the count reads the child's rounds under the view
    /// token (the view's first round reports 2).
    /// </summary>
    [Fact]
    public async Task Ansicht_Zaehlt_Ihre_Eigenen_Nacharbeitsrunden()
    {
        var s = await SetupAsync();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            db.PlanPositions.Single(p => p.Id == s.PositionId).Remediation = true;
            var yesterday = DateOnly.FromDateTime(factory.Clock.GetUtcNow().UtcDateTime).AddDays(-1);
            for (var i = 0; i < 2; i++)
                db.PracticeSessions.Add(new PracticeSession
                {
                    StudyPlanId = s.PlanId,
                    PlanPositionId = s.PositionId,
                    Day = yesterday,
                    Order = [0, 1, 2],
                    Cursor = 3,
                });
            db.SaveChanges();
        }

        var started = await s.View.PostAsJsonAsync(TestApi.PracticeBase(s.PlanId, s.PositionId), new { });
        Assert.True(started.IsSuccessStatusCode, await started.Content.ReadAsStringAsync());

        var round = (await started.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("remediation").GetProperty("round");
        Assert.Equal(1, round.GetInt32());
    }

    /// <summary>
    /// A child has several supervisors, and each view counts only its own rounds: another supervisor's view rounds and the
    /// unowned view rounds from before the impersonator column are not this view's. Seeded today and still open, so they
    /// would also be resumed. Red when <c>Rounds</c> takes every impersonated round (the view's first round reports 3).
    /// </summary>
    [Fact]
    public async Task Ansicht_Zaehlt_Nicht_Die_Runden_Einer_Anderen_Ansicht()
    {
        var s = await SetupAsync();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            db.PlanPositions.Single(p => p.Id == s.PositionId).Remediation = true;
            var today = DateOnly.FromDateTime(factory.Clock.GetUtcNow().UtcDateTime);
            foreach (var impersonator in new int?[] { int.MaxValue, null })
                db.PracticeSessions.Add(new PracticeSession
                {
                    StudyPlanId = s.PlanId,
                    PlanPositionId = s.PositionId,
                    Day = today,
                    Order = [0, 1, 2],
                    Impersonated = true,
                    ImpersonatorAccountId = impersonator,
                });
            db.SaveChanges();
        }

        var started = await s.View.PostAsJsonAsync(TestApi.PracticeBase(s.PlanId, s.PositionId), new { });
        Assert.True(started.IsSuccessStatusCode, await started.Content.ReadAsStringAsync());

        var round = (await started.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("remediation").GetProperty("round");
        Assert.Equal(1, round.GetInt32());
    }

    /// <summary>
    /// Each view resumes only its own open test attempt: one handed to another supervisor's account, or left without an
    /// account (a view attempt from before the column), is not this view's. Red when <c>Attempts</c> takes every
    /// impersonated attempt - the view would get the other one back instead of a fresh attempt.
    /// </summary>
    [Fact]
    public async Task Ansicht_Setzt_Nicht_Den_Test_Einer_Anderen_Ansicht_Fort()
    {
        var s = await SetupAsync();
        var baseUrl = TestsBase(s);
        var seen = new List<int>();
        foreach (var owner in new int?[] { int.MaxValue, null })
        {
            var attemptId = await TestApi.IdWithKeyAsync(await s.View.PostAsJsonAsync(baseUrl, new { }), "attemptId");
            Assert.DoesNotContain(attemptId, seen);
            seen.Add(attemptId);
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            db.TestAttempts.IgnoreQueryFilters().Single(t => t.Id == attemptId).ImpersonatorAccountId = owner;
            db.SaveChanges();
        }

        var fresh = await TestApi.IdWithKeyAsync(await s.View.PostAsJsonAsync(baseUrl, new { }), "attemptId");

        Assert.DoesNotContain(fresh, seen);
    }

    /// <summary>
    /// A view ends with the supervision: once the supervisor is removed from the child, the token issued before is refused.
    /// Red when the subject check looks at the account only - the removed supervisor keeps reading the child's arcade until
    /// the token expires.
    /// </summary>
    [Fact]
    public async Task Ansicht_Endet_Mit_Der_Betreuung()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Betreutes Kind"), pin = "6411" }));
        const string pin = "6412";
        var grandmaId = await TestApi.IdAsync(await factory.CreateClient().PostAsJsonAsync("/api/v1/supervisor/adults",
            new { name = TestApi.UniqueName("Oma"), pin }));
        var supervisors = $"/api/v1/supervisor/children/{childId}/supervisors";
        (await father.PostAsJsonAsync(supervisors, new { supervisorId = grandmaId, relation = "Grandma" })).EnsureSuccessStatusCode();
        var grandma = await TestApi.AdultAsync(factory, grandmaId, pin);
        var issued = await grandma.PostAsJsonAsync($"/api/v1/supervisor/children/{childId}/impersonation", new { });
        issued.EnsureSuccessStatusCode();
        var view = WithToken((await issued.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!);
        var today = $"/api/v1/student/children/{childId}/today";
        // The case only carries when the view worked while the supervision stood.
        Assert.Equal(HttpStatusCode.OK, (await view.GetAsync(today)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await father.DeleteAsync($"{supervisors}/{grandmaId}")).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await view.GetAsync(today)).StatusCode);
    }

    /// <summary>
    /// AK 9: an expired view token is refused. A statement of intent: the token is built by hand, so the case turns red
    /// only when lifetime validation is switched off for every token - the one-hour lifetime of an issued view token is
    /// asserted in <see cref="Supervisor_Bekommt_Ein_Token_Mit_Der_Sicht_Des_Kindes"/>.
    /// </summary>
    [Fact]
    public async Task Abgelaufene_Ansicht_Wird_Abgewiesen()
    {
        string expired;
        using (var scope = factory.Services.CreateScope())
        {
            var tokens = scope.ServiceProvider.GetRequiredService<TokenService>();
            var claims = new List<Claim>
            {
                new("aid", "1"), new(ClaimTypes.Role, Roles.Student), new("cid", "1"),
                new(ClaimsPrincipalExtensions.ImpersonatorClaim, "1"),
            };
            // Past the clock skew the host allows (one minute).
            var expires = DateTime.UtcNow.AddMinutes(-10);
            expired = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                NotBefore = expires.AddHours(-1),
                IssuedAt = expires.AddHours(-1),
                Expires = expires,
                SigningCredentials = new SigningCredentials(tokens.SigningKey, SecurityAlgorithms.HmacSha256),
            });
        }

        var res = await WithToken(expired).GetAsync("/api/v1/student/children/1/today");

        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    private async Task<Setup> SetupAsync(bool introduced = true)
    {
        // Noon UTC of the real day, so no day boundary sits inside a case.
        var start = new DateTimeOffset(DateTime.UtcNow.Date.AddHours(12), TimeSpan.Zero);
        factory.Clock.FreezeAt(start);
        var father = await TestApi.AdultAsync(factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, Words);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, introduced: introduced);
        var today = DateOnly.FromDateTime(start.UtcDateTime);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var plan = db.StudyPlans.Single(p => p.Id == planId);
            plan.StartDate = today.AddDays(-30);
            plan.EndDate = today.AddDays(30);
            // Introduced a month ago (asked typed whatever the box, B-476), all due today. Word 0 has not paid its
            // new-word bonus yet, so a right answer would pay the child - the coins the view must report and not book.
            foreach (var prog in introduced ? db.PositionItemProgress.Where(p => p.PlanPositionId == positionId).ToList() : [])
            {
                prog.Box = 3;
                prog.DueOn = today;
                prog.IntroducedAt = today.AddDays(-30);
                prog.NewBonusPaidAt = prog.ItemIndex == 0 ? null : start.UtcDateTime.AddDays(-30);
            }
            db.SaveChanges();
        }
        var issued = await father.PostAsJsonAsync("/api/v1/supervisor/children/1/impersonation", new { });
        issued.EnsureSuccessStatusCode();
        var view = WithToken((await issued.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!);
        return new Setup(father, await TestApi.ChildAsync(factory), view, planId, positionId);
    }

    private static async Task<List<JsonElement>> CardsAsync(HttpClient client, Setup s, int sessionId) =>
        (await client.GetFromJsonAsync<List<JsonElement>>($"{TestApi.PracticeBase(s.PlanId, s.PositionId)}/{sessionId}/cards"))!;

    private static bool IsLearnCard(JsonElement card) =>
        card.TryGetProperty("learnCard", out var flag) && flag.ValueKind == JsonValueKind.True;

    private static string TestsBase(Setup s) => $"/api/v1/student/study-plans/{s.PlanId}/positions/{s.PositionId}/tests";

    private static async Task<JsonElement> ReviewAsync(HttpClient client, Setup s, int sessionId, int itemIndex, string answer)
    {
        var res = await TestApi.PositionReviewAsync(client, s.PlanId, s.PositionId, sessionId, itemIndex, givenAnswer: answer);
        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<string> Text(HttpClient client, string url)
    {
        var res = await client.GetAsync(url);
        Assert.True(res.IsSuccessStatusCode, $"{url}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadAsStringAsync();
    }

    /// <summary>
    /// Everything of the child a round or a test could touch, as one comparable text: wallet entries, the position's
    /// atoms, the cross-plan learning state and its history, the position itself (build level), goal rewards and
    /// penalties, missions, achievements, the daily box, the child row (concurrency stamp) and the runs the child's
    /// readers see.
    /// </summary>
    private string Snapshot(Setup s)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var state = new
        {
            Points = db.ChildPointsEntries.AsNoTracking().Where(e => e.ChildId == 1).OrderBy(e => e.Id)
                .Select(e => new { e.Id, e.Kind, e.Amount }).ToList(),
            Atoms = db.PositionItemProgress.AsNoTracking().Where(p => p.PlanPositionId == s.PositionId).OrderBy(p => p.Id).ToList(),
            Items = db.ItemProgress.AsNoTracking().Where(p => p.ChildId == 1).OrderBy(p => p.Id).ToList(),
            History = db.ItemReviewEvents.AsNoTracking().Count(e => e.ChildId == 1),
            Position = db.PlanPositions.AsNoTracking().Single(p => p.Id == s.PositionId),
            GoalRewards = db.PositionGoalRewards.AsNoTracking().Count(r => r.PlanPositionId == s.PositionId),
            Penalties = db.PositionGoalPenalties.AsNoTracking().Count(r => r.PlanPositionId == s.PositionId),
            Missions = db.MissionAwards.AsNoTracking().Count(),
            Achievements = db.AchievementAwards.AsNoTracking().Count(),
            LadderRungs = db.LadderAwards.AsNoTracking().Count(l => l.ChildId == 1),
            Boxes = db.DailyBoxClaims.AsNoTracking().Count(c => c.ChildId == 1),
            Evaluations = db.DailyEvaluations.AsNoTracking().Count(e => e.ChildId == 1),
            EvaluatedDays = db.EvaluatedDays.AsNoTracking().Count(e => e.ChildId == 1),
            ClassTests = db.Klassenarbeiten.AsNoTracking().Where(k => k.ChildId == 1).OrderBy(k => k.Id)
                .Select(k => new { k.Id, k.PredictedLevel, k.PrepStartedOn }).ToList(),
            SubjectLevels = db.ChildSubjectLevels.AsNoTracking().Where(l => l.ChildId == 1).OrderBy(l => l.Id).ToList(),
            Child = db.Children.AsNoTracking().Single(c => c.Id == 1),
            Sessions = db.PracticeSessions.AsNoTracking().Count(x => x.StudyPlanId == s.PlanId),
            Attempts = db.TestAttempts.AsNoTracking().Count(x => x.StudyPlanId == s.PlanId),
        };
        return JsonSerializer.Serialize(state, SnapshotJson);
    }

    private (int sessions, int attempts) Runs(Setup s, bool impersonated)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        return (db.PracticeSessions.IgnoreQueryFilters().Count(x => x.StudyPlanId == s.PlanId && x.Impersonated == impersonated),
            db.TestAttempts.IgnoreQueryFilters().Count(x => x.StudyPlanId == s.PlanId && x.Impersonated == impersonated));
    }

    private int Coins()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        return db.ChildPointsEntries.Where(e => e.ChildId == 1).Sum(e => e.Amount);
    }

    private HttpClient WithToken(string token)
    {
        var c = factory.CreateClient();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private async Task<HttpClient> NewTeacherAsync()
    {
        const string pin = "5656";
        var created = await factory.CreateClient().PostAsJsonAsync("/api/v1/creator/teacher-accounts",
            new { name = TestApi.UniqueName("Frau Ansicht"), email = (string?)null, pin });
        created.EnsureSuccessStatusCode();
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("creatorId").GetInt32();
        var login = await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/adult", new { adultId = id, pin });
        login.EnsureSuccessStatusCode();
        return WithToken((await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!);
    }
}
