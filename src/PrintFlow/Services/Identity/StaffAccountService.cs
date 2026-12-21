using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PrintFlow.Models.Entities;

namespace PrintFlow.Services.Identity;

public class StaffAccountService(UserManager<AppUser> userManager)
{
    public const int MinPasswordLength = 10;

    public Task<bool> AnyAsync() => userManager.Users.AnyAsync();

    public async Task<(IdentityResult Result, AppUser User)> CreateAsync(StaffAccountInput input)
    {
        var user = new AppUser { UserName = input.UserName.Trim(), FullName = input.FullName.Trim() };
        var result = await userManager.CreateAsync(user, input.Password);
        return (result, user);
    }
}
