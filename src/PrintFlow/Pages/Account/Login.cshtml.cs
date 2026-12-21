using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Models.Entities;
using PrintFlow.Services.Identity;

namespace PrintFlow.Pages.Account;

[AllowAnonymous]
public class LoginModel(SignInManager<AppUser> signInManager, StaffAccountService accounts) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToPage("/Index");
        }

        return await accounts.AnyAsync() ? Page() : RedirectToPage("/Account/Setup");
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await signInManager.PasswordSignInAsync(
            Input.UserName.Trim(), Input.Password, Input.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            return Url.IsLocalUrl(ReturnUrl) ? LocalRedirect(ReturnUrl) : RedirectToPage("/Index");
        }

        ModelState.AddModelError("", result.IsLockedOut
            ? "Забагато невдалих спроб. Спробуйте ще раз за 5 хвилин."
            : "Неправильний логін або пароль.");
        return Page();
    }

    public class InputModel
    {
        [Display(Name = "Логін")]
        [Required(ErrorMessage = "Вкажіть логін.")]
        public string UserName { get; set; } = "";

        [Display(Name = "Пароль")]
        [Required(ErrorMessage = "Вкажіть пароль.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [Display(Name = "Запам'ятати мене")]
        public bool RememberMe { get; set; }
    }
}
