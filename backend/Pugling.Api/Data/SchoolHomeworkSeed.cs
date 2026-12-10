using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Models;

namespace Pugling.Api.Data;

/// <summary>
/// Test seam for the browser tests (B-761): a child with two homework taken over from school, in two subjects. The API cannot
/// reach that state - school homework only comes from the server's own WebUntis fetch, which a browser test cannot stub. The
/// rows are what <c>SchoolHomeworkImportService.ImportAsync</c> writes: the homework due today and one import record each.
/// Runs only when the seed runs <b>and</b> <c>Seed:SchoolHomeworkChild</c> is on, which only the Playwright configuration
/// sets; the home server and the copy server never seed. An own family, so the start state of every other spec stays.
/// </summary>
public static class SchoolHomeworkSeed
{
    /// <summary>The seeded supervisor; its id is part of the seed contract (5, after the planner family's supervisor).</summary>
    public const string AdultEmail = "schul-vater@example.com";

    /// <summary>The supervisor's PIN.</summary>
    public const string AdultPin = "0003";

    /// <summary>The child's name, how a spec finds it in the supervisor's child list.</summary>
    public const string ChildName = "Schul-Kind";

    /// <summary>The child's PIN.</summary>
    public const string ChildPin = "4444";

    /// <summary>Seeds the family once, anchored on the supervisor's e-mail.</summary>
    public static async Task RunAsync(PuglingDbContext db, AccountService accounts, LearningDay learningDay, TimeProvider time,
        CancellationToken ct)
    {
        if (await db.Adults.AnyAsync(a => a.Email == AdultEmail, ct)) return;
        var subjects = await db.Subjects.Where(s => s.Name == "Englisch" || s.Name == "Mathe").ToListAsync(ct);
        if (subjects.Count < 2) return;

        var adult = new Adult { Name = "Schul-Vater", Email = AdultEmail };
        var child = new Child { Name = ChildName, BirthYear = 2014 };
        db.Adults.Add(adult);
        db.Children.Add(child);
        await db.SaveChangesAsync(ct);
        db.SupervisorLinks.Add(new SupervisorLink { SupervisorId = adult.Id, StudentId = child.Id, Relation = SupervisorRelation.Father });

        var now = time.GetUtcNow().UtcDateTime;
        var webUntisId = 9001L;
        foreach (var (subject, text) in subjects.OrderBy(s => s.Name).Select(s => (s, s.Name == "Englisch" ? "Workbook p. 12 no. 3" : "S. 40 Nr. 5")))
        {
            var homework = new Homework
            {
                ChildId = child.Id,
                SubjectId = subject.Id,
                Text = text,
                DueOn = learningDay.Today,
                CreatedAt = now,
            };
            db.Homeworks.Add(homework);
            db.SchoolHomeworkImports.Add(new SchoolHomeworkImport
            {
                ChildId = child.Id,
                WebUntisId = webUntisId++,
                Homework = homework,
                ImportedAt = now,
            });
        }
        await db.SaveChangesAsync(ct);

        await accounts.EnsureForAdultAsync(adult, AdultPin, ct);
        await accounts.EnsureForChildAsync(child, ChildPin, ct);
    }
}
