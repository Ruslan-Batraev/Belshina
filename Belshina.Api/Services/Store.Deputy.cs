using Belshina.Shared;

namespace Belshina.Api.Services;

public partial class Store
{
    class Post
    {
        public string Line = "", Name = "", Operator = "", Unit = "", Status = "work";
        public int Tab, Rank, Plan, Fact;
        public bool Replaced;
    }

    readonly List<Post> _posts = new()
    {
        new() { Line = "КЛД-01", Name = "Каландр К-1", Operator = "Иванов Д. А.", Tab = 40192, Rank = 6, Plan = 80, Fact = 82, Unit = "пог. м" },
        new() { Line = "КЛД-02", Name = "Каландр К-2", Operator = "Ковалев П. Н.", Tab = 41005, Rank = 5, Plan = 75, Fact = 54, Unit = "пог. м", Status = "cool", Replaced = true },
        new() { Line = "СПК-03", Name = "Сборочный станок", Operator = "Сидоренко А. М.", Tab = 39811, Rank = 6, Plan = 115, Fact = 110, Unit = "покрышек" },
        new() { Line = "СПК-04", Name = "Сборочный станок", Operator = "Тарасов В. С.", Tab = 42189, Rank = 4, Plan = 90, Fact = 45, Unit = "покрышек", Status = "setup" },
        new() { Line = "ВЛК-12", Name = "Сектор вулканизации", Operator = "Чернов Е. Р.", Tab = 38774, Rank = 6, Plan = 190, Fact = 182, Unit = "шт." },
        new() { Line = "ЛШ-02", Name = "Шприцевание протектора", Operator = "Маркович К. И.", Tab = 41502, Rank = 5, Plan = 70, Fact = 68, Unit = "бабин", Status = "wait" },
    };
    readonly List<(string Name, int Tab, int Rank)> _reserve = new()
    { ("Петров А. И.", 40733, 5), ("Лукашевич О. С.", 39420, 6), ("Гринь М. В.", 41118, 4), ("Ковальчук Т. Р.", 40021, 5) };
    int _output = 368, _outputPlan = 400, _open = 18, _closed = 14, _replaced = 0, _downMin = 0;

    static (string, string) St(string s) => s switch
    {
        "work" => ("В работе", "ok"),
        "cool" => ("Охлаждение валков", "warn"),
        "setup" => ("Наладка типоразмера", "info"),
        "wait" => ("Ожидание смеси", "warn"),
        _ => ("Простой", "bad")
    };

    void TickDeputy()
    {
        foreach (var p in _posts.Where(p => p.Status == "work"))
        {
            var d = _r.Next(0, 3); p.Fact += d; _output += d;
        }
    }

