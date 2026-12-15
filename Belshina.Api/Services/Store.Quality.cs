using Belshina.Shared;

namespace Belshina.Api.Services;

public partial class Store
{
    class Recipe
    {
        public string Code = "", Name = "", Sub = "", Line = "", Temp = "", Speed = "", Tol = "";
        public bool Approved = true;
    }
    class Batch
    {
        public string Id = "", Mix = "", State = "pending";
        public double Temp, Max, Visc, ViscLim, Sulfur;
    }

    readonly List<Recipe> _recipes = new()
    {
        new() { Code = "РСП-16/Bel-205", Name = "Протектор 215/65R16", Sub = "Брекерная группа А-1", Line = "К-2 / Вал №3", Temp = "105 – 112 °C", Speed = "18.5 ± 0.5", Tol = "1.80 ± 0.05 мм" },
        new() { Code = "РСП-18/Bel-317", Name = "Боковина 225/55R18", Sub = "Усиленный каркас SUV", Line = "К-2 / Вал №1", Temp = "98 – 104 °C", Speed = "22.0 ± 0.3", Tol = "1.25 ± 0.03 мм" },
        new() { Code = "РСП-20/Bel-401", Name = "Герметик 175/70R13", Sub = "Бутилкаучуковый компаунд", Line = "К-1 / Вал №2", Temp = "90 – 95 °C", Speed = "14.0 ± 0.2", Tol = "0.85 ± 0.02 мм", Approved = false },
        new() { Code = "РСП-14/Bel-147", Name = "Подканавочный слой 185/65R15", Sub = "Промежуточный амортизатор", Line = "К-3 / Вал №4", Temp = "110 – 115 °C", Speed = "19.0 ± 0.4", Tol = "2.10 ± 0.08 мм" },
        new() { Code = "РСП-22/Bel-520", Name = "Экранирующий слой 245/45R19", Sub = "Арамидный корд высокой плотности", Line = "К-2 / Вал №2", Temp = "102 – 108 °C", Speed = "16.0 ± 0.3", Tol = "1.10 ± 0.04 мм", Approved = false },
    };
    readonly List<Batch> _batches = new()
    {
        new() { Id = "#РБ-2024-8849", Mix = "Смесь протекторная 215/65R16 Bel-205, Вал №3", Temp = 118.5, Max = 112, Visc = 68, ViscLim = 65, Sulfur = 1.8 },
        new() { Id = "#РБ-2024-8851", Mix = "Смесь боковинная 225/55R18 Bel-317, Вал №1", Temp = 107.3, Max = 104, Visc = 63, ViscLim = 65, Sulfur = 1.7 },
    };
    int _checked = 142, _deviations = 4, _quarantine = 2;
    readonly double[] _tempHist = { 108.2, 109.1, 110.4, 111.2, 113.8 };

    Batch? CurBatch => _batches.FirstOrDefault(b => b.State == "pending");

