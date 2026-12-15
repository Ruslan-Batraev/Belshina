using System.Security.Cryptography;
using System.Text;
using Belshina.Shared;

namespace Belshina.Api.Security;

public record DemoUser(string Login, string FullName, string Position, string Role)
{
    public UserDto ToDto() => new(Login, FullName, Position, Role, Roles.Title(Role));
}

/// <summary>
/// ДЕМО-хранилище пользователей. Общий пароль берётся из конфигурации (Demo:Password).
/// Для продакшена заменить на ASP.NET Identity / БД / AD с хешированием паролей.
/// </summary>
public sealed class UserStore
{
    readonly byte[] _password;
    public UserStore(IConfiguration cfg) => _password = Encoding.UTF8.GetBytes(cfg["Demo:Password"] ?? "belshina2024");

    public IReadOnlyList<DemoUser> All { get; } = new[]
    {
        new DemoUser("admin",    "Администратор",    "Все рабочие места",            Roles.Admin),
        new DemoUser("kuznecov", "Кузнецов С. В.",   "Зам. нач. цеха",               Roles.DeputyChief),
        new DemoUser("kovalev",  "Ковалёв В. М.",    "Инж. ОТК",                     Roles.QualityEngineer),
        new DemoUser("prog",     "Программист АСУ",  "Программист",                  Roles.Programmer),
        new DemoUser("sales",    "Зам. нач. сбыта",  "Заместитель начальника сбыта", Roles.SalesDeputy),
        new DemoUser("logist",   "Диспетчер Логист", "Логист",                       Roles.Logist),
        new DemoUser("store",    "Ковалев В. Н.",    "Кладовщик (Таб. №4109)",       Roles.Storekeeper),
    };

    public DemoUser? Validate(string login, string password)
    {
        var u = All.FirstOrDefault(x => string.Equals(x.Login, login, StringComparison.OrdinalIgnoreCase));
        var given = Encoding.UTF8.GetBytes(password ?? "");
        var okPwd = given.Length == _password.Length && CryptographicOperations.FixedTimeEquals(given, _password);
        return u != null && okPwd ? u : null;
    }
}