    WorkplaceDto BuildDeputy()
    {
        var delays = _posts.Count(p => p.Status is "cool" or "down");
        var vm = new WorkplaceDto
        {
            Role = Roles.DeputyChief, Title = "Рабочее место: Заместитель начальника цеха", Tag = "ЗМШ Сектор №2",
            Subtitle = "Оперативное управление сменами, расстановка персонала и контроль технологических узлов цеха",
            ActiveMenu = "Журнал партий"
        };
        vm.HeaderActions.Add(B("Суточный рапорт", "outline", "report"));
        vm.Kpis.Add(new("Расстановка персонала", "42 из 44 рабочих", $"2 на больничном • замен выполнено: {_replaced}", null, "ok", 95));
        vm.Kpis.Add(new("Сменные задания", $"{Pct(_output, _outputPlan)}% в графике", $"Выпуск: {_output} / {_outputPlan} шт.", "В графике", "info", Cap(Pct(_output, _outputPlan))));
        vm.Kpis.Add(new("Наряды на работу", $"{_open} откр / {_closed} закр", $"Всего зарегистрировано: {_open + _closed} за смену", null, "info", Pct(_closed, _open + _closed)));
        vm.Kpis.Add(delays == 0
            ? new Kpi("Задержка цикла", "Без задержек", $"Простои за смену: {_downMin} мин", null, "ok", 100)
            : new Kpi("Задержка цикла", $"{delays} {Pl(delays, "задержка", "задержки", "задержек")}",
                $"Простои за смену: {_downMin} мин • {string.Join(", ", _posts.Where(p => p.Status is "cool" or "down").Select(p => p.Line))}",
                null, "bad", Cap(75 + _downMin / 2)));

        var rows = new List<Cell[]>();
        foreach (var p in _posts)
        {
            var (txt, tone) = St(p.Status);
            var main = p.Status is "work" or "setup" ? B("Заменить", "outline", "replace", p.Line) : B("Устранить", "outline", "fix", p.Line);
            rows.Add(new[]
            {
                T(p.Line, mono: true, sub: p.Name),
                T(p.Operator + (p.Replaced ? " (Замена)" : ""), sub: $"Таб. №{p.Tab} • Разряд {p.Rank}"),
                T($"{p.Fact} / {p.Plan} {p.Unit}", sub: $"{Pct(p.Fact, p.Plan)}%"),
                T(txt, tone),
                Btns(main, B("Наряд", "outline", "nariad", p.Line))
            });
        }
        vm.Tables.Add(new("Расстановка бригад и статус оборудования",
            new[] { "Линия / станок", "Закреплённый оператор", "Выработка (факт / план)", "Статус поста", "Быстрое действие" }, rows,
            $"Показано 6 из 28 рабочих агрегатов цеха ЗМШ • {_posts.Count(p => p.Status == "work")} в работе • {_posts.Count(p => p.Status is "setup" or "wait")} наладка/ожидание • {delays} задержка цикла"));

        vm.Tables.Add(new("Оперативная связь", new[] { "Абонент", "Контакт", "Действие" }, new()
        {
            new[] { T("Диспетчерская ОАО «Белшина»", sub: "Суточный диспетчер: Власов Г. П."), T("Внутр. тел: 12-04 • Радиоканал #2"), Btns(B("Позвонить", "outline", "call", "Диспетчерская (12-04)")) },
            new[] { T("Мастер смены (Сборочный уч.)", sub: "Григорьев А. И."), T("Терминал ТЕРМ-ЗМШ-08"), Btns(B("Позвонить", "outline", "call", "Мастер смены (ТЕРМ-ЗМШ-08)")) },
            new[] { T("Дежурный механик цеха ЗМШ", sub: "Бригада ТОиР №3 (у каландра К-2)"), T("Завершение продувки охладителя", "warn"), Btns(B("Позвонить", "outline", "call", "Дежурный механик")) },
        }));

        var plan = new double[] { 67, 133, 200, 267, 333, _outputPlan };
        var fact = new double[] { 62, 125, 190, 252, 330, _output };
        vm.Chart = new ChartDto("Выпуск за смену, накопительно", "bars", "шт", "План на момент", "Факт", Hours, plan, fact);

        vm.SideActions.Add(B("Выдать сменное задание", "primary", "task"));
        vm.SideActions.Add(B("Запросить сырьё со склада", "outline", "raw"));
        vm.SideActions.Add(B("Зафиксировать простой", "danger", "downtime"));
        return vm;
    }

    Post? PostBy(string? line) => _posts.FirstOrDefault(p => p.Line == line);
    FieldDto LineField() => new() { Name = "line", Label = "Линия / станок", Type = "select", Options = _posts.Select(p => $"{p.Line} — {p.Name}").ToArray() };

