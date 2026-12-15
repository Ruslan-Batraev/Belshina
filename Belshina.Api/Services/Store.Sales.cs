using System.Text;
using Belshina.Shared;

namespace Belshina.Api.Services;

public partial class Store
{
    class Ord
    {
        public string Id = "", Client = "", Tire = "", Party = "", Ramp = "", Status = "ttn"; // loading | ttn | ready
        public int Qty, Loaded;
    }
    readonly List<Ord> _orders = new()
    {
        new() { Id = "ЗК-8842-БЛ", Client = "ООО «БелТрансЛогистик»", Tire = "215/65R16 Bel-205", Party = "#984-ЗМШ (Радиальная)", Qty = 640, Loaded = 420, Ramp = "Рампа №1", Status = "loading" },
        new() { Id = "ЗК-8839-БА", Client = "ОАО «БелАЗ» — Холдинг", Tire = "315/80R22.5 Bel-148", Party = "#112-СКГШ (Усиленный корд)", Qty = 280, Ramp = "Рампа №2", Status = "ttn" },
        new() { Id = "ЗК-1092-РФ", Client = "Экспорт РФ ТД «Кама-Бел»", Tire = "215/65R16 Bel-205", Party = "#980-ЗМШ (Экспортный стандарт)", Qty = 1200, Loaded = 1200, Ramp = "Рампа №3", Status = "ready" },
        new() { Id = "ЗК-8850-МА", Client = "ОАО «МАЗ» Управляющая компания", Tire = "315/80R22.5 Bel-148", Party = "#114-СКГШ", Qty = 420, Loaded = 110, Ramp = "Рампа №4", Status = "loading" },
        new() { Id = "ЗК-1095-РФ", Client = "Экспорт РФ ТД «Кама-Бел»", Tire = "215/65R16 Bel-205", Party = "#988-ЗМШ", Qty = 800, Ramp = "Ожидает КПП", Status = "ttn" },
        new() { Id = "ЗК-8854-БТ", Client = "ООО «БелТрансЛогистик»", Tire = "315/80R22.5 Bel-148", Party = "#115-СКГШ", Qty = 500, Loaded = 500, Ramp = "Рампа №1 (очередь)", Status = "ready" },
    };
    const int ShippedBase = 1610, ShipPlan = 4700;
    int Shipped => ShippedBase + _orders.Sum(o => o.Loaded);

    void TickSales()
    {
        foreach (var o in _orders.Where(o => o.Status == "loading"))
        {
            o.Loaded = Math.Min(o.Qty, o.Loaded + _r.Next(10, 31));
            if (o.Loaded >= o.Qty) o.Status = "ready";
        }
    }

    WorkplaceDto BuildSales()
    {
        var sh = Shipped;
        var queue = _orders.Count(o => o.Status != "ready");
        var revenue = (int)Math.Round(sh * 47.9167 / 1000) * 1000;
        var vm = new WorkplaceDto
        {
            Role = Roles.SalesDeputy, Title = "Рабочее место: Заместитель начальника сбыта", Tag = "ЗМШ / ОСП-Сбыт",
            Subtitle = "Контроль выполнения заказов, суточных планов отгрузки и диспетчеризация рамп готовой продукции"
        };
        vm.HeaderActions.Add(B("Утвердить реестр ТТН", "outline", "s_registry"));
        vm.HeaderActions.Add(B("Приоритет рампы", "outline", "s_priority"));
        vm.HeaderActions.Add(B("Экспорт сводки в 1С:Сбыт", "primary", "s_export"));
        vm.Kpis.Add(new("ЗМШ / Отгрузка", $"{Num(sh)} шин", $"Суточный план: {Num(ShipPlan)} шт • Остаток: {Num(Math.Max(0, ShipPlan - sh))} шт", $"{Pct(sh, ShipPlan)}% плана", "ok", Cap(Pct(sh, ShipPlan))));
        vm.Kpis.Add(new("Контракты в исполнении", "14 активных", "8 внутренних (РБ) / 6 экспортных • Срыв графика: 0", "Без срывов", "ok"));
        vm.Kpis.Add(new("Очередь КПП / рампы", $"{queue} {Pl(queue, "фура", "фуры", "фур")}", "Среднее время ожидания: 18 мин", "Рабочий темп", "warn"));
        vm.Kpis.Add(new("Выручка дня (предв.)", $"{Num(revenue)} BYN", $"Эквивалент: ~{(revenue * 28.7 / 1e6).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',')} млн RUB по курсу НБРБ", "Расчёт ОСП", "info"));

        var rows = _orders.Select(o => new[]
        {
            T(o.Id, mono: true, sub: o.Client), T(o.Tire, sub: "Партия: " + o.Party), T($"{Num(o.Qty)} шт"), T(o.Ramp),
            o.Status switch { "loading" => T($"В процессе погрузки ({o.Loaded}/{o.Qty})", "info"), "ttn" => T("Ожидает ТТН", "warn"), _ => T("Готов к отправке", "ok") },
            Btns(o.Status == "ttn" ? B("Согласовать отгрузку", "primary", "s_approve", o.Id) : B("Открыть спецификацию", "outline", "s_spec", o.Id))
        }).ToList();
        vm.Tables.Add(new("Оперативные заказы и партии отгрузки", new[] { "№ заказа / клиент", "Номенклатура шин", "Количество", "Рампа", "Статус погрузки", "Действие" }, rows,
            $"Интеграция с АСУ Склад & RFID воротами активна • Всего готово к убытию: {Num(sh)} шт | В очереди: {queue} автопоездов"));

        vm.Chart = new ChartDto("Отгрузка за смену, накопительно", "bars", "шт", "План на момент", "Факт", Hours,
            new double[] { 780, 1560, 2340, 3120, 3900, ShipPlan }, new double[] { 650, 1300, 2100, 2800, 3500, sh });
        return vm;
    }

