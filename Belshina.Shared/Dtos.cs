using System.ComponentModel.DataAnnotations;

namespace Belshina.Shared;

// ===== Авторизация =====
public class LoginRequest
{
    [Required] public string Login { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}
public record UserDto(string Login, string FullName, string Position, string Role, string RoleTitle);
public record LoginResponse(string Token, DateTimeOffset ExpiresAt, UserDto User);
public record WorkplaceInfoDto(string Role, string Title);
public record SystemStatusDto(bool EmergencyStop, DateTimeOffset ServerTime, string Version);

// ===== Рабочее место (то, что рисует клиент) =====

/// <summary>Кнопка. Action — имя действия для POST /actions, Target — идентификатор объекта,
/// Input — CSS-селектор поля, значение которого клиент отправит как values.code.</summary>
public record ActionBtn(string Text, string Style = "outline", string? Action = null, string? Target = null, string? Input = null);

/// <summary>Ячейка таблицы. Tone: ok | warn | bad | info. Если есть Buttons — в ячейке кнопки.</summary>
public record Cell(string Text, string? Tone = null, string? Sub = null, bool Mono = false, List<ActionBtn>? Buttons = null);

public record Kpi(string Title, string Value, string Sub, string? Badge = null, string? Tone = null, int? Progress = null);
public record TableDto(string Title, string[] Columns, List<Cell[]> Rows, string? Footer = null);
public record AlertDto(string Tag, string Title, string Text, List<ActionBtn> Buttons);
public record ScanDto(string Value, string Hint, ActionBtn Scan, ActionBtn Manual);

/// <summary>График. Kind: bars | line.</summary>
public record ChartDto(string Title, string Kind, string Unit, string PlanName, string FactName,
                       string[] Labels, double[] Plan, double[] Fact);

public class WorkplaceDto
{
    public string Role { get; set; } = "";
    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public string Tag { get; set; } = "";
    public string ActiveMenu { get; set; } = "";
    public string? Banner { get; set; }
    public List<ActionBtn> HeaderActions { get; set; } = new();
    public List<Kpi> Kpis { get; set; } = new();
    public AlertDto? Alert { get; set; }
    public ScanDto? Scan { get; set; }
    public ChartDto? Chart { get; set; }
    public List<TableDto> Tables { get; set; } = new();
    public List<ActionBtn> SideActions { get; set; } = new();
}

// ===== Действия кнопок =====
public class ActionRequest
{
    [Required] public string Action { get; set; } = "";
    public string? Target { get; set; }
    /// <summary>Значения формы/поля ввода. null — первый вызов (сервер может вернуть форму).</summary>
    public Dictionary<string, string>? Values { get; set; }
}

public class FieldDto
{
    public string Name { get; set; } = "";
    public string Label { get; set; } = "";
    public string Type { get; set; } = "text";   // text | number | select | note
    public string[]? Options { get; set; }
    public string? Value { get; set; }
}

/// <summary>Ответ на действие. Kind: toast | modal | form | download.</summary>
public class ActionResponse
{
    public bool Ok { get; set; } = true;
    public string Tone { get; set; } = "ok";     // ok | warn | bad | info
    public string? Message { get; set; }
    public string Kind { get; set; } = "toast";
    public string? Title { get; set; }
    public bool Mono { get; set; }
    public List<string>? Lines { get; set; }              // modal
    public List<FieldDto>? Fields { get; set; }           // form
    public string? SubmitText { get; set; }               // form
    public string? Action { get; set; }                   // form: какое действие вызвать при отправке
    public string? Target { get; set; }                   // form
    public string? FileName { get; set; }                 // download
    public string? Content { get; set; }                  // download
    public bool Reload { get; set; }                      // клиенту стоит перезагрузить данные целиком

    public static ActionResponse Done(string m) => new() { Message = m };
    public static ActionResponse Warn(string m) => new() { Ok = false, Tone = "warn", Message = m };
    public static ActionResponse Modal(string title, IEnumerable<string> lines, bool mono = false)
        => new() { Kind = "modal", Title = title, Lines = lines.ToList(), Mono = mono };
    public static ActionResponse Form(string title, string action, string? target, string submit, params FieldDto[] f)
        => new() { Kind = "form", Title = title, Action = action, Target = target, SubmitText = submit, Fields = f.ToList() };
    public static ActionResponse File(string name, string content, string msg)
        => new() { Kind = "download", FileName = name, Content = content, Message = msg };
}
