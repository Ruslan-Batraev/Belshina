using Belshina.Api.Security;
using Belshina.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Belshina.Api.Controllers;

[ApiController, Route("api/auth")]
public class AuthController : ControllerBase
{
    readonly UserStore _users;
    readonly TokenService _tokens;
    readonly IWebHostEnvironment _env;
    public AuthController(UserStore users, TokenService tokens, IWebHostEnvironment env)
    { _users = users; _tokens = tokens; _env = env; }

    /// <summary>Вход: возвращает JWT. Клиент передаёт его в заголовке Authorization: Bearer ...</summary>
    [HttpPost("login"), AllowAnonymous]
    public ActionResult<LoginResponse> Login(LoginRequest req)
    {
        var u = _users.Validate(req.Login, req.Password);
        if (u == null) return Problem(statusCode: 401, title: "Неверный логин или пароль");
        var (token, exp) = _tokens.Create(u);
        return new LoginResponse(token, exp, u.ToDto());
    }

    /// <summary>Текущий пользователь по токену.</summary>
    [HttpGet("me"), Authorize]
    public ActionResult<UserDto> Me()
    {
        var login = User.Claims.First(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier).Value;
        var u = _users.All.FirstOrDefault(x => x.Login == login);
        return u == null ? Unauthorized() : u.ToDto();
    }

    /// <summary>Список демо-учёток для экрана входа. Работает только в Development.</summary>
    [HttpGet("demo-users"), AllowAnonymous]
    public ActionResult<List<UserDto>> DemoUsers()
        => _env.IsDevelopment() ? _users.All.Select(u => u.ToDto()).ToList() : NotFound();
}
