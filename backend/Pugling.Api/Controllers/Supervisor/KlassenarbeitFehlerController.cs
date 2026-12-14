using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Controllers.Supervisor;

/// <summary>
/// The mistakes of a corrected class test (B-3203, B-684 decision 4): after looking at the scanned pages the supervisor
/// enters them by hand - a model reads handwriting unreliably, so the first version is a form, not a scanner. They show the
/// teacher agent what the school really asks and where the child fails despite good practice figures. A mistake is not edited:
/// a typo is fixed by deleting it and entering it again.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Supervisor + "/class-tests/{id:int}/errors")]
[Tags("Supervisor – Class Tests")]
[Produces("application/json")]
[Authorize(Roles = Roles.Supervisor)]
public class KlassenarbeitFehlerController(PuglingDbContext db, AuthAccess access, TimeProvider time) : ControllerBase
{
    /// <summary>At most this many mistakes per class test - a test is a handful of sheets.</summary>
    public const int MaxPerTest = 100;

    /// <summary>Longest text of one mistake.</summary>
    public const int MaxTextLength = 500;

    private async Task<Klassenarbeit?> FindOwnedAsync(int id, CancellationToken ct)
    {
        var k = await db.Klassenarbeiten.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        return k is not null && await access.OwnsChildAsync(User, k.ChildId, ct) ? k : null;
    }

    private static KlassenarbeitFehlerResponse Map(KlassenarbeitFehler f) =>
        new(f.Id, f.Text, f.Art, f.ExerciseId, f.Exercise?.Title, f.ItemIndex, f.CreatedAt);

    /// <summary>The mistakes of the test in the order they were entered (own children only).</summary>
    /// <param name="id">The class test.</param>
    /// <param name="skip">Number of entries to skip (paging).</param>
    /// <param name="take">Maximum number of hits (1..500). Total count in the <c>X-Total-Count</c> header.</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<KlassenarbeitFehlerResponse>>> List(int id, [FromQuery] int skip = 0,
        [FromQuery] int take = PagingExtensions.DefaultTake, CancellationToken ct = default)
    {
        if (await FindOwnedAsync(id, ct) is null) return NotFound();
        var rows = await db.KlassenarbeitFehlerListe.AsNoTracking().Include(f => f.Exercise)
            .Where(f => f.KlassenarbeitId == id).OrderBy(f => f.Id).ToPagedListAsync(Response, skip, take, ct);
        return Ok(rows.Select(Map).ToList());
    }

    /// <summary>
    /// Enters a mistake. The text is required (at most 500 characters); an <c>exerciseId</c> must name an existing catalog
    /// exercise, and an <c>itemIndex</c> needs one. At most 100 mistakes per test.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<KlassenarbeitFehlerResponse>> Create(int id, CreateKlassenarbeitFehlerDto dto, CancellationToken ct = default)
    {
        var k = await FindOwnedAsync(id, ct);
        if (k is null) return NotFound();
        var text = dto.Text?.Trim() ?? "";
        if (text.Length == 0) return this.ProblemWithCode(ApiErrors.ValidationError, "Text is required.");
        if (text.Length > MaxTextLength)
            return this.ProblemWithCode(ApiErrors.ValidationError, $"Text must have at most {MaxTextLength} characters.");
        if (!Enum.IsDefined(dto.Art)) return this.ProblemWithCode(ApiErrors.ValidationError, "Unknown kind of mistake.");
        if (dto.ItemIndex is < 0) return this.ProblemWithCode(ApiErrors.ValidationError, "itemIndex must not be negative.");
        if (dto.ItemIndex is not null && dto.ExerciseId is null)
            return this.ProblemWithCode(ApiErrors.ValidationError, "itemIndex needs an exerciseId.");
        // The exercise is checked under the write lock a delete of it takes, so the link never dangles.
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        string? title = null;
        if (dto.ExerciseId is { } exerciseId)
        {
            title = await db.Exercises.Where(e => e.Id == exerciseId).Select(e => e.Title).FirstOrDefaultAsync(ct);
            if (title is null) return this.ProblemWithCode(ApiErrors.InvalidReference, "Exercise not found.");
        }
        if (await db.KlassenarbeitFehlerListe.CountAsync(f => f.KlassenarbeitId == id, ct) >= MaxPerTest)
            return this.ProblemWithCode(ApiErrors.ValidationError, $"At most {MaxPerTest} mistakes per class test.");
        var row = new KlassenarbeitFehler
        {
            KlassenarbeitId = id,
            Text = text,
            Art = dto.Art,
            ExerciseId = dto.ExerciseId,
            ItemIndex = dto.ItemIndex,
            CreatedAt = time.GetUtcNow().UtcDateTime,
        };
        db.KlassenarbeitFehlerListe.Add(row);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return StatusCode(StatusCodes.Status201Created,
            new KlassenarbeitFehlerResponse(row.Id, row.Text, row.Art, row.ExerciseId, title, row.ItemIndex, row.CreatedAt));
    }

    /// <summary>Removes a mistake.</summary>
    [HttpDelete("{errorId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, int errorId, CancellationToken ct = default)
    {
        if (await FindOwnedAsync(id, ct) is null) return NotFound();
        return await db.KlassenarbeitFehlerListe.Where(f => f.Id == errorId && f.KlassenarbeitId == id).ExecuteDeleteAsync(ct) == 0
            ? NotFound() : NoContent();
    }
}
