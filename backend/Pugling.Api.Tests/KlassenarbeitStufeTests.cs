using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-745: the grade the supervisor enters on a class test sets the child's level in the test's subject - better grades in
/// full, worse ones at most one step below the snapshot (<see cref="Klassenarbeit.PredictedLevel"/>, B-744) - and a lowered
/// level stays anchored until the learning state beats it for seven days. Setup as in <see cref="KlassenarbeitPrognoseTests"/>:
/// mastery written as <see cref="ItemProgress"/> rows, evaluation days passed explicitly, the grade sent through the
/// supervisor endpoint. Every subject holds 10 words with 7 mastered, so its measured level and its snapshot are 3 - a
/// middle level, so a rise, a lowering by one and a lowering by more all differ.
/// </summary>
public class KlassenarbeitStufeTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static readonly DateOnly Day0 = new(2033, 2, 7);

    private record Stored(int Level, int BestLevel, bool ExamAnchored, DateOnly? BetterSince);

    private async Task<(int SubjectId, int ExerciseId)> SubjectOnLevel3Async(HttpClient father, string prefix)
    {
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name = TestApi.UniqueName(prefix) }));
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId, "Unit 1");
        var tag = Guid.NewGuid().ToString("N")[..8];
        var exerciseId = await TestApi.IdAsync(await father.PostAsJsonAsync(
            $"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/vocabulary", new
            {
                title = prefix,
                orderIndex = 1,
                rewardPoints = 10,
                config = new
                {
                    direction = "front-to-back",
                    sourceLang = "en",
                    targetLang = "de",
                    items = Enumerable.Range(0, 10).Select(i => new { front = $"{prefix}{tag}w{i}", back = $"{prefix}{tag}b{i}" }),
                },
            }));
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var plan = new StudyPlan { ChildId = 1, SubjectId = subjectId, Title = "Stufe", StartDate = Day0, EndDate = Day0.AddDays(90), Active = true };
        plan.Positions.Add(new PlanPosition { ExerciseId = exerciseId, Order = 0, Stage = (int)TestStage.FreeText, Cadence = GoalCadence.Daily, UseLeitner = true });
        db.StudyPlans.Add(plan);
        db.SaveChanges();
        Master(exerciseId, 7);
        return (subjectId, exerciseId);
    }

    // Puts the first `count` words of the exercise into box 5 (mastered); words mastered before stay as they are.
    private void Master(int exerciseId, int count)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var known = db.ItemProgress.Where(p => p.ChildId == 1 && p.ExerciseId == exerciseId).Select(p => p.ItemId).ToHashSet();
        foreach (var item in db.ExerciseItems.Where(i => i.ExerciseId == exerciseId).OrderBy(i => i.OrderIndex).Take(count).ToList())
            if (!known.Contains(item.Id)) db.ItemProgress.Add(new ItemProgress
            {
                ChildId = 1,
                ItemId = item.Id,
                ExerciseId = exerciseId,
                VocabularyId = item.VocabularyId,
                IntroducedAt = Day0,
                Box = ItemProgress.MaxBox,
                MasteryPercent = 100,
                SeenCount = 5,
                CorrectCount = 5,
            });
        db.SaveChanges();
    }

    private async Task EvaluateAsync(DateOnly day)
    {
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<SubjectLevelService>().EvaluateAsync(1, day, CancellationToken.None);
    }

    // The supervisor's "today" for the PATCH; noon UTC is the same German calendar day.
    private void Today(DateOnly day) => factory.Clock.FreezeAt(new DateTimeOffset(day.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero));

    private Stored Read(int subjectId)
    {
        using var scope = factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<PuglingDbContext>().ChildSubjectLevels.AsNoTracking()
            .Where(l => l.ChildId == 1 && l.SubjectId == subjectId)
            .Select(l => new Stored(l.Level, l.BestLevel, l.ExamAnchored, l.BetterSince)).Single();
    }

    private DateOnly? LastLowered(int subjectId)
    {
        using var scope = factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<PuglingDbContext>().ChildSubjectLevels.AsNoTracking()
            .Where(l => l.ChildId == 1 && l.SubjectId == subjectId).Select(l => l.LastLoweredOn).Single();
    }

    // Forgets every word of the exercise, so the measure falls to the worst grade (6).
    private void Unmaster(int exerciseId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        db.ItemProgress.RemoveRange(db.ItemProgress.Where(p => p.ChildId == 1 && p.ExerciseId == exerciseId));
        db.SaveChanges();
    }

    // Moves the stored level without the daily rules, as the run of a later day would have done.
    private void SetStoredLevel(int subjectId, int level)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        db.ChildSubjectLevels.Single(l => l.ChildId == 1 && l.SubjectId == subjectId).Level = level;
        db.SaveChanges();
    }

    private static async Task<int> PlanTestAsync(HttpClient father, int? subjectId, DateOnly date)
    {
        var res = await father.PostAsJsonAsync("/api/v1/supervisor/class-tests", new
        {
            childId = 1,
            title = "Vokabeltest",
            subjectId,
            scheduledDate = date.ToString("yyyy-MM-dd"),
            prepWindowDays = 0,
        });
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("klassenarbeit").GetProperty("id").GetInt32();
    }

    private static async Task PatchAsync(HttpClient father, int testId, object body) =>
        (await father.PatchAsJsonAsync($"/api/v1/supervisor/class-tests/{testId}", body)).EnsureSuccessStatusCode();

    private static Task GradeAsync(HttpClient father, int testId, decimal grade) => PatchAsync(father, testId, new { grade });

    // A subject on level 3 with a test on `day` that took its snapshot (3) on that day.
    private async Task<(int SubjectId, int ExerciseId, int TestId)> SnapshottedAsync(HttpClient father, string prefix, DateOnly day)
    {
        var (subjectId, exerciseId) = await SubjectOnLevel3Async(father, prefix);
        var testId = await PlanTestAsync(father, subjectId, day);
        await EvaluateAsync(day);
        Today(day);
        return (subjectId, exerciseId, testId);
    }

    // AK 1, rise: a grade better than the snapshot sets the level in full. Red if the rise were limited to one step (2)
    // or the grade had no effect (3).
    [Fact]
    public async Task Bessere_Note_hebt_voll()
    {
        var father = await TestApi.AdultAsync(factory);
        var (subjectId, _, testId) = await SnapshottedAsync(father, "StufeHoch", Day0);

        await GradeAsync(father, testId, 1.0m);

        Assert.Equal(new Stored(1, 1, false, null), Read(subjectId));
    }

    // AK 1, fall: a worse grade lowers by at most one step below the snapshot. Red if the fall were full (6) or the grade had
    // no effect (3).
    [Fact]
    public async Task Schlechtere_Note_senkt_hoechstens_eine_Stufe()
    {
        var father = await TestApi.AdultAsync(factory);
        var (subjectId, _, testId) = await SnapshottedAsync(father, "StufeRunter", Day0.AddDays(1));

        await GradeAsync(father, testId, 6.0m);

        Assert.Equal(4, Read(subjectId).Level);
    }

    // AK 2: the same grade sent twice applies once. Between the two the stored level moved (as a later day's run would);
    // red if every PATCH re-applied the grade (the level would be back at 4 instead of staying 5).
    [Fact]
    public async Task Dieselbe_Note_zweimal_wirkt_einmal()
    {
        var father = await TestApi.AdultAsync(factory);
        var (subjectId, _, testId) = await SnapshottedAsync(father, "StufeZweimal", Day0.AddDays(2));
        await GradeAsync(father, testId, 6.0m);
        Assert.Equal(4, Read(subjectId).Level);
        SetStoredLevel(subjectId, 5);

        await GradeAsync(father, testId, 6.0m);

        Assert.Equal(5, Read(subjectId).Level);
    }

    // AK 3 and AK 6: a corrected grade replaces the effect of the old one - 1 then 6 ends at 4 (the function of the snapshot),
    // not at a level computed from the first result - and the best level keeps the 1 the first grade reached. Red if the
    // correction were ignored (1), stacked on the first effect (2 = one step below 1), or overwrote the best level (4).
    [Fact]
    public async Task Korrigierte_Note_ersetzt_die_Wirkung_Bestwert_bleibt()
    {
        var father = await TestApi.AdultAsync(factory);
        var (subjectId, _, testId) = await SnapshottedAsync(father, "StufeKorrektur", Day0.AddDays(3));
        await GradeAsync(father, testId, 1.0m);
        Assert.Equal(1, Read(subjectId).Level);

        await GradeAsync(father, testId, 6.0m);

        var stored = Read(subjectId);
        Assert.Equal(4, stored.Level);
        Assert.Equal(1, stored.BestLevel);
    }

    // AK 4: correcting the grade of an older test leaves the level alone. The older test is created after the newer one, so
    // its id is higher: red if "latest" were read by id or by entry instead of by date, or not checked at all (6 → 4).
    [Fact]
    public async Task Korrektur_einer_aelteren_Arbeit_aendert_die_Stufe_nicht()
    {
        var father = await TestApi.AdultAsync(factory);
        var (subjectId, _) = await SubjectOnLevel3Async(father, "StufeAelter");
        var newer = await PlanTestAsync(father, subjectId, Day0.AddDays(6));
        var older = await PlanTestAsync(father, subjectId, Day0.AddDays(5));
        await EvaluateAsync(Day0.AddDays(5));
        await EvaluateAsync(Day0.AddDays(6));
        Today(Day0.AddDays(6));
        await GradeAsync(father, newer, 2.0m);
        Assert.Equal(2, Read(subjectId).Level);

        await GradeAsync(father, older, 6.0m);

        Assert.Equal(2, Read(subjectId).Level);
    }

    // AK 4, "written": a newer test that is still planned does not make the older one old - its grade applies. Red if
    // "latest" ignored the status (the planned test would count as the latest, the level would stay 3).
    [Fact]
    public async Task Geplante_neuere_Arbeit_sperrt_die_aeltere_nicht()
    {
        var father = await TestApi.AdultAsync(factory);
        var (subjectId, _, written) = await SnapshottedAsync(father, "StufeGeplant", Day0.AddDays(7));
        await PlanTestAsync(father, subjectId, Day0.AddDays(20));

        await GradeAsync(father, written, 1.0m);

        Assert.Equal(1, Read(subjectId).Level);
    }

    // AK 5, without subject: a graded test without a subject moves no level, although the child has one. Statement of
    // intent: held twice over - a test without a subject never gets a snapshot (B-744), and "latest of the subject" finds
    // nothing for it - so no one-line change of the service makes it red; it guards a rewrite that matched by child alone.
    [Fact]
    public async Task Arbeit_ohne_Fach_wirkt_nicht()
    {
        var father = await TestApi.AdultAsync(factory);
        var (subjectId, _, _) = await SnapshottedAsync(father, "StufeOhneFach", Day0.AddDays(8));
        var noSubject = await PlanTestAsync(father, null, Day0.AddDays(8));
        await EvaluateAsync(Day0.AddDays(8));

        await GradeAsync(father, noSubject, 1.0m);

        Assert.Equal(3, Read(subjectId).Level);
    }

    // AK 5, without snapshot: a test whose day passed without an evaluation has no snapshot; its grade moves nothing. Red if
    // the snapshot check went and the current level stood in for it (1.0 would lift to 1).
    [Fact]
    public async Task Arbeit_ohne_Schnappschuss_wirkt_nicht()
    {
        var father = await TestApi.AdultAsync(factory);
        var (subjectId, _) = await SubjectOnLevel3Async(father, "StufeOhneSchnappschuss");
        await EvaluateAsync(Day0.AddDays(9));
        var testId = await PlanTestAsync(father, subjectId, Day0.AddDays(10));
        await EvaluateAsync(Day0.AddDays(11));
        Today(Day0.AddDays(11));

        await GradeAsync(father, testId, 1.0m);

        Assert.Equal(3, Read(subjectId).Level);
    }

    // AK 7: entering the grade books nothing. Statement of intent: no line of the change books, so only an added booking
    // (a ChildPointsEntry on this path) makes it red.
    [Fact]
    public async Task Note_bucht_keine_Muenzen()
    {
        var father = await TestApi.AdultAsync(factory);
        var (subjectId, _, testId) = await SnapshottedAsync(father, "StufeBuchung", Day0.AddDays(12));
        int Entries()
        {
            using var scope = factory.Services.CreateScope();
            return scope.ServiceProvider.GetRequiredService<PuglingDbContext>().ChildPointsEntries.Count(e => e.ChildId == 1);
        }
        var before = Entries();

        await GradeAsync(father, testId, 1.0m);

        Assert.Equal(1, Read(subjectId).Level);
        Assert.Equal(before, Entries());
    }

    // Decision 7: a decimal grade is cut, not rounded - 2.7 against the snapshot 3 lifts to 2. Red if it were rounded (3).
    [Fact]
    public async Task Kommanote_wird_abgeschnitten()
    {
        var father = await TestApi.AdultAsync(factory);
        var (subjectId, _, testId) = await SnapshottedAsync(father, "StufeKomma", Day0.AddDays(13));

        await GradeAsync(father, testId, 2.7m);

        Assert.Equal(2, Read(subjectId).Level);
    }

    // Decision 8: clearing the grade does not turn the level back, and the anchor stays. Statement of intent: a cleared
    // grade reaches the service as "no grade", which returns at once, so dropping the controller's null check alone stays
    // green; red only for a rewrite that resets the level (3) or the anchor on a clear.
    [Fact]
    public async Task Geloeschte_Note_dreht_die_Stufe_nicht_zurueck()
    {
        var father = await TestApi.AdultAsync(factory);
        var (subjectId, _, testId) = await SnapshottedAsync(father, "StufeClear", Day0.AddDays(14));
        await GradeAsync(father, testId, 6.0m);

        await PatchAsync(father, testId, new { clearGrade = true });

        var stored = Read(subjectId);
        Assert.Equal(4, stored.Level);
        Assert.True(stored.ExamAnchored);
    }

    // Decision 6: after a test lowered the level, a better measure lifts it only after seven days in a row - not on the first
    // day, not on the seventh (6 days later), but on the eighth (7 days later); then the anchor falls. Red if the anchor were
    // ignored (3 on the first day) or the count used a different pace (3 on the seventh day, or still 4 on the eighth).
    [Fact]
    public async Task Anker_haelt_bis_der_Lernstand_sieben_Tage_besser_ist()
    {
        var father = await TestApi.AdultAsync(factory);
        var day = Day0.AddDays(20);
        var (subjectId, _, testId) = await SnapshottedAsync(father, "StufeAnker", day);
        await GradeAsync(father, testId, 6.0m);
        Assert.Equal(new Stored(4, 3, true, null), Read(subjectId));

        await EvaluateAsync(day.AddDays(1));
        Assert.Equal(new Stored(4, 3, true, day.AddDays(1)), Read(subjectId));

        await EvaluateAsync(day.AddDays(7));
        Assert.Equal(4, Read(subjectId).Level);

        await EvaluateAsync(day.AddDays(8));
        Assert.Equal(new Stored(3, 3, false, null), Read(subjectId));
    }

    // Decision 6, the other side: a test at or above its snapshot sets no anchor, and correcting a lowering grade to a good
    // one lifts the anchor it set. Red if every graded test anchored, or a correction kept the old anchor.
    [Fact]
    public async Task Gute_Note_setzt_keinen_Anker_Korrektur_hebt_ihn_auf()
    {
        var father = await TestApi.AdultAsync(factory);
        var (subjectId, _, testId) = await SnapshottedAsync(father, "StufeAnkerAuf", Day0.AddDays(30));
        await GradeAsync(father, testId, 3.0m);
        Assert.Equal(new Stored(3, 3, false, null), Read(subjectId));

        await GradeAsync(father, testId, 5.0m);
        Assert.True(Read(subjectId).ExamAnchored);

        await GradeAsync(father, testId, 2.0m);
        Assert.Equal(new Stored(2, 2, false, null), Read(subjectId));
    }

    // The day a grade is entered counts as evaluated: a run later the same day does not lower the lifted level again. The
    // grade is entered three days after the test, before that day's first evaluation. Red if the service left EvaluatedOn
    // alone (the run would lower 1 → 2, because the measure is 3 and no lowering happened yet).
    [Fact]
    public async Task Tag_der_Eintragung_zaehlt_als_bewertet()
    {
        var father = await TestApi.AdultAsync(factory);
        var day = Day0.AddDays(40);
        var (subjectId, _, testId) = await SnapshottedAsync(father, "StufeEintragetag", day);
        Today(day.AddDays(3));

        await GradeAsync(father, testId, 1.0m);
        await EvaluateAsync(day.AddDays(3));

        Assert.Equal(1, Read(subjectId).Level);
    }

    // Review finding: a grade entered on the test day before anybody opened the app takes the snapshot first and applies.
    // The level row exists from the day before, so without the fix the grade finds no snapshot and the level stays 3 -
    // red at the level assertion, not at a missing row.
    [Fact]
    public async Task Note_am_Klausurtag_vor_jedem_Zugriff_wirkt()
    {
        var father = await TestApi.AdultAsync(factory);
        var day = Day0.AddDays(60);
        var (subjectId, _) = await SubjectOnLevel3Async(father, "StufeFrueh");
        await EvaluateAsync(day.AddDays(-1));
        var testId = await PlanTestAsync(father, subjectId, day);
        Today(day);

        await GradeAsync(father, testId, 1.0m);

        Assert.Equal(1, Read(subjectId).Level);
    }

    // Review finding: a test recorded with its grade on the test day applies at once. Red if Create did not apply the grade
    // (3), or applied it without taking the snapshot first (3).
    [Fact]
    public async Task Nachgetragene_Arbeit_am_Klausurtag_wirkt()
    {
        var father = await TestApi.AdultAsync(factory);
        var day = Day0.AddDays(62);
        var (subjectId, _) = await SubjectOnLevel3Async(father, "StufeNachgetragen");
        await EvaluateAsync(day.AddDays(-1));
        Today(day);

        var res = await father.PostAsJsonAsync("/api/v1/supervisor/class-tests", new
        {
            childId = 1,
            title = "Vokabeltest",
            subjectId,
            scheduledDate = day.ToString("yyyy-MM-dd"),
            prepWindowDays = 0,
            grade = 2.0m,
        });
        res.EnsureSuccessStatusCode();

        Assert.Equal(2, Read(subjectId).Level);
    }

    // Review finding: a grade entered while the test is explicitly not written moves nothing; marking it written later
    // applies it, although the grade did not change. Red if the trigger looked at the grade alone (still 3 after the second
    // PATCH). The first assertion is a statement of intent: the service checks the status and "latest written" filters on it,
    // so dropping either one alone stays green (measured); only a rewrite dropping both makes it 1.
    [Fact]
    public async Task Note_wirkt_wenn_die_Arbeit_geschrieben_wird()
    {
        var father = await TestApi.AdultAsync(factory);
        var (subjectId, _, testId) = await SnapshottedAsync(father, "StufeStatus", Day0.AddDays(64));

        await PatchAsync(father, testId, new { grade = 1.0m, status = "Planned" });
        Assert.Equal(3, Read(subjectId).Level);

        await PatchAsync(father, testId, new { status = "Written" });
        Assert.Equal(1, Read(subjectId).Level);
    }

    // B-1400 AK 1: a test that lifted the level starts the pace of the lowering. The measure stays 3, so the run lowers the
    // lifted 1 - but not on the next day nor the sixth, only on the seventh after the test day, and by one step. Red if the
    // test left LastLoweredOn alone (2 on the next day, the row was never lowered before).
    [Fact]
    public async Task Gehobene_Stufe_sinkt_erst_sieben_Tage_nach_der_Klausur()
    {
        var father = await TestApi.AdultAsync(factory);
        var day = Day0.AddDays(70);
        var (subjectId, _, testId) = await SnapshottedAsync(father, "StufeTaktHoch", day);
        await GradeAsync(father, testId, 1.0m);

        await EvaluateAsync(day.AddDays(1));
        Assert.Equal(1, Read(subjectId).Level);
        await EvaluateAsync(day.AddDays(6));
        Assert.Equal(1, Read(subjectId).Level);
        await EvaluateAsync(day.AddDays(7));
        Assert.Equal(2, Read(subjectId).Level);
    }

    // B-1400 AK 2: the pace starts as well when the test lowered the level or kept it. The words are forgotten after the
    // grade, so the measure (6) is worse than both levels. Red if only a rise started the pace (5 and 4 on the next day).
    [Fact]
    public async Task Gesenkte_und_gehaltene_Stufe_starten_den_Takt_ebenso()
    {
        var father = await TestApi.AdultAsync(factory);
        var day = Day0.AddDays(80);
        var (lowered, loweredExercise, loweredTest) = await SnapshottedAsync(father, "StufeTaktRunter", day);
        var (kept, keptExercise, keptTest) = await SnapshottedAsync(father, "StufeTaktGleich", day);
        await GradeAsync(father, loweredTest, 6.0m);
        await GradeAsync(father, keptTest, 3.0m);
        Unmaster(loweredExercise);
        Unmaster(keptExercise);

        await EvaluateAsync(day.AddDays(1));
        Assert.Equal((4, 3), (Read(lowered).Level, Read(kept).Level));
        await EvaluateAsync(day.AddDays(7));
        Assert.Equal((5, 4), (Read(lowered).Level, Read(kept).Level));
    }

    // B-1400 AK 3: the pace counts from the test day, not from the day the grade was entered (three days later). Red if it
    // counted from the entry (still 1 on the seventh day after the test, LastLoweredOn three days later).
    [Fact]
    public async Task Takt_zaehlt_vom_Klausurtag_nicht_von_der_Eintragung()
    {
        var father = await TestApi.AdultAsync(factory);
        var day = Day0.AddDays(90);
        var (subjectId, _, testId) = await SnapshottedAsync(father, "StufeTaktTag", day);
        Today(day.AddDays(3));

        await GradeAsync(father, testId, 1.0m);
        Assert.Equal(day, LastLowered(subjectId));

        await EvaluateAsync(day.AddDays(7));
        Assert.Equal(2, Read(subjectId).Level);
    }

    // B-1400 AK 4: an older test that no longer takes effect does not touch the pace either. Red if the pace were set before
    // the "latest" check (LastLoweredOn would move back to the older test's day).
    [Fact]
    public async Task Aeltere_Arbeit_setzt_den_Takt_nicht()
    {
        var father = await TestApi.AdultAsync(factory);
        var (subjectId, _) = await SubjectOnLevel3Async(father, "StufeTaktAelter");
        var newer = await PlanTestAsync(father, subjectId, Day0.AddDays(101));
        var older = await PlanTestAsync(father, subjectId, Day0.AddDays(100));
        await EvaluateAsync(Day0.AddDays(100));
        await EvaluateAsync(Day0.AddDays(101));
        Today(Day0.AddDays(101));
        await GradeAsync(father, newer, 2.0m);
        Assert.Equal(Day0.AddDays(101), LastLowered(subjectId));

        await GradeAsync(father, older, 6.0m);

        Assert.Equal(Day0.AddDays(101), LastLowered(subjectId));
    }

    // B-1400 review finding: a test date moved into the future after the snapshot, together with the grade, starts the pace
    // today, not on the moved date. Red if the moved date were taken as it is (LastLoweredOn 30 days ahead).
    [Fact]
    public async Task Verschobenes_Klausurdatum_friert_das_Senken_nicht_ein()
    {
        var father = await TestApi.AdultAsync(factory);
        var day = Day0.AddDays(105);
        var (subjectId, _, testId) = await SnapshottedAsync(father, "StufeTaktVerschoben", day);

        await PatchAsync(father, testId, new { grade = 1.0m, scheduledDate = day.AddDays(30).ToString("yyyy-MM-dd") });

        Assert.Equal(1, Read(subjectId).Level);
        Assert.Equal(day, LastLowered(subjectId));
    }

    // B-1402 AK 1: test on Monday, the learning state lowers on Wednesday, the grade comes on Thursday and keeps the level.
    // The pace counts from Wednesday: no lowering on the next Monday, one on the Wednesday after. Red if the entry set the
    // pace back to the test day (LastLoweredOn Monday, then 4 on Monday).
    [Fact]
    public async Task Spaete_Eintragung_verkuerzt_den_Takt_nicht()
    {
        var father = await TestApi.AdultAsync(factory);
        var monday = Day0.AddDays(119);
        Assert.Equal(DayOfWeek.Monday, monday.DayOfWeek);
        var (subjectId, exerciseId, testId) = await SnapshottedAsync(father, "StufeTaktSpaet", monday);
        Unmaster(exerciseId);
        await EvaluateAsync(monday.AddDays(2));
        Assert.Equal(4, Read(subjectId).Level);
        Today(monday.AddDays(3));

        await GradeAsync(father, testId, 3.0m);
        Assert.Equal(3, Read(subjectId).Level);
        Assert.Equal(monday.AddDays(2), LastLowered(subjectId));

        await EvaluateAsync(monday.AddDays(7));
        Assert.Equal(3, Read(subjectId).Level);
        await EvaluateAsync(monday.AddDays(9));
        Assert.Equal(4, Read(subjectId).Level);
    }

    // B-1402 AK 2: a lowering before the test day does not hold back the test - the later day is the test day. Lowered on
    // day-3, the test keeps the level on day: no lowering on day+4, one on day+7. Red if an existing date were never
    // replaced (`if (row.LastLoweredOn is null)`): the pace would stay at day-3 and lower on day+4.
    [Fact]
    public async Task Senkung_vor_der_Klausur_verdraengt_den_Klausurtag_nicht()
    {
        var father = await TestApi.AdultAsync(factory);
        var day = Day0.AddDays(130);
        var (subjectId, exerciseId) = await SubjectOnLevel3Async(father, "StufeTaktVorher");
        var testId = await PlanTestAsync(father, subjectId, day);
        await EvaluateAsync(day.AddDays(-4));
        Unmaster(exerciseId);
        await EvaluateAsync(day.AddDays(-3));
        await EvaluateAsync(day);
        Today(day);

        await GradeAsync(father, testId, 4.0m);
        Assert.Equal((4, day), (Read(subjectId).Level, LastLowered(subjectId)));

        await EvaluateAsync(day.AddDays(4));
        Assert.Equal(4, Read(subjectId).Level);
        await EvaluateAsync(day.AddDays(7));
        Assert.Equal(5, Read(subjectId).Level);
    }

    // B-1401: the daily run read the row before a class test's grade committed and saves after it. A winner is played by an
    // interceptor: right before the run saves, another connection writes what the test leaves (level 4, anchored, the day
    // evaluated). The run measured 1 (all words mastered) and would lift. AK 1: the test's level and anchor stay - red without
    // the concurrency token (level 1, still anchored). AK 2: the run ends without an exception - red without the catch.
    [Fact]
    public async Task Tageslauf_ueberschreibt_die_Klausur_nicht()
    {
        var father = await TestApi.AdultAsync(factory);
        var day = Day0.AddDays(110);
        var (subjectId, exerciseId) = await SubjectOnLevel3Async(father, "StufeRennen");
        await EvaluateAsync(day.AddDays(-1));
        Master(exerciseId, 10);
        string connectionString;
        using (var scope = factory.Services.CreateScope())
            connectionString = scope.ServiceProvider.GetRequiredService<PuglingDbContext>().Database.GetConnectionString()!;
        var winner = new ExamWinner(connectionString, subjectId, day);
        using var host = factory.WithWebHostBuilder(b =>
            b.ConfigureServices(s => s.ConfigureDbContext<PuglingDbContext>(o => o.AddInterceptors(winner))));

        using (var scope = host.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<SubjectLevelService>().EvaluateAsync(1, day, CancellationToken.None);

        Assert.True(winner.Fired, "the winner must have written inside the run's save");
        Assert.Equal(new Stored(4, 3, true, null), Read(subjectId));
    }

    // Writes on its own connection what a class test's committed grade leaves, right before the first save of a level row
    // (the host's start-up saves pass by untouched).
    private sealed class ExamWinner(string connectionString, int subjectId, DateOnly day) : SaveChangesInterceptor
    {
        public bool Fired { get; private set; }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (!Fired && eventData.Context!.ChangeTracker.Entries<ChildSubjectLevel>().Any(e => e.State == EntityState.Modified))
            {
                Fired = true;
                await using var connection = new SqliteConnection(connectionString);
                await connection.OpenAsync(cancellationToken);
                await using var command = connection.CreateCommand();
                command.CommandText = """
                    UPDATE ChildSubjectLevels SET Level = 4, ExamAnchored = 1, EvaluatedOn = $day
                    WHERE ChildId = 1 AND SubjectId = $subject
                    """;
                command.Parameters.AddWithValue("$day", day.ToString("yyyy-MM-dd"));
                command.Parameters.AddWithValue("$subject", subjectId);
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
            return await base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }

    private static async Task<JsonElement> ReadLevelAsync(HttpClient father, int subjectId)
    {
        var levels = await father.GetFromJsonAsync<JsonElement>("/api/v1/supervisor/children/1/subject-levels");
        return levels.EnumerateArray().Single(l => l.GetProperty("subjectId").GetInt32() == subjectId);
    }

    // Merge review, finding A: an anchored level whose next grade is reached does not count from tomorrow but once the
    // better learning state held seven days - on the grading day (no better evaluation yet: the run starts tomorrow) and
    // on the next day (BetterSince set) alike, day + 8, the day the run lifts it. Red if the anchor were ignored
    // (day + 1 / day + 2) or the run counted from the wrong start.
    [Fact]
    public async Task Verankerte_Stufe_nennt_den_Tag_an_dem_die_Hebung_zaehlt()
    {
        var father = await TestApi.AdultAsync(factory);
        var day = Day0.AddDays(140);
        var (subjectId, _, testId) = await SnapshottedAsync(father, "StufeZaehltAb", day);
        await GradeAsync(father, testId, 6.0m);

        var onTestDay = await ReadLevelAsync(father, subjectId);
        Assert.Equal(0, onTestDay.GetProperty("wordsToNextLevel").GetInt32());
        Assert.Equal(day.AddDays(8).ToString("yyyy-MM-dd"), onTestDay.GetProperty("riseCountsFrom").GetString());

        Today(day.AddDays(1));
        var nextDay = await ReadLevelAsync(father, subjectId);
        Assert.Equal(new Stored(4, 3, true, day.AddDays(1)), Read(subjectId));
        Assert.Equal(day.AddDays(8).ToString("yyyy-MM-dd"), nextDay.GetProperty("riseCountsFrom").GetString());
    }

    // Merge review, finding A, the other side: without an anchor a reached level counts from tomorrow, and a level not yet
    // reached names no day. Red if the date were sent unconditionally (not null before) or not tomorrow without an anchor.
    [Fact]
    public async Task Ohne_Anker_zaehlt_die_erreichte_Stufe_ab_morgen()
    {
        var father = await TestApi.AdultAsync(factory);
        var day = Day0.AddDays(150);
        var (subjectId, exerciseId) = await SubjectOnLevel3Async(father, "StufeMorgen");
        await EvaluateAsync(day);
        Today(day);

        var before = await ReadLevelAsync(father, subjectId);
        Assert.NotEqual(0, before.GetProperty("wordsToNextLevel").GetInt32());
        Assert.Equal(JsonValueKind.Null, before.GetProperty("riseCountsFrom").ValueKind);

        Master(exerciseId, 10);
        var reached = await ReadLevelAsync(father, subjectId);
        Assert.Equal(0, reached.GetProperty("wordsToNextLevel").GetInt32());
        Assert.Equal(day.AddDays(1).ToString("yyyy-MM-dd"), reached.GetProperty("riseCountsFrom").GetString());
    }

    // Merge review, finding B: correcting only the subject of a graded test moves its effect - the old subject keeps the
    // lowered level (decision 8 by analogy) but loses the anchor, the new one takes the grade like a newly entered one
    // (snapshot 3 on the test day, grade 6 → 4, anchored). Red if the anchor stayed behind (old subject still anchored) or
    // the grade did not follow the subject (new subject still 3, unanchored).
    [Fact]
    public async Task Fachwechsel_nimmt_den_Anker_mit()
    {
        var father = await TestApi.AdultAsync(factory);
        var day = Day0.AddDays(160);
        var (english, _, testId) = await SnapshottedAsync(father, "StufeFachAlt", day);
        var (latin, _) = await SubjectOnLevel3Async(father, "StufeFachNeu");
        await GradeAsync(father, testId, 6.0m);
        Assert.Equal(new Stored(4, 3, true, null), Read(english));

        await PatchAsync(father, testId, new { subjectId = latin });

        Assert.Equal(new Stored(4, 3, false, null), Read(english));
        Assert.Equal(new Stored(4, 3, true, null), Read(latin));
    }

    // Finding B, the guard: only the test whose grade the old subject's level follows takes the anchor away. Moving an
    // older test leaves the anchor of the newer one standing. Red if every subject change released the anchor.
    [Fact]
    public async Task Fachwechsel_einer_aelteren_Arbeit_laesst_den_Anker_der_neueren()
    {
        var father = await TestApi.AdultAsync(factory);
        var day = Day0.AddDays(170);
        var (english, _, olderId) = await SnapshottedAsync(father, "StufeFachAeltere", day);
        var (latin, _) = await SubjectOnLevel3Async(father, "StufeFachZiel");
        await GradeAsync(father, olderId, 6.0m);
        var newerId = await PlanTestAsync(father, english, day.AddDays(1));
        await EvaluateAsync(day.AddDays(1));
        Today(day.AddDays(1));
        await GradeAsync(father, newerId, 5.0m);
        Assert.Equal(new Stored(5, 3, true, null), Read(english));

        await PatchAsync(father, olderId, new { subjectId = latin });

        Assert.Equal(new Stored(5, 3, true, null), Read(english));
    }

    // Merge re-review: releasing an anchor that already fell changes nothing, so it does not close the day either - the
    // daily evaluation of the old subject still runs that day. Red if the guard on ExamAnchored goes (EvaluatedOn moves).
    [Fact]
    public async Task Ein_schon_gefallener_Anker_laesst_den_Tag_offen()
    {
        var father = await TestApi.AdultAsync(factory);
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects",
            new { name = TestApi.UniqueName("StufeAnkerFrei") }));
        var day = Day0.AddDays(180);
        using (var seed = factory.Services.CreateScope())
        {
            var db = seed.ServiceProvider.GetRequiredService<PuglingDbContext>();
            db.ChildSubjectLevels.Add(new ChildSubjectLevel
            {
                ChildId = 1,
                SubjectId = subjectId,
                Level = 4,
                BestLevel = 3,
                ExamAnchored = false,
                EvaluatedOn = day,
            });
            db.SaveChanges();
        }

        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<SubjectLevelService>()
                .ReleaseExamAnchorAsync(1, subjectId, day.AddDays(1), CancellationToken.None);
            await scope.ServiceProvider.GetRequiredService<PuglingDbContext>().SaveChangesAsync();
        }

        using var read = factory.Services.CreateScope();
        Assert.Equal(day, read.ServiceProvider.GetRequiredService<PuglingDbContext>().ChildSubjectLevels.AsNoTracking()
            .Where(l => l.ChildId == 1 && l.SubjectId == subjectId).Select(l => l.EvaluatedOn).Single());
    }

    // Decision 6 inside the daily rule: a measure that is not better breaks the run (it starts again), and lowering ignores
    // the anchor. Red if the break kept the start (lift on day 8), or the anchor also held back the lowering (still 4).
    [Fact]
    public void Unterbrochene_Serie_beginnt_neu_Senken_ignoriert_den_Anker()
    {
        var start = Day0.AddDays(50);
        var row = new ChildSubjectLevel { Level = 4, BestLevel = 3, ExamAnchored = true, EvaluatedOn = start };

        SubjectLevelService.Apply(row, 3, start.AddDays(1));
        SubjectLevelService.Apply(row, 4, start.AddDays(2));
        Assert.Null(row.BetterSince);
        SubjectLevelService.Apply(row, 3, start.AddDays(3));
        SubjectLevelService.Apply(row, 3, start.AddDays(8));
        Assert.Equal(4, row.Level);
        SubjectLevelService.Apply(row, 3, start.AddDays(10));
        Assert.Equal(3, row.Level);
        Assert.False(row.ExamAnchored);

        var lowered = new ChildSubjectLevel { Level = 4, BestLevel = 3, ExamAnchored = true, EvaluatedOn = start };
        SubjectLevelService.Apply(lowered, 6, start.AddDays(1));
        Assert.Equal(5, lowered.Level);
        Assert.True(lowered.ExamAnchored);
    }
}
