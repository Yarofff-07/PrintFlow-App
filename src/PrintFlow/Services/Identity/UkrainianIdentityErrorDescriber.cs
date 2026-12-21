using Microsoft.AspNetCore.Identity;

namespace PrintFlow.Services.Identity;

/// <summary>Ukrainian texts for the Identity errors that the account pages can show.</summary>
public class UkrainianIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DefaultError() =>
        Error(nameof(DefaultError), "Сталася невідома помилка.");

    public override IdentityError ConcurrencyFailure() =>
        Error(nameof(ConcurrencyFailure), "Запис уже змінив інший користувач. Оновіть сторінку.");

    public override IdentityError InvalidUserName(string? userName) =>
        Error(nameof(InvalidUserName), "Логін може містити лише латинські літери, цифри та символи - . _ @ +");

    public override IdentityError PasswordTooShort(int length) =>
        Error(nameof(PasswordTooShort), $"Пароль має містити щонайменше {length} символів.");

    private static IdentityError Error(string code, string description) =>
        new() { Code = code, Description = description };
}
