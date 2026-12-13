using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-223, stage 1: the practice card no longer carries its hint text, only <c>hasHint</c>; the text comes from
/// <c>POST …/cards/{itemIndex}/hint</c>, which stamps <see cref="PositionItemProgress.HintedOn"/> for the child, and a
/// right answer on a hinted card pays half its base coins without the speed bonus.
/// </summary>
public class TippKostetTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private const string Tipp = "beginnt mit h";

    private sealed record Round(HttpClient Child, int PlanId, int PositionId, int SessionId, DateOnly Day)
    {
        public string Base => $"{TestApi.PracticeBase(PlanId, PositionId)}/{SessionId}";
    }

    /// <summary>
    /// Two words on the choice stage, the first with an author's hint, the second without. The choice keeps the hint
    /// (B-597 drops it only on the writing turn), and every word counts as introduced, so both cards are asked.
    /// </summary>
    private async Task<Round> RoundAsync(int speedThresholdSeconds = 0, int speedBonusPoints = 0,
        Action<PuglingDbContext, int>? beforeStart = null)
    {
        var father = await TestApi.AdultAsync(factory);
        var subjectId = await TestApi.DefaultSubjectIdAsync(father);
        var (seriesId, seriesUnitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId);
        var exerciseId = await TestApi.IdAsync(await father.PostAsJsonAsync(
            $"/api/v1/creator/textbook-series/{seriesId}/units/{seriesUnitId}/vocabulary", new
            {
                title = TestApi.UniqueName("Hinweisprobe"),
                orderIndex = 1,
                rewardPoints = 10,
                config = new
                {
                    direction = "front-to-back",
                    sourceLang = "en",
                    targetLang = "de",
                    items = new object[] { new { front = "hello", back = "hallo", hint = Tipp }, new { front = "goodbye", back = "tschüss" } },
                },
            }));
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.MultipleChoice,
            speedThresholdSeconds: speedThresholdSeconds, speedBonusPoints: speedBonusPoints);
        if (beforeStart is not null)
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            beforeStart(db, positionId);
            db.SaveChanges();
        }
        var child = await TestApi.ChildAsync(factory);
        var start = await child.PostAsJsonAsync(TestApi.PracticeBase(planId, positionId), new { });
        Assert.True(start.IsSuccessStatusCode, await start.Content.ReadAsStringAsync());
        var session = await start.Content.ReadFromJsonAsync<JsonElement>();
        return new Round(child, planId, positionId, session.GetProperty("id").GetInt32(),
            DateOnly.Parse(session.GetProperty("day").GetString()!));
    }

    private static async Task<JsonElement> ReviewAsync(HttpClient client, Round r, int itemIndex, string answer)
    {
        var res = await TestApi.PositionReviewAsync(client, r.PlanId, r.PositionId, r.SessionId, itemIndex, answer);
        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private PositionItemProgress Progress(Round r, int itemIndex)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        return db.PositionItemProgress.AsNoTracking().Single(p => p.PlanPositionId == r.PositionId && p.ItemIndex == itemIndex);
    }

    private List<string> Bookings(Round r)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var label = db.StudyPlans.Single(p => p.Id == r.PlanId).Title;
        var exercise = db.PlanPositions.Include(p => p.Exercise).Single(p => p.Id == r.PositionId).Exercise!.Title;
        return [.. db.ChildPointsEntries.AsNoTracking().Where(e => e.Reason.Contains(exercise)).OrderBy(e => e.Id)
            .Select(e => e.Reason)];
    }

    /// <summary>
    /// AK 1: the card says whether it has a hint, never which. Red when <c>PracticeCard</c> still carries the text, or
    /// <c>hasHint</c> is set on the card without one.
    /// </summary>
    [Fact]
    public async Task Karte_Sagt_Ob_Sie_Einen_Tipp_Hat_Aber_Nicht_Welchen()
    {
        var r = await RoundAsync();

        var cards = (await r.Child.GetFromJsonAsync<List<JsonElement>>($"{r.Base}/cards"))!
            .ToDictionary(c => c.GetProperty("itemIndex").GetInt32());

        Assert.True(cards[0].GetProperty("hasHint").GetBoolean());
        Assert.False(cards[1].GetProperty("hasHint").GetBoolean());
        Assert.All(cards.Values, c => Assert.False(c.TryGetProperty("hint", out _), "The practice card must not carry the hint text."));
        Assert.DoesNotContain(Tipp, JsonSerializer.Serialize(cards.Values));
    }

    /// <summary>
    /// AK 1 on the second path that builds a card: <c>ReviewOutcome.Next</c> and <c>next</c> carry <c>hasHint</c> as well.
    /// Red when only one of the card paths was switched over.
    /// </summary>
    [Fact]
    public async Task Naechste_Karte_Traegt_HasHint_Auch()
    {
        var r = await RoundAsync();

        var next = await r.Child.GetFromJsonAsync<JsonElement>($"{r.Base}/next");
        var first = next.GetProperty("card");
        var firstIndex = first.GetProperty("itemIndex").GetInt32();
        Assert.Equal(firstIndex == 0, first.GetProperty("hasHint").GetBoolean());
        var outcome = await ReviewAsync(r.Child, r, firstIndex, "falsch");
        var second = outcome.GetProperty("next");

        Assert.Equal(firstIndex != 0, second.GetProperty("hasHint").GetBoolean());
        Assert.False(second.TryGetProperty("hint", out _));
    }

    /// <summary>
    /// AK 2 and 3: the child's request returns the text and stamps the day; a right answer then pays half the base coins
    /// (10 new-content points → 5) and the booking says so. Red when no stamp is written, or the full base is booked.
    /// </summary>
    [Fact]
    public async Task Tipp_Des_Kindes_Stempelt_Und_Halbiert_Die_Basis()
    {
        var r = await RoundAsync();

        var res = await r.Child.PostAsync($"{r.Base}/cards/0/hint", null);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(Tipp, (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("hint").GetString());
        Assert.Equal(r.Day, Progress(r, 0).HintedOn);

        var outcome = await ReviewAsync(r.Child, r, 0, "hallo");

        Assert.True(outcome.GetProperty("wasCorrect").GetBoolean());
        Assert.Equal(5, outcome.GetProperty("awarded").GetInt32());
        Assert.Contains(Bookings(r), b => b.Contains("(mit Tipp, ½)"));
    }

    /// <summary>
    /// AK 3, speed: a hinted right answer earns no speed bonus, even within the threshold; the same answer without the hint
    /// does (the yardstick round). Red when the speed bonus survives the hint.
    /// </summary>
    [Theory]
    [InlineData(true, 0, 5)]
    [InlineData(false, 3, 10)]
    public async Task Tipp_Nimmt_Den_Tempo_Bonus(bool withHint, int expectedSpeed, int expectedBase)
    {
        factory.Clock.FreezeNow();
        var r = await RoundAsync(speedThresholdSeconds: 10, speedBonusPoints: 3);
        // A first answer, so the next one has a measured time (the first answer of a round has none).
        await ReviewAsync(r.Child, r, 1, "tschüss");
        factory.Clock.Advance(TimeSpan.FromSeconds(2));
        if (withHint) Assert.Equal(HttpStatusCode.OK, (await r.Child.PostAsync($"{r.Base}/cards/0/hint", null)).StatusCode);

        var outcome = await ReviewAsync(r.Child, r, 0, "hallo");

        Assert.Equal(expectedSpeed, outcome.GetProperty("speedBonus").GetInt32());
        Assert.Equal(expectedBase, outcome.GetProperty("awarded").GetInt32());
    }

    /// <summary>
    /// AK 4: without a hint request the card pays the full base and the booking names no hint. Red when the reduction
    /// fires without the stamp.
    /// </summary>
    [Fact]
    public async Task Ohne_Tipp_Zahlt_Die_Karte_Voll()
    {
        var r = await RoundAsync();

        var outcome = await ReviewAsync(r.Child, r, 0, "hallo");

        Assert.Equal(10, outcome.GetProperty("awarded").GetInt32());
        Assert.Null(Progress(r, 0).HintedOn);
        Assert.DoesNotContain(Bookings(r), b => b.Contains("mit Tipp"));
    }

    /// <summary>
    /// AK 4, a stamp from another day: a hint taken yesterday does not reduce today's answer. Red when the review reads
    /// "has a stamp" instead of "stamped today".
    /// </summary>
    [Fact]
    public async Task Tipp_Von_Gestern_Kostet_Heute_Nichts()
    {
        var r = await RoundAsync();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var prog = db.PositionItemProgress.Single(p => p.PlanPositionId == r.PositionId && p.ItemIndex == 0);
            prog.HintedOn = r.Day.AddDays(-1);
            db.SaveChanges();
        }

        var outcome = await ReviewAsync(r.Child, r, 0, "hallo");

        Assert.Equal(10, outcome.GetProperty("awarded").GetInt32());
    }

    /// <summary>
    /// Review of the merge 2026-12-04: a hint through yesterday's round would stamp yesterday and leave today's answer at
    /// full pay. Red when the child gets a hint from a round of another day, or when the supervisor loses it.
    /// </summary>
    [Fact]
    public async Task Tipp_Ueber_Die_Runde_Von_Gestern_Wird_Abgelehnt()
    {
        var r = await RoundAsync();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            db.PracticeSessions.Single(s => s.Id == r.SessionId).Day = r.Day.AddDays(-1);
            db.SaveChanges();
        }

        var res = await r.Child.PostAsync($"{r.Base}/cards/0/hint", null);

        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        Assert.Null(Progress(r, 0).HintedOn);

        // Other days stay the supervisor's: red when the guard drops its student condition.
        var father = await TestApi.AdultAsync(factory);
        var preview = await father.PostAsync($"{r.Base}/cards/0/hint", null);
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
        Assert.Equal(Tipp, (await preview.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("hint").GetString());
        Assert.Null(Progress(r, 0).HintedOn);
    }

    /// <summary>
    /// AK 5: the supervisor reads the text without a stamp, and the child's answer afterwards pays in full. Red when the
    /// preview stamps.
    /// </summary>
    [Fact]
    public async Task Vorschau_Des_Vaters_Stempelt_Nicht()
    {
        var r = await RoundAsync();
        var father = await TestApi.AdultAsync(factory);

        var res = await father.PostAsync($"{r.Base}/cards/0/hint", null);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(Tipp, (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("hint").GetString());
        Assert.Null(Progress(r, 0).HintedOn);
        Assert.Equal(10, (await ReviewAsync(r.Child, r, 0, "hallo")).GetProperty("awarded").GetInt32());
    }

    /// <summary>
    /// AK 5, the view as child (B-1442): the view gets the text like the child, and the stamp never reaches the child's
    /// row. Red when the action is not admitted for the view (403) or the wall lets the stamp through.
    /// </summary>
    [Fact]
    public async Task Ansicht_Als_Kind_Bekommt_Den_Tipp_Ohne_Stempel()
    {
        var r = await RoundAsync();
        var father = await TestApi.AdultAsync(factory);
        var login = await (await father.PostAsJsonAsync("/api/v1/supervisor/children/1/impersonation", new { }))
            .Content.ReadFromJsonAsync<JsonElement>();
        var view = factory.CreateClient();
        view.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.GetProperty("token").GetString());
        var viewRound = r with { SessionId = await TestApi.StartPositionSessionAsync(view, r.PlanId, r.PositionId) };

        var res = await view.PostAsync($"{viewRound.Base}/cards/0/hint", null);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(Tipp, (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("hint").GetString());
        Assert.Null(Progress(r, 0).HintedOn);
    }

    /// <summary>
    /// AK 6: an index outside the round and a card without a hint both answer 404, and neither stamps. Red when the
    /// endpoint serves any index, or hands out an empty hint.
    /// </summary>
    [Fact]
    public async Task Fremder_Index_Und_Karte_Ohne_Tipp_Sind_404()
    {
        var r = await RoundAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await r.Child.PostAsync($"{r.Base}/cards/99/hint", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await r.Child.PostAsync($"{r.Base}/cards/1/hint", null)).StatusCode);
        Assert.Null(Progress(r, 1).HintedOn);
    }

    /// <summary>
    /// AK 6, the round's wall: a word of the exercise that is not due today is not part of the round, so its hint is not
    /// served even though the word carries one. Red when the endpoint answers any index the exercise has, not only the
    /// round's cards (index 99 alone cannot tell: it lies outside the exercise as well).
    /// </summary>
    [Fact]
    public async Task Karte_Ausserhalb_Der_Runde_Gibt_Keinen_Tipp()
    {
        var r = await RoundAsync(beforeStart: (db, positionId) =>
        {
            var row = db.PositionItemProgress.Single(p => p.PlanPositionId == positionId && p.ItemIndex == 0);
            row.Box = 3;
            row.DueOn = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30);
        });

        var cards = await r.Child.GetFromJsonAsync<JsonElement>($"{r.Base}/cards");
        Assert.DoesNotContain(cards.EnumerateArray(), c => c.GetProperty("itemIndex").GetInt32() == 0);
        Assert.Equal(HttpStatusCode.NotFound, (await r.Child.PostAsync($"{r.Base}/cards/0/hint", null)).StatusCode);
        Assert.Null(Progress(r, 0).HintedOn);
    }

    /// <summary>
    /// AK 6, the wall of the card form: on the writing turn the same word carries no hint (B-597), so the endpoint has none
    /// to give - it follows the card, not the item. Red when the endpoint reads <c>ContentItem.Hint</c> directly.
    /// </summary>
    [Fact]
    public async Task Ohne_Tipp_Auf_Der_Karte_Gibt_Es_Keinen()
    {
        var father = await TestApi.AdultAsync(factory);
        var subjectId = await TestApi.DefaultSubjectIdAsync(father);
        var (seriesId, seriesUnitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId);
        var exerciseId = await TestApi.IdAsync(await father.PostAsJsonAsync(
            $"/api/v1/creator/textbook-series/{seriesId}/units/{seriesUnitId}/vocabulary", new
            {
                title = TestApi.UniqueName("Schreiben"),
                orderIndex = 1,
                rewardPoints = 10,
                config = new
                {
                    direction = "front-to-back",
                    sourceLang = "en",
                    targetLang = "de",
                    items = new[] { new { front = "hello", back = "hallo", hint = Tipp } },
                },
            }));
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText);
        var child = await TestApi.ChildAsync(factory);
        var sessionId = await TestApi.StartPositionSessionAsync(child, planId, positionId);
        var card = Assert.Single((await child.GetFromJsonAsync<List<JsonElement>>($"{TestApi.PracticeBase(planId, positionId)}/{sessionId}/cards"))!);

        Assert.False(card.GetProperty("hasHint").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound,
            (await child.PostAsync($"{TestApi.PracticeBase(planId, positionId)}/{sessionId}/cards/0/hint", null)).StatusCode);
    }

    /// <summary>
    /// The lazy row (brief, neighbour 3): a cloze gap has no introduction, so its progress row does not exist before the
    /// first answer - the hint creates it, and the answer after it pays half. Red when the endpoint stamps only an existing row.
    /// </summary>
    [Fact]
    public async Task Tipp_Vor_Der_Ersten_Antwort_Legt_Die_Zeile_An()
    {
        var father = await TestApi.AdultAsync(factory);
        var word = TestApi.UniqueName("castle");
        var (_, key) = await TestApi.CreateStoreVocabAsync(father, word, "die Burg");
        var subjectId = await TestApi.DefaultSubjectIdAsync(father);
        var (seriesId, seriesUnitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId);
        var exerciseId = await TestApi.IdAsync(await father.PostAsJsonAsync(
            $"/api/v1/creator/textbook-series/{seriesId}/units/{seriesUnitId}/cloze", new
            {
                title = TestApi.UniqueName("Lückentext Hinweisprobe"),
                orderIndex = 1,
                rewardPoints = 15,
                config = new { text = "The {{1}} is old.", gaps = new[] { new { index = 1, answer = "", vocabKey = key } } },
            }));
        // B-1540: on "translation + ..." stages the meaning is material; the paid tip lives on the plain free-text stage.
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)ClozeStage.FreeText);
        var child = await TestApi.ChildAsync(factory);
        var start = await (await child.PostAsJsonAsync(TestApi.PracticeBase(planId, positionId), new { })).Content.ReadFromJsonAsync<JsonElement>();
        var r = new Round(child, planId, positionId, start.GetProperty("id").GetInt32(), DateOnly.Parse(start.GetProperty("day").GetString()!));
        using (var scope = factory.Services.CreateScope())
            Assert.False(scope.ServiceProvider.GetRequiredService<PuglingDbContext>().PositionItemProgress.Any(p => p.PlanPositionId == positionId));

        var hint = await child.PostAsync($"{r.Base}/cards/0/hint", null);
        Assert.Equal(HttpStatusCode.OK, hint.StatusCode);
        Assert.Equal("die Burg", (await hint.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("hint").GetString());
        Assert.Equal(r.Day, Progress(r, 0).HintedOn);

        var outcome = await ReviewAsync(child, r, 0, word);
        Assert.True(outcome.GetProperty("wasCorrect").GetBoolean(), outcome.ToString());
        Assert.Equal(5, outcome.GetProperty("awarded").GetInt32());
    }

    /// <summary>
    /// The other order (brief, neighbour 3): a hint taken after the card was already scored today costs nothing more -
    /// the booking stays, and a second answer the same day is unscored anyway. Red when the hint rewrites a booking.
    /// </summary>
    [Fact]
    public async Task Tipp_Nach_Der_Antwort_Aendert_Die_Buchung_Nicht()
    {
        var r = await RoundAsync();
        var outcome = await ReviewAsync(r.Child, r, 0, "hallo");
        Assert.Equal(10, outcome.GetProperty("awarded").GetInt32());

        Assert.Equal(HttpStatusCode.OK, (await r.Child.PostAsync($"{r.Base}/cards/0/hint", null)).StatusCode);

        Assert.Equal(r.Day, Progress(r, 0).HintedOn);
        Assert.DoesNotContain(Bookings(r), b => b.Contains("mit Tipp"));
    }
}
