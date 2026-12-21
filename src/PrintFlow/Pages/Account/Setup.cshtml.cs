using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Models.Entities;
using PrintFlow.Services.Identity;

namespace PrintFlow.Pages.Account;

/// <summary>
/// Creates the only account. Works only while there is no account, and only from the
/// computer that runs the app, so nobody else on the network can claim it.
/// </summary>
[AllowAnonymous]
public class SetupModel(StaffAccountService accounts, SignInManager<AppUser> signInManager) : PageModel
{
    [BindProperty]
    public StaffAccountInput Input { get; set; } = new();

    public bool IsLocalRequest =>
        HttpContext.Connection.RemoteIpAddress is { } address && IPAddress.IsLoopback(address);

    public async Task<IActionResult> OnGetAsync() =>
        await accounts.AnyAsync() ? RedirectToPage("/Account/Login") : Page();

    public async Task<IActionResult> OnPostAsync()
    {
        if (await accounts.AnyAsync())
        {
            return RedirectToPage("/Account/Login");
        }

        if (!IsLocalRequest || !ModelState.IsValid)
        {
            return Page();
        }

        var (result, user) = await accounts.CreateAsync(Input);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return Page();
        }

        await signInManager.SignInAsync(user, isPersistent: false);
        return RedirectToPage("/Index");
    }
}
