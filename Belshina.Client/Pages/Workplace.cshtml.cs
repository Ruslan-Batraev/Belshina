using System.Net;
using System.Security.Claims;
using Belshina.Shared;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Belshina.Client.Pages;

[Authorize]
public class WorkplaceModel : PageModel
{
    readonly BelshinaApiClient _api;
    public WorkplaceModel(BelshinaApiClient api) => _api = api;

    public WorkplaceDto Wp { get; private set; } = new();

    string MyRole => User.FindFirstValue(ClaimTypes.Role) ?? "";
    // Обычный пользователь — только своё место; админ — любое из списка. Окончательно доступ проверяет API.
    string Resolve(string? role) => MyRole == Roles.Admin
        ? (Roles.Workplaces.Contains(role ?? "") ? role! : Roles.DeputyChief)
        : MyRole;

    // Страница целиком: /Workplace/{role}
    public async Task<IActionResult> OnGetAsync(string? role)
    {
        var r = Resolve(role);
        if (r != role) return RedirectToPage(new { role = r });
        var res = await Load(r);
        return res ?? Page();
    }

    // HTML-фрагмент для живого обновления: /Workplace/{role}?handler=Content
    public async Task<IActionResult> OnGetContentAsync(string? role)
    {
        var res = await Load(Resolve(role));
        return res ?? Partial("_Content", Wp);
    }

    // Нажатие кнопки: POST /Workplace/{role}?handler=Action (JSON). Прокси к API с токеном из cookie.
    public async Task<IActionResult> OnPostActionAsync(string? role, [FromBody] ActionRequest req)
    {
        try { return new JsonResult(await _api.DoActionAsync(Resolve(role), req)); }
        catch (HttpRequestException e) { return StatusCode((int)(e.StatusCode ?? HttpStatusCode.BadGateway)); }
    }

    async Task<IActionResult?> Load(string role)
    {
        try { Wp = (await _api.GetWorkplaceAsync(role))!; return null; }
        catch (HttpRequestException e) when (e.StatusCode == HttpStatusCode.Unauthorized)
        {   // токен истёк — выходим и просим войти снова
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToPage("/Login");
        }
        catch (HttpRequestException e) when (e.StatusCode == HttpStatusCode.Forbidden)
        {
            return RedirectToPage("/Index");
        }
    }
}
