using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-596: a vocabulary exercise holds 5 to 10 words. Above 10 no creator route lets it GROW (an existing longer one stays
/// storable at its length); below 5 it is assigned only on an explicit <c>allowShortList</c>. Words are counted, not cards,
/// and the weak-word review (up to 25 words, built by a service) is exempt. Each case names the change that turns it red.
/// </summary>
public class VocabWordLimitTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private sealed record Unit(HttpClient Father, int SubjectId, int SeriesId, int UnitId)
    {
        public string Vocab => $"/api/v1/creator/textbook-series/{SeriesId}/units/{UnitId}/vocabulary";
    }

    private async Task<Unit> UnitAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects",
            new { name = TestApi.UniqueName("Wortgrenze") }));
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId);
        return new Unit(father, subjectId, seriesId, unitId);
    }

    private static object[] InlineWords(int n) =>
        [.. Enumerable.Range(0, n).Select(i => new { front = TestApi.UniqueName($"w{i}"), back = $"Wort {i}" })];

    private static object Body(object config) => new { title = TestApi.UniqueName("Wörter"), orderIndex = 1, rewardPoints = 10, config };

    private static Task<HttpResponseMessage> PostInlineAsync(Unit u, int words, string direction = "front-to-back") =>
        u.Father.PostAsJsonAsync(u.Vocab, Body(new { direction, sourceLang = "en", targetLang = "de", items = InlineWords(words) }));

    // Store entries (optionally tagged) - the refs of a PUT and the hits of a tag snapshot.
    private static async Task<List<int>> StoreWordsAsync(HttpClient father, int n, string? tag = null)
    {
        var ids = new List<int>(n);
        for (var i = 0; i < n; i++)
            ids.Add(await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/vocabulary", new
            {
                sourceLanguage = "en",
                targetLanguage = "de",
                word = TestApi.UniqueName($"s{i}"),
                translation = $"Eintrag {i}",
                tags = tag is null ? null : new[] { tag },
            })));
        return ids;
    }

    private int WordCount(int exerciseId)
    {
        using var scope = factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<PuglingDbContext>().ExerciseItems.Count(i => i.ExerciseId == exerciseId);
    }

    /// <summary>
    /// An existing exercise with 44 words, as the real books left them before the rule. Created with 10 over the route, the
    /// rest written by the item service directly - no creator route may build it any more.
    /// </summary>
    private async Task<(int ExerciseId, List<int> Words)> LongExerciseAsync(Unit u, bool played)
    {
        var words = await StoreWordsAsync(u.Father, 44);
        var id = await TestApi.IdAsync(await u.Father.PostAsJsonAsync(u.Vocab,
            Body(new { direction = "front-to-back", refs = words.Take(10).Select(w => new { vocabularyId = w }) })));
        using (var scope = factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<Services.Creator.ExerciseItemService>()
                .ReconcileAsync(id, [.. words.Select(w => new Services.Creator.DesiredItem(w, null))], CancellationToken.None);
        if (played) TestApi.SeedLeitnerPosition(factory, id, stage: 1);
        Assert.Equal(44, WordCount(id));
        return (id, words);
    }

    private static Task<HttpResponseMessage> PutRefsAsync(Unit u, int exerciseId, IEnumerable<int> refs) =>
        u.Father.PutAsJsonAsync($"{u.Vocab}/{exerciseId}",
            Body(new { direction = "front-to-back", refs = refs.Select(w => new { vocabularyId = w }) }));

    private static Task AssertValidationAsync(HttpResponseMessage res, string? detailPart = null) =>
        AssertProblemAsync(res, "validation_error", detailPart);

    private static async Task AssertProblemAsync(HttpResponseMessage res, string code, string? detailPart = null)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.StatusCode == HttpStatusCode.BadRequest, $"{(int)res.StatusCode}: {body}");
        var problem = JsonDocument.Parse(body).RootElement;
        Assert.Equal(code, problem.GetProperty("code").GetString());
        if (detailPart is not null) Assert.Contains(detailPart, problem.GetProperty("detail").GetString());
    }

    // ---- AK 1 and 8: creating ------------------------------------------------------------------------------------------

    [Fact]
    public async Task Anlegen_Mit_Elf_Woertern_Abgewiesen_Mit_Zehn_Angenommen()
    {
        // Red if the limit is missing or sits above 11.
        var u = await UnitAsync();
        await AssertValidationAsync(await PostInlineAsync(u, 11), "11");
        // Red if the limit sits at >= 10.
        Assert.Equal(HttpStatusCode.Created, (await PostInlineAsync(u, 10)).StatusCode);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(5)]
    public async Task Beide_Richtungen_Zaehlen_Woerter_Nicht_Karten(int words)
    {
        // Red if CardCount is counted: ten words "both" are 20 cards.
        var u = await UnitAsync();
        Assert.Equal(HttpStatusCode.Created, (await PostInlineAsync(u, words, "both")).StatusCode);
    }

    // ---- AK 2 to 4: replacing ------------------------------------------------------------------------------------------

    [Fact]
    public async Task Gespielte_44er_Uebung_Darf_Gleich_Bleiben_Aber_Nicht_Wachsen_Und_Nicht_Schrumpfen()
    {
        var u = await UnitAsync();
        var (id, words) = await LongExerciseAsync(u, played: true);

        // Red if the rule checks only "after > 10": the unchanged 44 would be refused.
        var same = await PutRefsAsync(u, id, words);
        Assert.True(same.StatusCode == HttpStatusCode.OK, await same.Content.ReadAsStringAsync());

        // Red if growth above 10 is let through.
        var extra = await StoreWordsAsync(u.Father, 1);
        await AssertValidationAsync(await PutRefsAsync(u, id, words.Concat(extra)), "44");
        Assert.Equal(44, WordCount(id));

        // The shift lock still answers for a shorter list (409), the size rule does not take it over.
        var shorter = await PutRefsAsync(u, id, words.Take(43));
        Assert.Equal(HttpStatusCode.Conflict, shorter.StatusCode);
        Assert.Contains("exercise_items_locked", await shorter.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Ungespielte_44er_Uebung_Darf_Auf_30_Schrumpfen()
    {
        // Red if the upper bound applies to a PUT absolutely (30 > 10).
        var u = await UnitAsync();
        var (id, words) = await LongExerciseAsync(u, played: false);
        var res = await PutRefsAsync(u, id, words.Take(30));
        Assert.True(res.StatusCode == HttpStatusCode.OK, await res.Content.ReadAsStringAsync());
        Assert.Equal(30, WordCount(id));
    }

    [Fact]
    public async Task Put_Ohne_Items_Laesst_Die_44er_Uebung_Speicherbar()
    {
        // Red if the check counts the table although the payload carries no items.
        var u = await UnitAsync();
        var (id, _) = await LongExerciseAsync(u, played: true);
        var res = await u.Father.PutAsJsonAsync($"{u.Vocab}/{id}", Body(new { direction = "front-to-back" }));
        Assert.True(res.StatusCode == HttpStatusCode.OK, await res.Content.ReadAsStringAsync());
        Assert.Equal(44, WordCount(id));
    }

    // ---- AK 5: single item ---------------------------------------------------------------------------------------------

    [Fact]
    public async Task Einzelnes_Item_Nur_Bis_Zehn()
    {
        var u = await UnitAsync();
        var nine = await TestApi.IdAsync(await PostInlineAsync(u, 9));
        var item = new { front = TestApi.UniqueName("neu"), back = "neu" };
        Assert.Equal(HttpStatusCode.Created, (await u.Father.PostAsJsonAsync($"{u.Vocab}/{nine}/items", item)).StatusCode);
        // Red if the item route does not know the limit: the eleventh word would land.
        await AssertValidationAsync(await u.Father.PostAsJsonAsync($"{u.Vocab}/{nine}/items",
            new { front = TestApi.UniqueName("elf"), back = "elf" }), "11");
        Assert.Equal(10, WordCount(nine));

        var (longId, _) = await LongExerciseAsync(u, played: false);
        await AssertValidationAsync(await u.Father.PostAsJsonAsync($"{u.Vocab}/{longId}/items",
            new { front = TestApi.UniqueName("mehr"), back = "mehr" }), "44");
        Assert.Equal(44, WordCount(longId));
    }

    // ---- AK 6: tag snapshot --------------------------------------------------------------------------------------------

    [Fact]
    public async Task Tag_Schnappschuss_Mit_Elf_Treffern_Aendert_Nichts_Und_Nennt_Die_Zahl()
    {
        var u = await UnitAsync();
        var tag = TestApi.UniqueName("elf-treffer");
        await StoreWordsAsync(u.Father, 11, tag);
        var id = await TestApi.IdAsync(await PostInlineAsync(u, 5));
        // Red if the snapshot is cut to ten or saved, or the route does not know the limit; red too if the detail names a way
        // out the reader cannot take here (B-1452: splitting is not a tag snapshot's lever).
        var refused = await u.Father.PostAsJsonAsync($"{u.Vocab}/{id}/refs-from-tags", new { tags = new[] { tag } });
        var detail = await refused.Content.ReadAsStringAsync();
        await AssertValidationAsync(refused, "The tags match 11 words");
        Assert.Contains("narrow the tags", detail);
        Assert.Equal(5, WordCount(id));
    }

    [Fact]
    public async Task Tag_Schnappschuss_Mit_40_Treffern_Auf_Der_44er_Uebung_Erlaubt()
    {
        // Red if the snapshot is held to 10 absolutely instead of "must not grow".
        var u = await UnitAsync();
        var (id, _) = await LongExerciseAsync(u, played: false);
        var tag = TestApi.UniqueName("vierzig");
        await StoreWordsAsync(u.Father, 40, tag);
        var res = await u.Father.PostAsJsonAsync($"{u.Vocab}/{id}/refs-from-tags", new { tags = new[] { tag } });
        Assert.True(res.StatusCode == HttpStatusCode.OK, await res.Content.ReadAsStringAsync());
        Assert.Equal(40, WordCount(id));
    }

    // ---- AK 7: lower bound on assigning --------------------------------------------------------------------------------

    private static Task<HttpResponseMessage> AssignAsync(HttpClient father, int planId, int exerciseId, bool? allowShortList = null) =>
        father.PostAsJsonAsync($"/api/v1/supervisor/study-plans/{planId}/positions",
            allowShortList is null ? new { exerciseId, cadence = "Daily" } : (object)new { exerciseId, cadence = "Daily", allowShortList });

    [Fact]
    public async Task Vier_Woerter_Nur_Mit_AllowShortList_Fuenf_Ohne()
    {
        var u = await UnitAsync();
        var four = await TestApi.IdAsync(await PostInlineAsync(u, 4));
        var five = await TestApi.IdAsync(await PostInlineAsync(u, 5));

        // Red if the lower bound is missing or sits at creation instead of assigning (then `four` would not exist), or if it
        // answers with a generic code - the Vater-Web retry and the agent's skip key on this one (B-1452).
        await AssertProblemAsync(await AssignAsync(u.Father, await TestApi.CreateEmptyPlanAsync(u.Father), four),
            "vocabulary_list_too_short", "only 4 words");
        // Red if the field is ignored.
        Assert.Equal(HttpStatusCode.Created,
            (await AssignAsync(u.Father, await TestApi.CreateEmptyPlanAsync(u.Father), four, allowShortList: true)).StatusCode);
        // Red if the bound sits at 6 or counts something else than words.
        Assert.Equal(HttpStatusCode.Created, (await AssignAsync(u.Father, await TestApi.CreateEmptyPlanAsync(u.Father), five)).StatusCode);
    }

    /// <summary>
    /// B-1453: the picker asks before assigning, so the catalog row must speak the bound's unit. A three-word list in
    /// direction "both" is six cards; a picker comparing cards let it through and the server then refused the position.
    /// </summary>
    [Fact]
    public async Task Katalogzeile_Nennt_Woerter_Nicht_Karten_Und_Das_Manifest_Die_Grenze()
    {
        var u = await UnitAsync();
        var three = await TestApi.IdAsync(await PostInlineAsync(u, 3, "both"));

        var rows = await u.Father.GetFromJsonAsync<List<JsonElement>>($"/api/v1/creator/exercises?seriesUnitId={u.UnitId}");
        var row = Assert.Single(rows!, r => r.GetProperty("id").GetInt32() == three);
        // Red if wordCount reports cards (6) or stays empty.
        Assert.Equal(3, row.GetProperty("wordCount").GetInt32());
        Assert.Equal(6, row.GetProperty("itemCount").GetInt32());
        // Red if the server refuses something else than what the row announces as short.
        await AssertProblemAsync(await AssignAsync(u.Father, await TestApi.CreateEmptyPlanAsync(u.Father), three),
            "vocabulary_list_too_short", "only 3 words");

        var manifests = await u.Father.GetFromJsonAsync<List<JsonElement>>("/api/v1/creator/exercise-types");
        JsonElement Bound(string type) =>
            manifests!.Single(m => m.GetProperty("type").GetString() == type).GetProperty("minWordsToAssign");
        // Red if the bound does not reach the client, or reaches a type without one.
        Assert.Equal(5, Bound("Vocabulary").GetInt32());
        Assert.Equal(JsonValueKind.Null, Bound("Cloze").ValueKind);
    }

    [Fact]
    public async Task Leer_Anlegen_Und_Spaeter_Fuellen_Bleibt_Moeglich()
    {
        // Red if the lower bound fires on creation: the empty POST would be refused.
        var u = await UnitAsync();
        var created = await u.Father.PostAsJsonAsync(u.Vocab, Body(new { direction = "front-to-back", sourceLang = "en", targetLang = "de" }));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = await TestApi.IdAsync(created);
        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Created, (await u.Father.PostAsJsonAsync($"{u.Vocab}/{id}/items",
                new { front = TestApi.UniqueName($"f{i}"), back = $"f{i}" })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await AssignAsync(u.Father, await TestApi.CreateEmptyPlanAsync(u.Father), id)).StatusCode);
    }

    // ---- AK 9: the weak-word review is exempt --------------------------------------------------------------------------

    private async Task<HttpResponseMessage> ReviewAsync(Unit u, int words)
    {
        // The review takes only words the child has learning state for; the exercises that carry them stay within 10.
        var childId = await TestApi.IdAsync(await u.Father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Review-Kind"), pin = "4" + Random.Shared.Next(100, 999) }));
        var vocabIds = new List<int>();
        for (var left = words; left > 0; left -= 10)
        {
            var exerciseId = await TestApi.IdAsync(await PostInlineAsync(u, Math.Min(10, left)));
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var rows = db.ExerciseItems.Where(i => i.ExerciseId == exerciseId).OrderBy(i => i.OrderIndex).ToList();
            foreach (var r in rows)
                db.ItemProgress.Add(new ItemProgress { ChildId = childId, ItemId = r.Id, ExerciseId = exerciseId, VocabularyId = r.VocabularyId });
            db.SaveChanges();
            vocabIds.AddRange(rows.Select(r => r.VocabularyId));
        }
        var subjectId = u.SubjectId;
        var planId = await TestApi.IdAsync(await u.Father.PostAsJsonAsync("/api/v1/supervisor/study-plans",
            new { childId, title = "Review-Plan", durationDays = 7, subjectId }));
        return await u.Father.PostAsJsonAsync($"/api/v1/supervisor/study-plans/{planId}/positions/from-words",
            new { vocabularyIds = vocabIds });
    }

    [Theory]
    [InlineData(25)]
    [InlineData(3)]
    public async Task Wiederholung_Schwacher_Woerter_Bleibt_Ausgenommen(int words)
    {
        // 25: red if the upper bound sits in the shared ExerciseItemService. 3: red if the lower bound reaches the review.
        var res = await ReviewAsync(await UnitAsync(), words);
        Assert.True(res.StatusCode == HttpStatusCode.Created, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
    }

    // ---- B-1494: role and ownership come before the limit --------------------------------------------------------------

    /// <summary>A second adult (creator and supervisor of their own family) who holds no right on the unit's exercises.</summary>
    private async Task<HttpClient> ForeignAdultAsync()
    {
        var pin = "6" + Random.Shared.Next(100, 999);
        var res = await factory.CreateClient().PostAsJsonAsync("/api/v1/supervisor/adults",
            new { name = TestApi.UniqueName("Fremd"), pin });
        return await TestApi.AdultAsync(factory, await TestApi.IdAsync(res), pin);
    }

    /// <summary>Who may not write may not learn from the limit either: a rejection, never the limit's 400.</summary>
    private static async Task AssertRejectedAsync(HttpResponseMessage res, string who)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound,
            $"{who}: {(int)res.StatusCode} {body}");
    }

    /// <summary>
    /// Every creator route that knows the limit refuses a foreign creator and the student - with a body inside the limit and
    /// one past it, and the exercise keeps its words. Red per route if its write gate (<c>EnsureCanWrite</c>) is dropped:
    /// the foreign creator's inside body then lands (201/200). Dropping only the creator role turns the child's create red;
    /// on the three exercise routes the child's cases are a statement of intent, since <c>EnsureCanWrite</c> rejects a child
    /// as well.
    /// </summary>
    [Fact]
    public async Task Fremder_Creator_Und_Kind_Kommen_An_Keiner_Wortgrenzen_Route_Vorbei()
    {
        var u = await UnitAsync();
        var nine = await TestApi.IdAsync(await PostInlineAsync(u, 9));
        var tag = TestApi.UniqueName("fremd-tag");
        await StoreWordsAsync(u.Father, 11, tag);
        var fewTag = TestApi.UniqueName("fremd-wenig");
        await StoreWordsAsync(u.Father, 3, fewTag);
        var attackers = new[] { ("fremder Creator", await ForeignAdultAsync()), ("Kind", await TestApi.ChildAsync(factory)) };

        foreach (var (who, client) in attackers)
        {
            foreach (var words in new[] { 5, 11 })
                await AssertRejectedAsync(await client.PutAsJsonAsync($"{u.Vocab}/{nine}",
                    Body(new { direction = "front-to-back", sourceLang = "en", targetLang = "de", items = InlineWords(words) })),
                    $"{who}, PUT {words}");
            // The ninth word's exercise takes one more (inside) - and a tenth plus would not; the gate answers first either way.
            await AssertRejectedAsync(await client.PostAsJsonAsync($"{u.Vocab}/{nine}/items",
                new { front = TestApi.UniqueName("fremd"), back = "fremd" }), $"{who}, POST item");
            foreach (var t in new[] { fewTag, tag })
                await AssertRejectedAsync(await client.PostAsJsonAsync($"{u.Vocab}/{nine}/refs-from-tags",
                    new { tags = new[] { t } }), $"{who}, refs-from-tags {t}");
            Assert.Equal(9, WordCount(nine));
        }

        // The student role stops creating at all, inside the limit and past it.
        var child = await TestApi.ChildAsync(factory);
        foreach (var words in new[] { 5, 11 })
            await AssertRejectedAsync(await child.PostAsJsonAsync(u.Vocab,
                Body(new { direction = "front-to-back", sourceLang = "en", targetLang = "de", items = InlineWords(words) })),
                $"Kind, POST {words}");
    }

    /// <summary>
    /// The lower bound on assigning sits behind the plan's owner: a foreign supervisor gets the plan's rejection for a short
    /// list with and without <c>allowShortList</c>, never <c>vocabulary_list_too_short</c> (which would name the list's length
    /// to someone who may not assign it). Red if the assign route lost its <c>PlanOwnershipFilter</c>: the flagged request
    /// lands as 201.
    /// </summary>
    [Fact]
    public async Task Fremder_Supervisor_Kommt_An_Der_Untergrenze_Nicht_Vorbei()
    {
        var u = await UnitAsync();
        var four = await TestApi.IdAsync(await PostInlineAsync(u, 4));
        var planId = await TestApi.CreateEmptyPlanAsync(u.Father);
        var foreign = await ForeignAdultAsync();

        await AssertRejectedAsync(await AssignAsync(foreign, planId, four), "fremder Supervisor, ohne allowShortList");
        await AssertRejectedAsync(await AssignAsync(foreign, planId, four, allowShortList: true), "fremder Supervisor, allowShortList");
        using var scope = factory.Services.CreateScope();
        Assert.False(scope.ServiceProvider.GetRequiredService<PuglingDbContext>().PlanPositions.Any(p => p.StudyPlanId == planId));
    }
}
