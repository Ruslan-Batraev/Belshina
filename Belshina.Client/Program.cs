using System.Text.Encodings.Web;
using System.Text.Unicode;
using Belshina.Client.Infrastructure;
using Belshina.Shared;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.AddSingleton(HtmlEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Latin1Supplement,
    UnicodeRanges.Cyrillic, UnicodeRanges.GeneralPunctuation, UnicodeRanges.Arrows, UnicodeRanges.BoxDrawing,
    UnicodeRanges.LetterlikeSymbols, UnicodeRanges.MiscellaneousSymbols, UnicodeRanges.Dingbats));

// Вход в клиент: зашифрованная cookie; внутри неё лежит JWT-токен API.
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Login";
        o.AccessDeniedPath = "/Login";
        o.Cookie.Name = ".Belshina.Auth";
        o.Cookie.HttpOnly = true;
        o.SlidingExpiration = false;          // срок cookie = сроку токена API
    });
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery();            // защита POST-запросов от кнопок (заголовок RequestVerificationToken)

// Типизированный клиент API (из Belshina.Shared) + автоматическая подстановка токена
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<TokenHandler>();
builder.Services.AddHttpClient<BelshinaApiClient>(c =>
{
    var url = builder.Configuration["Api:BaseUrl"] ?? throw new InvalidOperationException("Api:BaseUrl не задан в appsettings.json");
    c.BaseAddress = new Uri(url);
    c.Timeout = TimeSpan.FromSeconds(15);
}).AddHttpMessageHandler<TokenHandler>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();
app.Run();
