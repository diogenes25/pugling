using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1158 on the service level, where the review of the story found the gaps: the history from before B-732 (no box on the row),
/// the pause of a word that sits in two exercises, two answers of one word before one save, and a miss as the very first
/// answer. Own fixture, because the cases freeze the shared test clock. The child is the test host's own (id 1); the words are
/// unique per case, the fixture's database is shared.
/// </summary>
public class WissensgradBestandTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static readonly DateTimeOffset Noon = new(DateTime.UtcNow.Date.AddHours(12), TimeSpan.Zero);

    private sealed record Item(int ItemId, int ExerciseId, int VocabularyId, string Front);

    private async Task<Item[]> ExerciseAsync(params string[] fronts)
    {
        factory.Clock.FreezeAt(Noon);
        var father = await TestApi.AdultAsync(factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, [.. fronts.Select(f => (f, "Wort"))]);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var items = db.ExerciseItems.Where(i => i.ExerciseId == exerciseId).OrderBy(i => i.OrderIndex).ToList();
        return [.. items.Select((i, k) => new Item(i.Id, exerciseId, i.VocabularyId, fronts[k]))];
    }

    private static ItemReviewEvent Row(Item item, DateTime at, bool correct, int stage, string? givenAnswer, int? boxBefore) => new()
    {
        ChildId = 1,
        ItemId = item.ItemId,
        ExerciseId = item.ExerciseId,
        VocabularyId = item.VocabularyId,
        Source = ItemReviewSource.Practice,
        StageValue = stage,
        GivenAnswer = givenAnswer,
        WasCorrect = correct,
        BoxBefore = boxBefore,
        At = at,
        Day = DateOnly.FromDateTime(at),
    };

    private static ContentItem ContentOf(Item item) =>
        new(0, "Wort", item.Front, [item.Front], ItemId: item.ItemId, VocabularyId: item.VocabularyId);

    /// <summary>
    /// Rows from before B-732 carry no box: a typed answer of that time counts, a self-assessment does not (the rule of the
    /// daily evaluation). Red when the grade reads only boxed rows - every word the sons learnt before that day would be 0.
    /// The boxed marker row of another word sets where the old rows end.
    /// </summary>
    [Fact]
    public async Task Altzeilen_ohne_Kasten_zaehlen_nach_der_Regel_der_Tagesauswertung()
    {
        var items = await ExerciseAsync(TestApi.UniqueName("alt-getippt"), TestApi.UniqueName("alt-eingeschaetzt"), TestApi.UniqueName("marke"));
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var old = Noon.UtcDateTime.AddDays(-30);
        db.ItemReviewEvents.AddRange(
            Row(items[0], old, correct: true, stage: (int)TestStage.FreeText, givenAnswer: "x", boxBefore: null),
            Row(items[1], old, correct: true, stage: (int)TestStage.SelfAssess, givenAnswer: null, boxBefore: null),
            Row(items[2], Noon.UtcDateTime.AddDays(-10), correct: true, stage: (int)TestStage.FreeText, givenAnswer: "y", boxBefore: 1));
        await db.SaveChangesAsync();

        var grades = await scope.ServiceProvider.GetRequiredService<KnowledgeService>()
            .GradesAsync(1, [items[0].VocabularyId, items[1].VocabularyId], default);

        Assert.Equal(100, grades[items[0].VocabularyId]);
        Assert.Equal(0, grades[items[1].VocabularyId]);
    }

    /// <summary>
    /// A word in two exercises: the pause is read from the item answered most recently, as the list reads it. Item A was answered
    /// 20 days ago on box 3 (due after 4 days, so half is gone); item B is answered now for the first time - its jump starts from
    /// 50, what the list showed, not from 100. Red when the pause is read from item B alone (it has none).
    /// </summary>
    [Fact]
    public async Task Die_Pause_eines_Worts_gilt_ueber_alle_seine_Items()
    {
        var a = await ExerciseAsync(TestApi.UniqueName("zwei-uebungen"));
        var b = await ExerciseAsync(a[0].Front);
        Assert.Equal(a[0].VocabularyId, b[0].VocabularyId);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var before = Noon.UtcDateTime.AddDays(-20);
        db.ItemProgress.Add(new ItemProgress
        {
            ChildId = 1,
            ItemId = a[0].ItemId,
            ExerciseId = a[0].ExerciseId,
            VocabularyId = a[0].VocabularyId,
            Box = 3,
            MasteryPercent = 50,
            LastAnswerAt = before,
        });
        db.ItemReviewEvents.Add(Row(a[0], before, correct: true, stage: (int)TestStage.FreeText, givenAnswer: "x", boxBefore: 2));
        await db.SaveChangesAsync();

        var jump = await scope.ServiceProvider.GetRequiredService<ItemProgressService>().RecordAsync(1, b[0].ExerciseId,
            ContentOf(b[0]), wasCorrect: false, (int)TestStage.FreeText, "falsch", ItemReviewSource.Practice, null,
            DateOnly.FromDateTime(Noon.UtcDateTime), countsForMastery: false, accentSlip: false, errorKind: null);

        Assert.Equal(new KnowledgeJump(50, 50), jump);
    }

    /// <summary>
    /// Two answers of one word before one save (a test records all its answers, and two cards may share a word): the second
    /// sees the first. Red when the unsaved rows are left out of the history the jump starts from (0 instead of 100).
    /// </summary>
    [Fact]
    public async Task Eine_zweite_Antwort_vor_dem_Speichern_sieht_die_erste()
    {
        var items = await ExerciseAsync(TestApi.UniqueName("ein-lauf"));
        using var scope = factory.Services.CreateScope();
        var progress = scope.ServiceProvider.GetRequiredService<ItemProgressService>();
        var day = DateOnly.FromDateTime(Noon.UtcDateTime);

        var first = await progress.RecordAsync(1, items[0].ExerciseId, ContentOf(items[0]), wasCorrect: true,
            (int)TestStage.FreeText, items[0].Front, ItemReviewSource.Test, null, day, countsForMastery: true, accentSlip: false, errorKind: null);
        var second = await progress.RecordAsync(1, items[0].ExerciseId, ContentOf(items[0]), wasCorrect: true,
            (int)TestStage.FreeText, items[0].Front, ItemReviewSource.Test, null, day, countsForMastery: true, accentSlip: false, errorKind: null);

        Assert.Equal(new KnowledgeJump(0, 100), first);
        Assert.Equal(new KnowledgeJump(100, 100), second);
    }

    /// <summary>A miss on a word never known leaves nothing to take half of: no change, no negative grade.</summary>
    [Fact]
    public async Task Ein_Fehler_als_erste_Antwort_laesst_den_Wert_bei_null()
    {
        var items = await ExerciseAsync(TestApi.UniqueName("erster-fehler"));
        using var scope = factory.Services.CreateScope();

        var jump = await scope.ServiceProvider.GetRequiredService<ItemProgressService>().RecordAsync(1, items[0].ExerciseId,
            ContentOf(items[0]), wasCorrect: false, (int)TestStage.FreeText, "falsch", ItemReviewSource.Practice, null,
            DateOnly.FromDateTime(Noon.UtcDateTime), countsForMastery: true, accentSlip: false, errorKind: AnswerErrorKind.WrongWord);

        Assert.Equal(new KnowledgeJump(0, 0), jump);
    }
}
