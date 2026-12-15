namespace Belshina.Shared;

/// <summary>Адреса API — единый источник для сервера и клиента.</summary>
public static class ApiRoutes
{
    public const string Login = "api/auth/login";
    public const string Me = "api/auth/me";
    public const string DemoUsers = "api/auth/demo-users";
    public const string Workplaces = "api/workplaces";
    public static string Workplace(string role) => $"api/workplaces/{role}";
    public static string Actions(string role) => $"api/workplaces/{role}/actions";
    public const string SystemStatus = "api/system/status";
}
