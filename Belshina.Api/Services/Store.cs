using System.Globalization;
using Belshina.Shared;

namespace Belshina.Api.Services;

/// <summary>Общее состояние цеха (в памяти). Singleton, потокобезопасно через lock.</summary>
public partial class Store
{
    readonly object _l = new();
    readonly Random _r = new();
    DateTime _last = DateTime.UtcNow;
    bool _estop;
    int _seq = 1000;

    public bool IsEStop => _estop;
    static readonly string[] Hours = { "07:00", "08:00", "09:00", "10:00", "11:00", "12:00" };

    // ---------- helpers ----------
    static Cell T(string t, string? tone = null, string? sub = null, bool mono = false) => new(t, tone, sub, mono);
    static Cell Btns(params ActionBtn[] b) => new("", null, null, false, b.ToList());
    static ActionBtn B(string t, string style = "outline", string? a = null, string? target = null, string? input = null)
        => new(t, style, a, target, input);
    static string Pl(int n, string a, string b, string c)
    {
        var m = n % 100; if (m >= 11 && m <= 14) return c;
        return (n % 10) switch { 1 => a, 2 or 3 or 4 => b, _ => c };
    }
    static string Num(int v) => v.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' ');
    static string F1(double v) => v.ToString("0.0", CultureInfo.InvariantCulture);
    static int Pct(double a, double b) => b <= 0 ? 0 : (int)Math.Round(a * 100 / b);
    static int Cap(int v) => Math.Max(0, Math.Min(100, v));
    static string V(ActionRequest q, string k) => q.Values != null && q.Values.TryGetValue(k, out var v) ? v ?? "" : "";
    static string Id(string? s) => (s ?? "").Trim().Split(' ')[0];
    int NextNo() => ++_seq;
    static string Stamp() => DateTime.Now.ToString("HH:mm:ss");

    // ---------- entry points ----------
    public WorkplaceDto Build(string role)
    {
        lock (_l)
        {
            Tick();
            var vm = role switch
            {
                Roles.QualityEngineer => BuildQuality(),
                Roles.Programmer => BuildProg(),
                Roles.SalesDeputy => BuildSales(),
                Roles.Logist => BuildLogist(),
                Roles.Storekeeper => BuildKeeper(),
                _ => BuildDeputy()
            };
            if (_estop) vm.Banner = "АВАРИЙНАЯ ОСТАНОВКА АКТИВИРОВАНА — технологические операции заблокированы";
            return vm;
        }
    }

    public ActionResponse Do(string role, ActionRequest q, string user)
    {
        lock (_l)
        {
            if (q.Action == "estop")
            {
                if (q.Values == null)
                    return ActionResponse.Form(_estop ? "Сброс аварийной остановки" : "Экстренная остановка",
                        "estop", null, _estop ? "Сбросить остановку" : "ОСТАНОВИТЬ ЦЕХ",
                        new FieldDto { Name = "info", Label = _estop ? "Возобновить работу цеха?" : "Остановить все технологические линии цеха ЗМШ?", Type = "note" });
                _estop = !_estop;
                var r = ActionResponse.Done(_estop ? $"Аварийная остановка активирована ({user})" : $"Остановка сброшена ({user})");
                r.Tone = _estop ? "bad" : "ok"; r.Reload = true; return r;
            }
            if (q.Action == "refresh") { Tick(); return ActionResponse.Done("Данные обновлены"); }
            if (_estop) return ActionResponse.Warn("Действие заблокировано: активна аварийная остановка. Сбросьте её в боковой панели.");

            return role switch
            {
                Roles.QualityEngineer => DoQuality(q),
                Roles.Programmer => DoProg(q),
                Roles.SalesDeputy => DoSales(q),
                Roles.Logist => DoLogist(q),
                Roles.Storekeeper => DoKeeper(q),
                _ => DoDeputy(q, user)
            };
        }
    }

    // Имитация живого процесса: не чаще раза в 5 секунд
    void Tick()
    {
        var now = DateTime.UtcNow;
        if (_estop) { _last = now; return; }
        if ((now - _last).TotalSeconds < 5) return;
        _last = now;
        TickDeputy(); TickSales(); TickLogist(); TickProg();
    }
}
