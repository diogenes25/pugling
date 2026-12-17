using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-220: the child's queue - today, this week, overdue - ordered by what doing nothing costs. Each case names the change
/// that makes it red. Today is Wednesday 2026-11-18 (noon UTC, the same learning day in Berlin); past days and prices are
/// seeded in the database, goals are met through the child's API.
/// </summary>
public class KindQueueTests : IClassFixture<PuglingWebAppFactory>
{
    private readonly PuglingWebAppFactory factory;
    private static readonly DateTimeOffset Wednesday = new(2026, 11, 18, 12, 0, 0, TimeSpan.Zero);

    public KindQueueTests(PuglingWebAppFactory factory)
    {
        this.factory = factory;
        factory.Clock.FreezeAt(Wednesday);
    }

    private DateOnly Today => DateOnly.FromDateTime(factory.Clock.GetUtcNow().UtcDateTime);

    private sealed record Child(HttpClient Father, HttpClient Client, int Id, int ExerciseId);

    private async Task<Child> ChildAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var pin = "7" + Random.Shared.Next(100, 999);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Queue-Kind"), pin }));
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father); // hello→hallo, goodbye→tschüss
        return new Child(father, await TestApi.ChildAsync(factory, childId, pin), childId, exerciseId);
    }

    // One position in a plan of its own, running since two days ago, with the given cadence and coin penalty.
    private (int PlanId, int PositionId) Position(Child c, GoalCadence cadence, int penalty, bool introduced = true,
        string? subject = null, int startOffset = -2)
    {
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, c.ExerciseId, (int)TestStage.FreeText,
            childId: c.Id, cadence: cadence, introduced: introduced);
        Write(db =>
        {
            var plan = db.StudyPlans.Single(p => p.Id == planId);
            plan.StartDate = Today.AddDays(startOffset);
            if (subject is not null) plan.SubjectId = db.Subjects.First(s => s.Name == subject).Id;
            var pos = db.PlanPositions.Single(p => p.Id == positionId);
            pos.PenaltyCoins = penalty;
            pos.CreatedAt = Today.AddDays(startOffset).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        });
        return (planId, positionId);
    }

    private void Write(Action<PuglingDbContext> change)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        change(db);
        db.SaveChanges();
    }

    private int PlanOf(int positionId)
    {
        using var scope = factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<PuglingDbContext>().PlanPositions.Single(p => p.Id == positionId).StudyPlanId;
    }

    private void SetDueOn(int positionId, DateOnly dueOn) =>
        Write(db => { foreach (var p in db.PositionItemProgress.Where(p => p.PlanPositionId == positionId)) p.DueOn = dueOn; });

    private static async Task PassTestAsync(Child c, int planId, int positionId)
    {
        var testsUrl = $"/api/v1/student/study-plans/{planId}/positions/{positionId}/tests";
        var attemptId = await TestApi.IdWithKeyAsync(await c.Client.PostAsJsonAsync(testsUrl, new { }), "attemptId");
        var answers = new[] { new { itemIndex = 0, givenAnswer = "hello" }, new { itemIndex = 1, givenAnswer = "goodbye" } };
        (await c.Client.PostAsJsonAsync($"{testsUrl}/{attemptId}/submit", new { answers })).EnsureSuccessStatusCode();
    }

    private static async Task<JsonElement> GetAsync(HttpClient client, string url)
    {
        var res = await client.GetAsync(url);
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static Task<JsonElement> QueueAsync(Child c) => GetAsync(c.Client, $"/api/v1/student/children/{c.Id}/queue");

    private static List<JsonElement> Group(JsonElement queue, string group) => queue.GetProperty(group).EnumerateArray().ToList();

    private static List<JsonElement> All(JsonElement queue) =>
        [.. Group(queue, "today"), .. Group(queue, "thisWeek"), .. Group(queue, "overdue")];

    private static bool Is(JsonElement e, string kind, int positionId) =>
        e.GetProperty("kind").GetString() == kind && e.GetProperty("positionId").ValueKind == JsonValueKind.Number
        && e.GetProperty("positionId").GetInt32() == positionId;

    private static string? DueBy(JsonElement e) =>
        e.GetProperty("dueBy").ValueKind == JsonValueKind.Null ? null : e.GetProperty("dueBy").GetString();

    // An enforced plan makes the duty of its tasks (a position without a task owes nothing), so a duty of the day is a task.
    private void SeedBonus(Child c, int positionId, PlannerMode mode = PlannerMode.Enforced, int? dutyPosition = null) =>
        Write(db => db.DailyPlans.Add(new DailyPlan
        {
            ChildId = c.Id,
            Day = Today,
            Mode = mode,
            CreatedAt = DateTime.UtcNow,
            BonusPositionId = positionId,
            BonusExerciseTitle = "Bonus-Übung",
            BonusReason = "Grund des Planers.",
            Tasks = dutyPosition is { } d
                ? [new DailyTask { PlanPositionId = d, ExerciseId = c.ExerciseId, ExerciseTitle = "Pflicht", Order = 1, Reason = "Pflicht" }]
                : [],
        }));

    /// <summary>
    /// B-1205: the enforced plan's bonus round stands under "today" as a free entry with the planner's reason once no duty is open,
    /// and never before. Red (expected 0 bonus entries while a duty is open, 1 after) when the bonus ignores the open duty, or is
    /// missing/charged once the duty is gone.
    /// </summary>
    [Fact]
    public async Task Bonus_Steht_Erst_Nach_Der_Pflicht_Und_Kostet_Nichts()
    {
        var c = await ChildAsync();
        var (dutyPlan, duty) = Position(c, GoalCadence.Daily, penalty: 20);
        var (_, bonus) = Position(c, GoalCadence.None, penalty: 0);
        SeedBonus(c, bonus, dutyPosition: duty);
        SetDueOn(bonus, Today.AddDays(9)); // no card of its own due: only the planner's suggestion leads there

        Assert.DoesNotContain(All(await QueueAsync(c)), e => e.GetProperty("kind").GetString() == "bonus");

        await PassTestAsync(c, dutyPlan, duty);
        var entry = Assert.Single(Group(await QueueAsync(c), "today"), e => Is(e, "bonus", bonus));
        Assert.Equal((0, "Bonus-Übung", "Grund des Planers."),
            (entry.GetProperty("penaltyCoins").GetInt32(), entry.GetProperty("title").GetString(), entry.GetProperty("reason").GetString()));
    }

    /// <summary>
    /// B-1205 review: the bonus is one round - after an answer on its position today it leaves the queue. Red (expected 0 bonus
    /// entries after the answer, 1 before) when the suggestion stays all day.
    /// </summary>
    [Fact]
    public async Task Bonus_Verschwindet_Nach_Der_Gespielten_Runde()
    {
        var c = await ChildAsync();
        var (_, bonus) = Position(c, GoalCadence.None, penalty: 0);
        SeedBonus(c, bonus);
        SetDueOn(bonus, Today.AddDays(9));
        Assert.Single(Group(await QueueAsync(c), "today"), e => Is(e, "bonus", bonus));

        Write(db => db.ItemReviewEvents.Add(new ItemReviewEvent { ChildId = c.Id, PlanPositionId = bonus, Day = Today, At = DateTime.UtcNow }));
        Assert.DoesNotContain(All(await QueueAsync(c)), e => e.GetProperty("kind").GetString() == "bonus");
    }

    /// <summary>B-1205: a shadow plan binds nobody, so its bonus is not shown. Red when the bonus ignores the plan's mode.</summary>
    [Fact]
    public async Task Bonus_Eines_Schattenplans_Wirkt_Nicht()
    {
        var c = await ChildAsync();
        var (_, bonus) = Position(c, GoalCadence.None, penalty: 0, introduced: false);
        SeedBonus(c, bonus, PlannerMode.Shadow);

        Assert.DoesNotContain(All(await QueueAsync(c)), e => e.GetProperty("kind").GetString() == "bonus");
    }

    /// <summary>AK 1: an open daily duty is due today with its price. Red when the entry drops the price.</summary>
    [Fact]
    public async Task Tagespflicht_Steht_Unter_Heute_Mit_Preis()
    {
        var c = await ChildAsync();
        var (_, pos) = Position(c, GoalCadence.Daily, penalty: 20);

        var duty = Assert.Single(Group(await QueueAsync(c), "today"), e => Is(e, "duty", pos));

        Assert.Equal(20, duty.GetProperty("penaltyCoins").GetInt32());
        Assert.Equal("2026-11-18", DueBy(duty));
        JsonAssert.True(duty, "duty");
        Assert.Equal("Daily", duty.GetProperty("cadence").GetString());
    }

    /// <summary>
    /// AK 2: a weekly duty is due by the week's Sunday, under "this week"; on the Sunday itself under "today". Red when the
    /// period end treats a weekly goal like a daily one.
    /// </summary>
    [Fact]
    public async Task Wochenpflicht_Bis_Sonntag_Am_Sonntag_Heute()
    {
        var c = await ChildAsync();
        var (_, pos) = Position(c, GoalCadence.Weekly, penalty: 15);

        var queue = await QueueAsync(c);
        var duty = Assert.Single(Group(queue, "thisWeek"), e => Is(e, "duty", pos));
        Assert.Equal("2026-11-22", DueBy(duty));
        Assert.Equal(15, duty.GetProperty("penaltyCoins").GetInt32());
        Assert.DoesNotContain(Group(queue, "today"), e => Is(e, "duty", pos));

        factory.Clock.FreezeAt(Wednesday.AddDays(4));
        var sunday = Assert.Single(Group(await QueueAsync(c), "today"), e => Is(e, "duty", pos));
        Assert.Equal("2026-11-22", DueBy(sunday));
    }

    /// <summary>
    /// AK 3 and AK 8: a met duty leaves the queue, and for every duty of the day the queue and <c>today</c> agree - an open
    /// one is in the queue, a met one is not. Red when the queue ignores <c>goalMet</c> or judges it by a rule of its own.
    /// </summary>
    [Fact]
    public async Task Erfuellte_Pflicht_Fehlt_Und_Today_Sagt_Dasselbe()
    {
        var c = await ChildAsync();
        var (planMet, posMet) = Position(c, GoalCadence.Daily, penalty: 10);
        var (_, posOpen) = Position(c, GoalCadence.Daily, penalty: 10);
        await PassTestAsync(c, planMet, posMet);

        var queue = await QueueAsync(c);
        var today = await GetAsync(c.Client, $"/api/v1/student/children/{c.Id}/today");
        var duties = All(queue).Where(e => e.GetProperty("kind").GetString() == "duty").ToList();

        Assert.DoesNotContain(duties, e => Is(e, "duty", posMet));
        Assert.Contains(duties, e => Is(e, "duty", posOpen));
        foreach (var p in today.GetProperty("positions").EnumerateArray().Where(p => p.GetProperty("cadence").GetString() != "None"))
            Assert.Equal(!p.GetProperty("goalMet").GetBoolean(), duties.Any(e => Is(e, "duty", p.GetProperty("positionId").GetInt32())));
    }

    /// <summary>
    /// AK 4: a card due before today makes a free position's cards overdue, one due today does not; yesterday's missed daily
    /// duty is no entry at all - its period is booked. Red when the overdue query compares with "today or earlier", or when a
    /// duty is called overdue.
    /// </summary>
    [Fact]
    public async Task Karte_Vor_Heute_Faellig_Ist_Ueberfaellig_Pflicht_Nie()
    {
        var c = await ChildAsync();
        var (_, late) = Position(c, GoalCadence.None, penalty: 0);
        SetDueOn(late, Today.AddDays(-1));
        var (_, onTime) = Position(c, GoalCadence.None, penalty: 0);
        SetDueOn(onTime, Today);
        var (_, missed) = Position(c, GoalCadence.Daily, penalty: 10);

        var queue = await QueueAsync(c);

        var overdue = Assert.Single(Group(queue, "overdue"), e => Is(e, "cards", late));
        Assert.Equal(2, overdue.GetProperty("count").GetInt32());
        Assert.Contains(Group(queue, "today"), e => Is(e, "cards", onTime));
        Assert.DoesNotContain(Group(queue, "overdue"), e => Is(e, "cards", onTime));
        // A statement of intent rather than a probe: the service has no way to build an overdue duty. It holds the rule
        // should a later kind of entry bring one.
        Assert.DoesNotContain(Group(queue, "overdue"), e => e.GetProperty("kind").GetString() == "duty");
        // The missed duty of yesterday is no second entry: the one duty entry is today's period.
        var duty = Assert.Single(All(queue), e => Is(e, "duty", missed));
        Assert.Equal("2026-11-18", DueBy(duty));
    }

    /// <summary>
    /// B-1414 AK 1: an open duty with due cards is one line - the duty with its price and the cards as its count, no cards line
    /// of the same position. Red when the cards line comes back or the duty drops the count.
    /// </summary>
    [Fact]
    public async Task Pflicht_Mit_Karten_Ist_Eine_Zeile()
    {
        var c = await ChildAsync();
        var (_, pos) = Position(c, GoalCadence.Daily, penalty: 20);

        var queue = await QueueAsync(c);

        var line = Assert.Single(All(queue), e => e.GetProperty("positionId").ValueKind == JsonValueKind.Number
            && e.GetProperty("positionId").GetInt32() == pos);
        Assert.Equal("duty", line.GetProperty("kind").GetString());
        Assert.Equal(20, line.GetProperty("penaltyCoins").GetInt32());
        Assert.Equal(2, line.GetProperty("count").GetInt32());
        JsonAssert.False(line, "cardsOverdue");
    }

    /// <summary>
    /// B-1414 AK 2: late cards of a duty position leave the duty in its group - "today" - and only mark it; "overdue" carries no
    /// line of that position. Red when the duty moves to "overdue" or the mark is missing.
    /// </summary>
    [Fact]
    public async Task Ueberfaellige_Karten_Einer_Pflicht_Bleiben_Bei_Heute()
    {
        var c = await ChildAsync();
        var (_, pos) = Position(c, GoalCadence.Daily, penalty: 10);
        SetDueOn(pos, Today.AddDays(-1));

        var queue = await QueueAsync(c);

        var duty = Assert.Single(Group(queue, "today"), e => Is(e, "duty", pos));
        JsonAssert.True(duty, "cardsOverdue");
        Assert.Equal(2, duty.GetProperty("count").GetInt32());
        Assert.DoesNotContain(Group(queue, "overdue"), e => e.GetProperty("positionId").ValueKind == JsonValueKind.Number
            && e.GetProperty("positionId").GetInt32() == pos);
    }

    /// <summary>
    /// B-1414 AK 3: once the duty is met its due cards stand alone again, without a price. Red when the cards vanish with the
    /// duty (a merge that only ever builds the duty line).
    /// </summary>
    [Fact]
    public async Task Erfuellte_Pflicht_Behaelt_Ihre_Karten()
    {
        var c = await ChildAsync();
        var (plan, pos) = Position(c, GoalCadence.Daily, penalty: 10);
        await PassTestAsync(c, plan, pos);
        SetDueOn(pos, Today);

        var queue = await QueueAsync(c);

        var cards = Assert.Single(All(queue), e => e.GetProperty("positionId").ValueKind == JsonValueKind.Number
            && e.GetProperty("positionId").GetInt32() == pos);
        Assert.Equal("cards", cards.GetProperty("kind").GetString());
        Assert.Equal(0, cards.GetProperty("penaltyCoins").GetInt32());
        JsonAssert.True(cards, "duty");
    }

    /// <summary>
    /// Risk 2 of the estimate: never learnt cards are due but not late - a fresh position must not read "overdue". Red when the
    /// overdue query drops its <c>IntroducedAt</c> condition (a row without a due date can never be "before today" anyway).
    /// </summary>
    [Fact]
    public async Task Nie_Gelernte_Karten_Sind_Nicht_Ueberfaellig()
    {
        var c = await ChildAsync();
        var (_, fresh) = Position(c, GoalCadence.None, penalty: 0, introduced: false);
        Write(db => db.PositionItemProgress.Add(new PositionItemProgress
        {
            PlanPositionId = fresh,
            ExerciseId = c.ExerciseId,
            ItemIndex = 0,
            DueOn = Today.AddDays(-3),
        }));

        var queue = await QueueAsync(c);

        Assert.Contains(Group(queue, "today"), e => Is(e, "cards", fresh));
        Assert.Empty(Group(queue, "overdue"));
    }

    /// <summary>
    /// AK 5: a free position shows only as cards, not as a duty, and without price although it carries a penalty. Red when it
    /// appears as a duty entry (a cards entry never carries a price, so the price half guards the rule, it is no probe).
    /// </summary>
    [Fact]
    public async Task Freie_Position_Nur_Als_Karten_Ohne_Preis()
    {
        var c = await ChildAsync();
        var (_, free) = Position(c, GoalCadence.None, penalty: 30);

        var entries = All(await QueueAsync(c)).Where(e => e.GetProperty("positionId").ValueKind == JsonValueKind.Number
            && e.GetProperty("positionId").GetInt32() == free).ToList();

        var cards = Assert.Single(entries);
        Assert.Equal("cards", cards.GetProperty("kind").GetString());
        JsonAssert.False(cards, "duty");
        Assert.Equal(0, cards.GetProperty("penaltyCoins").GetInt32());
        Assert.Equal(2, cards.GetProperty("count").GetInt32());
    }

    /// <summary>
    /// AK 6: a duty "until done" is due today without a date and leaves the queue once done. Red when it gets a date, or when
    /// it stays after its last day (rule: <c>HasDutyOn</c>).
    /// </summary>
    [Fact]
    public async Task Bis_Erledigt_Ohne_Datum_Und_Danach_Weg()
    {
        var c = await ChildAsync();
        var (_, pos) = Position(c, GoalCadence.UntilDone, penalty: 5);

        var duty = Assert.Single(Group(await QueueAsync(c), "today"), e => Is(e, "duty", pos));
        Assert.Null(DueBy(duty));
        Assert.Equal("UntilDone", duty.GetProperty("cadence").GetString());

        Write(db => db.PlanPositions.Single(p => p.Id == pos).CompletedOn = Today.AddDays(-1));
        Assert.DoesNotContain(All(await QueueAsync(c)), e => Is(e, "duty", pos));
    }

    /// <summary>
    /// The overdue count reads only the cards the learn round plays: a late card beyond the position's pool (a shrunk
    /// <c>ItemCount</c>) is no debt. Red when the count takes the late rows without the round's due list.
    /// </summary>
    [Fact]
    public async Task Ueberfaellig_Nur_Innerhalb_Des_Pools()
    {
        var c = await ChildAsync();
        var (_, pos) = Position(c, GoalCadence.None, penalty: 0);
        SetDueOn(pos, Today);
        Write(db =>
        {
            db.PlanPositions.Single(p => p.Id == pos).ItemCount = 1;
            db.PositionItemProgress.Single(p => p.PlanPositionId == pos && p.ItemIndex == 1).DueOn = Today.AddDays(-1);
        });

        var queue = await QueueAsync(c);

        Assert.Contains(Group(queue, "today"), e => Is(e, "cards", pos));
        Assert.DoesNotContain(Group(queue, "overdue"), e => Is(e, "cards", pos));
    }

    /// <summary>
    /// The overdue count reads the exercise the position plays (B-848): a late row of another exercise - a prerequisite
    /// played before - is no debt of today's round. Red when the count ignores the row's exercise.
    /// </summary>
    [Fact]
    public async Task Ueberfaellig_Nur_Fuer_Die_Gespielte_Uebung()
    {
        var c = await ChildAsync();
        var other = await TestApi.CreateVocabExerciseAsync(c.Father);
        var (_, pos) = Position(c, GoalCadence.None, penalty: 0);
        SetDueOn(pos, Today);
        Write(db => db.PositionItemProgress.Add(new PositionItemProgress
        {
            PlanPositionId = pos,
            ExerciseId = other,
            ItemIndex = 0,
            IntroducedAt = Today.AddDays(-5),
            DueOn = Today.AddDays(-1),
        }));

        var queue = await QueueAsync(c);

        Assert.Contains(Group(queue, "today"), e => Is(e, "cards", pos));
        Assert.DoesNotContain(Group(queue, "overdue"), e => Is(e, "cards", pos));
    }

    /// <summary>
    /// Review B-220: a remediation plays its open tasks, not the due cards - a task solved earlier and due again is no debt. Red
    /// when the overdue count reads a remediation's cards like a Leitner round.
    /// </summary>
    [Fact]
    public async Task Nacharbeit_Hat_Keine_Ueberfaelligen_Karten()
    {
        var c = await ChildAsync();
        var (_, pos) = Position(c, GoalCadence.UntilDone, penalty: 5);
        Write(db => db.PlanPositions.Single(p => p.Id == pos).Remediation = true);
        SetDueOn(pos, Today.AddDays(-2));

        var queue = await QueueAsync(c);

        var duty = Assert.Single(Group(queue, "today"), e => Is(e, "duty", pos));
        JsonAssert.False(duty, "cardsOverdue");
        // Re-review B-220: nor does it count the Leitner due list, which its round never plays.
        Assert.Equal(0, duty.GetProperty("count").GetInt32());
    }

    /// <summary>
    /// Re-review B-220: once a remediation's goal is met for the day, no stand-alone cards line appears - its round has no due
    /// cards to play. Red when the queue counts a remediation's Leitner due list.
    /// </summary>
    [Fact]
    public async Task Erfuellte_Nacharbeit_Zeigt_Keine_Kartenzeile()
    {
        var c = await ChildAsync();
        var (_, pos) = Position(c, GoalCadence.Daily, penalty: 5);
        Write(db => db.PlanPositions.Single(p => p.Id == pos).Remediation = true);
        SetDueOn(pos, Today);
        // The day's goal is met: a passed test is the duty's done rule for this vocabulary position.
        await PassTestAsync(c, PlanOf(pos), pos);
        SetDueOn(pos, Today);

        Assert.DoesNotContain(All(await QueueAsync(c)), e => e.GetProperty("positionId").ValueKind == JsonValueKind.Number
            && e.GetProperty("positionId").GetInt32() == pos);
    }

    /// <summary>
    /// B-1414 decision 2 for a weekly goal: late cards leave the duty under "this week" with the mark. Red when the group
    /// follows the late cards instead of the goal (a daily duty cannot show it: its group is "today" either way).
    /// </summary>
    [Fact]
    public async Task Wochenpflicht_Mit_Spaeten_Karten_Bleibt_Diese_Woche()
    {
        var c = await ChildAsync();
        var (_, pos) = Position(c, GoalCadence.Weekly, penalty: 10);
        SetDueOn(pos, Today.AddDays(-1));

        var queue = await QueueAsync(c);

        var duty = Assert.Single(Group(queue, "thisWeek"), e => Is(e, "duty", pos));
        JsonAssert.True(duty, "cardsOverdue");
        Assert.Empty(Group(queue, "overdue"));
    }

    /// <summary>
    /// Review B-220, price gate (B-1022): on a day whose period owes nothing - a pause the father set - the duty stays listed but
    /// without a price, as the path shows no penalty either. Red when the queue copies <c>penaltyCoins</c> without
    /// <c>owesDuty</c>.
    /// </summary>
    [Fact]
    public async Task Ohne_Schuld_Kein_Preis()
    {
        var c = await ChildAsync();
        var (_, pos) = Position(c, GoalCadence.Daily, penalty: 20);
        Write(db => db.ChildPauses.Add(new ChildPause { ChildId = c.Id, From = Today, Until = Today, Note = "krank" }));

        var today = await GetAsync(c.Client, $"/api/v1/student/children/{c.Id}/today");
        var status = Assert.Single(today.GetProperty("positions").EnumerateArray(), p => p.GetProperty("positionId").GetInt32() == pos);
        JsonAssert.False(status, "owesDuty");
        Assert.Equal(20, status.GetProperty("penaltyCoins").GetInt32());

        var duty = Assert.Single(Group(await QueueAsync(c), "today"), e => Is(e, "duty", pos));
        Assert.Equal(0, duty.GetProperty("penaltyCoins").GetInt32());
        JsonAssert.True(duty, "duty");
    }

    /// <summary>AK 7: another father's child answers like <c>today</c>. Red when the ownership filter is missing on the route.</summary>
    [Fact]
    public async Task Fremdes_Kind_Antwortet_Wie_Today()
    {
        var c = await ChildAsync();
        Position(c, GoalCadence.Daily, penalty: 10);
        // A fresh father of his own: the seeded one (TestApi.AdultAsync) is the father of every test child.
        var strangerId = await TestApi.IdAsync(await factory.CreateClient().PostAsJsonAsync("/api/v1/supervisor/adults",
            new { name = TestApi.UniqueName("Fremder-Vater"), pin = "4321" }));
        var stranger = await TestApi.AdultAsync(factory, strangerId, "4321");

        var today = await stranger.GetAsync($"/api/v1/student/children/{c.Id}/today");
        var queue = await stranger.GetAsync($"/api/v1/student/children/{c.Id}/queue");

        Assert.False(queue.IsSuccessStatusCode);
        Assert.Equal(today.StatusCode, queue.StatusCode);
    }

    /// <summary>
    /// AK 9: the highest price first, then the subject, entries without a price last. The plan of Französisch comes first in
    /// the source order, so each part has its own red: sorting by subject before price puts Englisch 5 first; dropping the
    /// subject tie-break keeps Französisch 5 before Englisch 5; dropping the price order puts Englisch first.
    /// </summary>
    [Fact]
    public async Task Preis_Absteigend_Dann_Fach_Ohne_Preis_Zuletzt()
    {
        var c = await ChildAsync();
        var (_, fr20) = Position(c, GoalCadence.Daily, penalty: 20, subject: "Französisch", startOffset: -3);
        var (_, fr5) = Position(c, GoalCadence.Daily, penalty: 5, subject: "Französisch", startOffset: -3);
        var (_, en5) = Position(c, GoalCadence.Daily, penalty: 5, subject: "Englisch");
        var (_, free) = Position(c, GoalCadence.None, penalty: 0, subject: "Englisch", startOffset: -4);
        Write(db =>
        {
            // One plan per subject, as the father files them: the second Französisch position joins the first one's plan.
            var first = db.PlanPositions.Single(p => p.Id == fr20).StudyPlanId;
            db.PlanPositions.Single(p => p.Id == fr5).StudyPlanId = first;
        });

        var today = Group(await QueueAsync(c), "today");

        var priced = today.TakeWhile(e => e.GetProperty("penaltyCoins").GetInt32() > 0).ToList();
        Assert.Equal([fr20, en5, fr5], priced.Select(e => e.GetProperty("positionId").GetInt32()));
        Assert.All(today.Skip(priced.Count), e => Assert.Equal(0, e.GetProperty("penaltyCoins").GetInt32()));
        // The free position's plan starts first, so its line leads the source order - only the price puts it last.
        Assert.Contains(today.Skip(priced.Count), e => Is(e, "cards", free));
    }

    /// <summary>
    /// Decision 3, missions: an open daily mission is due today, an open weekly one by Sunday, with the steps still missing; a
    /// completed one is not listed. Red without the mission source, or with the period end ignored.
    /// </summary>
    [Fact]
    public async Task Offene_Missionen_Nach_Restzeit()
    {
        var c = await ChildAsync();
        async Task<int> MissionAsync(string title, string period, int target, string metric = "CorrectReviews") =>
            await TestApi.IdAsync(await c.Father.PostAsJsonAsync($"/api/v1/supervisor/children/{c.Id}/missions",
                new { title, metric, target, period, rewardPoints = 0 }));
        var daily = await MissionAsync("Fünf richtig heute", "Daily", 5);
        var weekly = await MissionAsync("Zehn richtig diese Woche", "Weekly", 10);
        // A mission met today: one passed test of a position.
        var done = await MissionAsync("Ein Test heute", "Daily", 1, metric: "TestsPassed");
        var (plan, pos) = Position(c, GoalCadence.Daily, penalty: 0);
        await PassTestAsync(c, plan, pos);

        var queue = await QueueAsync(c);
        bool IsMission(JsonElement e, int id) =>
            e.GetProperty("kind").GetString() == "mission" && e.GetProperty("missionId").GetInt32() == id;

        var d = Assert.Single(Group(queue, "today"), e => IsMission(e, daily));
        Assert.Equal("2026-11-18", DueBy(d));
        Assert.Equal(5, d.GetProperty("count").GetInt32());
        JsonAssert.False(d, "duty");
        var w = Assert.Single(Group(queue, "thisWeek"), e => IsMission(e, weekly));
        Assert.Equal("2026-11-22", DueBy(w));
        Assert.DoesNotContain(All(queue), e => IsMission(e, done));
    }

    /// <summary>
    /// Decision 3, objectives: an active objective past its due date is overdue; one still in time is not listed. Red without
    /// the objective source, or when an open objective is listed as overdue.
    /// </summary>
    [Fact]
    public async Task Ueberfaellige_Ziele_Stehen_Unter_Ueberfaellig()
    {
        var c = await ChildAsync();
        var subjectId = await TestApi.DefaultSubjectIdAsync(c.Father);
        async Task<int> ObjectiveAsync(string title, DateOnly due) =>
            await TestApi.IdAsync(await c.Father.PostAsJsonAsync($"/api/v1/supervisor/children/{c.Id}/objectives", new
            {
                title,
                motivation = (string?)null,
                kind = "Committed",
                start = (string?)null,
                dueDate = due,
                rewardOnComplete = 0,
                rewardPerKeyResult = 0,
                keyResults = new[]
                {
                    new { subjectId, seriesUnitId = (int?)null, exerciseId = (int?)null, metric = "AvgMastery", targetValue = 100, title = (string?)null },
                },
            }));
        var late = await ObjectiveAsync("Alle Wörter sicher", Today.AddDays(7));
        var inTime = await ObjectiveAsync("Noch Zeit", Today.AddDays(7));
        // The father's API takes no past due date for a new objective; the deadline passing is what makes one late.
        Write(db => db.Objectives.Single(o => o.Id == late).DueDate = Today.AddDays(-1));

        var queue = await QueueAsync(c);

        var o = Assert.Single(Group(queue, "overdue"), e => e.GetProperty("kind").GetString() == "objective");
        Assert.Equal(late, o.GetProperty("objectiveId").GetInt32());
        Assert.Equal("2026-11-17", DueBy(o));
        Assert.DoesNotContain(All(queue), e => e.GetProperty("kind").GetString() == "objective"
            && e.GetProperty("objectiveId").GetInt32() == inTime);
    }
}