    ActionResponse DoDeputy(ActionRequest q, string user)
    {
        var p = PostBy(q.Target);
        switch (q.Action)
        {
            case "replace":
                if (p == null) break;
                if (_reserve.Count == 0) return ActionResponse.Warn("Резерв операторов пуст");
                if (q.Values == null)
                    return ActionResponse.Form($"Замена оператора — {p.Line}", "replace", p.Line, "Заменить",
                        new FieldDto { Name = "op", Label = "Оператор из резерва", Type = "select", Options = _reserve.Select(x => $"{x.Tab} {x.Name} (р.{x.Rank})").ToArray() });
                {
                    var tab = int.Parse(Id(V(q, "op")));
                    var r = _reserve.First(x => x.Tab == tab);
                    _reserve.Remove(r);
                    _reserve.Add((p.Operator, p.Tab, p.Rank));
                    p.Operator = r.Name; p.Tab = r.Tab; p.Rank = r.Rank; p.Replaced = true; _replaced++;
                    return ActionResponse.Done($"{p.Line}: оператор заменён на {r.Name}");
                }
            case "fix":
                if (p == null) break;
                p.Status = "work";
                if (_open > 0) { _open--; _closed++; }
                return ActionResponse.Done($"{p.Line}: неисправность устранена, пост в работе");
            case "nariad":
                if (p == null) break;
                return ActionResponse.Modal($"Наряд на пост {p.Line}", new[]
                {
                    $"Наряд №Н-{p.Tab % 1000:000}/А", $"Станок: {p.Name}", $"Оператор: {p.Operator} (Таб. №{p.Tab}, разряд {p.Rank})",
                    $"Задание: {p.Plan} {p.Unit} за смену", $"Выполнено: {p.Fact} ({Pct(p.Fact, p.Plan)}%)", $"Статус: {St(p.Status).Item1}", "Смена: А (07:00–19:00)"
                });
            case "task":
                if (q.Values == null)
                    return ActionResponse.Form("Выдать сменное задание", "task", null, "Выдать",
                        LineField(),
                        new FieldDto { Name = "kind", Label = "Тип задания", Type = "select", Options = new[] { "Увеличить плановый выпуск", "Переналадка типоразмера", "Плановая профилактика" } },
                        new FieldDto { Name = "qty", Label = "Количество (для увеличения плана)", Type = "number", Value = "10" });
                {
                    var t = PostBy(Id(V(q, "line"))); if (t == null) break;
                    var kind = V(q, "kind"); int.TryParse(V(q, "qty"), out var qty); qty = Math.Max(0, qty);
                    if (kind.StartsWith("Увеличить")) { t.Plan += qty; _outputPlan += qty; }
                    else if (kind.StartsWith("Переналадка")) t.Status = "setup";
                    _open++;
                    return ActionResponse.Done($"Наряд №Н-{NextNo()} выдан: {t.Line} — {kind}");
                }
            case "raw":
                if (q.Values == null)
                    return ActionResponse.Form("Запрос сырья со склада", "raw", null, "Отправить запрос",
                        new FieldDto { Name = "mat", Label = "Материал", Type = "select", Options = new[] { "Смесь протекторная", "Смесь боковинная", "Кордное полотно", "Бортовая лента" } },
                        new FieldDto { Name = "qty", Label = "Количество, кг", Type = "number", Value = "500" });
                foreach (var w in _posts.Where(x => x.Status == "wait")) w.Status = "work";
                return ActionResponse.Done($"Заявка №СК-{NextNo()} на склад: {V(q, "mat")}, {V(q, "qty")} кг. Сырьё подано на посты");
            case "downtime":
                if (q.Values == null)
                    return ActionResponse.Form("Зафиксировать простой", "downtime", null, "Зафиксировать",
                        LineField(),
                        new FieldDto { Name = "reason", Label = "Причина", Type = "select", Options = new[] { "Отказ оборудования", "Нет сырья", "Ожидание наладки", "Авария энергоснабжения" } },
                        new FieldDto { Name = "min", Label = "Длительность, мин", Type = "number", Value = "10" });
                {
                    var t = PostBy(Id(V(q, "line"))); if (t == null) break;
                    int.TryParse(V(q, "min"), out var m); m = Math.Max(1, m);
                    t.Status = "down"; _downMin += m; _open++;
                    return new ActionResponse { Tone = "warn", Message = $"Простой {t.Line}: {V(q, "reason")}, {m} мин. Открыт наряд на устранение" };
                }
            case "report":
                return ActionResponse.File($"sutochny_raport_{DateTime.Now:yyyyMMdd_HHmm}.txt",
                    $"СУТОЧНЫЙ РАПОРТ — ЗМШ Сектор №2\nДата: {DateTime.Now:dd.MM.yyyy HH:mm}\nСоставил: {user}\n\n" +
                    $"Выпуск: {_output} / {_outputPlan} шт. ({Pct(_output, _outputPlan)}%)\nНаряды: открыто {_open}, закрыто {_closed}\nПростои: {_downMin} мин\n\n" +
                    string.Join("\n", _posts.Select(x => $"{x.Line,-7} {x.Operator,-18} {x.Fact}/{x.Plan} {x.Unit} — {St(x.Status).Item1}")),
                    "Суточный рапорт сформирован");
            case "call":
                return new ActionResponse { Tone = "info", Message = $"Вызов абонента: {q.Target}…" };
        }
        return ActionResponse.Warn("Действие не выполнено");
    }
}
