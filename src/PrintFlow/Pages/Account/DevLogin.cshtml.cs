using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PrintFlow.Pages.Account;

/// <summary>
/// TEMP-DEV-LOGIN: signs in without an account, to try the app out. Works only in the
/// Development environment and only from this computer. Nothing is saved to the database.
/// To remove it, delete DevLogin.cshtml, DevLogin.cshtml.cs and _DevLoginButton.cshtml,
/// and the lines marked TEMP-DEV-LOGIN in Login.cshtml and Setup.cshtml.
/// </summary>
[AllowAnonymous]
public class DevLoginModel(IWebHostEnvironment environment) : PageModel
{
    public IActionResult OnGet() => NotFound();

    public async Task<IActionResult> OnPostAsync()
    {
        var isLocal = HttpContext.Connection.RemoteIpAddress is { } address && IPAddress.IsLoopback(address);
        if (!environment.IsDevelopment() || !isLocal)
        {
            return NotFound();
        }

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "dev"), new Claim(ClaimTypes.Name, "Тестовий вхід")],
            IdentityConstants.ApplicationScheme);
        await HttpContext.SignInAsync(IdentityConstants.ApplicationScheme, new ClaimsPrincipal(identity));
        return RedirectToPage("/Index");
    }
}
