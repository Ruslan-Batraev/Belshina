using Belshina.Api.Security;
using Belshina.Api.Services;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<UserStore>();
builder.Services.AddSingleton<Store>();          // состояние цеха (в памяти); позже заменить на БД

builder.Services.AddControllers();
builder.Services.AddProblemDetails();

builder.Services
    .AddAuthentication(BearerHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, BearerHandler>(BearerHandler.SchemeName, null);
builder.Services.AddAuthorization();

// CORS: адреса клиента задаются в appsettings.json -> Cors:Origins.
// Если список пуст, в Development разрешены любые источники.
builder.Services.AddCors(o => o.AddPolicy("Client", p =>
{
    var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? Array.Empty<string>();
    if (origins.Length > 0) p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
    else if (builder.Environment.IsDevelopment()) p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
}));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
    app.UseHttpsRedirection();
}

app.UseCors("Client");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/", () => Results.Content(
    "<h1>Belshina API работает</h1><p>Это сервер данных, интерфейс — в проекте Belshina.Client.</p><p><a href='/api/system/health'>/api/system/health</a></p>",
    "text/html; charset=utf-8"));
app.Run();
