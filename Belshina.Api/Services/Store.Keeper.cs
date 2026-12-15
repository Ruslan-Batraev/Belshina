using Belshina.Shared;

namespace Belshina.Api.Services;

public partial class Store
{
    class Inc
    {
        public string Code = "", Rfid = "", Model = "", Party = "", Section = "", Cell = "", Tier = "", State = "new"; // new | placed | rejected
        public int Qty;
    }
    class Pick
    {
        public string Id = "", Model = "", Party = "", Ramp = "";
        public int Plan, Done;
    }
    readonly List<Inc> _inc = new()
    {
        new() { Code = "4810148002931", Rfid = "RFID-ZM-992140", Model = "Belshina Artmotion 205/55 R16", Party = "#РБ-2024-8849", Section = "Вулканизация В-12", Cell = "Стеллаж С-14 / Ячейка 08", Tier = "Нижний ярус (свободно 18 мест)", Qty = 240 },
        new() { Code = "4810148002948", Rfid = "RFID-ZM-992141", Model = "Belshina AstartA 225/65 R17", Party = "#РБ-2024-8712", Section = "Вулканизация В-09", Cell = "Стеллаж С-11 / Ячейка 02", Tier = "Средний ярус (свободно 12 мест)", Qty = 200 },
        new() { Code = "4810148002955", Rfid = "RFID-ZM-992142", Model = "Belshina Bravado 185/75 R16C", Party = "#РБ-2024-8902", Section = "Вулканизация В-15", Cell = "Стеллаж С-15 / Ячейка 11", Tier = "Нижний ярус (свободно 7 мест)", Qty = 140 },
    };
    readonly List<Pick> _picks = new()
    {
        new() { Id = "#ORD-9021-A", Model = "Belshina Artmotion 205/55 R16", Party = "#РБ-2024-8849", Plan = 320, Done = 280, Ramp = "Рампа №02 (МАЗ Logistics)" },
        new() { Id = "#ORD-9018-C", Model = "Belshina AstartA 225/65 R17", Party = "#РБ-2024-8712", Plan = 200, Done = 200, Ramp = "Рампа №01 (Экспорт РФ)" },
        new() { Id = "#ORD-9024-B", Model = "Belshina Bravado 185/75 R16C", Party = "#РБ-2024-8902", Plan = 140, Done = 140, Ramp = "Рампа №03 (Ж/Д Вагон 44)" },
        new() { Id = "#ORD-9029-D", Model = "Belshina Escort 175/70 R13", Party = "#РБ-2024-8930", Plan = 200, Done = 0, Ramp = "Рампа №04 (Ожидание авто)" },
    };
    string? _cur;
    int _received = 840, _cells = 2450, _errors = 0;
    const int CellsTotal = 3140, ReceivePlan = 1000, PickPlan = 860;

    Inc? CurInc => _inc.FirstOrDefault(i => i.State == "new" && i.Code == _cur) ?? _inc.FirstOrDefault(i => i.State == "new");

    WorkplaceDto BuildKeeper()
    {
        var picked = _picks.Sum(p => p.Done);
        var vm = new WorkplaceDto
        {
            Role = Roles.Storekeeper, Title = "Рабочее место: Кладовщик", Tag = "ТЕРМИНАЛ №04 • СГП №2 / ЗМШ",
            Subtitle = "Текущий оператор терминала: Ковалев В.Н. (Таб. №4109)"
        };
        vm.Kpis.Add(new("ЗМШ / Цех вулканизации", $"{Num(_received)} шин", $"Принято с производства за смену • План смены: {Num(ReceivePlan)} шин", "Поток активен", "info", Cap(Pct(_received, ReceivePlan))));
        vm.Kpis.Add(new("Рампы отгрузки 1-4", $"{Num(picked)} шин", $"Скомплектовано к отгрузке • План отгрузки: {PickPlan} шин", "3 автопоезда", "info", Cap(Pct(picked, PickPlan))));
        vm.Kpis.Add(new("СГП-2 Ёмкость", $"{Pct(_cells, CellsTotal)}%", $"Ячеек заполнено: {Num(_cells)} из {Num(CellsTotal)} мест • Зона A/B/C", $"{Num(CellsTotal - _cells)} мест свободно", "warn", Pct(_cells, CellsTotal)));
        vm.Kpis.Add(new("Валидация RFID/ШК", _errors.ToString(), "Ошибок сканирования / несоответствий • Интерлоки активны", _errors == 0 ? "Норма" : "Есть ошибки", _errors == 0 ? "ok" : "warn", Cap(100 - _errors * 10)));

        var c = CurInc;
        vm.Scan = new ScanDto(c == null ? "" : $"{c.Code} / {c.Rfid}", "Беспроводной сканер Zebra DS3678: подключён (98%)",
            B("Сканировать", "primary", "scan", null, "#scanInput"), B("Ручной ввод", "outline", "manual"));
        if (c != null)
            vm.Alert = new AlertDto("ОТК ПРОЙДЕНО", c.Model,
                $"Партия {c.Party} • ГОСТ 4754-97 • Участок: {c.Section} • Количество: {c.Qty} шт • Назначенная ячейка WMS: {c.Cell} — {c.Tier}",
                new List<ActionBtn> { B("Подтвердить размещение", "primary", "place", c.Code), B("Ярлык ячейки", "outline", "label", c.Code), B("В брак", "danger", "reject", c.Code) });

        var rows = _picks.Select(p =>
        {
            var st = p.Done >= p.Plan ? "ready" : p.Done == 0 ? "wait" : "work";
            return new[]
            {
                T(p.Id, mono: true), T(p.Model, sub: "Партия " + p.Party), T($"{p.Plan} / {p.Done} шт"), T(p.Ramp),
                st switch { "ready" => T("Готов к погрузке", "ok"), "work" => T($"В процессе сборки ({Pct(p.Done, p.Plan)}%)", "warn"), _ => T("Ожидание партии") },
                Btns(st switch { "ready" => B("Накладная ТТН", "outline", "k_ttn", p.Id), "work" => B("Комплектовать", "primary", "k_collect", p.Id), _ => B("Начать отбор", "outline", "k_start", p.Id) })
            };
        }).ToList();
        vm.Tables.Add(new("Текущие задания комплектации для рамп отгрузки", new[] { "№ задания", "Партия / модель шины", "Количество (план / собрано)", "Целевая рампа", "Статус", "Действие" }, rows));

        vm.Chart = new ChartDto("Приёмка с производства за смену, накопительно", "bars", "шин", "План на момент", "Факт", Hours,
            new double[] { 170, 340, 510, 680, 850, ReceivePlan }, new double[] { 150, 310, 470, 640, 780, _received });
        return vm;
    }

