namespace Belshina.Shared;

/// <summary>Роли пользователей = рабочие места цеха.</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string DeputyChief = "DeputyChief";         // Заместитель начальника цеха
    public const string QualityEngineer = "QualityEngineer"; // Техническая группа / ОТК
    public const string Programmer = "Programmer";           // Программист АСУ
    public const string SalesDeputy = "SalesDeputy";         // Заместитель начальника сбыта
    public const string Logist = "Logist";                   // Логист
    public const string Storekeeper = "Storekeeper";         // Кладовщик

    /// <summary>Все рабочие места (без Admin).</summary>
    public static readonly string[] Workplaces =
        { DeputyChief, QualityEngineer, Programmer, SalesDeputy, Logist, Storekeeper };

    public static string Title(string role) => role switch
    {
        DeputyChief => "Заместитель начальника цеха",
        QualityEngineer => "Техническая группа (ОТК)",
        Programmer => "Программист",
        SalesDeputy => "Заместитель начальника сбыта",
        Logist => "Логист",
        Storekeeper => "Кладовщик",
        _ => "Администратор"
    };
}
