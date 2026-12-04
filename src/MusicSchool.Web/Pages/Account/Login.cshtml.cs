using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using MusicSchool.Web.Models;

namespace MusicSchool.Web.Pages.Account;

/// <summary>
/// Вхід у систему. Захист: обмеження частоти запитів (rate limiting), блокування облікового запису
/// після 5 невдалих спроб (lockout), CSRF-токен у формі, перевірка returnUrl (лише локальні адреси).
/// </summary>
[EnableRateLimiting("login")]
public class LoginModel(SignInManager<AppUser> signIn, ILogger<LoginModel> logger) : PageModel
{
    public class InputModel
    {
        [Required(ErrorMessage = "Вкажіть e-mail")]
        [EmailAddress(ErrorMessage = "Некоректний e-mail")]
        [Display(Name = "E-mail")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Вкажіть пароль")]
        [DataType(DataType.Password)]
        [Display(Name = "Пароль")]
        public string Password { get; set; } = "";

        [Display(Name = "Запам'ятати мене")]
        public bool RememberMe { get; set; }
    }

    [BindProperty] public InputModel Input { get; set; } = new();
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated == true) return LocalRedirect(SafeReturn());
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        var result = await signIn.PasswordSignInAsync(Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            logger.LogInformation("Вхід: {Email}", Input.Email);
            return LocalRedirect(SafeReturn());
        }
        if (result.IsLockedOut)
        {
            logger.LogWarning("Обліковий запис заблоковано: {Email}", Input.Email);
            ModelState.AddModelError(string.Empty, "Забагато невдалих спроб. Обліковий запис тимчасово заблоковано на 5 хвилин.");
            return Page();
        }
        // Не уточнюємо, що саме неправильно (e-mail чи пароль), щоб не допомагати підбору
        ModelState.AddModelError(string.Empty, "Неправильний e-mail або пароль.");
        return Page();
    }

    private string SafeReturn() => !string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : "/";
}
