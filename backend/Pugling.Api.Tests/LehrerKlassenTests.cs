using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1760: a teacher opens a class, a parent joins a child with the code - and the teacher still reaches no child.
/// </summary>
public class LehrerKlassenTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private async Task<(int AdultId, HttpClient Client)> NewTeacherAsync(string pin = "1212")
    {
        var created = await factory.CreateClient().PostAsJsonAsync("/api/v1/creator/teacher-accounts",
            new { name = TestApi.UniqueName("Lehrerin"), email = (string?)null, pin });
        created.EnsureSuccessStatusCode();
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("creatorId").GetInt32();
        var login = await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/adult", new { adultId = id, pin });
        login.EnsureSuccessStatusCode();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString());
        return (id, client);
    }

    private static async Task<JsonElement> CreateClassAsync(HttpClient teacher, string name = "7b Englisch")
    {
        var res = await teacher.PostAsJsonAsync("/api/v1/creator/classes", new { name });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static Task<HttpResponseMessage> JoinAsync(HttpClient father, string code, string alias = "Theo", int childId = 1) =>
        father.PostAsJsonAsync($"/api/v1/supervisor/children/{childId}/class-memberships", new { joinCode = code, alias });

    /// <summary>
    /// AK 1: a class comes with an 8-character code from the reading-friendly alphabet and no members; a second teacher does not
    /// see it. Red when the code is shorter, uses 0/O/1/I, or the list is not filtered by the teacher.
    /// </summary>
    [Fact]
    public async Task Lehrer_Legt_Klasse_An_Und_Bekommt_Code_Nur_Fuer_Sich()
    {
        var (_, teacher) = await NewTeacherAsync();
        var (_, other) = await NewTeacherAsync("3434");

        var created = await CreateClassAsync(teacher);

        var code = created.GetProperty("joinCode").GetString()!;
        Assert.Equal(8, code.Length);
        Assert.All(code, c => Assert.Contains(c, Alphabet));
        Assert.Equal(0, created.GetProperty("memberCount").GetInt32());
        var mine = await teacher.GetFromJsonAsync<List<JsonElement>>("/api/v1/creator/classes");
        Assert.Contains(mine!, c => c.GetProperty("id").GetInt32() == created.GetProperty("id").GetInt32());
        var foreign = await other.GetFromJsonAsync<List<JsonElement>>("/api/v1/creator/classes");
        Assert.DoesNotContain(foreign!, c => c.GetProperty("id").GetInt32() == created.GetProperty("id").GetInt32());
        var blank = await teacher.PostAsJsonAsync("/api/v1/creator/classes", new { name = "  " });
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
    }

    /// <summary>
    /// AK 2, 3: the supervisor joins the child with a sloppily typed code (lower case, spaces); the child shows in the
    /// supervisor's list, the teacher's class counts one member - and the teacher got NO supervisor link. Leaving removes it.
    /// Red when the join creates a <c>SupervisorLink</c>, the code is compared case-sensitively, or the delete leaves the member.
    /// </summary>
    [Fact]
    public async Task Vater_Tritt_Bei_Lehrer_Bekommt_Keine_Betreuung_Und_Austritt_Loest()
    {
        var (teacherId, teacher) = await NewTeacherAsync();
        var father = await TestApi.AdultAsync(factory);
        var created = await CreateClassAsync(teacher);
        var classId = created.GetProperty("id").GetInt32();
        var typed = created.GetProperty("joinCode").GetString()!.ToLowerInvariant().Insert(4, " ");

        var joined = await JoinAsync(father, typed, "  Theo  ");

        Assert.Equal(HttpStatusCode.Created, joined.StatusCode);
        var body = await joined.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Theo", body.GetProperty("alias").GetString());
        Assert.Equal(classId, body.GetProperty("classId").GetInt32());
        var list = await father.GetFromJsonAsync<List<JsonElement>>("/api/v1/supervisor/children/1/class-memberships");
        Assert.Single(list!, m => m.GetProperty("classId").GetInt32() == classId);
        var classes = await teacher.GetFromJsonAsync<List<JsonElement>>("/api/v1/creator/classes");
        Assert.Equal(1, classes!.Single(c => c.GetProperty("id").GetInt32() == classId).GetProperty("memberCount").GetInt32());
        // The teacher's view carries no child at all - only the count.
        Assert.DoesNotContain("Theo", await (await teacher.GetAsync("/api/v1/creator/classes")).Content.ReadAsStringAsync());
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            Assert.Empty(db.SupervisorLinks.Where(l => l.SupervisorId == teacherId));
        }

        var left = await father.DeleteAsync($"/api/v1/supervisor/children/1/class-memberships/{body.GetProperty("id").GetInt32()}");
        Assert.Equal(HttpStatusCode.NoContent, left.StatusCode);
        var after = await teacher.GetFromJsonAsync<List<JsonElement>>("/api/v1/creator/classes");
        Assert.Equal(0, after!.Single(c => c.GetProperty("id").GetInt32() == classId).GetProperty("memberCount").GetInt32());
    }

    /// <summary>
    /// The refusals: unknown code 404 (the same answer for every wrong code), twice into the same class 409, no alias 400,
    /// someone else's child 404. Red when one of them is let through or answers differently.
    /// </summary>
    [Fact]
    public async Task Beitritt_Lehnt_Falschen_Code_Doppelten_Beitritt_Fehlenden_Alias_Und_Fremdes_Kind_Ab()
    {
        var (_, teacher) = await NewTeacherAsync();
        var father = await TestApi.AdultAsync(factory);
        var code = (await CreateClassAsync(teacher)).GetProperty("joinCode").GetString()!;

        Assert.Equal(HttpStatusCode.NotFound, (await JoinAsync(father, "AAAAAAAA")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await JoinAsync(father, "---")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await JoinAsync(father, code, " ")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await JoinAsync(father, code)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await JoinAsync(father, code)).StatusCode);

        var stranger = await factory.CreateClient().PostAsJsonAsync("/api/v1/supervisor/adults", new { name = "Fremder Vater", pin = "5656" });
        var strangerId = (await stranger.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        var other = await TestApi.AdultAsync(factory, strangerId, "5656");
        Assert.Equal(HttpStatusCode.NotFound, (await JoinAsync(other, code, "Theo", childId: 1)).StatusCode);
    }

    /// <summary>
    /// A new code kills the old one and keeps the members; deleting the class removes its memberships. Red when the old code
    /// still opens the door, the renewal drops the members, or another teacher can delete the class.
    /// </summary>
    [Fact]
    public async Task Neuer_Code_Entwertet_Den_Alten_Und_Loeschen_Nimmt_Die_Mitglieder_Mit()
    {
        var (_, teacher) = await NewTeacherAsync();
        var (_, other) = await NewTeacherAsync("3434");
        var father = await TestApi.AdultAsync(factory);
        var created = await CreateClassAsync(teacher);
        var classId = created.GetProperty("id").GetInt32();
        var oldCode = created.GetProperty("joinCode").GetString()!;
        Assert.Equal(HttpStatusCode.Created, (await JoinAsync(father, oldCode)).StatusCode);

        var renewed = await (await teacher.PostAsync($"/api/v1/creator/classes/{classId}/join-code", null)).Content.ReadFromJsonAsync<JsonElement>();

        Assert.NotEqual(oldCode, renewed.GetProperty("joinCode").GetString());
        Assert.Equal(1, renewed.GetProperty("memberCount").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, (await JoinAsync(father, oldCode, childId: 1)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync($"/api/v1/creator/classes/{classId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsync($"/api/v1/creator/classes/{classId}/join-code", null)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await teacher.DeleteAsync($"/api/v1/creator/classes/{classId}")).StatusCode);
        var memberships = await father.GetFromJsonAsync<List<JsonElement>>("/api/v1/supervisor/children/1/class-memberships");
        Assert.DoesNotContain(memberships!, m => m.GetProperty("classId").GetInt32() == classId);
    }

    /// <summary>
    /// AK 4, the wall: even with a child in the teacher's class, the teacher's token reaches no child - not the child itself, not
    /// the points, not the supervisors, not the class memberships. Red when a class (or its endpoints) opens any of these doors.
    /// </summary>
    [Theory]
    [InlineData("/api/v1/supervisor/children/1")]
    [InlineData("/api/v1/supervisor/children/1/points")]
    [InlineData("/api/v1/supervisor/children/1/supervisors")]
    [InlineData("/api/v1/supervisor/children/1/class-memberships")]
    public async Task Lehrer_Kommt_Auch_Mit_Klasse_An_Kein_Kind(string route)
    {
        var (_, teacher) = await NewTeacherAsync();
        var father = await TestApi.AdultAsync(factory);
        var code = (await CreateClassAsync(teacher)).GetProperty("joinCode").GetString()!;
        Assert.Equal(HttpStatusCode.Created, (await JoinAsync(father, code)).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await teacher.GetAsync(route)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await JoinAsync(teacher, code, "Heimlich")).StatusCode);
    }
}
