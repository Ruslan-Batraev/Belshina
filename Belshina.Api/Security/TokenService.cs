using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Belshina.Api.Security;

/// <summary>
/// Выпуск и проверка стандартных JWT (HS256) без сторонних пакетов.
/// Токен совместим с любыми JWT-библиотеками, поэтому при желании этот класс и BearerHandler
/// можно заменить на пакет Microsoft.AspNetCore.Authentication.JwtBearer без изменений в клиенте.
/// </summary>
public sealed class TokenService
{
    readonly JwtOptions _o;
    readonly byte[] _key;

    public TokenService(IOptions<JwtOptions> options)
    {
        _o = options.Value;
        if (string.IsNullOrWhiteSpace(_o.Key) || _o.Key.Length < 32)
            throw new InvalidOperationException("Jwt:Key должен быть не короче 32 символов (appsettings.json или user-secrets).");
        _key = Encoding.UTF8.GetBytes(_o.Key);
    }

    public (string Token, DateTimeOffset Expires) Create(DemoUser u)
    {
        var now = DateTimeOffset.UtcNow;
        var exp = now.AddMinutes(_o.ExpireMinutes);
        var header = B64(JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, object> { ["alg"] = "HS256", ["typ"] = "JWT" }));
        var payload = B64(JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, object>
        {
            ["sub"] = u.Login, ["name"] = u.FullName, ["role"] = u.Role, ["pos"] = u.Position,
            ["iss"] = _o.Issuer, ["aud"] = _o.Audience, ["iat"] = now.ToUnixTimeSeconds(), ["exp"] = exp.ToUnixTimeSeconds()
        }));
        var data = header + "." + payload;
        return (data + "." + B64(Sign(data)), exp);
    }

    public ClaimsPrincipal? Validate(string token)
    {
        try
        {
            var p = token.Split('.');
            if (p.Length != 3) return null;

            using var h = JsonDocument.Parse(Unb64(p[0]));
            if (h.RootElement.GetProperty("alg").GetString() != "HS256") return null;   // защита от alg=none

            if (!CryptographicOperations.FixedTimeEquals(Sign(p[0] + "." + p[1]), Unb64(p[2]))) return null;

            using var d = JsonDocument.Parse(Unb64(p[1]));
            var r = d.RootElement;
            if (r.GetProperty("exp").GetInt64() <= DateTimeOffset.UtcNow.ToUnixTimeSeconds()) return null;
            if (r.GetProperty("iss").GetString() != _o.Issuer || r.GetProperty("aud").GetString() != _o.Audience) return null;

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, r.GetProperty("sub").GetString()!),
                new Claim(ClaimTypes.Name, r.GetProperty("name").GetString()!),
                new Claim(ClaimTypes.Role, r.GetProperty("role").GetString()!),
                new Claim("position", r.GetProperty("pos").GetString() ?? ""),
            };
            return new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer", ClaimTypes.Name, ClaimTypes.Role));
        }
        catch { return null; }
    }

    byte[] Sign(string data) { using var h = new HMACSHA256(_key); return h.ComputeHash(Encoding.ASCII.GetBytes(data)); }
    static string B64(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    static byte[] Unb64(string s)
    {
        s = s.Replace('-', '+').Replace('_', '/');
        s = s.PadRight(s.Length + (4 - s.Length % 4) % 4, '=');
        return Convert.FromBase64String(s);
    }
}
