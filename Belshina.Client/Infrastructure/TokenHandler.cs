using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication;

namespace Belshina.Client.Infrastructure;

/// <summary>
/// Подставляет токен API (лежит в зашифрованной cookie входа) в каждый исходящий запрос к API.
/// Так токен никогда не попадает в браузерный JavaScript.
/// </summary>
public sealed class TokenHandler : DelegatingHandler
{
    readonly IHttpContextAccessor _http;
    public TokenHandler(IHttpContextAccessor http) => _http = http;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var ctx = _http.HttpContext;
        if (ctx != null && request.Headers.Authorization == null)
        {
            var token = await ctx.GetTokenAsync("access_token");
            if (!string.IsNullOrEmpty(token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        return await base.SendAsync(request, ct);
    }
}
