using System.Security.Claims;
using DcsShiftTracker.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace DcsShiftTracker.Services
{
    /// <summary>
    /// Dodaje do ciasteczka logowania informację, że użytkownik musi zmienić hasło tymczasowe.
    /// Dzięki temu filtr nie musi odpytywać bazy przy każdym żądaniu.
    /// </summary>
    public class AppClaimsPrincipalFactory : UserClaimsPrincipalFactory<AppUser, IdentityRole>
    {
        public const string MustChangePasswordClaim = "dcs:must_change_password";

        public AppClaimsPrincipalFactory(UserManager<AppUser> userManager,
                                         RoleManager<IdentityRole> roleManager,
                                         IOptions<IdentityOptions> options)
            : base(userManager, roleManager, options)
        {
        }

        protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppUser user)
        {
            var identity = await base.GenerateClaimsAsync(user);
            if (user.MustChangePassword)
                identity.AddClaim(new Claim(MustChangePasswordClaim, "true"));
            return identity;
        }
    }
}
