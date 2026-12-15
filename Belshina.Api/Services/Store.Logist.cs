using Belshina.Shared;

namespace Belshina.Api.Services;

public partial class Store
{
    class Trip
    {
        public string Id = "", Driver = "", Plate = "", Carrier = "", Dest = "", Cargo = "", Status = "plan"; // plan | wait | loading | docs | done
        public int? Ramp;
        public int Qty, Loaded;
    }
    readonly List<(int N, string Type, string Note)> _rampDefs = new()
    {
        (1, "Тентованная", ""), (2, "Боковая/Паллет", ""), (3, "Тентованная", ""), (4, "КГШ ворота", "Готова к приёму крупногабаритных ТС"),
        (5, "Стандарт", ""), (6, "Стандарт", "Техобслуживание доквеллера завершено"), (7, "Стандарт", ""), (8, "КГШ ворота", "Зарезервирована под партию СКГШ (БЕЛАЗ)")
    };
    readonly List<Trip> _trips = new()
    {
        new() { Id = "Р-24/0981", Driver = "Ковалёв И.В.", Plate = "МАЗ 5440 (АН 7741-7)", Carrier = "ООО «БелТранс»", Dest = "Москва (РЦ-Юг)", Cargo = "Belshina Artmotion 185/65 R15", Qty = 240, Loaded = 144, Ramp = 1, Status = "loading" },
        new() { Id = "Р-24/0982", Driver = "Маркович Д.С.", Plate = "Scania R450 (9122 ВТ-7)", Carrier = "ЧТУП «БелМагистраль»", Dest = "Минск", Cargo = "Belshina Astarta SUV 225/60 R17", Qty = 180, Ramp = 2, Status = "wait" },
        new() { Id = "Р-24/0980", Driver = "Сидоренко А.А.", Plate = "Volvo FH16 (4480 IB-4)", Carrier = "СП «Совтрансавто»", Dest = "Минск (Склад №4)", Cargo = "Belshina Бел-100 (Сельхозшина)", Qty = 64, Loaded = 64, Ramp = 3, Status = "docs" },
        new() { Id = "Р-24/0983", Driver = "Захаров Р.Т.", Plate = "Mercedes Actros (3105 AI-3)", Carrier = "ГомельТрансАвто", Dest = "Гомель", Cargo = "Artmotion Snow 205/55 R16", Qty = 300, Loaded = 270, Ramp = 5, Status = "loading" },
        new() { Id = "Р-24/0984", Driver = "Волков Н.П.", Plate = "MAN TGX (8814 AB-7)", Carrier = "Северо-Запад Логистик", Dest = "Санкт-Петербург", Cargo = "Belshina Бел-253 175/70 R13", Qty = 160, Loaded = 56, Ramp = 7, Status = "loading" },
        new() { Id = "Р-24/0985", Driver = "Новик А.Л.", Plate = "Renault T (7731 ТХ-7)", Carrier = "ООО «ТрансЛайн»", Dest = "Брест", Cargo = "Belshina Bravado 185/75 R16C", Qty = 120 },
        new() { Id = "Р-24/0986", Driver = "Гурин С.В.", Plate = "DAF XF (5520 КМ-3)", Carrier = "ЧТУП «ЭкспрессАвто»", Dest = "Витебск", Cargo = "Belshina Escort 175/70 R13", Qty = 200 },
    };
    int _completed = 18; double _tons = 342.6;

    Trip? OnRamp(int n) => _trips.FirstOrDefault(t => t.Ramp == n && t.Status != "done");

    void TickLogist()
    {
        foreach (var t in _trips.ToList())
        {
            if (t.Status == "wait" && _r.Next(0, 2) == 0) t.Status = "loading";
            else if (t.Status == "loading")
            {
                t.Loaded = Math.Min(t.Qty, t.Loaded + _r.Next(6, 16));
                if (t.Loaded >= t.Qty) t.Status = "docs";
            }
        }
    }

    static (string, string) TripSt(Trip t) => t.Status switch
    {
        "plan" => ("Ожидает рампу", "warn"),
        "wait" => ("К погрузке (ожидание подачи)", "warn"),
        "loading" => ($"Погрузка {Pct(t.Loaded, t.Qty)}% ({t.Loaded}/{t.Qty})", "info"),
        "docs" => ("Документы готовы", "ok"),
        _ => ("Отправлен", "ok")
    };

