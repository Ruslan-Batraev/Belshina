using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Belshina.Api.Security;

/// <summary>Схема аутентификации "Authorization: Bearer &lt;jwt&gt;". Ошибки → 401, нет роли → 403.</summary>
public sealed class BearerHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "Bearer";
    readonly TokenService _tokens;

    public BearerHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder, TokenService tokens)
        : base(options, logger, encoder) => _tokens = tokens;

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(AuthenticateResult.NoResult());

        var principal = _tokens.Validate(header[7..].Trim());
        return Task.FromResult(principal == null
            ? AuthenticateResult.Fail("Недействительный или просроченный токен")
            : AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }
}
