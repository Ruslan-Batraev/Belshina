using Belshina.Shared;

namespace Belshina.Api.Services;

public partial class Store
{
    class Dev
    {
        public string Id = "", Name = "", Sub = "", Model = "", Ip = "", Version = "", Latest = "", Hash = "", Proto = "", Cycle = "";
        public string Status = "ok"; // ok | calib | work | updating
    }
    class Req
    {
        public string Id = "", Title = "", Text = "", Kind = "", Device = "", State = "new"; // new | accepted | done
    }

    readonly List<Dev> _devs = new()
    {
        new() { Id = "K1", Name = "Каландр К-1", Sub = "Кордная линия", Model = "Siemens S7-1517F-3 PN", Ip = "192.168.10.12:4840", Version = "v3.2.4-rel", Latest = "v3.2.5-rel", Hash = "a7f8c1", Proto = "OPC UA", Cycle = "10 мс" },
        new() { Id = "K2", Name = "Каландр К-2", Sub = "Термовал №3", Model = "Siemens S7-1518-4 PN/DP", Ip = "192.168.10.14:4840", Version = "v3.2.4-rel", Latest = "v3.2.5-rel", Hash = "b21c9d", Proto = "OPC UA", Cycle = "10 мс", Status = "calib" },
        new() { Id = "S1", Name = "Станок СПД-1", Sub = "Сборка покрышек", Model = "Beckhoff IPC C6920 (TwinCAT 3)", Ip = "192.168.12.31:502", Version = "v4.0.12-cnc", Latest = "v4.0.13-cnc", Hash = "91de23", Proto = "Modbus TCP", Cycle = "5 мс (ЧПУ)" },
        new() { Id = "S2", Name = "Станок СПД-2", Sub = "Сборка покрышек", Model = "Beckhoff IPC C6920 (TwinCAT 3)", Ip = "192.168.12.32:502", Version = "v4.0.12-cnc", Latest = "v4.0.13-cnc", Hash = "91de23", Proto = "Modbus TCP", Cycle = "5 мс (ЧПУ)" },
        new() { Id = "V4", Name = "Прессы вулканизации ВП-4/8", Sub = "Сектор А", Model = "Siemens S7-1515-2 PN", Ip = "192.168.14.05:4840", Version = "v2.9.1-vulc", Latest = "v2.9.1-vulc", Hash = "e43a19", Proto = "OPC UA", Cycle = "25 мс" },
    };
    readonly List<Req> _reqs = new()
    {
        new() { Id = "АСУ-248/СМЕНА-А", Kind = "calib", Device = "K2", Title = "Каландр К-2 — калибровка датчика термопары вала №3",
            Text = "Поступила 24 мин назад от бригадира смены. Дрейф аналогового канала 4-20мА (модуль AI 8xU/I HS) на +4.2°C выше технологической уставки рецепта. Требуется программная юстировка коэффициентов смещения." },
        new() { Id = "АСУ-251/СМЕНА-А", Kind = "regl", Device = "V4", Title = "Прессы ВП-4/8 — обновление регламента опроса",
            Text = "Поступила 6 мин назад от технолога. Требуется загрузка нового регламента цикла вулканизации (рецепт 4Б-12) в контроллер S7-1515-2 PN." },
    };
    readonly List<(string T, double V)> _bus = new()
    { ("11:41:10", 5.1), ("11:41:15", 4.8), ("11:41:20", 5.4), ("11:41:25", 6.0), ("11:41:30", 5.2), ("11:41:35", 4.9), ("11:41:40", 5.5), ("11:41:45", 5.0) };

    string Hash() => Guid.NewGuid().ToString("N")[..6];

    void TickProg()
    {
        foreach (var d in _devs.Where(d => d.Status == "updating")) { d.Version = d.Latest; d.Hash = Hash(); d.Status = "ok"; }
        AddBusSample();
    }
    void AddBusSample()
    {
        _bus.Add((Stamp(), Math.Round(4.5 + _r.NextDouble() * 2.5, 1)));
        while (_bus.Count > 12) _bus.RemoveAt(0);
    }