    WorkplaceDto BuildLogist()
    {
        var free = _rampDefs.Count(r => OnRamp(r.N) == null);
        var vm = new WorkplaceDto
        {
            Role = Roles.Logist, Title = "Рабочее место: Логист", Tag = "ЗМШ / СГП / Сектор погрузки",
            Subtitle = "Управление рейсами и диспетчирование рамп • Синхронизация с системой пропусков КПП и WMS"
        };
        vm.HeaderActions.Add(B("Назначить рампу", "primary", "l_assign"));
        vm.HeaderActions.Add(B("Выписать пропуск на КПП", "outline", "l_pass"));
        vm.HeaderActions.Add(B("Сформировать путевой лист", "outline", "l_waybill"));
        vm.Kpis.Add(new("Под погрузкой", $"{8 - free} {Pl(8 - free, "машина", "машины", "машин")}", $"Лимит сектора: 8 рамп • Загрузка мощности {Pct(8 - free, 8)}%", "В норме", "ok", Pct(8 - free, 8)));
        vm.Kpis.Add(new("Завершено рейсов", $"{_completed} {Pl(_completed, "машина", "машины", "машин")}", $"Отгружено {F1(_tons)} т автошин • План смены (24 машины): {Pct(_completed, 24)}%", "Смена А", "info", Cap(Pct(_completed, 24))));
        vm.Kpis.Add(new("Свободные ворота", $"{free} из 8", "Свободные рампы: " + (free == 0 ? "нет" : string.Join(", ", _rampDefs.Where(r => OnRamp(r.N) == null).Select(r => "№" + r.N))), free > 0 ? "Готово" : "Занято", free > 0 ? "ok" : "warn", Pct(free, 8)));
        vm.Kpis.Add(new("Среднее время", "34 мин", "Опережение графика: −11 мин • Норматив ТУ СГП: макс 45 мин", "≤ 45 мин", "ok"));

        var ramps = _rampDefs.Select(d =>
        {
            var t = OnRamp(d.N);
            if (t == null)
                return new[] { T($"Рампа {d.N}", sub: d.Type), T("—"), T("—"), T("Свободна"), T(d.Note == "" ? "Готова к приёму" : d.Note), Btns(B("Назначить ТС", "outline", "l_assign", d.N.ToString())) };
            var (txt, tone) = TripSt(t);
            return new[] { T($"Рампа {d.N}", sub: d.Type), T(t.Plate), T(t.Carrier), T(t.Dest, sub: t.Status == "wait" ? "На досмотре КПП-2" : null), T(txt, tone), T("—") };
        }).ToList();
        vm.Tables.Add(new("Мониторинг отгрузочных ворот / рамп (Сектор А: 8 ворот)", new[] { "Рампа", "Транспорт", "Перевозчик", "Направление / статус", "Состояние", "Действие" }, ramps));

        var trips = _trips.Select(t =>
        {
            var (txt, tone) = TripSt(t);
            return new[]
            {
                T(t.Id, mono: true), T(t.Driver, sub: t.Plate), T(t.Carrier), T(t.Dest),
                T(t.Cargo, sub: $"{t.Qty} шт / {Num((int)(t.Qty * 9))} кг"), T(t.Ramp == null ? "—" : $"Рампа {t.Ramp}"), T(txt, tone),
                Btns(B("Открыть", "outline", "l_trip", t.Id), B("Путевой лист", "outline", "l_waybill", t.Id))
            };
        }).ToList();
        vm.Tables.Add(new($"Таблица запланированных рейсов на смену (всего: {_trips.Count + 5} рейсов)", new[] { "№ рейса", "Водитель / госномер", "Перевозчик", "Направление", "Номенклатура груза", "Рампа", "Статус рейса", "Действия" }, trips));

        vm.Chart = new ChartDto("Завершённые рейсы за смену, накопительно", "bars", "рейсов", "План на момент", "Факт", Hours,
            new double[] { 4, 8, 12, 16, 20, 24 }, new double[] { 3, 6, 10, 14, 16, _completed });
        return vm;
    }

    string Waybill(Trip t) =>
        $"ПУТЕВОЙ ЛИСТ {t.Id}\nДата: {DateTime.Now:dd.MM.yyyy HH:mm}\nВодитель: {t.Driver}\nТС: {t.Plate}\nПеревозчик: {t.Carrier}\n" +
        $"Направление: {t.Dest}\nГруз: {t.Cargo}, {t.Qty} шт\nМасса: {t.Qty * 9} кг\nРампа: {(t.Ramp?.ToString() ?? "не назначена")}\n";

