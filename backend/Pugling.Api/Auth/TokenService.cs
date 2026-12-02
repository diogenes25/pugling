using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Pugling.Api.Models;

namespace Pugling.Api.Auth;

/// <summary>Issues signed JWTs – with an account subject (<c>aid</c>) and one or more roles.</summary>
public class TokenService(IConfiguration config)
{
    private const int LifetimeHours = 12;

    /// <summary>Signing key from configuration (dev fallback; set via Jwt:Key in prod).</summary>
    private string Key => config["Jwt:Key"] ?? "pugling-dev-signing-key-change-me-please-0123456789";

    /// <summary>The symmetric key used to sign issued tokens (derived from <see cref="Key"/>).</summary>
    public SymmetricSecurityKey SigningKey => new(Encoding.UTF8.GetBytes(Key));

    /// <summary>
    /// The canonical way: token from an account together with its role profiles. Carries <c>aid</c> (account),
    /// one <see cref="ClaimTypes.Role"/> claim per role (Creator/Supervisor/Student), as well as <c>fid</c>
    /// (adult of the Creator/Supervisor profiles) and <c>cid</c> (child of the Student profile), where present.
    /// </summary>
    /// <param name="account">The login account for which the token is issued.</param>
    /// <param name="profiles">The account's role profiles – one tier claim per profile.</param>
    /// <param name="isAdmin">Additionally sets the <see cref="Roles.Admin"/> claim (break-glass superuser, from <see cref="Adult.IsAdmin"/>).</param>
    public (string token, DateTime expiresAt) IssueForAccount(Account account, IReadOnlyList<AccountProfile> profiles, bool isAdmin = false)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, account.Id.ToString()),
            new("aid", account.Id.ToString()),
            new(ClaimTypes.Name, account.DisplayName),
        };

        var roles = profiles.Select(p => p.Role).Distinct().ToList();
        if (roles.Contains(ProfileRole.Creator)) claims.Add(new(ClaimTypes.Role, Roles.Creator));
        if (roles.Contains(ProfileRole.Supervisor)) claims.Add(new(ClaimTypes.Role, Roles.Supervisor));
        if (roles.Contains(ProfileRole.Student)) claims.Add(new(ClaimTypes.Role, Roles.Student));
        if (isAdmin) claims.Add(new(ClaimTypes.Role, Roles.Admin));

        var fid = profiles.FirstOrDefault(p => p.AdultId is not null)?.AdultId;
        if (fid is not null) claims.Add(new("fid", fid.Value.ToString()));
        var cid = profiles.FirstOrDefault(p => p.ChildId is not null)?.ChildId;
        if (cid is not null) claims.Add(new("cid", cid.Value.ToString()));

        return Issue(claims);
    }

    /// <summary>
    /// A "view as child" token (B-1442): the student role and the child's <c>cid</c>, so that the child's surface and every
    /// anti-cheat rule of the child apply unchanged - plus <see cref="ClaimsPrincipalExtensions.ImpersonatorClaim"/>,
    /// which makes the whole request read-only for the child's world. <c>aid</c> stays the supervisor's account: the
    /// subject check then ends the view when that account is deleted, and nothing written under it can pass as the child.
    /// Short-lived and without renewal, so a forgotten tab does not stay "the child" for days.
    /// </summary>
    /// <param name="supervisorAccount">The account of the supervisor who looks.</param>
    /// <param name="childId">The child whose view is taken.</param>
    /// <param name="childName">The child's display name (shown by the child's surface).</param>
    public (string token, DateTime expiresAt) IssueImpersonation(Account supervisorAccount, int childId, string childName)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, supervisorAccount.Id.ToString()),
            new("aid", supervisorAccount.Id.ToString()),
            new(ClaimTypes.Name, childName),
            new(ClaimTypes.Role, Roles.Student),
            new("cid", childId.ToString()),
            new(ClaimsPrincipalExtensions.ImpersonatorClaim, supervisorAccount.Id.ToString()),
        };
        return Issue(claims, ImpersonationLifetime);
    }

    /// <summary>Lifetime of a "view as child" token (B-1442, decision 6).</summary>
    public static readonly TimeSpan ImpersonationLifetime = TimeSpan.FromHours(1);

    private (string, DateTime) Issue(List<Claim> claims, TimeSpan? lifetime = null)
    {
        var expires = DateTime.UtcNow.Add(lifetime ?? TimeSpan.FromHours(LifetimeHours));
        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = expires,
            SigningCredentials = new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256),
        };
        return (new JsonWebTokenHandler().CreateToken(descriptor), expires);
    }
}