    (string, string) DevSt(Dev d) => d.Status switch
    {
        "calib" => ("Требуется калибровка", "warn"),
        "work" => ("В наладке", "info"),
        "updating" => ("Обновление прошивки…", "info"),
        _ => ($"Связь стабильна ({d.Proto})", "ok")
    };

    WorkplaceDto BuildProg()
    {
        var upd = _devs.Count(d => d.Status == "updating");
        var online = 48 - upd;
        var open = _reqs.Where(r => r.State != "done").ToList();
        var vm = new WorkplaceDto
        {
            Role = Roles.Programmer, Title = "Рабочее место: Программист", Tag = "ЗМШ • Участок вулканизации и каландров",
            Subtitle = "Мониторинг контроллеров, аудит контрольных сумм и наряды на ПО оборудования", ActiveMenu = "Телеметрия линий"
        };
        vm.HeaderActions.Add(B("Опрос шины (1с)", "outline", "poll"));
        vm.HeaderActions.Add(B("Диагностическая консоль", "primary", "console"));
        vm.Kpis.Add(new("Доступность ПЛК/ЧПУ", $"{online} из 48 онлайн", upd == 0 ? "Все узлы SCADA/PROFINET доступны" : $"Обновляется прошивка: {upd}", $"{Pct(online, 48)}%", upd == 0 ? "ok" : "warn", Pct(online, 48)));
        vm.Kpis.Add(new("Контроль сумм ПО", upd == 0 ? "Все проверены (OK)" : "Идёт проверка…", "Несанкционированных правок: 0", "SHA-256 OK", "ok"));
        vm.Kpis.Add(new("Сбои / ошибки шины", "0 критических", $"Задержка шины: {F1(_bus[^1].V)} мс / CRC error: 0", "Штатно", "info"));
        vm.Kpis.Add(new("Наряды на ПО / калибровку", $"{open.Count} {Pl(open.Count, "наряд", "наряда", "нарядов")}",
            $"{open.Count(r => r.Kind == "calib")} калибровка, {open.Count(r => r.Kind == "regl")} обновление регламента",
            open.Count > 0 ? "Требуют внимания" : "Нет открытых", open.Count > 0 ? "warn" : "ok"));

        var r0 = open.FirstOrDefault();
        if (r0 != null)
        {
            var btns = new List<ActionBtn> { B("Открыть карту AI-канала", "outline", "ai_card", r0.Id) };
            btns.Add(r0.State == "new" ? B("Принять в работу", "primary", "r_accept", r0.Id) : B("В работе ✓", "outline", "r_accept", r0.Id));
            btns.Add(B("Завершить наладку", r0.State == "accepted" ? "primary" : "outline", "r_finish", r0.Id));
            vm.Alert = new AlertDto($"ЗАЯВКА №{r0.Id}" + (r0.State == "accepted" ? " • В РАБОТЕ" : ""), r0.Title, r0.Text, btns);
        }

        var rows = _devs.Select(d =>
        {
            var (txt, tone) = DevSt(d);
            return new[]
            {
                T(d.Name, sub: d.Sub), T(d.Model), T(d.Ip, mono: true),
                T($"{d.Version} #{d.Hash}", mono: true, sub: d.Status == "calib" ? "Калибровка AI" : (d.Version != d.Latest ? $"Доступна {d.Latest}" : null)),
                T(txt, tone), T(d.Cycle),
                Btns(B("Лог связи", "outline", "dev_log", d.Id), B("Обновить прошивку", d.Status == "calib" ? "primary" : "outline", "dev_fw", d.Id))
            };
        }).ToList();
        vm.Tables.Add(new("Оборудование цеха: статус контроллеров, ЧПУ и прошивок",
            new[] { "Станок / линия", "Модель ПЛК / ЧПУ", "IP-адрес / порт", "Версия ПО / SHA", "Статус обмена", "Цикл опроса", "Действие" }, rows,
            $"Пакетный джиттер: < 0.4 мс • Потери пакетов: 0.000% • CRC Ok: {1492028 + _bus.Count * 1000:N0} пакетов • Шлюз PTP IEEE 1588 — Lock".Replace(',', ' ')));

        vm.Chart = new ChartDto("Задержка опроса шины, мс (последние 12 измерений)", "line", "мс", "Лимит таймаута", "Задержка опроса",
            _bus.Select(x => x.T).ToArray(), Enumerable.Repeat(8.0, _bus.Count).ToArray(), _bus.Select(x => x.V).ToArray());
        return vm;
    }

