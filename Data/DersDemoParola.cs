using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Data;

// Normal çalıştırmada bu doğrulayıcı kaydedilmez.
public sealed class DersDemoParola(IConfiguration ayar, IdentityErrorDescriber hatalar)
    : PasswordValidator<IdentityUser>(hatalar)
{
    public override Task<IdentityResult> ValidateAsync(UserManager<IdentityUser> manager, IdentityUser user, string? password)
    {
        if (string.Equals(user.Email,ayar["Clinic:AdminEmail"],StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrEmpty(password) && password==ayar["Clinic:AdminPassword"])
            return Task.FromResult(IdentityResult.Success);
        return base.ValidateAsync(manager,user,password);
    }
}