    ActionResponse DoSales(ActionRequest q)
    {
        var o = _orders.FirstOrDefault(x => x.Id == q.Target);
        switch (q.Action)
        {
            case "s_approve":
                if (o == null) break; o.Status = "loading";
                return ActionResponse.Done($"{o.Id}: ТТН согласована, погрузка начата");
            case "s_spec":
                if (o == null) break;
                return ActionResponse.Modal($"Спецификация {o.Id}", new[]
                {
                    $"Клиент: {o.Client}", $"Номенклатура: {o.Tire}", $"Партия: {o.Party}", $"Количество: {o.Qty} шт", $"Погружено: {o.Loaded} шт ({Pct(o.Loaded, o.Qty)}%)", $"Рампа: {o.Ramp}",
                    $"Масса брутто: ~{Math.Round(o.Qty * 9.0 / 1000, 1).ToString(System.Globalization.CultureInfo.InvariantCulture)} т"
                });
            case "s_registry":
            {
                var n = 0; foreach (var x in _orders.Where(x => x.Status == "ttn")) { x.Status = "loading"; n++; }
                return n == 0 ? ActionResponse.Warn("Нет ТТН, ожидающих утверждения") : ActionResponse.Done($"Реестр ТТН утверждён: согласовано документов — {n}");
            }
            case "s_priority":
                if (q.Values == null)
                    return ActionResponse.Form("Приоритет рампы", "s_priority", null, "Назначить",
                        new FieldDto { Name = "ord", Label = "Заказ", Type = "select", Options = _orders.Where(x => x.Status != "ready").Select(x => $"{x.Id} — {x.Tire}").ToArray() },
                        new FieldDto { Name = "ramp", Label = "Рампа", Type = "select", Options = new[] { "Рампа №1", "Рампа №2", "Рампа №3", "Рампа №4", "Рампа №5" } });
                {
                    var t = _orders.FirstOrDefault(x => x.Id == Id(V(q, "ord"))); if (t == null) break;
                    t.Ramp = V(q, "ramp"); return ActionResponse.Done($"{t.Id}: назначена {t.Ramp}");
                }
            case "s_export":
            {
                var sb = new StringBuilder("order;client;tire;party;qty;loaded;ramp;status\n");
                foreach (var x in _orders) sb.Append($"{x.Id};{x.Client};{x.Tire};{x.Party};{x.Qty};{x.Loaded};{x.Ramp};{x.Status}\n");
                return ActionResponse.File($"1c_sales_{DateTime.Now:yyyyMMdd_HHmm}.csv", "\uFEFF" + sb, "Сводка выгружена в файл для 1С:Сбыт");
            }
        }
        return ActionResponse.Warn("Действие не выполнено");
    }
}
