using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Belshina.Shared;

/// <summary>
/// Готовый клиент API для Belshina.Client.
/// Регистрация: builder.Services.AddHttpClient&lt;BelshinaApiClient&gt;(c =&gt; c.BaseAddress = new Uri("https://localhost:7xxx/"));
/// </summary>
public class BelshinaApiClient
{
    readonly HttpClient _http;
    public BelshinaApiClient(HttpClient http) => _http = http;

    public string? Token { get; private set; }
    public UserDto? User { get; private set; }
    public bool IsAuthenticated => Token != null;

    public void SetToken(string? token)
    {
        Token = token;
        _http.DefaultRequestHeaders.Authorization = token == null ? null : new AuthenticationHeaderValue("Bearer", token);
    }

    public void Logout() { SetToken(null); User = null; }

    /// <summary>Вход. Возвращает null при неверном логине/пароле.</summary>
    public async Task<LoginResponse?> LoginAsync(string login, string password, CancellationToken ct = default)
    {
        var r = await _http.PostAsJsonAsync(ApiRoutes.Login, new LoginRequest { Login = login, Password = password }, ct);
        if (r.StatusCode == System.Net.HttpStatusCode.Unauthorized) return null;
        r.EnsureSuccessStatusCode();
        var res = await r.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken: ct);
        if (res != null) { SetToken(res.Token); User = res.User; }
        return res;
    }

    public Task<UserDto?> MeAsync(CancellationToken ct = default)
        => _http.GetFromJsonAsync<UserDto>(ApiRoutes.Me, ct);

    public Task<List<UserDto>?> DemoUsersAsync(CancellationToken ct = default)
        => _http.GetFromJsonAsync<List<UserDto>>(ApiRoutes.DemoUsers, ct);

    public Task<List<WorkplaceInfoDto>?> GetWorkplacesAsync(CancellationToken ct = default)
        => _http.GetFromJsonAsync<List<WorkplaceInfoDto>>(ApiRoutes.Workplaces, ct);

    public Task<WorkplaceDto?> GetWorkplaceAsync(string role, CancellationToken ct = default)
        => _http.GetFromJsonAsync<WorkplaceDto>(ApiRoutes.Workplace(role), ct);

    public async Task<ActionResponse> DoActionAsync(string role, ActionRequest request, CancellationToken ct = default)
    {
        var r = await _http.PostAsJsonAsync(ApiRoutes.Actions(role), request, ct);
        r.EnsureSuccessStatusCode();
        return (await r.Content.ReadFromJsonAsync<ActionResponse>(cancellationToken: ct))!;
    }

    public Task<SystemStatusDto?> GetStatusAsync(CancellationToken ct = default)
        => _http.GetFromJsonAsync<SystemStatusDto>(ApiRoutes.SystemStatus, ct);
}
