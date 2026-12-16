using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// The free run of the tower game (B-5216): a child without a playable position - its plans ended, or hold too few words -
/// still plays its own weakest words. Half the coins of a level, no level credit, no teacher-assigned words.
/// </summary>
public class TowerFreeRunTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static readonly (string Front, string Back)[] Words =
        [("dog", "Hund"), ("cat", "Katze"), ("house", "Haus"), ("tree", "Baum"), ("water", "Wasser"), ("bread", "Brot")];

    private static string Base() => "/api/v1/student/children/1/tower-game";

    /// <summary>Gives child 1 a learning state (item progress) for every word of the exercise, in the given box.</summary>
    private void Learn(int exerciseId, int box, Func<string, bool>? onlyMeaning = null)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var items = db.ExerciseItems.Where(i => i.ExerciseId == exerciseId)
            .Join(db.Vocabularies, i => i.VocabularyId, v => v.Id, (i, v) => new { ItemId = i.Id, VocabularyId = v.Id, v.Translation })
            .ToList();
        foreach (var x in items.Where(x => onlyMeaning?.Invoke(x.Translation) ?? true))
            db.ItemProgress.Add(new ItemProgress
            {
                ChildId = 1,
                ItemId = x.ItemId,
                ExerciseId = exerciseId,
                VocabularyId = x.VocabularyId,
                Box = box,
            });
        db.SaveChanges();
    }

    private async Task<TowerRunResponse> StartFreeAsync(HttpClient child)
    {
        var res = await child.PostAsJsonAsync($"{Base()}/runs", new StartTowerRunDto(TowerGameService.FreePlayPositionId));
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<TowerRunResponse>())!;
    }

    private async Task ClearAsync()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        await db.TowerGameRuns.Where(r => r.ChildId == 1).ExecuteDeleteAsync();
        await db.ItemProgress.Where(p => p.ChildId == 1).ExecuteDeleteAsync();
        // The unit fill reads the child's textbook; the tests of this class share one database, so start without one.
        await db.Textbooks.Where(t => t.ChildId == 1).ExecuteDeleteAsync();
        await db.ChildPointsEntries.Where(e => e.ChildId == 1 && e.Kind == PointKind.TowerGameCoins).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task OhneLernstand_BleibtDasFreieSpielAus_UndDerStartIstNichtGefunden()
    {
        await ClearAsync();
        var child = await TestApi.ChildAsync(factory);

        var overview = await child.GetFromJsonAsync<TowerGameOverview>(Base());
        var start = await child.PostAsJsonAsync($"{Base()}/runs", new StartTowerRunDto(TowerGameService.FreePlayPositionId));

        // Red if the free run were always offered: a child that knows nothing has no words to build towers from.
        Assert.DoesNotContain(overview!.Positions, p => p.Free);
        Assert.Equal(HttpStatusCode.NotFound, start.StatusCode);
    }

    [Fact]
    public async Task FreiesSpiel_LaeuftOhneSpielbarePosition_ZahltHalbeMuenzenUndZaehltKeinenLevel()
    {
        await ClearAsync();
        var father = await TestApi.AdultAsync(factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, Words);
        Learn(exerciseId, box: 2);
        var child = await TestApi.ChildAsync(factory);

        var overview = await child.GetFromJsonAsync<TowerGameOverview>(Base());
        var free = Assert.Single(overview!.Positions, p => p.Free);
        // Red if the entry stood without the flag or with a real position id: the game starts it through the same call.
        Assert.Equal(TowerGameService.FreePlayPositionId, free.PlanPositionId);
        Assert.Equal(Words.Length, free.WordCount);

        var run = await StartFreeAsync(child);
        Assert.Equal(TowerGameService.FreePlayPositionId, run.PlanPositionId);
        Assert.Equal(Words.Length, run.Towers.Count);
        foreach (var (front, back) in Words)
        {
            var assign = await child.PostAsJsonAsync($"{Base()}/assign", new AssignTowerTokenDto(run.RunId,
                run.Tokens.Single(t => t.Word == front).TokenId, run.Towers.Single(t => t.Prompt == back).TowerId));
            Assert.Equal(HttpStatusCode.OK, assign.StatusCode);
            Assert.True((await assign.Content.ReadFromJsonAsync<TowerAssignResult>())!.Correct);
        }
        var end = (await (await child.PostAsync($"{Base()}/runs/{run.RunId}/end", null))
            .Content.ReadFromJsonAsync<TowerRunEndResult>())!;

        // Red if the free run paid the full level (10) or nothing at all.
        Assert.True(end.Won);
        Assert.Equal(new TowerGameOptions().CoinsPerWin / 2, end.CoinsAwarded);
        // Red if the free run were counted toward a position's levels: it has none.
        Assert.Equal(0, end.LevelsRequired);
        Assert.Equal(0, end.LevelsPassed);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        // Red if the run kept a position: the column is the mark of a free run.
        Assert.Null(db.TowerGameRuns.Single(r => r.Id == run.RunId).PlanPositionId);
        // The words were learned in the tower: the answers sit in the child's history without a position.
        Assert.True(db.ItemReviewEvents.Any(e => e.ChildId == 1 && e.Source == ItemReviewSource.Game && e.PlanPositionId == null));
    }

    [Fact]
    public async Task FreiesSpiel_NimmtDieSchwaechstenWoerterZuerst_UndLaesstDieStaerkstenWeg()
    {
        await ClearAsync();
        var father = await TestApi.AdultAsync(factory);
        // 155 words: five more than a run holds. The five well learned ones must be the ones left out.
        (string Front, string Back)[] many = [.. Enumerable.Range(1, 155).Select(i => ($"word{i:000}", $"Wort{i:000}"))];
        var exerciseId = await TestApi.CreateLongVocabExerciseAsync(factory, father, "en", "de", many);
        Learn(exerciseId, box: 1);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var strong = db.ItemProgress.Where(p => p.ChildId == 1 && p.ExerciseId == exerciseId).OrderBy(p => p.ItemId).Take(5).ToList();
            foreach (var p in strong) p.Box = ItemProgress.MaxBox;
            db.SaveChanges();
        }
        var child = await TestApi.ChildAsync(factory);

        var run = await StartFreeAsync(child);

        // Red if the free run took the first 150 words instead of the weakest: then the strong ones would be on the field.
        Assert.Equal(150, run.Towers.Count);
        using var check = factory.Services.CreateScope();
        var cdb = check.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var strongItems = cdb.ItemProgress.Where(p => p.ChildId == 1 && p.Box == ItemProgress.MaxBox).Select(p => p.ItemId).ToList();
        var onRun = cdb.TowerGameRunItems.Where(i => i.RunId == run.RunId).Select(i => i.ExerciseItemId).ToList();
        Assert.Equal(5, strongItems.Count);
        Assert.Empty(onRun.Intersect(strongItems));
    }

    [Fact]
    public async Task FreiesSpiel_NimmtKeineWoerterEinerAuftragsposition()
    {
        await ClearAsync();
        var father = await TestApi.AdultAsync(factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, Words);
        var (_, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, stage: 1);
        Learn(exerciseId, box: 1);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var exercise = db.PlanPositions.Where(p => p.Id == positionId).Select(p => p.Exercise!).Single();
            var unit = db.SeriesUnits.Single(u => u.Id == exercise.SeriesUnitId);
            var subjectId = db.TextbookSeries.Where(s => s.Id == unit.SeriesId).Select(s => s.SubjectId).Single()!.Value;
            var cls = new TeacherClass { Teacher = new Adult { Name = TestApi.UniqueName("Lehrerin") }, Name = "7c", JoinCode = TestApi.UniqueName("C").ToUpperInvariant() };
            var a = new TeacherAssignment { Class = cls, SeriesUnitId = unit.Id, SubjectId = subjectId, DueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(5) };
            a.Positions.Add(new AssignmentPosition { ChildId = 1, PlanPositionId = positionId });
            db.TeacherAssignments.Add(a);
            db.SaveChanges();
        }
        var child = await TestApi.ChildAsync(factory);

        var overview = await child.GetFromJsonAsync<TowerGameOverview>(Base());

        // Red without the exclusion: a free run pays coins, so a teacher's point-free words would earn them here.
        Assert.DoesNotContain(overview!.Positions, p => p.Free);
        Assert.Equal(HttpStatusCode.NotFound,
            (await child.PostAsJsonAsync($"{Base()}/runs", new StartTowerRunDto(TowerGameService.FreePlayPositionId))).StatusCode);
    }

    [Fact]
    public async Task FreiesSpiel_FuelltAusDerAktuellenUnitAuf_WennDerLernstandZuWenigHat()
    {
        await ClearAsync();
        var father = await TestApi.AdultAsync(factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, Words);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var unitId = db.Exercises.Where(e => e.Id == exerciseId).Select(e => e.SeriesUnitId).Single();
            db.Textbooks.Add(new Textbook { ChildId = 1, Title = "Testbuch", CurrentUnitId = unitId });
            db.SaveChanges();
        }
        // Only two words are known; the unit holds the other four.
        Learn(exerciseId, box: 1, meaning => meaning is "Hund" or "Katze");
        var child = await TestApi.ChildAsync(factory);

        var run = await StartFreeAsync(child);

        // Red without the unit fill: two known words are below the minimum, the child would get no game. The unit's other
        // exercises of the shared test database may add more words, so only the exercise's own four are named.
        Assert.All(Words, w => Assert.Contains(run.Towers, t => t.Prompt == w.Back));
    }

    [Fact]
    public async Task FreiesSpiel_NimmtAuchBeimUnitFuellenKeineWoerterEinerAuftragsposition()
    {
        await ClearAsync();
        var father = await TestApi.AdultAsync(factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, Words);
        var (_, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, stage: 1);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var exercise = db.PlanPositions.Where(p => p.Id == positionId).Select(p => p.Exercise!).Single();
            var unit = db.SeriesUnits.Single(u => u.Id == exercise.SeriesUnitId);
            var subjectId = db.TextbookSeries.Where(s => s.Id == unit.SeriesId).Select(s => s.SubjectId).Single()!.Value;
            var cls = new TeacherClass { Teacher = new Adult { Name = TestApi.UniqueName("Lehrerin") }, Name = "7d", JoinCode = TestApi.UniqueName("C").ToUpperInvariant() };
            var a = new TeacherAssignment { Class = cls, SeriesUnitId = unit.Id, SubjectId = subjectId, DueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(5) };
            a.Positions.Add(new AssignmentPosition { ChildId = 1, PlanPositionId = positionId });
            db.TeacherAssignments.Add(a);
            // The child learns this very unit but has no learning state yet: the unit fill is the only word source.
            db.Textbooks.Add(new Textbook { ChildId = 1, Title = "Testbuch", CurrentUnitId = unit.Id });
            db.SaveChanges();
        }
        var child = await TestApi.ChildAsync(factory);

        var overview = await child.GetFromJsonAsync<TowerGameOverview>(Base());

        // Red without the exclusion in the unit fill: the assigned exercise's words would form a free run that pays coins.
        // (The shared test unit may hold other exercises; their words may fill the run, but never these six.)
        var free = overview!.Positions.SingleOrDefault(p => p.Free);
        if (free is not null)
        {
            var run = await StartFreeAsync(child);
            Assert.DoesNotContain(run.Towers, t => Words.Any(w => w.Back == t.Prompt));
        }
    }

    [Fact]
    public async Task FreiesSpiel_ZahltNurDenRestDerTageskappe()
    {
        await ClearAsync();
        var father = await TestApi.AdultAsync(factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, Words);
        Learn(exerciseId, box: 2);
        var cap = new TowerGameOptions().DailyCoinCap;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            db.ChildPointsEntries.Add(new ChildPointsEntry
            {
                ChildId = 1,
                Kind = PointKind.TowerGameCoins,
                Amount = cap - 2,
                Reason = "Vokabel-Türme: Level geschafft",
                CreatedAt = DateTime.UtcNow,
            });
            db.SaveChanges();
        }
        var child = await TestApi.ChildAsync(factory);
        var run = await StartFreeAsync(child);
        foreach (var (front, back) in Words)
            await child.PostAsJsonAsync($"{Base()}/assign", new AssignTowerTokenDto(run.RunId,
                run.Tokens.Single(t => t.Word == front).TokenId, run.Towers.Single(t => t.Prompt == back).TowerId));

        var end = (await (await child.PostAsync($"{Base()}/runs/{run.RunId}/end", null))
            .Content.ReadFromJsonAsync<TowerRunEndResult>())!;

        // Red if the half-level amount ignored the daily cap (5 would be paid) or the cap ignored the free run (2 left, pays 2).
        Assert.True(end.Won);
        Assert.Equal(2, end.CoinsAwarded);
        Assert.Equal(cap, end.CoinsToday);
    }
}