    ActionResponse DoLogist(ActionRequest q)
    {
        switch (q.Action)
        {
            case "l_assign":
            {
                var tripsFree = _trips.Where(t => t.Ramp == null && t.Status == "plan").ToList();
                var rampsFree = _rampDefs.Where(r => OnRamp(r.N) == null).ToList();
                if (q.Values == null)
                {
                    if (tripsFree.Count == 0) return ActionResponse.Warn("Нет рейсов, ожидающих рампу");
                    if (rampsFree.Count == 0) return ActionResponse.Warn("Нет свободных рамп");
                    var ro = rampsFree.Select(r => $"{r.N} — Рампа {r.N} ({r.Type})").ToArray();
                    return ActionResponse.Form("Назначить рампу", "l_assign", q.Target, "Назначить",
                        new FieldDto { Name = "trip", Label = "Рейс", Type = "select", Options = tripsFree.Select(t => $"{t.Id} — {t.Driver} → {t.Dest}").ToArray() },
                        new FieldDto { Name = "ramp", Label = "Рампа", Type = "select", Options = ro, Value = ro.FirstOrDefault(x => x.StartsWith(q.Target + " ")) });
                }
                var trip = _trips.FirstOrDefault(t => t.Id == Id(V(q, "trip")));
                int.TryParse(Id(V(q, "ramp")), out var n);
                if (trip == null || n == 0 || OnRamp(n) != null) return ActionResponse.Warn("Рампа уже занята или рейс не найден");
                trip.Ramp = n; trip.Status = "wait";
                return ActionResponse.Done($"Рейс {trip.Id} назначен на рампу {n}");
            }
            case "l_pass":
            {
                var ready = _trips.Where(t => t.Status == "docs").ToList();
                if (q.Values == null)
                {
                    if (ready.Count == 0) return ActionResponse.Warn("Нет рейсов с готовыми документами для выписки пропуска");
                    return ActionResponse.Form("Выписать пропуск на КПП", "l_pass", null, "Выписать",
                        new FieldDto { Name = "trip", Label = "Рейс (документы готовы)", Type = "select", Options = ready.Select(t => $"{t.Id} — {t.Plate}").ToArray() });
                }
                var tr = _trips.FirstOrDefault(t => t.Id == Id(V(q, "trip"))); if (tr == null) break;
                tr.Status = "done"; _completed++; _tons = Math.Round(_tons + tr.Qty * 9 / 1000.0, 1);
                return ActionResponse.Done($"Пропуск №КПП-{NextNo()} выписан, {tr.Plate} покинул территорию. Рампа {tr.Ramp} свободна");
            }
            case "l_waybill":
            {
                if (q.Target == null || !q.Target.StartsWith("Р-"))
                {
                    if (q.Values == null)
                        return ActionResponse.Form("Сформировать путевой лист", "l_waybill", null, "Сформировать",
                            new FieldDto { Name = "trip", Label = "Рейс", Type = "select", Options = _trips.Where(t => t.Status != "done").Select(t => $"{t.Id} — {t.Driver}").ToArray() });
                    var tt = _trips.FirstOrDefault(t => t.Id == Id(V(q, "trip"))); if (tt == null) break;
                    return ActionResponse.File($"putevoy_{tt.Id.Replace('/', '_')}.txt", Waybill(tt), "Путевой лист сформирован");
                }
                var t1 = _trips.FirstOrDefault(t => t.Id == q.Target); if (t1 == null) break;
                return ActionResponse.File($"putevoy_{t1.Id.Replace('/', '_')}.txt", Waybill(t1), "Путевой лист сформирован");
            }
            case "l_trip":
            {
                var t = _trips.FirstOrDefault(x => x.Id == q.Target); if (t == null) break;
                return ActionResponse.Modal($"Рейс {t.Id}", new[]
                {
                    $"Водитель: {t.Driver}", $"ТС: {t.Plate}", $"Перевозчик: {t.Carrier}", $"Направление: {t.Dest}", $"Груз: {t.Cargo}",
                    $"Количество: {t.Qty} шт ({t.Qty * 9} кг)", $"Рампа: {(t.Ramp?.ToString() ?? "не назначена")}", $"Статус: {TripSt(t).Item1}"
                });
            }
        }
        return ActionResponse.Warn("Действие не выполнено");
    }
}
