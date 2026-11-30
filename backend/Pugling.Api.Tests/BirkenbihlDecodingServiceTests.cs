using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;

namespace Pugling.Api.Tests;

/// <summary>
/// Tests for the Birkenbihl decoding: the tokenizer (<see cref="BirkenbihlDecodingService.Tokenize"/>)
/// works statelessly; the store lookup (<see cref="BirkenbihlDecodingService.LookupAsync"/>)
/// compares the word surface case-insensitively, but the language codes deliberately EXACTLY - a documented
/// guarantee (fail-closed) that had been untested so far.
/// </summary>
public class BirkenbihlDecodingServiceTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    [Fact]
    public void Tokenize_HaeltWortInnerenApostroph_UndWirftSatzzeichenWeg()
    {
        // An apostrophe inside a word stays ("Don't" = one token), punctuation separates, digits only count
        // WITHIN a word ("R2D2"); a standalone number token does not start with a letter and drops out.
        var tokens = BirkenbihlDecodingService.Tokenize("Don't run, R2D2! 42 times.");
        Assert.Equal(new[] { "Don't", "run", "R2D2", "times" }, tokens);
    }

    [Fact]
    public void Tokenize_LeererSatz_LiefertNichts() => Assert.Empty(BirkenbihlDecodingService.Tokenize(""));

    [Fact]
    public async Task Lookup_WortCaseInsensitiv_AberSprachcodeExakt()
    {
        // Create the vocabulary entry in the store under the codes "en"/"de" …
        var father = await TestApi.AdultAsync(factory);
        await TestApi.CreateStoreVocabAsync(father, "house", "Haus", src: "en", tgt: "de");

        using var scope = factory.Services.CreateScope();
        var decoder = scope.ServiceProvider.GetRequiredService<BirkenbihlDecodingService>();

        // … the capitalization of the WORD does not matter → a hit …
        var hit = await decoder.LookupAsync("en", "de", "House");
        Assert.NotNull(hit[0].Best);

        // … the LANGUAGE CODE, by contrast, is compared exactly: "EN" ≠ "en" → no hit.
        var miss = await decoder.LookupAsync("EN", "de", "house");
        Assert.Null(miss[0].Best);
    }
    // B-648 AK 1. Each test stores under its own native-language code, so other tests' "ville"/"be" stay out.
    private async Task<(BirkenbihlDecodingService Decoder, IServiceScope Scope, string Native, HttpClient Father)> SetupAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var scope = factory.Services.CreateScope();
        return (scope.ServiceProvider.GetRequiredService<BirkenbihlDecodingService>(), scope, TestApi.UniqueName("n"), father);
    }

    // Red if the folding step goes ("ville" without a hit) or the article is folded on the text side instead.
    [Fact]
    public async Task Lookup_Findet_Eintrag_Mit_Artikel_Und_To()
    {
        var (decoder, scope, native, father) = await SetupAsync();
        using var _ = scope;
        await TestApi.CreateStoreVocabAsync(father, "la ville", "Stadt", src: "fr", tgt: native);
        await TestApi.CreateStoreVocabAsync(father, "l'école", "Schule", src: "fr", tgt: native);
        await TestApi.CreateStoreVocabAsync(father, "(to) live", "leben", src: "en", tgt: native);

        Assert.Equal("la ville", (await decoder.LookupAsync("fr", native, "ville"))[0].Best?.Word);
        Assert.Equal("l'école", (await decoder.LookupAsync("fr", native, "école"))[0].Best?.Word);
        Assert.Equal("(to) live", (await decoder.LookupAsync("en", native, "live"))[0].Best?.Word);
        // Review fix: a photographed book spells the elision typographically.
        await TestApi.CreateStoreVocabAsync(father, "l’hôpital", "Krankenhaus", src: "fr", tgt: native);
        Assert.Equal("l’hôpital", (await decoder.LookupAsync("fr", native, "hôpital"))[0].Best?.Word);
        // An article alone never finds the noun it stands in front of.
        Assert.Null((await decoder.LookupAsync("fr", native, "la"))[0].Best);
    }

    // Red if folded hits are listed before exact ones (the provisional choice would be the folded homonym), or dropped
    // once an exact hit exists (the creator could not pick "(to) live").
    [Fact]
    public async Task Exakter_Treffer_Geht_Vor_Dem_Gefalteten()
    {
        var (decoder, scope, native, father) = await SetupAsync();
        using var _ = scope;
        await TestApi.CreateStoreVocabAsync(father, "(to) live", "leben", src: "en", tgt: native);
        await TestApi.CreateStoreVocabAsync(father, "live", "live (Konzert)", src: "en", tgt: native);

        var t = (await decoder.LookupAsync("en", native, "live"))[0];

        Assert.Equal("live", t.Best?.Word);
        Assert.Equal(["live", "(to) live"], t.Candidates.Select(c => c.Word));
    }

    // Red if the guesser or the suggestion query goes, or a suggestion is made where a hit exists.
    [Fact]
    public async Task Gebeugte_Form_Ohne_Treffer_Schlaegt_Die_Grundform_Vor()
    {
        var (decoder, scope, native, father) = await SetupAsync();
        using var _ = scope;
        var (beId, _) = await TestApi.CreateStoreVocabAsync(father, "(to) be", "sein", src: "en", tgt: native);
        var (walkId, _) = await TestApi.CreateStoreVocabAsync(father, "walk", "gehen", src: "en", tgt: native);
        await TestApi.CreateStoreVocabAsync(father, "has", "hat", src: "en", tgt: native);
        await TestApi.CreateStoreVocabAsync(father, "have", "haben", src: "en", tgt: native);

        var lookups = await decoder.LookupAsync("en", native, "is walked has");

        Assert.Null(lookups[0].Best);
        Assert.Equal(beId, lookups[0].BaseFormSuggestion?.Id);
        Assert.Equal(walkId, lookups[1].BaseFormSuggestion?.Id);
        Assert.NotNull(lookups[2].Best);
        Assert.Null(lookups[2].BaseFormSuggestion);
    }

    // Decision 10: only a base form that stands in the store is suggested, and only a verb or unclassified entry without a
    // base form of its own. Red if the filter on part of speech goes (the noun "cat" would be the base of "cats").
    [Fact]
    public async Task Vorschlag_Nur_Fuer_Verb_Oder_Unbestimmt_Im_Speicher()
    {
        var (decoder, scope, native, father) = await SetupAsync();
        using var _ = scope;
        var (catId, _) = await TestApi.CreateStoreVocabAsync(father, "cat", "Katze", src: "en", tgt: native);
        (await father.PatchAsJsonAsync($"/api/v1/creator/vocabulary/{catId}", new { partOfSpeech = "Noun" })).EnsureSuccessStatusCode();

        var lookups = await decoder.LookupAsync("en", native, "cats goes");

        Assert.Null(lookups[0].BaseFormSuggestion);
        // Statement of intent, not a guard: "go" is not in this store, and a suggestion is always a store entry.
        Assert.Null(lookups[1].BaseFormSuggestion);
    }
}