    void Advance() { _cur = _inc.FirstOrDefault(i => i.State == "new")?.Code; }

    ActionResponse DoKeeper(ActionRequest q)
    {
        var i = _inc.FirstOrDefault(x => x.Code == q.Target);
        var p = _picks.FirstOrDefault(x => x.Id == q.Target);
        switch (q.Action)
        {
            case "manual":
                if (q.Values == null)
                    return ActionResponse.Form("Ручной ввод кода", "manual", null, "Найти партию",
                        new FieldDto { Name = "code", Label = "Штрихкод или RFID-метка", Type = "text" });
                return Scan(V(q, "code"));
            case "scan":
                return Scan(V(q, "code"));
            case "place":
                if (i == null || i.State != "new") break;
                i.State = "placed"; _received += i.Qty; _cells++; Advance();
                return ActionResponse.Done($"{i.Model}: размещено {i.Qty} шт → {i.Cell}");
            case "reject":
                if (i == null || i.State != "new") break;
                i.State = "rejected"; _errors++; Advance();
                return new ActionResponse { Tone = "bad", Message = $"Партия {i.Party} отправлена в брак ({i.Qty} шт)" };
            case "label":
                if (i == null) break;
                return ActionResponse.Modal("Ярлык ячейки", new[]
                {
                    "┌──────────────────────────────┐", $"  {i.Cell}", $"  {i.Model}", $"  Партия {i.Party}  •  {i.Qty} шт",
                    $"  ШК: {i.Code}", "└──────────────────────────────┘"
                }, mono: true);
            case "k_collect":
                if (p == null) break;
                p.Done = Math.Min(p.Plan, p.Done + 40);
                return ActionResponse.Done($"{p.Id}: собрано {p.Done} из {p.Plan} шт" + (p.Done >= p.Plan ? " — готов к погрузке" : ""));
            case "k_start":
                if (p == null) break;
                p.Done = Math.Min(p.Plan, 20);
                return ActionResponse.Done($"{p.Id}: отбор начат, собрано {p.Done} шт");
            case "k_ttn":
                if (p == null) break;
                return ActionResponse.File($"ttn_{p.Id.Trim('#')}.txt",
                    $"ТОВАРНО-ТРАНСПОРТНАЯ НАКЛАДНАЯ\nЗадание: {p.Id}\nГрузоотправитель: ОАО «Белшина»\nГруз: {p.Model}, партия {p.Party}\nКоличество: {p.Done} шт\nРампа: {p.Ramp}\nДата: {DateTime.Now:dd.MM.yyyy HH:mm}\n",
                    "Накладная ТТН сформирована");
        }
        return ActionResponse.Warn("Действие не выполнено");
    }

    ActionResponse Scan(string code)
    {
        code = (code ?? "").Trim();
        if (code == "") return ActionResponse.Warn("Введите или отсканируйте код");
        var m = _inc.FirstOrDefault(x => x.State == "new" && (code.Contains(x.Code) || code.Contains(x.Rfid, StringComparison.OrdinalIgnoreCase)));
        if (m == null)
        {
            _errors++;
            return ActionResponse.Warn("Код не найден среди принятых ОТК партий. Ошибка сканирования зафиксирована");
        }
        _cur = m.Code;
        return ActionResponse.Done($"Партия {m.Party} распознана: {m.Model}");
    }
}
