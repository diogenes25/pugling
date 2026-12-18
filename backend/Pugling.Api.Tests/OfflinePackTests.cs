using System.Net;
using System.Net.Http.Json;

namespace Pugling.Api.Tests;

/// <summary>
/// The offline pack (B-6101): the child's playable vocabulary positions with sealed references, valid 72 hours, handed
/// to the child itself only.
/// </summary>
public class OfflinePackTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static readonly (string Front, string Back)[] Words =
        [("dog", "Hund"), ("cat", "Katze"), ("house", "Haus"), ("tree", "Baum"), ("water", "Wasser"), ("bread", "Brot")];

    private const string Url = "/api/v1/student/children/1/offline/pack";

    private async Task<int> SeedAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, Words);
        return TestApi.SeedLeitnerPosition(factory, exerciseId, stage: 1).Item2;
    }

    [Fact]
    public async Task Paket_TraegtDieWoerterDerPositionMitVersiegeltenReferenzen_72Stunden()
    {
        var positionId = await SeedAsync();
        var child = await TestApi.ChildAsync(factory);

        var pack = (await (await child.GetAsync(Url)).Content.ReadFromJsonAsync<OfflinePackResponse>())!;

        var position = pack.Positions.Single(p => p.PlanPositionId == positionId);
        Assert.Equal(Words.Select(w => w.Front).Order(), position.Words.Select(w => w.Foreign).Order());
        // Red if the meaning were dropped: the device could show nothing to ask for.
        Assert.Equal(Words.Select(w => w.Back).Order(), position.Words.Select(w => w.Translation).Order());
        Assert.All(position.Words, w => Assert.Contains(w.Foreign, w.Accepted));
        // Red if references were plain item ids: unique per word and not a number.
        Assert.Equal(position.Words.Count, position.Words.Select(w => w.WordRef).Distinct().Count());
        Assert.All(position.Words, w => Assert.False(int.TryParse(w.WordRef, out _)));
        Assert.Equal(TimeSpan.FromHours(72), pack.ValidUntil - pack.IssuedAt);
        Assert.Equal(72 * 3600, pack.ValiditySeconds);
        Assert.False(string.IsNullOrWhiteSpace(pack.PackId));
    }

    [Fact]
    public async Task Paket_GehoertNurDemKindSelbst_NieDemVaterNochEinemFremdenKind()
    {
        await SeedAsync();
        var father = await TestApi.AdultAsync(factory);

        // Red if the action were only [Authorize]-checked by ownership: the supervisor sees the solutions elsewhere,
        // but must not be handed a pack that is meant for a device.
        Assert.Equal(HttpStatusCode.Forbidden, (await father.GetAsync(Url)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync(Url)).StatusCode);
    }

    [Fact]
    public async Task Paket_PackIdUndReferenzenSindProAbrufNeu()
    {
        await SeedAsync();
        var child = await TestApi.ChildAsync(factory);
        var a = (await (await child.GetAsync(Url)).Content.ReadFromJsonAsync<OfflinePackResponse>())!;
        var b = (await (await child.GetAsync(Url)).Content.ReadFromJsonAsync<OfflinePackResponse>())!;

        Assert.NotEqual(a.PackId, b.PackId);
        Assert.Empty(a.Positions.SelectMany(p => p.Words).Select(w => w.WordRef)
            .Intersect(b.Positions.SelectMany(p => p.Words).Select(w => w.WordRef)));
    }
}
