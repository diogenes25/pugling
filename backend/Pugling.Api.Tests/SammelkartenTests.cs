using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1157 stage 1 (server): a word becomes a card when its knowledge grade first reaches the threshold; the rarity reads the
/// mistakes before it; the album names "N of M" per unit; only the owner reads it. Each case names the change that turns it red.
/// </summary>
public class SammelkartenTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private string[] Front = [];

    private async Task<(HttpClient Child, int ChildId, int PlanId, int PositionId)> SetupAsync(string pin)
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Karten-Kind"), pin }));
        var child = await TestApi.ChildAsync(factory, childId, pin);
        var tag = Guid.NewGuid().ToString("N")[..6];
        Front = [$"alpha{tag}", $"beta{tag}"];
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, (Front[0], $"a{tag}"), (Front[1], $"b{tag}"));
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId);
        return (child, childId, planId, positionId);
    }

    private static async Task<JsonElement> AlbumAsync(HttpClient child, int childId) =>
        await child.GetFromJsonAsync<JsonElement>($"/api/v1/student/children/{childId}/cards");

    /// <summary>
    /// A typed right answer lifts a word to grade 100: one card, in the album under its unit as "1 of 2". A repeated answer of the
    /// same word later does not make a second one. Red if the card is not won at the threshold (empty album), if the unit's total
    /// counts anything but its distinct words, or if a repeat (the grade is still above the threshold) books a second card.
    /// </summary>
    [Fact]
    public async Task Ein_Gemeistertes_Wort_Wird_Genau_Eine_Karte_Im_Album_Der_Unit()
    {
        var (child, childId, planId, positionId) = await SetupAsync("8431");
        var sid = await TestApi.StartPositionSessionAsync(child, planId, positionId);
        Assert.Equal(0, (await AlbumAsync(child, childId)).GetProperty("collected").GetInt32());

        (await TestApi.PositionReviewAsync(child, planId, positionId, sid, 0, givenAnswer: Front[0])).EnsureSuccessStatusCode();
        (await TestApi.PositionReviewAsync(child, planId, positionId, sid, 0, givenAnswer: Front[0])).EnsureSuccessStatusCode();

        var album = await AlbumAsync(child, childId);
        Assert.Equal(1, album.GetProperty("collected").GetInt32());
        var unit = Assert.Single(album.GetProperty("units").EnumerateArray());
        Assert.Equal(1, unit.GetProperty("collected").GetInt32());
        Assert.Equal(2, unit.GetProperty("total").GetInt32());
        var card = Assert.Single(unit.GetProperty("cards").EnumerateArray());
        Assert.Equal(Front[0], card.GetProperty("word").GetString());
        Assert.Equal("Common", card.GetProperty("rarity").GetString());
    }

    /// <summary>
    /// The rarity is the mistakes on the way, nothing drawn: 0-1 common, 2-4 rare, 5+ epic - at the borders. A card won below the
    /// threshold does not exist; one won at it carries its mistakes. Red if a border moves (an off-by-one), if the rarity
    /// ignores the mistakes, or if the threshold check is gone (the 79 % card appears).
    /// </summary>
    [Fact]
    public async Task Die_Seltenheit_Liest_Die_Fehler_Auf_Dem_Weg()
    {
        Assert.Equal([CardRarity.Common, CardRarity.Common, CardRarity.Rare, CardRarity.Rare, CardRarity.Epic],
            new[] { 0, 1, 2, 4, 5 }.Select(CardService.RarityOf));

        var (_, childId, _, _) = await SetupAsync("8432");
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var vocabularyId = await db.Vocabularies.Select(v => v.Id).FirstAsync();
        var cards = scope.ServiceProvider.GetRequiredService<CardService>();
        await cards.WinAsync(childId, vocabularyId, CardService.GradeThreshold - 1, 0, CancellationToken.None);
        await db.SaveChangesAsync();
        Assert.Empty(db.CollectedCards.Where(c => c.ChildId == childId));
        await cards.WinAsync(childId, vocabularyId, CardService.GradeThreshold, 5, CancellationToken.None);
        await db.SaveChangesAsync();
        var card = await db.CollectedCards.AsNoTracking().SingleAsync(c => c.ChildId == childId);
        Assert.Equal((5, CardRarity.Epic), (card.Mistakes, card.Rarity));
    }

    /// <summary>The album is the child's own: another family's child gets 404. Red if the ownership filter is missing (200).</summary>
    [Fact]
    public async Task Das_Album_Gehoert_Dem_Kind()
    {
        var (_, childId, _, _) = await SetupAsync("8433");
        var (other, _, _, _) = await SetupAsync("8434");
        var res = await other.GetAsync($"/api/v1/student/children/{childId}/cards");
        Assert.True(res.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden, res.StatusCode.ToString());
    }

    /// <summary>
    /// The mistakes on the way come from the answer-recording service (called directly: a round repeats a missed word without scoring it, so the HTTP path cannot reach five counted misses): five counted misses, then a free-typed hit, make an epic card that
    /// carries five mistakes. Red if the mistake count handed to the card stays 0 (every card common, the mutant that survived
    /// the first build) or counts the hit as a mistake.
    /// </summary>
    [Fact]
    public async Task Fuenf_Fehler_Vor_Dem_Treffer_Machen_Die_Karte_Episch()
    {
        var father = await TestApi.AdultAsync(factory);
        var tag = Guid.NewGuid().ToString("N")[..6];
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, ($"mühe{tag}", "effort"));
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var item = await db.ExerciseItems.AsNoTracking().SingleAsync(i => i.ExerciseId == exerciseId);
        var content = new ContentItem(0, "effort", $"mühe{tag}", [$"mühe{tag}"], ItemId: item.Id, VocabularyId: item.VocabularyId);
        var progress = scope.ServiceProvider.GetRequiredService<ItemProgressService>();
        var day = DateOnly.FromDateTime(DateTime.UtcNow);
        for (var k = 0; k < 5; k++)
            await progress.RecordAsync(1, exerciseId, content, wasCorrect: false, (int)TestStage.FreeText, "falsch", ItemReviewSource.Practice,
                null, day, countsForMastery: true, accentSlip: false, errorKind: AnswerErrorKind.WrongWord);
        await db.SaveChangesAsync();
        Assert.Empty(db.CollectedCards.Where(c => c.ChildId == 1 && c.VocabularyId == item.VocabularyId));
        await progress.RecordAsync(1, exerciseId, content, wasCorrect: true, (int)TestStage.FreeText, $"mühe{tag}", ItemReviewSource.Practice,
            null, day, countsForMastery: true, accentSlip: false, errorKind: null);
        await db.SaveChangesAsync();

        var card = await db.CollectedCards.AsNoTracking().SingleAsync(c => c.ChildId == 1 && c.VocabularyId == item.VocabularyId);
        Assert.Equal((5, CardRarity.Epic), (card.Mistakes, card.Rarity));
    }
}
