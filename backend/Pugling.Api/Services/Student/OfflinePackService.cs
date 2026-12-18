using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;

namespace Pugling.Api.Services.Student;

/// <summary>
/// The offline pack (B-6101): the words of the child's playable vocabulary positions plus a sealed pack id and sealed
/// word references. Nothing is stored for a pack - its id carries child, issue time and a nonce, sealed with the
/// server's key ring, which lives next to the database and so survives a restart. A pack of a lost key ring is
/// unreadable (<see cref="TryOpenPack"/> says so) and the device must fetch a new one.
/// <para>
/// The solutions leave the server here on purpose (decision B-5210/1: the sync grades again and pays like online). What
/// limits the harm: the pack is the child's own, valid for 72 hours, and the sync (B-6102) accepts only references of
/// the pack named, grades every answer with the online rule and pays under the same daily caps.
/// </para>
/// </summary>
public class OfflinePackService(PuglingDbContext db, IDataProtectionProvider protection, TowerGameService game, TimeProvider time)
{
    /// <summary>How long a pack may be played from.</summary>
    public static readonly TimeSpan Validity = TimeSpan.FromHours(72);

    /// <summary>Words of one position in a pack - the same bound a run has.</summary>
    private const int MaxWordsPerPosition = 150;

    private readonly IDataProtector protector = protection.CreateProtector("Pugling.OfflinePack.v1");

    /// <summary>A pack id read back: whose it is, when it was issued and its nonce.</summary>
    public record OpenedPack(int ChildId, DateTime IssuedAt, string Nonce)
    {
        /// <summary>The end of the window in which the pack may be played.</summary>
        public DateTime ValidUntil => IssuedAt + Validity;
    }

    /// <summary>The pack for the child: every playable vocabulary position the game lists, with its words.</summary>
    public async Task<OfflinePackResponse> BuildAsync(int childId, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(8));
        // The same positions the online game offers; the free run (-1) has no plan position and stays online for now.
        var overview = await game.OverviewAsync(childId, ct);
        var listed = overview.Positions.Where(p => p.PlanPositionId > 0).ToList();
        var positionIds = listed.Select(p => p.PlanPositionId).ToList();

        var rows = await (
            from p in db.PlanPositions.AsNoTracking()
            where positionIds.Contains(p.Id)
            join i in db.ExerciseItems.AsNoTracking() on p.ExerciseId equals i.ExerciseId
            join v in db.Vocabularies.AsNoTracking() on i.VocabularyId equals v.Id
            orderby p.Id, i.Id
            select new { PositionId = p.Id, ItemId = i.Id, v.Word, v.Translation, v.SourceLanguage, v.PartOfSpeech })
            .ToListAsync(ct);
        var itemIds = rows.Select(r => r.ItemId).Distinct().ToList();
        var boxes = await db.ItemProgress.AsNoTracking()
            .Where(p => p.ChildId == childId && itemIds.Contains(p.ItemId))
            .ToDictionaryAsync(p => p.ItemId, p => p.Box, ct);

        var positions = new List<OfflinePackPosition>();
        foreach (var position in listed)
        {
            var words = rows.Where(r => r.PositionId == position.PlanPositionId
                    && !string.IsNullOrWhiteSpace(r.Word) && !string.IsNullOrWhiteSpace(r.Translation))
                .Take(MaxWordsPerPosition)
                .Select(r =>
                {
                    var language = r.SourceLanguage.Trim();
                    return new OfflinePackWord(SealWord(childId, nonce, r.ItemId), r.Word.Trim(), r.Translation.Trim(), [r.Word.Trim()],
                        TowerGameService.WordValue(boxes.TryGetValue(r.ItemId, out var box) ? box : null),
                        language.Length > 0 ? language : null,
                        language.Length > 0 && ExerciseContentResolver.MayDropArticle(r.PartOfSpeech) ? language : null);
                }).ToList();
            if (words.Count >= TowerGameService.MinWords)
                positions.Add(new OfflinePackPosition(position.PlanPositionId, position.PlanTitle, position.SubjectName,
                    position.ExerciseTitle, words));
        }
        return new OfflinePackResponse(protector.Protect($"{childId}|{now.Ticks}|{nonce}"), now, now + Validity,
            (int)Validity.TotalSeconds, positions);
    }

    /// <summary>Reads a pack id; <c>null</c> for a forged one, one of another key ring, or one that is not this child's.</summary>
    public OpenedPack? TryOpenPack(string packId, int childId)
    {
        try
        {
            var parts = protector.Unprotect(packId).Split('|');
            if (parts.Length != 3 || !int.TryParse(parts[0], out var owner) || owner != childId
                || !long.TryParse(parts[1], out var ticks))
                return null;
            return new OpenedPack(owner, new DateTime(ticks, DateTimeKind.Utc), parts[2]);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    /// <summary>The exercise item of a word reference, if it was sealed for this child and this pack; otherwise <c>null</c>.</summary>
    public int? TryOpenWord(string wordRef, int childId, string packNonce)
    {
        try
        {
            var parts = protector.Unprotect(wordRef).Split('|');
            return parts.Length == 5 && parts[0] == childId.ToString() && parts[1] == packNonce && parts[3] == "W"
                && int.TryParse(parts[2], out var itemId) ? itemId : null;
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private string SealWord(int childId, string packNonce, int itemId) =>
        protector.Protect($"{childId}|{packNonce}|{itemId}|W|{Convert.ToHexString(RandomNumberGenerator.GetBytes(4))}");
}
