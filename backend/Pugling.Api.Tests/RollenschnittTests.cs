using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Pugling.Api.Tests;

/// <summary>
/// B-681, AC 1 (statement of intent, it holds today's state): an account with a Creator profile only - a teacher account
/// - steers no plan, position or class test and runs no family shop. The father rewards, the planner teaches, and no
/// teacher identity gets near a child's plan or wallet (decision 1: no <c>Teacher</c> role, no <c>TeacherLink</c>).
/// One representative write route per route family; the full action list is the ownership matrix's job.
/// <para>
/// AC 3 (the father runs shop and redemption as before) is held by <c>ShopFlowTests</c>, which drives the shop with the
/// seeded father; this class only pins that the shop gate stays the supervisor tier.
/// </para>
/// </summary>
public class RollenschnittTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    /// <summary>A teacher account (Creator profile only), logged in - its token carries no Supervisor claim.</summary>
    private async Task<HttpClient> TeacherAsync()
    {
        const string pin = "4321";
        var res = await factory.CreateClient().PostAsJsonAsync("/api/v1/creator/teacher-accounts",
            new { name = TestApi.UniqueName("Lehrkraft"), email = (string?)null, pin });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var account = await res.Content.ReadFromJsonAsync<JsonElement>();
        var login = await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/adult",
            new { adultId = account.GetProperty("creatorId").GetInt32(), pin });
        login.EnsureSuccessStatusCode();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString());
        return client;
    }

    /// <summary>
    /// Red per family if its gate is opened to <c>Creator</c> or <c>AnyAdult</c>: the request then passes authorization and
    /// ends in 400/404/201 instead of 403. The ids point at the seeded father's data (plan 1, child 1). Exception: the
    /// position routes and the plan PATCH also sit behind <c>PlanOwnershipFilter</c>, which answers a non-owner with 403 as
    /// well - there the row holds "a teacher does not get through", not "the role gate is there" (measured for positions:
    /// opening only that gate stays green; the plan PATCH by reading the filter).
    /// </summary>
    [Theory]
    [InlineData("plan", "POST", "/api/v1/supervisor/study-plans")]
    [InlineData("plan", "PATCH", "/api/v1/supervisor/study-plans/1")]
    [InlineData("position", "POST", "/api/v1/supervisor/study-plans/1/positions")]
    [InlineData("position", "PATCH", "/api/v1/supervisor/study-plans/1/positions/1")]
    [InlineData("class-test", "POST", "/api/v1/supervisor/class-tests")]
    [InlineData("class-test", "PATCH", "/api/v1/supervisor/class-tests/1")]
    [InlineData("shop", "POST", "/api/v1/supervisor/shop/articles")]
    [InlineData("shop", "POST", "/api/v1/supervisor/children/1/shop/inventory/1/redeem")]
    public async Task Lehrerkonto_Bekommt_403_Auf_Steuerung_Und_Shop(string family, string method, string url)
    {
        var teacher = await TeacherAsync();

        var res = await teacher.SendAsync(new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = JsonContent.Create(new { }),
        });

        Assert.True(res.StatusCode == HttpStatusCode.Forbidden,
            $"{family}: {method} {url} answered {(int)res.StatusCode} {await res.Content.ReadAsStringAsync()}");
    }

    /// <summary>
    /// B-681, AC 4 for the father's limits (B-731 built them on <c>PATCH supervisor/children/{id}</c>; its pause endpoints
    /// are held by <c>LerntageTests.Pausen_Endpunkte_Pruefen_Rolle_Eigentum_Und_Zeitraum</c>): floor, ceiling and penalty
    /// amount take the Supervisor claim and ownership - a creator-only account gets 403, another father 404, and the stored
    /// value stays. Red if the children controller's gate is opened (403 turns into 404 through the ownership filter) or
    /// its ownership filter goes (404 turns into 2xx). The last asserts only catch a refusal that wrote anyway.
    /// </summary>
    [Fact]
    public async Task Leitplanken_Nur_Mit_Supervisor_Und_Eigentum()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Leitplankenkind"), pin = "1357" }));
        var url = $"/api/v1/supervisor/children/{childId}";
        var limits = new { dailyTasksMin = 2, dailyTasksMax = 5, penaltyCoinsPerMissedTask = 4 };

        var teacher = await TeacherAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await teacher.PatchAsJsonAsync(url, limits)).StatusCode);
        // Seeded adult 3 is a father of other children (PIN 0001).
        var stranger = await TestApi.AdultAsync(factory, id: 3, pin: "0001");
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PatchAsJsonAsync(url, limits)).StatusCode);

        var child = await father.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal(JsonValueKind.Null, child.GetProperty("dailyTasksMin").ValueKind);
        Assert.Equal(JsonValueKind.Null, child.GetProperty("dailyTasksMax").ValueKind);
        Assert.Equal(JsonValueKind.Null, child.GetProperty("penaltyCoinsPerMissedTask").ValueKind);
    }
}
