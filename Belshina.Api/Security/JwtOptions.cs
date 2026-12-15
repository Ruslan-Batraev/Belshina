namespace Belshina.Api.Security;

public class JwtOptions
{
    public string Issuer { get; set; } = "Belshina.Api";
    public string Audience { get; set; } = "Belshina.Client";
    public string Key { get; set; } = "";
    public int ExpireMinutes { get; set; } = 480;
}
