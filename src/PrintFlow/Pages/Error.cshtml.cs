using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PrintFlow.Pages;

/// <summary>
/// Shown for unhandled exceptions and for empty error responses such as 404. The original
/// request is re-executed here, so a failed form post arrives as a post. The code is read
/// from the query directly, without model binding: binding also reads the form, and the form of
/// a rejected request (for example, a too large upload) cannot be read.
/// </summary>
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[AllowAnonymous]
[IgnoreAntiforgeryToken]
public class ErrorModel : PageModel
{
    public string? RequestId { get; private set; }

    public int Code { get; private set; }

    public string Title => Code switch
    {
        404 => "Сторінку не знайдено",
        400 or 405 => "Запит не вдалося обробити",
        403 => "Доступ заборонено",
        413 => "Файл завеликий",
        _ => "Сталася помилка",
    };

    public string Explanation => Code switch
    {
        404 => "Можливо, запис видалено або посилання неправильне.",
        400 or 405 => "Найчастіше так буває, коли сторінка була відкрита задовго або файл перевищує 100 МБ. Оновіть сторінку й спробуйте ще раз.",
        403 => "У вас немає доступу до цієї сторінки.",
        413 => "Найбільший розмір файлу — 100 МБ.",
        _ => "Не вдалося виконати запит. Спробуйте ще раз. Якщо помилка повторюється, повідомте адміністратора й назвіть код запиту.",
    };

    public void OnGet() => Show();

    public void OnPost() => Show();

    private void Show()
    {
        Code = int.TryParse(Request.Query["code"], out var code) ? code : 500;
        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
    }
}
