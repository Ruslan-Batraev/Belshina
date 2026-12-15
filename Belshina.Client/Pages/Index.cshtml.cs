using System.Security.Claims;
using Belshina.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Belshina.Client.Pages;

[Authorize]
public class IndexModel : PageModel
{
    /// Главная = рабочее место пользователя (админ попадает на первое).
    public IActionResult OnGet()
    {
        var role = User.FindFirstValue(ClaimTypes.Role);
        if (role == null || role == Roles.Admin) role = Roles.DeputyChief;
        return RedirectToPage("/Workplace", new { role });
    }
}
