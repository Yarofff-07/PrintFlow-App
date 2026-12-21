using System.ComponentModel.DataAnnotations;

namespace PrintFlow.Services.Identity;

public class StaffAccountInput
{
    [Display(Name = "Ім'я та прізвище")]
    [Required(ErrorMessage = "Вкажіть ім'я та прізвище.")]
    [StringLength(100, ErrorMessage = "Не більше {1} символів.")]
    public string FullName { get; set; } = "";

    [Display(Name = "Логін")]
    [Required(ErrorMessage = "Вкажіть логін.")]
    [StringLength(50, ErrorMessage = "Не більше {1} символів.")]
    public string UserName { get; set; } = "";

    [Display(Name = "Пароль")]
    [Required(ErrorMessage = "Вкажіть пароль.")]
    [StringLength(100, MinimumLength = StaffAccountService.MinPasswordLength,
        ErrorMessage = "Пароль має містити від {2} до {1} символів.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Display(Name = "Повторіть пароль")]
    [Required(ErrorMessage = "Повторіть пароль.")]
    [Compare(nameof(Password), ErrorMessage = "Паролі не збігаються.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";
}
