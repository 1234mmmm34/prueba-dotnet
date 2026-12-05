using System.Reflection;
using System.Text.Json.Serialization;

namespace MaintenanceApi.Data;

public static class EnumValues<TEnum> where TEnum : struct, Enum
{
    private static readonly Dictionary<TEnum, string> ToDb = Enum.GetValues<TEnum>()
        .ToDictionary(value => value, GetDbName);

    private static readonly Dictionary<string, TEnum> FromDb = ToDb
        .ToDictionary(pair => pair.Value, pair => pair.Key);

    public static string ToDatabase(TEnum value) => ToDb[value];

    public static TEnum FromDatabase(string value) => FromDb[value];

    private static string GetDbName(TEnum value)
    {
        var member = typeof(TEnum).GetField(value.ToString())!;
        return member.GetCustomAttribute<JsonStringEnumMemberNameAttribute>()?.Name ?? value.ToString();
    }
}
