using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1159: a tower rises only through a writing round. The words a tower received are kept per tower place on the
/// server; the round asks each once, grades every written answer with the exercise rule, pays 5/3/1 points by the help
/// chosen before the answer, passes at 25 (the tower rises, its words are used up) and fails once 25 is out of reach or
/// the round is left (the tower keeps its words). Written answers are booked as typed answers of the game.
/// </summary>
public class TowerUpgradeTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static readonly (string Front, string Back)[] Words =
    [
        ("dog", "Hund"), ("cat", "Katze"), ("house", "Haus"), ("tree", "Baum"),
        ("water", "Wasser"), ("bread", "Brot"), ("milk", "Milch"), ("apple", "Apfel"),
    ];

    private static readonly Dictionary<string, string> AnswerOf = Words.ToDictionary(w => w.Back, w => w.Front);

    // Enums travel as strings (the API's global convention).
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static string Base(int childId = 1) => $"/api/v1/student/children/{childId}/tower-game";

    private async Task<(HttpClient child, int positionId, TowerRunResponse run)> StartRunAsync()
    {
        ResetTowerGame();
        var father = await TestApi.AdultAsync(factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, Words);
        var (_, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, stage: 1);
        var child = await TestApi.ChildAsync(factory);
        var res = await child.PostAsJsonAsync($"{Base()}/runs", new StartTowerRunDto(positionId));
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (child, positionId, (await res.Content.ReadFromJsonAsync<TowerRunResponse>())!);
    }

    private void ResetTowerGame()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        db.TowerGameRuns.Where(r => r.ChildId == 1).ExecuteDelete();
    }

    private static async Task<TowerAssignResult> GiveAsync(HttpClient child, TowerRunResponse run, int wordIndex, int? slot)
    {
        var (front, back) = Words[wordIndex];
        var res = await child.PostAsJsonAsync($"{Base()}/assign", new AssignTowerTokenDto(run.RunId,
            run.Tokens.Single(t => t.Word == front).TokenId, run.Towers.Single(t => t.Prompt == back).TowerId, slot));
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<TowerAssignResult>())!;
    }

    /// <summary>A run whose tower at place 0 received the first <paramref name="words"/> words.</summary>
    private async Task<(HttpClient child, int positionId, TowerRunResponse run)> TowerWithWordsAsync(int words)
    {
        var started = await StartRunAsync();
        for (var i = 0; i < words; i++) Assert.True((await GiveAsync(started.child, started.run, i, 0)).Correct);
        return started;
    }

    private static async Task<HttpResponseMessage> StartUpgradeAsync(HttpClient child, TowerRunResponse run, int slot = 0) =>
        await child.PostAsync($"{Base()}/runs/{run.RunId}/towers/{slot}/upgrade", null);

    private static async Task<TowerUpgradeState> StartedAsync(HttpClient child, TowerRunResponse run)
    {
        var res = await StartUpgradeAsync(child, run);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<TowerUpgradeState>(Json))!;
    }

    private static async Task<TowerUpgradeAnswerResult> AnswerAsync(HttpClient child, TowerRunResponse run, TowerUpgradeState state,
        string given)
    {
        var res = await child.PostAsJsonAsync($"{Base()}/runs/{run.RunId}/upgrade/answer",
            new AnswerTowerUpgradeDto(state.Current!.Order, given));
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<TowerUpgradeAnswerResult>(Json))!;
    }

    private static async Task<TowerUpgradeAnswerResult> AnswerRightAsync(HttpClient child, TowerRunResponse run, TowerUpgradeState state) =>
        await AnswerAsync(child, run, state, AnswerOf[state.Current!.Prompt]);

    private static async Task<TowerUpgradeState> EaseAsync(HttpClient child, TowerRunResponse run, TowerUpgradeState state,
        TowerUpgradeEase ease)
    {
        var res = await child.PostAsJsonAsync($"{Base()}/runs/{run.RunId}/upgrade/ease",
            new EaseTowerUpgradeDto(state.Current!.Order, ease), Json);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<TowerUpgradeState>(Json))!;
    }

    private int UnusedWordsAt(int runId, int slot)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        return db.TowerGameRunItems.Count(i => i.RunId == runId && i.Slot == slot && i.ConsumedAt == null);
    }

    [Theory]
    [InlineData(TowerUpgradeEase.Free, 5)]
    [InlineData(TowerUpgradeEase.LetterBoxes, 3)]
    [InlineData(TowerUpgradeEase.LetterScramble, 1)]
    public void Punkte_JeHilfsstufe(TowerUpgradeEase ease, int points) =>
        // Red if the table changed or two helps swapped their values.
        Assert.Equal(points, TowerGameService.UpgradePoints(ease));

    [Theory]
    [InlineData(0, 5, false)]
    [InlineData(20, 1, false)]
    [InlineData(19, 1, true)]
    [InlineData(3, 4, true)]
    [InlineData(6, 4, false)]
    public void Ausser_Reichweite_ErstWennAuchFreiesSchreibenNichtMehrReicht(int points, int left, bool outOfReach) =>
        // Red if the goal of 25 moved (20 + one free word would no longer just reach it) or the rule used another best case.
        Assert.Equal(outOfReach, TowerGameService.UpgradeOutOfReach(points, left));

    [Fact]
    public async Task Turm_MitVierWoertern_LaesstSichNichtVerbessern_MitFuenfSchon()
    {
        var (child, _, run) = await TowerWithWordsAsync(4);

        var early = await StartUpgradeAsync(child, run);
        // Red if the threshold of five words were not checked: four words would open a round.
        Assert.Equal(HttpStatusCode.Conflict, early.StatusCode);
        Assert.Contains("tower_upgrade_not_ready", await early.Content.ReadAsStringAsync());

        var fifth = await GiveAsync(child, run, 4, 0);
        // Red if the assignment stopped reporting the tower: the game could not show the upgrade symbol.
        Assert.Equal(new TowerSlotState(0, 1, 5, 5, true), fifth.Tower);

        var state = await StartedAsync(child, run);
        Assert.Equal(5, state.WordsLeft);
        Assert.Null(state.Succeeded);
        // Red if the round asked a word the tower never received.
        Assert.Contains(state.Current!.Prompt, Words.Take(5).Select(w => w.Back));
    }

    [Fact]
    public async Task Wort_ZaehltNurFuerDenErstenTurm_UndNurMitPlatzImFeld()
    {
        var (child, _, run) = await StartRunAsync();
        await GiveAsync(child, run, 0, 0);
        // The same word again, now named for another tower.
        var again = await GiveAsync(child, run, 0, 1);

        // Red if a later place overwrote the first: a client could then move words between towers at will.
        Assert.Equal(1, UnusedWordsAt(run.RunId, 0));
        Assert.Equal(0, again.Tower!.Words);

        var outside = await child.PostAsJsonAsync($"{Base()}/assign", new AssignTowerTokenDto(run.RunId,
            run.Tokens.Single(t => t.Word == "cat").TokenId, run.Towers.Single(t => t.Prompt == "Katze").TowerId, 5));
        // Red if the place were not checked against the field: a sixth tower would collect words.
        Assert.Equal(HttpStatusCode.BadRequest, outside.StatusCode);
    }

    [Fact]
    public async Task FuenfFreiGeschrieben_ErgebenFuenfundzwanzig_TurmSteigt_UndWoerterSindVerbraucht()
    {
        var (child, _, run) = await TowerWithWordsAsync(5);
        var state = await StartedAsync(child, run);
        // Red if the free prompt carried a help: the mask or the letters would give the word away before the answer.
        Assert.Null(state.Current!.Pattern);
        Assert.Null(state.Current.Letters);

        TowerUpgradeAnswerResult result = null!;
        for (var i = 0; i < 5; i++)
        {
            var asked = state.Current!.Prompt;
            result = await AnswerRightAsync(child, run, state);
            Assert.True(result.Correct);
            Assert.Equal(5, result.PointsAwarded);
            // The word is revealed with the result, not before.
            Assert.Equal(AnswerOf[asked], result.Expected);
            state = result.State;
        }

        // Red if 25 did not pass or the tower did not rise.
        Assert.True(result.State.Succeeded);
        Assert.Equal(25, result.State.Points);
        Assert.Equal(new TowerSlotState(0, 2, 0, 5, false), result.State.Tower);
        // Red if the words stayed: the next upgrade would need no new words.
        Assert.Equal(0, UnusedWordsAt(run.RunId, 0));
    }

    [Fact]
    public async Task ZweiMitKaestchen_DieUebrigenFrei_Ergeben26_UndAuchDasUngefragteWortIstVerbraucht()
    {
        var (child, _, run) = await TowerWithWordsAsync(7);
        var state = await StartedAsync(child, run);

        for (var i = 0; i < 2; i++)
        {
            state = await EaseAsync(child, run, state, TowerUpgradeEase.LetterBoxes);
            var answer = AnswerOf[state.Current!.Prompt];
            // Red if the boxes did not show one box per letter of the word to write.
            Assert.Equal(new string('_', answer.Length), state.Current.Pattern);
            var boxed = await AnswerRightAsync(child, run, state);
            Assert.Equal(3, boxed.PointsAwarded);
            state = boxed.State;
        }
        for (var i = 0; i < 3; i++) state = (await AnswerRightAsync(child, run, state)).State;
        Assert.Equal(21, state.Points);
        Assert.Null(state.Succeeded);

        var last = await AnswerRightAsync(child, run, state);

        // The father's example: 3 + 3 + 5 + 5 + 5 + 5 = 26, with one word of seven never asked.
        Assert.Equal(26, last.State.Points);
        Assert.True(last.State.Succeeded);
        // Red if only the asked words were used up: the seventh would carry over to the next upgrade.
        Assert.Equal(0, UnusedWordsAt(run.RunId, 0));
    }

    [Fact]
    public async Task VierundzwanzigPunkte_ReichenNicht_DerRutschLaeuftWeiter()
    {
        var (child, _, run) = await TowerWithWordsAsync(7);
        var state = await StartedAsync(child, run);
        state = await EaseAsync(child, run, state, TowerUpgradeEase.LetterBoxes);
        state = await EaseAsync(child, run, state, TowerUpgradeEase.LetterScramble);
        state = (await AnswerRightAsync(child, run, state)).State;
        state = await EaseAsync(child, run, state, TowerUpgradeEase.LetterBoxes);
        state = (await AnswerRightAsync(child, run, state)).State;
        for (var i = 0; i < 4; i++) state = (await AnswerRightAsync(child, run, state)).State;

        // 1 + 3 + 4 * 5 = 24: red if the goal were 24 or lower.
        Assert.Equal(24, state.Points);
        Assert.Null(state.Succeeded);
        Assert.Equal(1, state.WordsLeft);
        Assert.True((await AnswerRightAsync(child, run, state)).State.Succeeded);
    }

    [Fact]
    public async Task Buchstaben_GebenDieBuchstabenDesWortes_UndEinenPunkt_ZurueckGehtNicht()
    {
        var (child, _, run) = await TowerWithWordsAsync(5);
        var state = await StartedAsync(child, run);
        state = await EaseAsync(child, run, state, TowerUpgradeEase.LetterScramble);
        var answer = AnswerOf[state.Current!.Prompt];

        // Red if the scramble help did not carry the word's letters.
        Assert.Equal(answer.Order(), string.Concat(state.Current.Letters!).Order());

        var back = await child.PostAsJsonAsync($"{Base()}/runs/{run.RunId}/upgrade/ease",
            new EaseTowerUpgradeDto(state.Current!.Order, TowerUpgradeEase.LetterBoxes), Json);
        // Red if a weaker help could be chosen after a stronger one.
        Assert.Equal(HttpStatusCode.BadRequest, back.StatusCode);

        var result = await AnswerRightAsync(child, run, state);
        Assert.Equal(1, result.PointsAwarded);
        // 1 point with four words left: 1 + 20 < 25, the round ends at once and the tower keeps its words.
        Assert.False(result.State.Succeeded);
        Assert.Equal(5, UnusedWordsAt(run.RunId, 0));
    }

    [Fact]
    public async Task Fehler_GibtNull_UndEndetDenRutsch_WennFuenfundzwanzigNichtMehrErreichbar()
    {
        var (child, _, run) = await TowerWithWordsAsync(5);
        var state = await StartedAsync(child, run);
        var asked = state.Current!.Prompt;

        var miss = await AnswerAsync(child, run, state, "zzz");

        Assert.False(miss.Correct);
        Assert.Equal(0, miss.PointsAwarded);
        Assert.Equal(AnswerOf[asked], miss.Expected);
        // Red without the out-of-reach rule: four free words could bring only 20, the round would run on to no end.
        Assert.False(miss.State.Succeeded);
        Assert.Null(miss.State.Current);
        // Red if a failed round used the words up.
        Assert.Equal(new TowerSlotState(0, 1, 5, 5, true), miss.State.Tower);
    }

    [Fact]
    public async Task Verlassen_VerwirftDenRutsch_DerTurmBehaeltSeineWoerter()
    {
        var (child, _, run) = await TowerWithWordsAsync(6);
        var state = await StartedAsync(child, run);
        state = (await AnswerRightAsync(child, run, state)).State;
        Assert.Equal(5, state.Points);

        var left = await child.PostAsync($"{Base()}/runs/{run.RunId}/upgrade/cancel", null);
        var after = (await left.Content.ReadFromJsonAsync<TowerUpgradeState>(Json))!;
        Assert.False(after.Succeeded);
        Assert.Equal(6, after.Tower.Words);

        var late = await child.PostAsJsonAsync($"{Base()}/runs/{run.RunId}/upgrade/answer", new AnswerTowerUpgradeDto(0, "dog"));
        // Red if the left round still took answers: its points would come back.
        Assert.Equal(HttpStatusCode.Conflict, late.StatusCode);
        Assert.Contains("tower_upgrade_none", await late.Content.ReadAsStringAsync());

        // A new round starts from nothing.
        Assert.Equal(0, (await StartedAsync(child, run)).Points);
    }

    [Fact]
    public async Task NeuerStart_VerlaesstDenOffenenRutsch_UndLaufende_SchliesstIhn()
    {
        var (child, _, run) = await TowerWithWordsAsync(5);
        var first = await StartedAsync(child, run);
        await AnswerRightAsync(child, run, first);

        // Red if a second start kept the first round's points (or two rounds ran at once).
        Assert.Equal(0, (await StartedAsync(child, run)).Points);

        await child.PostAsJsonAsync($"{Base()}/runs/{run.RunId}/end", new EndTowerRunDto(1));
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        // Red if the run's end left a round open.
        Assert.False(await db.TowerUpgradeRounds.AnyAsync(r => r.RunId == run.RunId && r.EndedAt == null));
    }

    [Fact]
    public async Task Geschriebenes_Wort_ZaehltAlsTippantwort_EinmalJeTag_UndHebtDenWissensgradUeberDieZuordnung()
    {
        var (child, positionId, run) = await TowerWithWordsAsync(5);
        var state = await StartedAsync(child, run);
        var asked = state.Current!.Prompt;

        var result = await AnswerRightAsync(child, run, state);

        // Red if the game's cap at the pick (40) still held for written words.
        Assert.Equal(100, result.Knowledge!.To);

        // A second round on the same day: five right answers ask every word once, the first one again.
        await child.PostAsync($"{Base()}/runs/{run.RunId}/upgrade/cancel", null);
        state = await StartedAsync(child, run);
        for (var i = 0; i < 5; i++) state = (await AnswerRightAsync(child, run, state)).State;
        Assert.True(state.Succeeded);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var written = await db.ItemReviewEvents
            .Where(e => e.PlanPositionId == positionId && e.StageValue != TowerGameService.AssignStage)
            .Join(db.Vocabularies, e => e.VocabularyId, v => v.Id, (e, v) => new { e, v.Translation })
            .Where(x => x.Translation == asked).Select(x => x.e).ToListAsync();
        Assert.Equal(2, written.Count);
        Assert.All(written, e => Assert.Equal(ItemReviewSource.Game, e.Source));
        // Red if the written answer were booked as a pick (stage 0) instead of its typing stage.
        Assert.All(written, e => Assert.Equal((int)TestStage.FreeText, e.StageValue));
        // Red if every written answer moved the box: repeating rounds would farm the word up.
        Assert.Single(written, e => e.BoxBefore != null);
    }

    [Fact]
    public async Task Geschriebene_Woerter_FuellenWederTruheNochSerie()
    {
        var (child, _, run) = await TowerWithWordsAsync(5);
        var before = (await child.GetFromJsonAsync<TowerGameOverview>(Base()))!.Progress.WordsToday;
        var state = await StartedAsync(child, run);
        for (var i = 0; i < 5; i++) state = (await AnswerRightAsync(child, run, state)).State;

        // Red if the chest and the streak counted written words: a repeatable round would fill them without new words.
        Assert.Equal(before, (await child.GetFromJsonAsync<TowerGameOverview>(Base()))!.Progress.WordsToday);
    }

    [Fact]
    public async Task Schreibzeit_ZaehltNichtAlsSpielzeit()
    {
        var (child, _, run) = await TowerWithWordsAsync(5);
        var state = await StartedAsync(child, run);
        int Played()
        {
            using var scope = factory.Services.CreateScope();
            return scope.ServiceProvider.GetRequiredService<PuglingDbContext>().TowerGameRuns
                .Where(r => r.Id == run.RunId).Select(r => r.PlayedSeconds).Single();
        }
        var before = Played();
        // The child thought for five minutes over the word.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var r = db.TowerGameRuns.Single(x => x.Id == run.RunId);
            r.LastBeatAt = r.LastBeatAt.AddMinutes(-5);
            db.SaveChanges();
        }

        await AnswerRightAsync(child, run, state);
        await child.PostAsync($"{Base()}/runs/{run.RunId}/heartbeat", null);

        // Red if a writing call counted like a beat (it would add the clamp of 20 seconds) or did not reset the clock
        // (the heartbeat after it would).
        Assert.InRange(Played() - before, 0, 2);
    }

    [Fact]
    public async Task GezeigteHilfe_Bindet_VerlassenBuchtDasWortAlsFehler()
    {
        var (child, positionId, run) = await TowerWithWordsAsync(5);
        var state = await StartedAsync(child, run);
        state = await EaseAsync(child, run, state, TowerUpgradeEase.LetterScramble);
        var peeked = state.Current!.Prompt;

        await child.PostAsync($"{Base()}/runs/{run.RunId}/upgrade/cancel", null);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var written = await db.ItemReviewEvents
            .Where(e => e.PlanPositionId == positionId && e.StageValue != TowerGameService.AssignStage)
            .Join(db.Vocabularies, e => e.VocabularyId, v => v.Id, (e, v) => new { e, v.Translation })
            .Where(x => x.Translation == peeked).Select(x => x.e).SingleAsync();
        // Red if leaving after a peek booked nothing: the next round could write the word "from memory" for full points,
        // its first counted answer of the day moving the box and the grade.
        Assert.False(written.WasCorrect);
        Assert.Equal((int)TestStage.LetterScramble, written.StageValue);
        Assert.NotNull(written.BoxBefore);
    }

    [Fact]
    public async Task Doppeltipp_TrifftNichtDasNaechsteWort()
    {
        var (child, positionId, run) = await TowerWithWordsAsync(5);
        var state = await StartedAsync(child, run);
        var first = state.Current!;
        var answered = await AnswerRightAsync(child, run, state);

        // The same request again, a few milliseconds late.
        var repeat = await child.PostAsJsonAsync($"{Base()}/runs/{run.RunId}/upgrade/answer",
            new AnswerTowerUpgradeDto(first.Order, AnswerOf[first.Prompt]));
        // Red if the answer named no word: the repeat would be graded against word 2 - a miss that fails the round.
        Assert.Equal(HttpStatusCode.Conflict, repeat.StatusCode);

        var lateEase = await child.PostAsJsonAsync($"{Base()}/runs/{run.RunId}/upgrade/ease",
            new EaseTowerUpgradeDto(first.Order, TowerUpgradeEase.LetterBoxes), Json);
        // Red if a late help request eased the next word and cut its points.
        Assert.Equal(HttpStatusCode.Conflict, lateEase.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        Assert.Equal(1, await db.ItemReviewEvents.CountAsync(e => e.PlanPositionId == positionId
            && e.StageValue != TowerGameService.AssignStage));
        var round = await db.TowerUpgradeRounds.Include(r => r.Words).SingleAsync(r => r.RunId == run.RunId);
        Assert.Equal(5, round.Points);
        Assert.All(round.Words.Where(w => w.AnsweredAt == null), w => Assert.Equal(TowerUpgradeEase.Free, w.Ease));
        Assert.Equal(answered.State.Current!.Order, round.Words.OrderBy(w => w.Order).First(w => w.AnsweredAt == null).Order);
    }

    [Fact]
    public async Task Schliessen_WechseltDenStempel_DamitEineParalleleAntwortVerliert()
    {
        var (child, _, run) = await TowerWithWordsAsync(5);
        await StartedAsync(child, run);
        Guid StampOfFirst()
        {
            using var scope = factory.Services.CreateScope();
            return scope.ServiceProvider.GetRequiredService<PuglingDbContext>().TowerUpgradeRounds
                .Where(r => r.RunId == run.RunId).OrderBy(r => r.Id).Select(r => r.ConcurrencyStamp).First();
        }
        var before = StampOfFirst();

        await StartedAsync(child, run);

        // Red if closing kept the stamp: an answer to the first round read before the new start would still save and pass
        // it, while the new round holds the same words for a second level.
        Assert.NotEqual(before, StampOfFirst());
    }

    [Fact]
    public async Task Geschriebene_Woerter_ZaehlenNichtFuerDieMissionTurmwoerter()
    {
        var (child, _, run) = await TowerWithWordsAsync(5);
        int Metric()
        {
            using var scope = factory.Services.CreateScope();
            var today = scope.ServiceProvider.GetRequiredService<LearningDay>().Today;
            return scope.ServiceProvider.GetRequiredService<MetricsService>()
                .ValueAsync(1, ProgressMetric.TowerWordsCorrect, today, today, today).GetAwaiter().GetResult();
        }
        var before = Metric();
        var state = await StartedAsync(child, run);
        for (var i = 0; i < 5; i++) state = (await AnswerRightAsync(child, run, state)).State;

        // Red if the mission metric counted written words: a repeatable round would pay tower-word missions.
        Assert.Equal(before, Metric());
    }

    [Fact]
    public async Task Schreiben_NurDasKindSelbst_UndNichtNachDemLaufende()
    {
        var (child, _, run) = await TowerWithWordsAsync(5);
        var father = await TestApi.AdultAsync(factory);

        // Red if the write endpoints lost the student check: the supervisor could write for the child.
        Assert.Equal(HttpStatusCode.Forbidden, (await StartUpgradeAsync(father, run)).StatusCode);

        await child.PostAsJsonAsync($"{Base()}/runs/{run.RunId}/end", new EndTowerRunDto(1));
        var late = await StartUpgradeAsync(child, run);
        // Red if an ended level still took a writing round.
        Assert.Equal(HttpStatusCode.Conflict, late.StatusCode);
        Assert.Contains("tower_game_run_closed", await late.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Buchstaben_FuerEinNichtMischbaresWort_WerdenAbgelehnt()
    {
        ResetTowerGame();
        (string Front, string Back)[] hyphen = [.. Enumerable.Range(1, 5).Select(i => ($"ice-cream{i}", $"Eis{i}"))];
        var father = await TestApi.AdultAsync(factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, hyphen);
        var (_, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, stage: 1);
        var child = await TestApi.ChildAsync(factory);
        var run = (await (await child.PostAsJsonAsync($"{Base()}/runs", new StartTowerRunDto(positionId)))
            .Content.ReadFromJsonAsync<TowerRunResponse>())!;
        foreach (var (front, back) in hyphen)
            await child.PostAsJsonAsync($"{Base()}/assign", new AssignTowerTokenDto(run.RunId,
                run.Tokens.Single(t => t.Word == front).TokenId, run.Towers.Single(t => t.Prompt == back).TowerId, 0));
        var state = await StartedAsync(child, run);
        Assert.False(state.Current!.Scramblable);

        var res = await child.PostAsJsonAsync($"{Base()}/runs/{run.RunId}/upgrade/ease",
            new EaseTowerUpgradeDto(state.Current.Order, TowerUpgradeEase.LetterScramble), Json);

        // Red if the scramble help were taken for a hyphenated word: the child would see boxes and earn 1 point instead of 3.
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Tuerme_ZeigenStufeUndWoerterJePlatz()
    {
        var (child, _, run) = await TowerWithWordsAsync(3);
        await GiveAsync(child, run, 3, 2);

        var towers = (await child.GetFromJsonAsync<List<TowerSlotState>>($"{Base()}/runs/{run.RunId}/towers"))!;

        Assert.Equal(TowerGameService.TowerSlots, towers.Count);
        Assert.Equal(3, towers[0].Words);
        Assert.Equal(1, towers[2].Words);
        Assert.All(towers, t => Assert.Equal(1, t.Level));
    }
}
