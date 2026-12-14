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
/// server; from level + 2 words (B-1622) a round asks each once to the end (B-1245), grades every written answer with the exercise rule,
/// pays 5/3/1 points by the help chosen before the answer and passes with five points per needed word (the tower rises, only the
/// words written from memory are used up). A failed or left round keeps every word, and after any round the tower waits
/// for a new word. Written answers are booked as typed answers of the game.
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

    private static async Task<TowerUpgradeState> StartedAsync(HttpClient child, TowerRunResponse run, int slot = 0)
    {
        var res = await StartUpgradeAsync(child, run, slot);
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

    /// <summary>Gives the words <paramref name="from"/> to <paramref name="from"/>+<paramref name="count"/>-1 to the tower at <paramref name="slot"/>.</summary>
    private static async Task<TowerAssignResult> GiveManyAsync(HttpClient child, TowerRunResponse run, int from, int count, int slot)
    {
        TowerAssignResult last = null!;
        for (var i = from; i < from + count; i++) Assert.True((last = await GiveAsync(child, run, i, slot)).Correct);
        return last;
    }

    private static async Task StartRefusedAsync(HttpClient child, TowerRunResponse run, string code, int slot = 0)
    {
        var res = await StartUpgradeAsync(child, run, slot);
        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Contains(code, await res.Content.ReadAsStringAsync());
    }

    private async Task<TowerSlotState> TowerAsync(HttpClient child, TowerRunResponse run, int slot = 0) =>
        (await child.GetFromJsonAsync<List<TowerSlotState>>($"{Base()}/runs/{run.RunId}/towers"))![slot];

    [Fact]
    public async Task Turm_AufStufeEins_BrauchtDreiWoerter_Und15Punkte()
    {
        var (child, _, run) = await TowerWithWordsAsync(2);

        // B-1622: level + 2 words. Red if two words already counted (a threshold below three).
        var refused = await StartUpgradeAsync(child, run);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        var body = await refused.Content.ReadAsStringAsync();
        Assert.Contains("tower_upgrade_not_ready", body);
        // The refusal names the threshold of this level, not a fixed one.
        Assert.Contains("2 of 3 words", body);

        var third = await GiveAsync(child, run, 2, 0);
        // Red if the old fixed four came back: three words would not be ready on level 1.
        Assert.Equal(new TowerSlotState(0, 1, 3, 3, true, false), third.Tower);

        var state = await StartedAsync(child, run);
        Assert.Equal(3, state.WordsLeft);
        // Decision 4: five points per needed word. Red if the fixed 20 stayed - three words could never pass.
        Assert.Equal(15, state.PointsNeeded);
        Assert.Contains(state.Current!.Prompt, Words.Take(3).Select(w => w.Back));

        for (var i = 0; i < 3; i++) state = (await AnswerRightAsync(child, run, state)).State;
        Assert.True(state.Succeeded);
        Assert.Equal(15, state.Points);
        // The result keeps the threshold the round was played for, not the one of the risen tower.
        Assert.Equal(15, state.PointsNeeded);
        Assert.Equal(new TowerSlotState(0, 2, 0, 4, false, true), state.Tower);
    }

    [Fact]
    public async Task Turm_AufStufeZwei_BrauchtVierWoerter_Und20Punkte()
    {
        var (child, _, run) = await TowerWithWordsAsync(3);
        var state = await StartedAsync(child, run);
        for (var i = 0; i < 3; i++) state = (await AnswerRightAsync(child, run, state)).State;
        Assert.Equal(2, state.Tower!.Level);

        // Three new words are enough on level 1 but not on level 2. Red if the threshold did not grow with the level.
        await GiveManyAsync(child, run, 3, 3, 0);
        Assert.Equal(new TowerSlotState(0, 2, 3, 4, false, false), await TowerAsync(child, run));
        var refused = await StartUpgradeAsync(child, run);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Contains("3 of 4 words", await refused.Content.ReadAsStringAsync());

        var fourth = await GiveAsync(child, run, 6, 0);
        Assert.Equal(new TowerSlotState(0, 2, 4, 4, true, false), fourth.Tower);
        state = await StartedAsync(child, run);
        Assert.Equal(20, state.PointsNeeded);

        // 3 * 5 = 15 would pass on level 1; on level 2 it fails. Red if the points did not grow with the words.
        state = (await AnswerAsync(child, run, state, "zzz")).State;
        for (var i = 0; i < 3; i++) state = (await AnswerRightAsync(child, run, state)).State;
        Assert.Equal(15, state.Points);
        Assert.False(state.Succeeded);
        Assert.Equal(2, state.Tower!.Level);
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
            run.Tokens.Single(t => t.Word == "cat").TokenId, run.Towers.Single(t => t.Prompt == "Katze").TowerId,
            TowerGameService.MaxTowerPlaces));
        // Red if the place were not checked at all: a client could invent towers without end.
        Assert.Equal(HttpStatusCode.BadRequest, outside.StatusCode);
    }

    /// <summary>
    /// A map decides how many tower places it has, and the largest has six. Red if the place were checked against
    /// <see cref="TowerGameService.TowerSlots"/> (five) again: the sixth tower of that map could never take a word.
    /// </summary>
    [Fact]
    public async Task SechsterTurm_NimmtWoerter_UndLaesstSichVerbessern()
    {
        var (child, _, run) = await StartRunAsync();

        var last = await GiveManyAsync(child, run, 0, 4, slot: 5);

        Assert.Equal(4, last.Tower!.Words);
        Assert.True((await TowerAsync(child, run, 5)).UpgradeReady);
        Assert.Equal(5, (await StartedAsync(child, run, 5)).Slot);
    }

    /// <summary>
    /// The read a client falls back on when the reply to an answer got lost: red if it showed the word already graded
    /// instead of the next one, or lost the result of a round that ended with the lost reply.
    /// </summary>
    [Fact]
    public async Task Rutsch_LaesstSichNachlesen_OffenUndNachDemEnde()
    {
        var (child, _, run) = await TowerWithWordsAsync(4);
        var none = await child.GetAsync($"{Base()}/runs/{run.RunId}/upgrade");
        Assert.Equal(HttpStatusCode.Conflict, none.StatusCode);
        Assert.Contains("tower_upgrade_none", await none.Content.ReadAsStringAsync());

        var state = await StartedAsync(child, run);
        var first = await AnswerRightAsync(child, run, state);
        var read = (await child.GetFromJsonAsync<TowerUpgradeState>($"{Base()}/runs/{run.RunId}/upgrade", Json))!;
        Assert.Equal(first.State.Current!.Order, read.Current!.Order);
        Assert.Equal(5, read.Points);
        Assert.Null(read.Succeeded);

        state = first.State;
        while (state.Current is not null) state = (await AnswerRightAsync(child, run, state)).State;
        read = (await child.GetFromJsonAsync<TowerUpgradeState>($"{Base()}/runs/{run.RunId}/upgrade", Json))!;
        Assert.True(read.Succeeded);
        Assert.Null(read.Current);
        Assert.Equal(2, read.Tower.Level);
    }

    [Fact]
    public async Task VierFreiGeschrieben_ErgebenZwanzig_TurmSteigt_UndWoerterSindVerbraucht()
    {
        var (child, _, run) = await TowerWithWordsAsync(4);
        var state = await StartedAsync(child, run);
        // Red if the free prompt carried a help: the mask or the letters would give the word away before the answer.
        Assert.Null(state.Current!.Pattern);
        Assert.Null(state.Current.Letters);

        TowerUpgradeAnswerResult result = null!;
        for (var i = 0; i < 4; i++)
        {
            var asked = state.Current!.Prompt;
            result = await AnswerRightAsync(child, run, state);
            Assert.True(result.Correct);
            Assert.Equal(5, result.PointsAwarded);
            // The word is revealed with the result, not before.
            Assert.Equal(AnswerOf[asked], result.Expected);
            state = result.State;
        }

        // Red if 20 did not pass or the tower did not rise.
        Assert.True(result.State.Succeeded);
        Assert.Equal(20, result.State.Points);
        Assert.Equal(4, result.State.WordsUsed);
        Assert.Equal(new TowerSlotState(0, 2, 0, 4, false, true), result.State.Tower);
        // Red if the words stayed: the next upgrade would need no new words.
        Assert.Equal(0, UnusedWordsAt(run.RunId, 0));
    }

    [Fact]
    public async Task Erfolg_LaeuftBisZumLetztenWort_UndVerbrauchtNurDieFreiGeschriebenen()
    {
        var (child, _, run) = await TowerWithWordsAsync(7);
        var state = await StartedAsync(child, run);

        var helped = new List<string>();
        for (var i = 0; i < 2; i++)
        {
            state = await EaseAsync(child, run, state, TowerUpgradeEase.LetterBoxes);
            var answer = AnswerOf[state.Current!.Prompt];
            // Red if the boxes did not show one box per letter of the word to write.
            Assert.Equal(new string('_', answer.Length), state.Current.Pattern);
            helped.Add(state.Current.Prompt);
            var boxed = await AnswerRightAsync(child, run, state);
            Assert.Equal(3, boxed.PointsAwarded);
            state = boxed.State;
        }
        for (var i = 0; i < 4; i++) state = (await AnswerRightAsync(child, run, state)).State;

        // 3 + 3 + 4 * 5 = 26: the goal is met with one word to come. Red if the round still ended at the goal.
        Assert.Equal(26, state.Points);
        Assert.Null(state.Succeeded);
        Assert.Equal(1, state.WordsLeft);

        var last = await AnswerRightAsync(child, run, state);

        Assert.Equal(31, last.State.Points);
        Assert.True(last.State.Succeeded);
        Assert.Equal(5, last.State.WordsUsed);
        // Red if every word were used up (B-1159's rule): the two helped words must stay for the next round.
        Assert.Equal(2, UnusedWordsAt(run.RunId, 0));
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var kept = await db.TowerGameRunItems.Where(i => i.RunId == run.RunId && i.Slot == 0 && i.ConsumedAt == null)
            .Join(db.ExerciseItems, i => i.ExerciseItemId, e => e.Id, (i, e) => e.VocabularyId)
            .Join(db.Vocabularies, id => id, v => v.Id, (id, v) => v.Translation).ToListAsync();
        Assert.Equal(helped.Order(), kept.Order());
    }

    [Fact]
    public async Task VierzehnPunkte_ReichenNicht_UndDieRundeLaeuftTrotzdemBisZumEnde()
    {
        var (child, _, run) = await TowerWithWordsAsync(4);
        var state = await StartedAsync(child, run);
        state = await EaseAsync(child, run, state, TowerUpgradeEase.LetterBoxes);
        state = (await AnswerRightAsync(child, run, state)).State;
        state = await EaseAsync(child, run, state, TowerUpgradeEase.LetterScramble);
        state = (await AnswerRightAsync(child, run, state)).State;
        state = (await AnswerRightAsync(child, run, state)).State;
        // 3 + 1 + 5 = 9 with one word left: level 1's 15 is out of reach. Red if the round still ended early (B-1159's rule).
        Assert.Null(state.Succeeded);
        Assert.Equal(1, state.WordsLeft);

        var last = await AnswerRightAsync(child, run, state);

        // 14: red if the goal were 14 or lower.
        Assert.Equal(14, last.State.Points);
        Assert.False(last.State.Succeeded);
        Assert.Equal(0, last.State.WordsUsed);
        // Red if a failed round used words up.
        Assert.Equal(4, UnusedWordsAt(run.RunId, 0));
    }

    [Fact]
    public async Task EinFehler_KostetNichtDenTurm_WennDieUebrigenZwanzigBringen()
    {
        var (child, _, run) = await TowerWithWordsAsync(5);
        var state = await StartedAsync(child, run);
        var asked = state.Current!.Prompt;

        var miss = await AnswerAsync(child, run, state, "zzz");

        Assert.False(miss.Correct);
        Assert.Equal(0, miss.PointsAwarded);
        Assert.Equal(AnswerOf[asked], miss.Expected);
        // Red if the copy form were not sent: the game could only compare against the whole entry.
        Assert.Equal(AnswerOf[asked], miss.Copy);
        // Red if a miss still ended the round: the four words left would not be practised.
        Assert.Null(miss.State.Succeeded);
        Assert.Equal(4, miss.State.WordsLeft);
        state = miss.State;
        for (var i = 0; i < 4; i++) state = (await AnswerRightAsync(child, run, state)).State;

        Assert.True(state.Succeeded);
        Assert.Equal(20, state.Points);
        // Red if the missed word were used up with the others.
        Assert.Equal(1, UnusedWordsAt(run.RunId, 0));
    }

    [Fact]
    public async Task Buchstaben_GebenDieBuchstabenDesWortes_UndEinenPunkt_ZurueckGehtNicht()
    {
        var (child, _, run) = await TowerWithWordsAsync(4);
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
        // Every next word starts without a help again.
        Assert.Equal(TowerUpgradeEase.Free, result.State.Current!.Ease);
        Assert.Null(result.State.Succeeded);
    }

    [Fact]
    public async Task NachFehlschlag_WartetDerTurm_BisEinNeuesWortKommt()
    {
        var (child, _, run) = await TowerWithWordsAsync(4);
        var state = await StartedAsync(child, run);
        for (var i = 0; i < 4; i++) state = (await AnswerAsync(child, run, state, "zzz")).State;
        Assert.False(state.Succeeded);
        // Red if the failed round's state did not report the wait: the game would offer a round the server refuses.
        Assert.Equal(new TowerSlotState(0, 1, 4, 3, false, true), state.Tower);

        // Red without the wait: the same four words could be retried at once, without anything new learnt.
        await StartRefusedAsync(child, run, "tower_upgrade_needs_new_word");
        Assert.Equal(new TowerSlotState(0, 1, 4, 3, false, true), await TowerAsync(child, run));

        // A word for another tower does not lift this tower's wait.
        await GiveAsync(child, run, 4, 1);
        await StartRefusedAsync(child, run, "tower_upgrade_needs_new_word");

        var fresh = await GiveAsync(child, run, 5, 0);
        // Red if a new word did not lift the wait.
        Assert.Equal(new TowerSlotState(0, 1, 5, 3, true, false), fresh.Tower);
        Assert.Equal(5, (await StartedAsync(child, run)).WordsLeft);
        // Red if the wait read an older round than the newest: the open round holds the fifth word already.
        await StartRefusedAsync(child, run, "tower_upgrade_needs_new_word");
    }

    [Fact]
    public async Task NachErfolg_WartetDerTurm_AuchWennGenugWoerterBlieben()
    {
        var (child, _, run) = await TowerWithWordsAsync(8);
        var state = await StartedAsync(child, run);
        for (var i = 0; i < 8; i++)
        {
            if (i % 2 == 0) state = await EaseAsync(child, run, state, TowerUpgradeEase.LetterBoxes);
            state = (await AnswerRightAsync(child, run, state)).State;
        }

        // 4 * 3 + 4 * 5 = 32: passed, the four helped words stay.
        Assert.True(state.Succeeded);
        Assert.Equal(4, UnusedWordsAt(run.RunId, 0));
        // Red if the wait read only the word count: four words left would open the next round at once (decision 5).
        Assert.Equal(new TowerSlotState(0, 2, 4, 4, false, true), state.Tower);
        await StartRefusedAsync(child, run, "tower_upgrade_needs_new_word");
    }

    [Fact]
    public async Task Verlassen_VerwirftDenRutsch_UndZaehltAlsVersuch()
    {
        var (child, _, run) = await TowerWithWordsAsync(4);
        var state = await StartedAsync(child, run);
        state = (await AnswerRightAsync(child, run, state)).State;
        Assert.Equal(5, state.Points);

        var left = await child.PostAsync($"{Base()}/runs/{run.RunId}/upgrade/cancel", null);
        var after = (await left.Content.ReadFromJsonAsync<TowerUpgradeState>(Json))!;
        Assert.False(after.Succeeded);
        Assert.Equal(4, after.Tower.Words);
        Assert.True(after.Tower.WaitsForNewWord);

        var late = await child.PostAsJsonAsync($"{Base()}/runs/{run.RunId}/upgrade/answer", new AnswerTowerUpgradeDto(1, "dog"));
        // Red if the left round still took answers: its points would come back.
        Assert.Equal(HttpStatusCode.Conflict, late.StatusCode);
        Assert.Contains("tower_upgrade_none", await late.Content.ReadAsStringAsync());

        // Red if leaving did not count as a try: cancelling a weak round would be a free retry.
        await StartRefusedAsync(child, run, "tower_upgrade_needs_new_word");
        await GiveAsync(child, run, 4, 0);
        // A new round starts from nothing.
        Assert.Equal(0, (await StartedAsync(child, run)).Points);
    }

    [Fact]
    public async Task OffenerRutsch_IstEinVersuch_EinAndererTurmVerlaesstIhn_UndLaufende_SchliesstIhn()
    {
        var (child, _, run) = await TowerWithWordsAsync(4);
        await GiveManyAsync(child, run, 4, 4, 1);
        var first = await StartedAsync(child, run);
        await AnswerRightAsync(child, run, first);

        // Red if a start on the same tower replaced its open round: an app closed on a weak round would retry for free.
        await StartRefusedAsync(child, run, "tower_upgrade_needs_new_word");

        // Another tower may start; it leaves the open round (one open round per run).
        Assert.Equal(0, (await StartedAsync(child, run, 1)).Points);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            Assert.Equal(1, await db.TowerUpgradeRounds.CountAsync(r => r.RunId == run.RunId && r.EndedAt == null));
        }

        await child.PostAsJsonAsync($"{Base()}/runs/{run.RunId}/end", new EndTowerRunDto(1));
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            // Red if the run's end left a round open.
            Assert.False(await db.TowerUpgradeRounds.AnyAsync(r => r.RunId == run.RunId && r.EndedAt == null));
        }
    }

    [Fact]
    public async Task Geschriebenes_Wort_ZaehltAlsTippantwort_EinmalJeTag_UndHebtDenWissensgradUeberDieZuordnung()
    {
        var (child, positionId, run) = await TowerWithWordsAsync(4);
        var state = await StartedAsync(child, run);
        var asked = state.Current!.Prompt;

        var result = await AnswerRightAsync(child, run, state);

        // Red if the game's cap at the pick (40) still held for written words.
        Assert.Equal(100, result.Knowledge!.To);

        // A second round on the same day after a new word: five right answers ask every word once, the first one again.
        await child.PostAsync($"{Base()}/runs/{run.RunId}/upgrade/cancel", null);
        await GiveAsync(child, run, 4, 0);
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

    /// <summary>
    /// A write error that is no collision must not be answered as one. Red if "a round is open" decided it again: the round
    /// being answered is still open after the failed save, so the child would be told to try again for ever and the error
    /// would reach no log.
    /// </summary>
    [Fact]
    public async Task EchterSchreibfehler_IstKeinKonflikt()
    {
        var (child, _, run) = await TowerWithWordsAsync(4);
        var state = await StartedAsync(child, run);
        void Sql(string sql)
        {
            using var scope = factory.Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<PuglingDbContext>().Database.ExecuteSqlRaw(sql);
        }
        Sql("CREATE TRIGGER TowerUpgradeProbe BEFORE INSERT ON ItemReviewEvents BEGIN SELECT RAISE(ABORT, 'probe'); END;");
        try
        {
            var res = await child.PostAsJsonAsync($"{Base()}/runs/{run.RunId}/upgrade/answer",
                new AnswerTowerUpgradeDto(state.Current!.Order, AnswerOf[state.Current.Prompt]));

            Assert.Equal(HttpStatusCode.InternalServerError, res.StatusCode);
        }
        finally
        {
            Sql("DROP TRIGGER TowerUpgradeProbe;");
        }
        // Nothing of the failed answer stayed: the same word is still asked and can be answered.
        Assert.Equal(5, (await AnswerRightAsync(child, run, state)).PointsAwarded);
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
        var (child, _, run) = await TowerWithWordsAsync(4);
        await GiveManyAsync(child, run, 4, 4, 1);
        await StartedAsync(child, run);
        Guid StampOfFirst()
        {
            using var scope = factory.Services.CreateScope();
            return scope.ServiceProvider.GetRequiredService<PuglingDbContext>().TowerUpgradeRounds
                .Where(r => r.RunId == run.RunId).OrderBy(r => r.Id).Select(r => r.ConcurrencyStamp).First();
        }
        var before = StampOfFirst();

        await StartedAsync(child, run, 1);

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

    // B-992: the second row is a word-list entry with a slot word - plain letters, yet no scramble (its boxes fix the slot).
    [Theory]
    [InlineData("ice-cream{0}")]
    [InlineData("marcher{0} sur qc")]
    public async Task Buchstaben_FuerEinNichtMischbaresWort_WerdenAbgelehnt(string frontFormat)
    {
        ResetTowerGame();
        (string Front, string Back)[] hyphen = [.. Enumerable.Range(1, 5).Select(i => (string.Format(frontFormat, i), $"Eis{i}"))];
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

        Assert.Equal(TowerGameService.MaxTowerPlaces, towers.Count);
        Assert.Equal(3, towers[0].Words);
        Assert.Equal(1, towers[2].Words);
        Assert.All(towers, t => Assert.Equal(1, t.Level));
    }
}
