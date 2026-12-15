using Belshina.Api.Services;
using Belshina.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Belshina.Api.Controllers;

[ApiController, Route("api/system")]
public class SystemController : ControllerBase
{
    readonly Store _store;
    public SystemController(Store store) => _store = store;

    /// <summary>Статус системы (в т.ч. аварийная остановка) — для индикаторов в шапке клиента.</summary>
    [HttpGet("status"), Authorize]
    public SystemStatusDto Status() => new(_store.IsEStop, DateTimeOffset.Now, "1.0");

    /// <summary>Проверка живости без авторизации.</summary>
    [HttpGet("health"), AllowAnonymous]
    public IActionResult Health() => Ok(new { status = "ok" });
}
