using Microsoft.AspNetCore.Identity;

namespace MusicSchool.Web.Models;

/// <summary>
/// Користувач системи (таблиця AspNetUsers). Для ролі «Викладач» зберігає зв'язок із записом
/// викладача, щоб показувати лише його учнів і розклад.
/// </summary>
public class AppUser : IdentityUser
{
    public string DisplayName { get; set; } = "";
    public int? TeacherId { get; set; }
    public Teacher? Teacher { get; set; }
}