    WorkplaceDto BuildQuality()
    {
        var pending = _recipes.Count(r => !r.Approved);
        var vm = new WorkplaceDto
        {
            Role = Roles.QualityEngineer, Title = "Рабочее место: Техническая группа", Tag = "Цех каландрования №2",
            Subtitle = "Контроль соблюдения рецептур резиносмесей, технологических регламентов каландрования и качества кордного полотна",
            ActiveMenu = "Рецептурные карты"
        };
        vm.HeaderActions.Add(B("Обновить данные", "outline", "refresh"));
        vm.Kpis.Add(new("Проверено замеров", _checked.ToString(), $"{F1(Math.Round((_checked - _deviations) * 1000.0 / _checked) / 10)}% соответствия ТУ", null, "ok"));
        vm.Kpis.Add(new("Отклонения T°/охлаждение", _deviations.ToString(), "Каландры №1, №3 (Δ +4..+7 °C)", null, "warn"));
        vm.Kpis.Add(new("На согласовании", pending.ToString(), pending > 0 ? "Ожидает вердикта технолога" : "Нет ожидающих карт", null, "info"));
        vm.Kpis.Add(new("В карантине (брак)", _quarantine.ToString(), "Изолированы на участке ВТК", null, "bad"));

        var b = CurBatch;
        if (b != null)
            vm.Alert = new AlertDto("ВНИМАНИЕ ТЕХНОЛОГА", b.Mix,
                $"{b.Id} • Температура смеси {F1(b.Temp)} °C при регламентном максимуме {F1(b.Max)} °C (отклонение +{F1(b.Temp - b.Max)} °C). " +
                $"Вязкость по Муни {b.Visc} ML (предел {b.ViscLim}), сера {F1(b.Sulfur)}%.",
                new List<ActionBtn>
                {
                    B("Согласовать допуск по ТУ", "primary", "q_approve", b.Id),
                    B("Направить на повторную переработку", "outline", "q_rework", b.Id),
                    B("В карантин", "danger", "q_quarantine", b.Id),
                });

        var rows = _recipes.Select(r => new[]
        {
            T(r.Code, mono: true), T(r.Name, sub: r.Sub), T(r.Line),
            T(r.Temp, r.Approved ? null : "warn"), T(r.Speed), T(r.Tol),
            T(r.Approved ? "Утверждено" : "В ревизии", r.Approved ? "ok" : "warn"),
            Btns(r.Approved ? B("Карта ТУ", "link", "recipe_card", r.Code) : B("Согласовать", "warn", "recipe_approve", r.Code))
        }).ToList();
        vm.Tables.Add(new("Журнал рецептурных карт и утверждённых технологических допусков",
            new[] { "Шифр смеси / карта", "Назначение & типоразмер", "Линия / вал", "Режим T° (регламент)", "Скорость (м/мин)", "Допуск толщины", "Статус карты", "Действие" },
            rows, "Показано 5 из 28 активных рецептурных карт цеха ЗМШ"));

        var cur = b?.Temp ?? 111.0;
        vm.Chart = new ChartDto("Температура смеси на валу, °C (текущая смена)", "line", "°C", "Регламентный максимум", "Температура смеси",
            new[] { "10:30", "10:45", "11:00", "11:15", "11:30", "11:42" },
            Enumerable.Repeat(b?.Max ?? 112.0, 6).ToArray(),
            _tempHist.Append(cur).ToArray());
        return vm;
    }

    ActionResponse DoQuality(ActionRequest q)
    {
        var b = _batches.FirstOrDefault(x => x.Id == q.Target);
        switch (q.Action)
        {
            case "q_approve":
                if (b == null) break; b.State = "approved"; _checked++;
                return ActionResponse.Done($"{b.Id}: допуск по ТУ согласован");
            case "q_rework":
                if (b == null) break; b.State = "rework"; _checked++;
                return new ActionResponse { Tone = "info", Message = $"{b.Id}: направлена на повторную переработку" };
            case "q_quarantine":
                if (b == null) break; b.State = "quarantine"; _checked++; _quarantine++;
                return new ActionResponse { Tone = "bad", Message = $"{b.Id}: партия помещена в карантин" };
            case "recipe_approve":
            {
                var r = _recipes.FirstOrDefault(x => x.Code == q.Target); if (r == null) break;
                r.Approved = true; return ActionResponse.Done($"Рецептурная карта {r.Code} утверждена");
            }
            case "recipe_card":
            {
                var r = _recipes.FirstOrDefault(x => x.Code == q.Target); if (r == null) break;
                return ActionResponse.Modal($"Карта ТУ {r.Code}", new[]
                {
                    $"Назначение: {r.Name}", $"Особенности: {r.Sub}", $"Линия / вал: {r.Line}", $"Режим T°: {r.Temp}",
                    $"Скорость: {r.Speed} м/мин", $"Допуск толщины: {r.Tol}", $"Статус: {(r.Approved ? "Утверждено" : "В ревизии")}"
                });
            }
        }
        return ActionResponse.Warn("Действие не выполнено");
    }
}
