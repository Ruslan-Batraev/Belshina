using System.Security.Claims;
using Belshina.Api.Services;
using Belshina.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Belshina.Api.Controllers;

/// <summary>Рабочие места. Пользователь видит только своё; Admin — любое.</summary>
[ApiController, Route("api/workplaces"), Authorize]
public class WorkplacesController : ControllerBase
{
    readonly Store _store;
    public WorkplacesController(Store store) => _store = store;

    string MyRole => User.FindFirstValue(ClaimTypes.Role) ?? "";
    bool CanAccess(string role) => Roles.Workplaces.Contains(role) && (MyRole == Roles.Admin || MyRole == role);

    /// <summary>Рабочие места, доступные текущему пользователю.</summary>
    [HttpGet]
    public ActionResult<List<WorkplaceInfoDto>> List()
        => Roles.Workplaces.Where(CanAccess).Select(r => new WorkplaceInfoDto(r, Roles.Title(r))).ToList();

    /// <summary>Данные рабочего места: KPI, таблицы, график, кнопки.</summary>
    [HttpGet("{role}")]
    public ActionResult<WorkplaceDto> Get(string role)
    {
        if (!Roles.Workplaces.Contains(role)) return Problem(statusCode: 404, title: "Рабочее место не найдено");
        if (!CanAccess(role)) return Problem(statusCode: 403, title: "Нет доступа к этому рабочему месту");
        return _store.Build(role);
    }

    /// <summary>Выполнить действие кнопки. Ответ описывает, что показать клиенту (toast/modal/form/download).</summary>
    [HttpPost("{role}/actions")]
    public ActionResult<ActionResponse> Act(string role, ActionRequest req)
    {
        if (!Roles.Workplaces.Contains(role)) return Problem(statusCode: 404, title: "Рабочее место не найдено");
        if (!CanAccess(role)) return Problem(statusCode: 403, title: "Нет доступа к этому рабочему месту");
        return _store.Do(role, req, User.Identity?.Name ?? "оператор");
    }
}
