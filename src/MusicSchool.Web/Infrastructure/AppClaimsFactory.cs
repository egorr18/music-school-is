using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using MusicSchool.Web.Models;

namespace MusicSchool.Web.Infrastructure;

/// <summary>
/// Під час входу додає в cookie користувача його Id викладача та ім'я для показу.
/// Тоді сторінкам не треба щоразу звертатися до БД, щоб дізнатися, чиї дані показувати.
/// </summary>
public class AppClaimsFactory(UserManager<AppUser> users, RoleManager<IdentityRole> roles, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<AppUser, IdentityRole>(users, roles, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppUser user)
    {
        var id = await base.GenerateClaimsAsync(user);
        if (user.TeacherId is int t) id.AddClaim(new Claim(ClaimsExtensions.TeacherIdClaim, t.ToString()));
        id.AddClaim(new Claim("display_name", string.IsNullOrEmpty(user.DisplayName) ? user.UserName ?? "" : user.DisplayName));
        return id;
    }
}