    ActionResponse DoProg(ActionRequest q)
    {
        var d = _devs.FirstOrDefault(x => x.Id == q.Target);
        var r = _reqs.FirstOrDefault(x => x.Id == q.Target);
        switch (q.Action)
        {
            case "poll":
            {
                AddBusSample();
                var avg = _bus.Average(x => x.V);
                return new ActionResponse { Tone = "info", Message = $"Опрос шины: {48 - _devs.Count(x => x.Status == "updating")}/48 ответили, средний отклик {F1(avg)} мс, потерь 0" };
            }
            case "console":
                return ActionResponse.Modal("Диагностическая консоль", new[]
                {
                    $"[{Stamp()}] > opc.browse ns=2;s=ZMSH",
                    $"[{Stamp()}] 5 узлов, 48 тегов, статус: GOOD",
                    $"[{Stamp()}] > profinet.scan",
                    $"[{Stamp()}] найдено устройств: 48, ошибок: 0",
                    $"[{Stamp()}] > sha256.verify --all",
                    $"[{Stamp()}] {_devs.Count}/{_devs.Count} образов ПО совпадают с эталоном",
                    $"[{Stamp()}] > ptp.status", $"[{Stamp()}] PTP IEEE 1588: Lock, offset 0.2 мкс",
                }, mono: true);
            case "ai_card":
            {
                var k2 = _devs.First(x => x.Id == "K2");
                return ActionResponse.Modal("Карта AI-канала", new[]
                {
                    "Контроллер: Siemens S7-1518-4 PN/DP", "Модуль: AI 8xU/I HS, канал 3 (4-20 мА)", "Датчик: термопара вала №3",
                    k2.Status == "calib" || k2.Status == "work" ? "Дрейф: +4.2 °C" : "Дрейф: 0.0 °C (калибровка выполнена)",
                    "Уставка рецепта: 112.0 °C", "Коэффициент смещения: " + (k2.Status == "ok" ? "−4.2 (применён)" : "0.0")
                });
            }
            case "r_accept":
                if (r == null) break;
                if (r.State != "new") return ActionResponse.Warn("Наряд уже принят в работу");
                r.State = "accepted";
                var dv = _devs.FirstOrDefault(x => x.Id == r.Device); if (dv != null && dv.Status == "calib") dv.Status = "work";
                return ActionResponse.Done($"Заявка №{r.Id} принята в работу");
            case "r_finish":
                if (r == null) break;
                if (r.State != "accepted") return ActionResponse.Warn("Сначала примите наряд в работу");
                r.State = "done";
                var dd = _devs.FirstOrDefault(x => x.Id == r.Device); if (dd != null) { dd.Status = "ok"; if (r.Kind == "regl") { dd.Hash = Hash(); } }
                return ActionResponse.Done($"Заявка №{r.Id} закрыта. Наладка завершена");
            case "dev_log":
                if (d == null) break;
                return ActionResponse.Modal($"Лог связи — {d.Name}", new[]
                {
                    $"[{Stamp()}] connect {d.Ip} ({d.Proto})", $"[{Stamp()}] session established, cycle {d.Cycle}",
                    $"[{Stamp()}] read 48 tags OK, RTT {F1(4 + _r.NextDouble() * 3)} ms", $"[{Stamp()}] firmware {d.Version} sha {d.Hash} verified",
                    $"[{Stamp()}] heartbeat OK", $"[{Stamp()}] status: {DevSt(d).Item1}"
                }, mono: true);
            case "dev_fw":
                if (d == null) break;
                if (d.Status == "updating") return ActionResponse.Warn("Обновление уже выполняется");
                if (d.Version == d.Latest) return ActionResponse.Warn($"{d.Name}: установлена актуальная версия {d.Version}");
                d.Status = "updating";
                return new ActionResponse { Tone = "info", Message = $"{d.Name}: загрузка прошивки {d.Latest}, проверка SHA-256…" };
        }
        return ActionResponse.Warn("Действие не выполнено");
    }
}
