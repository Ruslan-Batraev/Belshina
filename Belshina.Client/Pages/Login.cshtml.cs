using System.Security.Claims;
using Belshina.Shared;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Belshina.Client.Pages;

[AllowAnonymous]
public class LoginModel : PageModel
{
    readonly BelshinaApiClient _api;
    public LoginModel(BelshinaApiClient api) => _api = api;

    [BindProperty] public string Login { get; set; } = "";
    [BindProperty] public string Password { get; set; } = "";
    public string? Error { get; private set; }
    public List<UserDto> Demo { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToPage("/Index");
        await LoadDemo();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        LoginResponse? res;
        try { res = await _api.LoginAsync(Login?.Trim() ?? "", Password ?? ""); }
        catch (HttpRequestException) { Error = "API недоступен. Проверьте, что Belshina.Api запущен и адрес в appsettings.json верный."; await LoadDemo(); return Page(); }

        if (res == null) { Error = "Неверный логин или пароль"; await LoadDemo(); return Page(); }

        var u = res.User;
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, u.Login), new(ClaimTypes.Name, u.FullName),
            new(ClaimTypes.Role, u.Role), new("position", u.Position)
        };
        var props = new AuthenticationProperties { IsPersistent = false, ExpiresUtc = res.ExpiresAt };
        props.StoreTokens(new[] { new AuthenticationToken { Name = "access_token", Value = res.Token } });   // JWT — внутри cookie
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)), props);
        return RedirectToPage("/Index");
    }

    async Task LoadDemo()
    {
        try { Demo = await _api.DemoUsersAsync() ?? new(); } catch { Demo = new(); }   // в продакшене API вернёт 404 — ничего не показываем
    }
}
